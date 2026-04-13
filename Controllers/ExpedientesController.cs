using MediCare.API.Models.DTOs.Expediente;
using MediCare.API.Models.Responses;
using MediCare.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.API.Controllers;

[ApiController]
[Authorize(Roles = "admin,medico")]
[Route("api/[controller]")]
public class ExpedientesController : ControllerBase
{
    private readonly ExpedienteService _expedienteService;

    public ExpedientesController(ExpedienteService expedienteService)
    {
        _expedienteService = expedienteService;
    }

    [HttpGet("{pacienteId:int}")]
    public async Task<ActionResult<ApiResponse<ExpedienteDTO>>> GetExpediente(int pacienteId, CancellationToken cancellationToken)
    {
        var result = await _expedienteService.GetExpedienteAsync(pacienteId, cancellationToken);
        return Ok(new ApiResponse<ExpedienteDTO>(true, result, null));
    }

    [HttpGet("{pacienteId:int}/notas")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<NotaEvolucionDTO>>>> GetNotas(int pacienteId, CancellationToken cancellationToken)
    {
        var result = await _expedienteService.GetNotasAsync(pacienteId, cancellationToken);
        return Ok(new ApiResponse<IReadOnlyCollection<NotaEvolucionDTO>>(true, result, null));
    }

    [HttpPost("{pacienteId:int}/notas")]
    public async Task<ActionResult<ApiResponse<NotaEvolucionDTO>>> CreateNota(
        int pacienteId,
        [FromBody] NotaCreateDTO dto,
        CancellationToken cancellationToken)
    {
        var result = await _expedienteService.CreateNotaAsync(pacienteId, dto, cancellationToken);
        return Ok(new ApiResponse<NotaEvolucionDTO>(true, result, null));
    }

    [HttpGet("{pacienteId:int}/recetas")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<RecetaDTO>>>> GetRecetas(int pacienteId, CancellationToken cancellationToken)
    {
        var result = await _expedienteService.GetRecetasAsync(pacienteId, cancellationToken);
        return Ok(new ApiResponse<IReadOnlyCollection<RecetaDTO>>(true, result, null));
    }

    [HttpPost("{pacienteId:int}/recetas")]
    public async Task<ActionResult<ApiResponse<RecetaDTO>>> CreateReceta(
        int pacienteId,
        [FromBody] RecetaCreateDTO dto,
        CancellationToken cancellationToken)
    {
        var result = await _expedienteService.CreateRecetaAsync(pacienteId, dto, cancellationToken);
        return Ok(new ApiResponse<RecetaDTO>(true, result, null));
    }
}
