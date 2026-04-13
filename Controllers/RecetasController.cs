using MediCare.API.Models.DTOs.Expediente;
using MediCare.API.Models.Responses;
using MediCare.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.API.Controllers;

[ApiController]
[Authorize(Roles = "admin,medico")]
[Route("api/[controller]")]
public class RecetasController : ControllerBase
{
    private readonly ExpedienteService _expedienteService;

    public RecetasController(ExpedienteService expedienteService)
    {
        _expedienteService = expedienteService;
    }

    [HttpPatch("{id:int}/imprimir")]
    public async Task<ActionResult<ApiResponse<RecetaDTO>>> MarcarImpresa(
        int id,
        [FromBody] RecetaImprimirDTO dto,
        CancellationToken cancellationToken)
    {
        var result = await _expedienteService.MarcarImpresaAsync(id, dto.Impresa, cancellationToken);
        return Ok(new ApiResponse<RecetaDTO>(true, result, null));
    }
}
