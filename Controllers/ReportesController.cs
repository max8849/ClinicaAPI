using System.Globalization;
using MediCare.API.Middleware;
using MediCare.API.Models.DTOs.Reportes;
using MediCare.API.Models.Responses;
using MediCare.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.API.Controllers;

[ApiController]
[Authorize(Roles = "admin,medico")]
[Route("api/[controller]")]
public class ReportesController : ControllerBase
{
    private readonly ReporteService _svc;

    public ReportesController(ReporteService svc)
    {
        _svc = svc;
    }

    /// <summary>
    /// Reporte de citas en un rango de fechas.
    /// </summary>
    [HttpGet("citas")]
    [ProducesResponseType(typeof(ApiResponse<ReporteCitasDTO>), 200)]
    public async Task<ActionResult<ApiResponse<ReporteCitasDTO>>> GetCitas(
        [FromQuery] string? desde,
        [FromQuery] string? hasta,
        [FromQuery] int?    medicoId,
        CancellationToken   ct = default)
    {
        var hoy      = DateOnly.FromDateTime(DateTime.Today);
        var fechaDesde = ParseDate(desde, hoy.AddDays(-29)); // últimos 30 días por defecto
        var fechaHasta = ParseDate(hasta, hoy);

        var result = await _svc.GetReporteCitasAsync(fechaDesde, fechaHasta, medicoId, ct);
        return Ok(new ApiResponse<ReporteCitasDTO>(true, result, null));
    }

    /// <summary>
    /// Reporte general de pacientes.
    /// </summary>
    [HttpGet("pacientes")]
    [ProducesResponseType(typeof(ApiResponse<ReportePacientesDTO>), 200)]
    public async Task<ActionResult<ApiResponse<ReportePacientesDTO>>> GetPacientes(CancellationToken ct)
    {
        var result = await _svc.GetReportePacientesAsync(ct);
        return Ok(new ApiResponse<ReportePacientesDTO>(true, result, null));
    }

    /// <summary>
    /// Reporte de rendimiento por médico en un rango de fechas.
    /// </summary>
    [HttpGet("medicos")]
    [ProducesResponseType(typeof(ApiResponse<ReporteMedicosDTO>), 200)]
    public async Task<ActionResult<ApiResponse<ReporteMedicosDTO>>> GetMedicos(
        [FromQuery] string? desde,
        [FromQuery] string? hasta,
        CancellationToken   ct = default)
    {
        var hoy        = DateOnly.FromDateTime(DateTime.Today);
        var fechaDesde = ParseDate(desde, new DateOnly(hoy.Year, hoy.Month, 1)); // inicio de mes
        var fechaHasta = ParseDate(hasta, hoy);

        var result = await _svc.GetReporteMedicosAsync(fechaDesde, fechaHasta, ct);
        return Ok(new ApiResponse<ReporteMedicosDTO>(true, result, null));
    }

    // ── Helper ────────────────────────────────────────────────────────
    private static DateOnly ParseDate(string? input, DateOnly fallback)
    {
        if (string.IsNullOrWhiteSpace(input)) return fallback;

        if (DateOnly.TryParseExact(input, "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            return parsed;

        throw new ApiException(StatusCodes.Status400BadRequest,
            $"Fecha inválida '{input}'. Usa formato YYYY-MM-DD.");
    }
}
