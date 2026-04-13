using MediCare.API.Models.DTOs.Citas;
using MediCare.API.Models.DTOs.Common;
using MediCare.API.Models.DTOs.Pacientes;
using MediCare.API.Models.Responses;
using MediCare.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class PacientesController : ControllerBase
{
    private readonly PacienteService _pacienteService;

    public PacientesController(PacienteService pacienteService)
    {
        _pacienteService = pacienteService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResultDTO<PacienteListDTO>>>> Get(
        [FromQuery] string? q,
        [FromQuery] string? sexo,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _pacienteService.GetPagedAsync(q, sexo, page, pageSize, cancellationToken);
        return Ok(new ApiResponse<PagedResultDTO<PacienteListDTO>>(true, result, null));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<PacienteDetalleDTO>>> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await _pacienteService.GetByIdAsync(id, cancellationToken);
        return Ok(new ApiResponse<PacienteDetalleDTO>(true, result, null));
    }

    [Authorize(Roles = "admin,medico")]
    [HttpPost]
    public async Task<ActionResult<ApiResponse<PacienteDetalleDTO>>> Create(
        [FromBody] PacienteCreateDTO dto,
        CancellationToken cancellationToken)
    {
        var result = await _pacienteService.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, new ApiResponse<PacienteDetalleDTO>(true, result, null));
    }

    [Authorize(Roles = "admin,medico")]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<PacienteDetalleDTO>>> Update(
        int id,
        [FromBody] PacienteUpdateDTO dto,
        CancellationToken cancellationToken)
    {
        var result = await _pacienteService.UpdateAsync(id, dto, cancellationToken);
        return Ok(new ApiResponse<PacienteDetalleDTO>(true, result, null));
    }

    [Authorize(Roles = "admin,medico")]
    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(int id, CancellationToken cancellationToken)
    {
        await _pacienteService.DeleteAsync(id, cancellationToken);
        return Ok(new ApiResponse<object>(true, null, "Paciente desactivado correctamente"));
    }

    [HttpGet("{id:int}/citas")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<CitaDTO>>>> GetCitas(int id, CancellationToken cancellationToken)
    {
        var result = await _pacienteService.GetCitasByPacienteAsync(id, cancellationToken);
        return Ok(new ApiResponse<IReadOnlyCollection<CitaDTO>>(true, result, null));
    }
}
