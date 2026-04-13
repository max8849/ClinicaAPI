namespace MediCare.API.Models.DTOs.Auth;

public record UsuarioDTO(
    int Id,
    string Nombre,
    string Apellidos,
    string NombreCompleto,
    string Email,
    string Rol,
    string? Especialidad,
    string? Cedula
);
