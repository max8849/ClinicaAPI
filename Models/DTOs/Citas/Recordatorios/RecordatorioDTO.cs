namespace MediCare.API.Models.DTOs.Recordatorios;

public record RecordatorioDTO(
    int     Id,
    int     CitaId,
    string  CitaFolio,
    string  PacienteNombre,
    string  Telefono,
    string  Canal,
    string  Estado,
    string? Respuesta,
    string  EnviadoAt,
    string? RespondidoAt
);

public record RecordatorioStatsDTO(
    int TotalEnviados,
    int Confirmados,
    int Cancelados,
    int SinRespuesta,
    int Errores,
    decimal PorcentajeRespuesta
);
