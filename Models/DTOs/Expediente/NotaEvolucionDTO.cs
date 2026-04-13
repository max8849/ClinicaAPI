namespace MediCare.API.Models.DTOs.Expediente;

public record NotaEvolucionDTO(
    int Id,
    int PacienteId,
    int? CitaId,
    int MedicoId,
    string MedicoNombre,
    string Fecha,
    string Hora,
    string MotivoConsulta,
    string ExploracionFisica,
    string Diagnostico,
    string Plan,
    decimal? Peso,
    decimal? Talla,
    decimal? Imc,
    decimal? Temperatura,
    string? TensionArterial,
    int? FrecuenciaCardiaca,
    int? FrecuenciaRespiratoria,
    int? SaturacionO2,
    string FirmadoPor,
    string Cedula,
    string CreatedAt
);
