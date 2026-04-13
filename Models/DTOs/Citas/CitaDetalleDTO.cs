namespace MediCare.API.Models.DTOs.Citas;

public record CitaDetalleDTO(
    int Id,
    string Folio,
    string Fecha,
    string Hora,
    int DuracionMin,
    string Motivo,
    string Tipo,
    string Estado,
    string? Notas,
    PacienteResumenDTO Paciente,
    MedicoResumenDTO Medico
);

public record PacienteResumenDTO(
    int Id,
    string Folio,
    string Nombre,
    string Telefono,
    string? Email
);

public record MedicoResumenDTO(
    int Id,
    string Nombre,
    string? Especialidad,
    string? Cedula,
    string Email
);
