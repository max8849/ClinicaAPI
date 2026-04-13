namespace MediCare.API.Models.DTOs.Citas;

public record CitaDTO(
    int Id,
    string Folio,
    int PacienteId,
    string PacienteNombre,
    int MedicoId,
    string MedicoNombre,
    string? MedicoEspecialidad,
    string Fecha,
    string Hora,
    int DuracionMin,
    string Motivo,
    string Tipo,
    string Estado,
    string? Notas
);
