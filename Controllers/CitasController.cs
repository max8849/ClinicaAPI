using MediCare.API.Models.DTOs.Citas;
using MediCare.API.Models.DTOs.Common;
using MediCare.API.Models.Responses;
using MediCare.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class CitasController : ControllerBase
{
    private readonly CitaService _citaService;

    public CitasController(CitaService citaService)
    {
        _citaService = citaService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResultDTO<CitaDTO>>>> Get(
        [FromQuery] string? fecha,
        [FromQuery] string? estado,
        [FromQuery] int? medicoId,
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _citaService.GetPagedAsync(fecha, estado, medicoId, q, page, pageSize, cancellationToken);
        return Ok(new ApiResponse<PagedResultDTO<CitaDTO>>(true, result, null));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<CitaDetalleDTO>>> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await _citaService.GetByIdAsync(id, cancellationToken);
        return Ok(new ApiResponse<CitaDetalleDTO>(true, result, null));
    }

    [Authorize(Roles = "admin,medico,recepcionista")]
    [HttpPost]
    public async Task<ActionResult<ApiResponse<CitaDTO>>> Create([FromBody] CitaCreateDTO dto, CancellationToken cancellationToken)
    {
        var result = await _citaService.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, new ApiResponse<CitaDTO>(true, result, null));
    }

    [Authorize(Roles = "admin,medico")]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<CitaDTO>>> Update(int id, [FromBody] CitaUpdateDTO dto, CancellationToken cancellationToken)
    {
        var result = await _citaService.UpdateAsync(id, dto, cancellationToken);
        return Ok(new ApiResponse<CitaDTO>(true, result, null));
    }

    [Authorize(Roles = "admin,medico,recepcionista")]
    [HttpPatch("{id:int}/estado")]
    public async Task<ActionResult<ApiResponse<CitaDTO>>> UpdateEstado(
        int id,
        [FromBody] CitaEstadoUpdateDTO dto,
        CancellationToken cancellationToken)
    {
        var result = await _citaService.UpdateEstadoAsync(id, dto.Estado, cancellationToken);
        return Ok(new ApiResponse<CitaDTO>(true, result, null));
    }

    [Authorize(Roles = "admin,medico")]
    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponse<CitaDTO>>> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await _citaService.CancelAsync(id, cancellationToken);
        return Ok(new ApiResponse<CitaDTO>(true, result, "Cita cancelada correctamente"));
    }
}
