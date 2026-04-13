using MediCare.API.Models.DTOs.Recordatorios;
using MediCare.API.Models.Responses;
using MediCare.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class RecordatoriosController : ControllerBase
{
    private readonly RecordatorioService _svc;

    public RecordatoriosController(RecordatorioService svc)
    {
        _svc = svc;
    }

    /// <summary>
    /// Envía un recordatorio manual para una cita específica.
    /// Útil desde el panel cuando el médico quiere avisar de inmediato.
    /// </summary>
    [Authorize(Roles = "admin,medico,recepcionista")]
    [HttpPost("enviar")]
    [ProducesResponseType(typeof(ApiResponse<RecordatorioDTO>), 201)]
    public async Task<ActionResult<ApiResponse<RecordatorioDTO>>> EnviarManual(
        [FromBody] EnviarManualDTO dto,
        CancellationToken ct)
    {
        var result = await _svc.EnviarManualAsync(dto.CitaId, dto.Canal, ct);
        return CreatedAtAction(nameof(GetByCita), new { citaId = dto.CitaId },
            new ApiResponse<RecordatorioDTO>(true, result, "Recordatorio enviado correctamente"));
    }


    /// <summary>
    /// Lista todos los recordatorios enviados para una cita.
    /// </summary>
    [HttpGet("cita/{citaId:int}")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<RecordatorioDTO>>), 200)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<RecordatorioDTO>>>> GetByCita(
        int citaId, CancellationToken ct)
    {
        var result = await _svc.GetByCitaAsync(citaId, ct);
        return Ok(new ApiResponse<IReadOnlyCollection<RecordatorioDTO>>(true, result, null));
    }

    [HttpGet("fecha/{fecha}")]
    public async Task<ActionResult<ApiResponse<List<RecordatorioDTO>>>> GetByFecha(
    string fecha, CancellationToken cancellationToken)
    {
        var result = await _svc.GetByFechaAsync(fecha, cancellationToken);
        return Ok(new ApiResponse<List<RecordatorioDTO>>(true, result, null));
    }

    /// <summary>
    /// Estadísticas de recordatorios para el dashboard / reportes.
    /// </summary>
    [Authorize(Roles = "admin,medico")]
    [HttpGet("stats")]
    [ProducesResponseType(typeof(ApiResponse<RecordatorioStatsDTO>), 200)]
    public async Task<ActionResult<ApiResponse<RecordatorioStatsDTO>>> GetStats(
        [FromQuery] string? desde,
        [FromQuery] string? hasta,
        CancellationToken   ct)
    {
        var hoy     = DateOnly.FromDateTime(DateTime.Today);
        var dDesde  = ParseDate(desde, hoy.AddDays(-29));
        var dHasta  = ParseDate(hasta, hoy);
        var result  = await _svc.GetStatsAsync(dDesde, dHasta, ct);
        return Ok(new ApiResponse<RecordatorioStatsDTO>(true, result, null));
    }

    private static DateOnly ParseDate(string? input, DateOnly fallback)
    {
        if (string.IsNullOrWhiteSpace(input)) return fallback;
        return DateOnly.TryParseExact(input, "yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var d) ? d : fallback;
    }


}
