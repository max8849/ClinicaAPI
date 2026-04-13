namespace MediCare.API.Models.DTOs.Reportes;

public record ReportePacientesDTO(
    int TotalActivos,
    int TotalInactivos,
    int NuevosMes,
    int NuevosAnio,
    IReadOnlyCollection<PacientesPorSexoDTO>  PorSexo,
    IReadOnlyCollection<PacientesPorEdadDTO>  PorRangoEdad,
    IReadOnlyCollection<PacientesPorMesDTO>   RegistrosPorMes,
    IReadOnlyCollection<TopDiagnosticoDTO>    TopDiagnosticos,
    IReadOnlyCollection<TopAlergiaDTO>        TopAlergias
);

public record PacientesPorSexoDTO(string Sexo, int Total);
public record PacientesPorEdadDTO(string Rango, int Total);
public record PacientesPorMesDTO(int Anio, int Mes, string NombreMes, int Total);
public record TopDiagnosticoDTO(string Diagnostico, int Frecuencia);
public record TopAlergiaDTO(string Alergia, int Frecuencia);
