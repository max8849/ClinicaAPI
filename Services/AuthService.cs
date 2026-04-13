using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BCrypt.Net;
using MediCare.API.Data;
using MediCare.API.Middleware;
using MediCare.API.Models.DTOs.Auth;
using MediCare.API.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace MediCare.API.Services;

public class AuthService
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _configuration;

    public AuthService(AppDbContext db, IConfiguration configuration)
    {
        _db = db;
        _configuration = configuration;
    }

    public async Task<LoginResponseDTO> LoginAsync(LoginDTO dto, CancellationToken cancellationToken = default)
    {
        var email = dto.Email.Trim();

        var usuario = await _db.Usuarios
            .FirstOrDefaultAsync(x => x.Email == email && x.Activo, cancellationToken);

        if (usuario is null || !BCrypt.Net.BCrypt.Verify(dto.Password, usuario.PasswordHash))
        {
            throw new ApiException(StatusCodes.Status401Unauthorized, "Credenciales inválidas");
        }

        return BuildLoginResponse(usuario);
    }

    public LoginResponseDTO BuildLoginResponse(Usuario usuario)
    {
        var expiresHours = _configuration.GetValue<int>("Jwt:ExpiresHours");
        var expiresAt = DateTime.UtcNow.AddHours(expiresHours <= 0 ? 8 : expiresHours);
        var token = GenerateToken(usuario, expiresAt);

        return new LoginResponseDTO(
            token,
            ToUsuarioDto(usuario),
            expiresAt
        );
    }

    public static UsuarioDTO ToUsuarioDto(Usuario usuario)
        => new(
            usuario.Id,
            usuario.Nombre,
            usuario.Apellidos,
            $"{usuario.Nombre} {usuario.Apellidos}".Trim(),
            usuario.Email,
            usuario.Rol,
            usuario.Especialidad,
            usuario.Cedula
        );

    private string GenerateToken(Usuario usuario, DateTime expiresAt)
    {
        var key = _configuration["Jwt:Key"]
                  ?? throw new InvalidOperationException("La configuración Jwt:Key es obligatoria.");

        var issuer = _configuration["Jwt:Issuer"];
        var audience = _configuration["Jwt:Audience"];

        var claims = new List<Claim>
        {
            new("sub", usuario.Id.ToString()),
            new(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new(ClaimTypes.Email, usuario.Email),
            new("email", usuario.Email),
            new(ClaimTypes.Role, usuario.Rol),
            new("role", usuario.Rol),
            new("nombre", $"{usuario.Nombre} {usuario.Apellidos}".Trim())
        };

        if (!string.IsNullOrWhiteSpace(usuario.Cedula))
        {
            claims.Add(new Claim("cedula", usuario.Cedula));
        }

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer,
            audience,
            claims,
            expires: expiresAt,
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
