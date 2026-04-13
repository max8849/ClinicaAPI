using MediCare.API.Data;
using MediCare.API.Models.DTOs.Auth;
using MediCare.API.Models.Responses;
using MediCare.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediCare.API.Controllers;

/// <summary>
/// Endpoint público (autenticado) para consultar médicos activos.
/// La gestión CRUD de médicos se hace desde /api/usuarios (solo admin).
/// </summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
public class MedicosController : ControllerBase
{
    private readonly AppDbContext _db;

    public MedicosController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<UsuarioDTO>>), 200)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<UsuarioDTO>>>> Get(CancellationToken ct)
    {
        var medicos = await _db.Usuarios
            .AsNoTracking()
            .Where(x => x.Activo && x.Rol == "medico")
            .OrderBy(x => x.Apellidos).ThenBy(x => x.Nombre)
            .ToListAsync(ct);

        var result = medicos.Select(AuthService.ToUsuarioDto).ToList();
        return Ok(new ApiResponse<IReadOnlyCollection<UsuarioDTO>>(true, result, null));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<UsuarioDTO>), 200)]
    public async Task<ActionResult<ApiResponse<UsuarioDTO>>> GetById(int id, CancellationToken ct)
    {
        var medico = await _db.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.Activo && x.Rol == "medico", ct);

        if (medico is null)
            return NotFound(new ApiResponse<object>(false, null, "Médico no encontrado"));

        return Ok(new ApiResponse<UsuarioDTO>(true, AuthService.ToUsuarioDto(medico), null));
    }
}
