using MediCare.API.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediCare.API.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(AppDbContext db, IConfiguration config, IWebHostEnvironment env)
    {
        if (await db.Usuarios.AnyAsync()) return;

        var adminEmail    = config["Seed:AdminEmail"];
        var adminPassword = config["Seed:AdminPassword"];

        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
        {
            await db.Usuarios.AddAsync(new Usuario
            {
                Nombre       = config["Seed:AdminNombre"]    ?? "Admin",
                Apellidos    = config["Seed:AdminApellidos"] ?? "Sistema",
                Email        = adminEmail,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword),
                Rol          = "admin",
                Activo       = true
            });
            await db.SaveChangesAsync();
            return;
        }

        // Sin config de seed y fuera de desarrollo → no crear nada (evita usuarios demo en prod)
        if (!env.IsDevelopment()) return;

        // Usuarios de demostración para desarrollo (contraseña: MediCare2024!)
        const string devHash = "$2b$12$aX04b7M.XzILNFDVFRc/3ehUAO5YQXQYtkW4gl3jtw80kf57SJHou";
        var usuarios = new List<Usuario>
        {
            new() { Nombre="Admin",     Apellidos="MediCare",       Email="admin@clinica.mx",
                    PasswordHash=devHash, Rol="admin",         Activo=true },
            new() { Nombre="Carlos",    Apellidos="Mendoza Ríos",   Email="cmendoza@clinica.mx",
                    PasswordHash=devHash, Rol="medico",        Especialidad="Medicina General",
                    Cedula="4521890",   Activo=true },
            new() { Nombre="Laura",     Apellidos="Vega Castillo",  Email="lvega@clinica.mx",
                    PasswordHash=devHash, Rol="medico",        Especialidad="Pediatría",
                    Cedula="3318742",   Activo=true },
            new() { Nombre="Roberto",   Apellidos="Sánchez Torres", Email="rsanchez@clinica.mx",
                    PasswordHash=devHash, Rol="medico",        Especialidad="Medicina Interna",
                    Cedula="5601234",   Activo=true },
            new() { Nombre="Recepción", Apellidos="Demo",           Email="recepcion@clinica.mx",
                    PasswordHash=devHash, Rol="recepcionista", Activo=true }
        };

        await db.Usuarios.AddRangeAsync(usuarios);
        await db.SaveChangesAsync();
    }
}
