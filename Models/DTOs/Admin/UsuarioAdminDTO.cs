namespace MediCare.API.Models.DTOs.Admin;

public record UsuarioAdminDTO(
    int     Id,
    string  Nombre,
    string  Apellidos,
    string  NombreCompleto,
    string  Email,
    string  Rol,
    string? Especialidad,
    string? Cedula,
    bool    Activo,
    string  CreatedAt
);
