using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using MediCare.API.Data;
using MediCare.API.Middleware;
using MediCare.API.Models.Responses;
using MediCare.API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// ── Base de datos ─────────────────────────────────────────────────────
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddScoped<SmsService>();
builder.Services.AddScoped<RecordatorioService>();
// builder.Services.AddHostedService<RecordatorioJob>(); // Twilio deshabilitado

// ── JWT ───────────────────────────────────────────────────────────────
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var jwtSection = builder.Configuration.GetSection("Jwt");
        var key = builder.Configuration["Jwt:Key"];

        if (string.IsNullOrWhiteSpace(key))
            throw new InvalidOperationException("La configuración Jwt:Key es obligatoria.");

        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.SaveToken = true;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidIssuer              = jwtSection["Issuer"],
            ValidateAudience         = true,
            ValidAudience            = jwtSection["Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            ValidateLifetime         = true,
            ClockSkew                = TimeSpan.Zero,
            NameClaimType            = "nombre",
            RoleClaimType            = ClaimTypes.Role
        };

        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                if (context.Exception is SecurityTokenExpiredException)
                    context.Response.Headers.Append("x-token-expired", "true");
                return Task.CompletedTask;
            },
            OnChallenge = async context =>
            {
                if (context.Response.HasStarted) return;
                context.HandleResponse();
                context.Response.StatusCode  = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";
                var expired = context.Response.Headers
                    .TryGetValue("x-token-expired", out var h) &&
                    h.ToString().Equals("true", StringComparison.OrdinalIgnoreCase);
                var message = expired ? "Token expirado" : "No autorizado";
                var payload = JsonSerializer.Serialize(
                    new ApiResponse<object>(false, null, message),
                    new JsonSerializerOptions(JsonSerializerDefaults.Web)
                    { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull });
                await context.Response.WriteAsync(payload);
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode  = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";
                var payload = JsonSerializer.Serialize(
                    new ApiResponse<object>(false, null, "No tienes permisos para esta acción"),
                    new JsonSerializerOptions(JsonSerializerDefaults.Web)
                    { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull });
                await context.Response.WriteAsync(payload);
            }
        };
    });

builder.Services.AddAuthorization();

// ── CORS ──────────────────────────────────────────────────────────────
var corsOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
                  ?? Array.Empty<string>();

builder.Services.AddCors(options =>
    options.AddPolicy("MediCareCors", policy =>
        policy.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod()));

// ── Controllers + JSON ────────────────────────────────────────────────
builder.Services
    .AddControllers()
    .AddJsonOptions(opts =>
    {
        opts.JsonSerializerOptions.PropertyNamingPolicy        = JsonNamingPolicy.CamelCase;
        opts.JsonSerializerOptions.DefaultIgnoreCondition      = JsonIgnoreCondition.WhenWritingNull;
    });

builder.Services.Configure<JsonOptions>(opts =>
{
    opts.SerializerOptions.PropertyNamingPolicy   = JsonNamingPolicy.CamelCase;
    opts.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});

builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var firstError = context.ModelState.Values
            .SelectMany(v => v.Errors)
            .Select(e => e.ErrorMessage)
            .FirstOrDefault();

        return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(
            new ApiResponse<object>(false, null,
                string.IsNullOrWhiteSpace(firstError) ? "Validación fallida" : firstError));
    };
});

// ── Swagger ───────────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title       = "MediCare API",
        Version     = "v2",
        Description = "API para gestión de clínicas y consultorios privados — v2 con admin y reportes"
    });

    var jwtScheme = new OpenApiSecurityScheme
    {
        Name          = "Authorization",
        Description   = "JWT Bearer: Bearer {token}",
        In            = ParameterLocation.Header,
        Type          = SecuritySchemeType.Http,
        Scheme        = "bearer",
        BearerFormat  = "JWT",
        Reference     = new OpenApiReference
        {
            Type = ReferenceType.SecurityScheme,
            Id   = JwtBearerDefaults.AuthenticationScheme
        }
    };

    options.AddSecurityDefinition(jwtScheme.Reference.Id, jwtScheme);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [jwtScheme] = Array.Empty<string>()
    });
});

// ── Servicios de la aplicación ────────────────────────────────────────
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<PacienteService>();
builder.Services.AddScoped<CitaService>();
builder.Services.AddScoped<ExpedienteService>();
builder.Services.AddScoped<FolioService>();
builder.Services.AddScoped<UsuarioService>();   // ← nuevo
builder.Services.AddScoped<ReporteService>();   // ← nuevo

// ── Pipeline ──────────────────────────────────────────────────────────
var app = builder.Build();

app.UseMiddleware<ExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("MediCareCors");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// ── Migración + seed ──────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await DbInitializer.SeedAsync(db, app.Configuration, app.Environment);
}

app.Run();
