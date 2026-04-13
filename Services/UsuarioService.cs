using MediCare.API.Data;
using MediCare.API.Middleware;
using MediCare.API.Models.DTOs.Admin;
using MediCare.API.Models.DTOs.Auth;
using MediCare.API.Models.DTOs.Common;
using MediCare.API.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediCare.API.Services;

public class UsuarioService
{
    private readonly AppDbContext _db;

    public UsuarioService(AppDbContext db)
    {
        _db = db;
    }

    // ── Lista paginada ────────────────────────────────────────────────
    public async Task<PagedResultDTO<UsuarioAdminDTO>> GetPagedAsync(
        string? q,
        string? rol,
        bool? activo,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        page = page <= 0 ? 1 : page;
        pageSize = pageSize <= 0 ? 20 : Math.Min(pageSize, 100);

        var query = _db.Usuarios.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(x =>
                x.Nombre.Contains(term) ||
                x.Apellidos.Contains(term) ||
                x.Email.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(rol))
            query = query.Where(x => x.Rol == rol.Trim().ToLowerInvariant());

        if (activo.HasValue)
            query = query.Where(x => x.Activo == activo.Value);

        var total = await query.CountAsync(ct);
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);

        var items = await query
            .OrderBy(x => x.Rol)
            .ThenBy(x => x.Apellidos)
            .ThenBy(x => x.Nombre)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new UsuarioAdminDTO(
                x.Id,
                x.Nombre,
                x.Apellidos,
                (x.Nombre + " " + x.Apellidos).Trim(),
                x.Email,
                x.Rol,
                x.Especialidad,
                x.Cedula,
                x.Activo,
                x.CreatedAt.ToString("yyyy-MM-ddTHH:mm:ssZ")))
            .ToListAsync(ct);

        return new PagedResultDTO<UsuarioAdminDTO>(items, total, page, pageSize, totalPages);
    }

    // ── Get por ID ────────────────────────────────────────────────────
    public async Task<UsuarioAdminDTO> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var u = await _db.Usuarios.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Usuario no encontrado");

        return Map(u);
    }

    // ── Crear usuario ─────────────────────────────────────────────────
    public async Task<UsuarioAdminDTO> CreateAsync(UsuarioCreateDTO dto, CancellationToken ct = default)
    {
        var email = dto.Email.Trim().ToLowerInvariant();

        var existe = await _db.Usuarios.AnyAsync(x => x.Email == email, ct);
        if (existe)
            throw new ApiException(StatusCodes.Status409Conflict, "Ya existe un usuario con ese email");

        var usuario = new Usuario
        {
            Nombre       = dto.Nombre.Trim(),
            Apellidos    = dto.Apellidos.Trim(),
            Email        = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Rol          = dto.Rol.Trim().ToLowerInvariant(),
            Especialidad = Normalize(dto.Especialidad),
            Cedula       = Normalize(dto.Cedula),
            Activo       = true,
            CreatedAt    = DateTime.UtcNow
        };

        _db.Usuarios.Add(usuario);
        await _db.SaveChangesAsync(ct);
        return Map(usuario);
    }

    // ── Actualizar usuario ────────────────────────────────────────────
    public async Task<UsuarioAdminDTO> UpdateAsync(int id, UsuarioUpdateDTO dto, CancellationToken ct = default)
    {
        var usuario = await _db.Usuarios.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Usuario no encontrado");

        var email = dto.Email.Trim().ToLowerInvariant();
        var emailDuplicado = await _db.Usuarios
            .AnyAsync(x => x.Email == email && x.Id != id, ct);

        if (emailDuplicado)
            throw new ApiException(StatusCodes.Status409Conflict, "Ese email ya está en uso por otro usuario");

        usuario.Nombre       = dto.Nombre.Trim();
        usuario.Apellidos    = dto.Apellidos.Trim();
        usuario.Email        = email;
        usuario.Rol          = dto.Rol.Trim().ToLowerInvariant();
        usuario.Especialidad = Normalize(dto.Especialidad);
        usuario.Cedula       = Normalize(dto.Cedula);
        usuario.Activo       = dto.Activo;

        await _db.SaveChangesAsync(ct);
        return Map(usuario);
    }

    // ── Activar / desactivar ──────────────────────────────────────────
    public async Task<UsuarioAdminDTO> SetActivoAsync(int id, bool activo, CancellationToken ct = default)
    {
        var usuario = await _db.Usuarios.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Usuario no encontrado");

        usuario.Activo = activo;
        await _db.SaveChangesAsync(ct);
        return Map(usuario);
    }

    // ── Reset de contraseña (admin) ───────────────────────────────────
    public async Task ResetPasswordAsync(int id, ResetPasswordDTO dto, CancellationToken ct = default)
    {
        var usuario = await _db.Usuarios.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Usuario no encontrado");

        usuario.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NuevaPassword);
        await _db.SaveChangesAsync(ct);
    }

    // ── Cambio de contraseña propia ───────────────────────────────────
    public async Task CambiarPasswordPropiaAsync(int userId, CambiarPasswordDTO dto, CancellationToken ct = default)
    {
        var usuario = await _db.Usuarios.FirstOrDefaultAsync(x => x.Id == userId, ct)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Usuario no encontrado");

        if (!BCrypt.Net.BCrypt.Verify(dto.PasswordActual, usuario.PasswordHash))
            throw new ApiException(StatusCodes.Status400BadRequest, "La contraseña actual es incorrecta");

        usuario.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NuevaPassword);
        await _db.SaveChangesAsync(ct);
    }

    // ── Perfil propio ─────────────────────────────────────────────────
    public async Task<UsuarioAdminDTO> GetPerfilAsync(int userId, CancellationToken ct = default)
        => await GetByIdAsync(userId, ct);

    // ── Helpers ───────────────────────────────────────────────────────
    private static UsuarioAdminDTO Map(Usuario u) => new(
        u.Id,
        u.Nombre,
        u.Apellidos,
        $"{u.Nombre} {u.Apellidos}".Trim(),
        u.Email,
        u.Rol,
        u.Especialidad,
        u.Cedula,
        u.Activo,
        u.CreatedAt.ToString("yyyy-MM-ddTHH:mm:ssZ"));

    private static string? Normalize(string? v)
        => string.IsNullOrWhiteSpace(v) ? null : v.Trim();
}
