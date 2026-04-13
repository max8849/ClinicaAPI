namespace MediCare.API.Models.DTOs.Dashboard;

public record DashboardStatsDTO(
    int CitasHoy,
    int Confirmadas,
    int Pendientes,
    int CompletadasMes,
    int TotalPacientes,
    int TotalMedicos,
    int CitasSemana,
    int NuevosPacientesMes
);
