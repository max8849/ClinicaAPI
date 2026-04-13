using MediCare.API.Data;
using MediCare.API.Models.DTOs.Dashboard;
using MediCare.API.Models.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediCare.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _db;

    public DashboardController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("stats")]
    [ProducesResponseType(typeof(ApiResponse<DashboardStatsDTO>), 200)]
    public async Task<ActionResult<ApiResponse<DashboardStatsDTO>>> GetStats(CancellationToken ct)
    {
        var hoy         = DateOnly.FromDateTime(DateTime.Today);
        var inicioSemana = hoy.AddDays(-(int)DateTime.Today.DayOfWeek);
        var inicioMes   = new DateOnly(hoy.Year, hoy.Month, 1);
        var finMes      = inicioMes.AddMonths(1);

        var citasHoy    = await _db.Citas.CountAsync(x => x.Fecha == hoy, ct);
        var confirmadas = await _db.Citas.CountAsync(
            x => x.Fecha == hoy && (x.Estado == "confirmada" || x.Estado == "en_curso"), ct);
        var pendientes  = await _db.Citas.CountAsync(
            x => x.Fecha == hoy && x.Estado == "programada", ct);
        var completadasMes = await _db.Citas.CountAsync(
            x => x.Fecha >= inicioMes && x.Fecha < finMes && x.Estado == "completada", ct);
        var totalPacientes = await _db.Pacientes.CountAsync(x => x.Activo, ct);
        var totalMedicos   = await _db.Usuarios.CountAsync(x => x.Activo && x.Rol == "medico", ct);
        var citasSemana    = await _db.Citas.CountAsync(
            x => x.Fecha >= inicioSemana && x.Fecha <= hoy, ct);
        var nuevosPacientesMes = await _db.Pacientes.CountAsync(
            x => x.CreatedAt >= inicioMes.ToDateTime(TimeOnly.MinValue) &&
                 x.CreatedAt < finMes.ToDateTime(TimeOnly.MinValue), ct);

        var dto = new DashboardStatsDTO(
            citasHoy, confirmadas, pendientes, completadasMes,
            totalPacientes, totalMedicos, citasSemana, nuevosPacientesMes);

        return Ok(new ApiResponse<DashboardStatsDTO>(true, dto, null));
    }
}
