namespace MediCare.API.Models.DTOs.Reportes;

public record ReporteMedicosDTO(
    int TotalMedicos,
    IReadOnlyCollection<RendimientoMedicoDTO> Rendimiento
);

public record RendimientoMedicoDTO(
    int     MedicoId,
    string  MedicoNombre,
    string? Especialidad,
    int     TotalCitas,
    int     Completadas,
    int     Canceladas,
    int     NoAsistio,
    decimal PorcentajeAsistencia,
    int     TotalNotas,
    int     TotalRecetas
);
