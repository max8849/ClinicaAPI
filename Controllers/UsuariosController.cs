using MediCare.API.Extensions;
using MediCare.API.Models.DTOs.Admin;
using MediCare.API.Models.DTOs.Auth;
using MediCare.API.Models.DTOs.Common;
using MediCare.API.Models.Responses;
using MediCare.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class UsuariosController : ControllerBase
{
    private readonly UsuarioService _svc;

    public UsuariosController(UsuarioService svc)
    {
        _svc = svc;
    }

    // ── Solo admin ────────────────────────────────────────────────────

    [Authorize(Roles = "admin")]
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResultDTO<UsuarioAdminDTO>>), 200)]
    public async Task<ActionResult<ApiResponse<PagedResultDTO<UsuarioAdminDTO>>>> Get(
        [FromQuery] string? q,
        [FromQuery] string? rol,
        [FromQuery] bool?   activo,
        [FromQuery] int     page     = 1,
        [FromQuery] int     pageSize = 20,
        CancellationToken   ct       = default)
    {
        var result = await _svc.GetPagedAsync(q, rol, activo, page, pageSize, ct);
        return Ok(new ApiResponse<PagedResultDTO<UsuarioAdminDTO>>(true, result, null));
    }

    [Authorize(Roles = "admin")]
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<UsuarioAdminDTO>), 200)]
    public async Task<ActionResult<ApiResponse<UsuarioAdminDTO>>> GetById(int id, CancellationToken ct)
    {
        var result = await _svc.GetByIdAsync(id, ct);
        return Ok(new ApiResponse<UsuarioAdminDTO>(true, result, null));
    }

    [Authorize(Roles = "admin")]
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<UsuarioAdminDTO>), 201)]
    public async Task<ActionResult<ApiResponse<UsuarioAdminDTO>>> Create(
        [FromBody] UsuarioCreateDTO dto,
        CancellationToken ct)
    {
        var result = await _svc.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id },
            new ApiResponse<UsuarioAdminDTO>(true, result, null));
    }

    [Authorize(Roles = "admin")]
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<UsuarioAdminDTO>), 200)]
    public async Task<ActionResult<ApiResponse<UsuarioAdminDTO>>> Update(
        int id,
        [FromBody] UsuarioUpdateDTO dto,
        CancellationToken ct)
    {
        var result = await _svc.UpdateAsync(id, dto, ct);
        return Ok(new ApiResponse<UsuarioAdminDTO>(true, result, null));
    }

    [Authorize(Roles = "admin")]
    [HttpPatch("{id:int}/activar")]
    [ProducesResponseType(typeof(ApiResponse<UsuarioAdminDTO>), 200)]
    public async Task<ActionResult<ApiResponse<UsuarioAdminDTO>>> Activar(int id, CancellationToken ct)
    {
        var result = await _svc.SetActivoAsync(id, true, ct);
        return Ok(new ApiResponse<UsuarioAdminDTO>(true, result, "Usuario activado"));
    }

    [Authorize(Roles = "admin")]
    [HttpPatch("{id:int}/desactivar")]
    [ProducesResponseType(typeof(ApiResponse<UsuarioAdminDTO>), 200)]
    public async Task<ActionResult<ApiResponse<UsuarioAdminDTO>>> Desactivar(int id, CancellationToken ct)
    {
        var result = await _svc.SetActivoAsync(id, false, ct);
        return Ok(new ApiResponse<UsuarioAdminDTO>(true, result, "Usuario desactivado"));
    }

    [Authorize(Roles = "admin")]
    [HttpPatch("{id:int}/reset-password")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    public async Task<ActionResult<ApiResponse<object>>> ResetPassword(
        int id,
        [FromBody] ResetPasswordDTO dto,
        CancellationToken ct)
    {
        await _svc.ResetPasswordAsync(id, dto, ct);
        return Ok(new ApiResponse<object>(true, null, "Contraseña restablecida correctamente"));
    }

    // ── Cualquier usuario autenticado ─────────────────────────────────

    [HttpGet("me")]
    [ProducesResponseType(typeof(ApiResponse<UsuarioAdminDTO>), 200)]
    public async Task<ActionResult<ApiResponse<UsuarioAdminDTO>>> GetMe(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var result = await _svc.GetPerfilAsync(userId, ct);
        return Ok(new ApiResponse<UsuarioAdminDTO>(true, result, null));
    }

    [HttpPatch("me/password")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    public async Task<ActionResult<ApiResponse<object>>> CambiarPassword(
        [FromBody] CambiarPasswordDTO dto,
        CancellationToken ct)
    {
        var userId = User.GetUserId();
        await _svc.CambiarPasswordPropiaAsync(userId, dto, ct);
        return Ok(new ApiResponse<object>(true, null, "Contraseña actualizada correctamente"));
    }
}
