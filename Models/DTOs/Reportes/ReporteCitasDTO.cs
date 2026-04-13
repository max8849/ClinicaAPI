namespace MediCare.API.Models.DTOs.Reportes;

public record ReporteCitasDTO(
    string  FechaDesde,
    string  FechaHasta,
    int     TotalCitas,
    int     Completadas,
    int     Canceladas,
    int     NoAsistio,
    int     Pendientes,
    decimal PorcentajeCompletadas,
    IReadOnlyCollection<CitasPorDiaDTO>    PorDia,
    IReadOnlyCollection<CitasPorMedicoDTO> PorMedico,
    IReadOnlyCollection<CitasPorTipoDTO>   PorTipo,
    IReadOnlyCollection<CitasPorEstadoDTO> PorEstado
);

public record CitasPorDiaDTO(string Fecha, int Total, int Completadas, int Canceladas);

public record CitasPorMedicoDTO(
    int     MedicoId,
    string  MedicoNombre,
    string? Especialidad,
    int     Total,
    int     Completadas,
    int     Canceladas
);

public record CitasPorTipoDTO(string Tipo, int Total);

public record CitasPorEstadoDTO(string Estado, int Total);
