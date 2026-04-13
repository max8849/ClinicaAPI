using MediCare.API.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediCare.API.Data;

public static class DbInitializer
{
    // Contraseña por defecto: MediCare2024!
    private const string DefaultHash = "$2b$12$aX04b7M.XzILNFDVFRc/3ehUAO5YQXQYtkW4gl3jtw80kf57SJHou";

    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Usuarios.AnyAsync()) return;

        var usuarios = new List<Usuario>
        {
            new() { Nombre="Admin",     Apellidos="MediCare",         Email="admin@clinica.mx",
                    PasswordHash=DefaultHash, Rol="admin",          Activo=true },
            new() { Nombre="Carlos",    Apellidos="Mendoza Ríos",     Email="cmendoza@clinica.mx",
                    PasswordHash=DefaultHash, Rol="medico",         Especialidad="Medicina General",
                    Cedula="4521890",   Activo=true },
            new() { Nombre="Laura",     Apellidos="Vega Castillo",    Email="lvega@clinica.mx",
                    PasswordHash=DefaultHash, Rol="medico",         Especialidad="Pediatría",
                    Cedula="3318742",   Activo=true },
            new() { Nombre="Roberto",   Apellidos="Sánchez Torres",   Email="rsanchez@clinica.mx",
                    PasswordHash=DefaultHash, Rol="medico",         Especialidad="Medicina Interna",
                    Cedula="5601234",   Activo=true },
            new() { Nombre="Recepción", Apellidos="Demo",             Email="recepcion@clinica.mx",
                    PasswordHash=DefaultHash, Rol="recepcionista",  Activo=true }
        };

        await db.Usuarios.AddRangeAsync(usuarios);
        await db.SaveChangesAsync();
    }
}
