namespace MediCare.API.Models.DTOs.Pacientes;

public record PacienteListDTO(
    int Id,
    string Folio,
    string Nombre,
    string ApellidoPaterno,
    string? ApellidoMaterno,
    int Edad,
    string Sexo,
    string Telefono,
    string? Email,
    string? Alergias,
    string? UltimaConsulta,
    int TotalConsultas
);
