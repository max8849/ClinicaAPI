using System.Globalization;
using MediCare.API.Data;
using MediCare.API.Middleware;
using MediCare.API.Models.DTOs.Citas;
using MediCare.API.Models.DTOs.Common;
using MediCare.API.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediCare.API.Services;

public class CitaService
{
    private static readonly HashSet<string> EstadosValidos = new(StringComparer.OrdinalIgnoreCase)
    {
        "programada", "confirmada", "presente", "en_curso", "completada", "cancelada", "no_asistio"
    };

    private static readonly HashSet<string> TiposValidos = new(StringComparer.OrdinalIgnoreCase)
    {
        "consulta", "seguimiento", "urgencia", "procedimiento",
        "limpieza", "extraccion", "endodoncia", "ortodoncia",
        "implante", "estetica"
    };

    private readonly AppDbContext _db;
    private readonly FolioService _folioService;

    public CitaService(AppDbContext db, FolioService folioService)
    {
        _db = db;
        _folioService = folioService;
    }

    public async Task<PagedResultDTO<CitaDTO>> GetPagedAsync(
        string? fecha,
        string? estado,
        int? medicoId,
        string? q,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        page = page <= 0 ? 1 : page;
        pageSize = pageSize <= 0 ? 20 : Math.Min(pageSize, 100);

        var query = _db.Citas
            .AsNoTracking()
            .Include(x => x.Paciente)
            .Include(x => x.Medico)
            .Where(x => x.Paciente.Activo && x.Medico.Activo)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(fecha))
        {
            var parsedDate = ParseDate(fecha, "La fecha debe tener formato YYYY-MM-DD");
            query = query.Where(x => x.Fecha == parsedDate);
        }

        if (!string.IsNullOrWhiteSpace(estado))
        {
            var normalizedEstado = estado.Trim().ToLowerInvariant();
            query = query.Where(x => x.Estado == normalizedEstado);
        }

        if (medicoId.HasValue && medicoId.Value > 0)
        {
            query = query.Where(x => x.MedicoId == medicoId.Value);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(x =>
                x.Folio.Contains(term) ||
                x.Motivo.Contains(term) ||
                x.Paciente.Nombre.Contains(term) ||
                x.Paciente.ApellidoPaterno.Contains(term) ||
                (x.Paciente.ApellidoMaterno != null && x.Paciente.ApellidoMaterno.Contains(term)) ||
                x.Medico.Nombre.Contains(term) ||
                x.Medico.Apellidos.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);

        var citas = await query
            .OrderBy(x => x.Fecha)
            .ThenBy(x => x.Hora)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = citas.Select(MapList).ToList();

        var totalPagesCita = (int)Math.Ceiling(total / (double)pageSize);
        return new PagedResultDTO<CitaDTO>(items, total, page, pageSize, totalPagesCita);
    }

    public async Task<CitaDetalleDTO> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var cita = await _db.Citas
            .AsNoTracking()
            .Include(x => x.Paciente)
            .Include(x => x.Medico)
            .FirstOrDefaultAsync(x => x.Id == id && x.Paciente.Activo && x.Medico.Activo, cancellationToken);

        if (cita is null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Cita no encontrada");
        }

        return new CitaDetalleDTO(
            cita.Id,
            cita.Folio,
            cita.Fecha.ToString("yyyy-MM-dd"),
            cita.Hora,
            cita.DuracionMin,
            cita.Motivo,
            cita.Tipo,
            cita.Estado,
            cita.Notas,
            new PacienteResumenDTO(
                cita.Paciente.Id,
                cita.Paciente.Folio,
                BuildPacienteNombre(cita.Paciente),
                cita.Paciente.Telefono,
                cita.Paciente.Email
            ),
            new MedicoResumenDTO(
                cita.Medico.Id,
                $"{cita.Medico.Nombre} {cita.Medico.Apellidos}".Trim(),
                cita.Medico.Especialidad,
                cita.Medico.Cedula,
                cita.Medico.Email
            )
        );
    }

    public async Task<CitaDTO> CreateAsync(CitaCreateDTO dto, CancellationToken cancellationToken = default)
    {
        ValidateTipo(dto.Tipo);

        var paciente = await _db.Pacientes.FirstOrDefaultAsync(x => x.Id == dto.PacienteId && x.Activo, cancellationToken);
        if (paciente is null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Paciente no encontrado");
        }

        var medico = await _db.Usuarios.FirstOrDefaultAsync(
            x => x.Id == dto.MedicoId && x.Activo && x.Rol == "medico",
            cancellationToken);

        if (medico is null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Médico no encontrado");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable,
            cancellationToken);

        var folio = await _folioService.GenerateCitaFolioAsync(cancellationToken);
        var fechaCita = ParseDate(dto.Fecha, "La fecha debe tener formato YYYY-MM-DD");

        var cita = new Cita
        {
            Folio = folio,
            PacienteId = dto.PacienteId,
            MedicoId = dto.MedicoId,
            Fecha = fechaCita,
            Hora = dto.Hora.Trim(),
            DuracionMin = dto.DuracionMin <= 0 ? 30 : dto.DuracionMin,
            Motivo = dto.Motivo.Trim(),
            Tipo = dto.Tipo.Trim().ToLowerInvariant(),
            Estado = "programada",
            Notas = null,
            CreatedAt = DateTime.UtcNow
        };

        _db.Citas.Add(cita);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        cita.Paciente = paciente;
        cita.Medico = medico;

        return MapList(cita);
    }

    public async Task<CitaDTO> UpdateAsync(int id, CitaUpdateDTO dto, CancellationToken cancellationToken = default)
    {
        ValidateTipo(dto.Tipo);
        ValidateEstado(dto.Estado);

        var cita = await _db.Citas
            .Include(x => x.Paciente)
            .Include(x => x.Medico)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (cita is null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Cita no encontrada");
        }

        var paciente = await _db.Pacientes.FirstOrDefaultAsync(x => x.Id == dto.PacienteId && x.Activo, cancellationToken);
        if (paciente is null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Paciente no encontrado");
        }

        var medico = await _db.Usuarios.FirstOrDefaultAsync(
            x => x.Id == dto.MedicoId && x.Activo && x.Rol == "medico",
            cancellationToken);

        if (medico is null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Médico no encontrado");
        }

        cita.PacienteId = dto.PacienteId;
        cita.MedicoId = dto.MedicoId;
        cita.Fecha = ParseDate(dto.Fecha, "La fecha debe tener formato YYYY-MM-DD");
        cita.Hora = dto.Hora.Trim();
        cita.DuracionMin = dto.DuracionMin <= 0 ? 30 : dto.DuracionMin;
        cita.Motivo = dto.Motivo.Trim();
        cita.Tipo = dto.Tipo.Trim().ToLowerInvariant();
        cita.Estado = dto.Estado.Trim().ToLowerInvariant();
        cita.Notas = string.IsNullOrWhiteSpace(dto.Notas) ? null : dto.Notas.Trim();

        await _db.SaveChangesAsync(cancellationToken);

        cita.Paciente = paciente;
        cita.Medico = medico;

        return MapList(cita);
    }

    public async Task<CitaDTO> UpdateEstadoAsync(int id, string estado, CancellationToken cancellationToken = default)
    {
        ValidateEstado(estado);

        var cita = await _db.Citas
            .Include(x => x.Paciente)
            .Include(x => x.Medico)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (cita is null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Cita no encontrada");
        }

        cita.Estado = estado.Trim().ToLowerInvariant();
        await _db.SaveChangesAsync(cancellationToken);

        return MapList(cita);
    }

    public async Task<CitaDTO> CancelAsync(int id, CancellationToken cancellationToken = default)
    {
        var cita = await _db.Citas
            .Include(x => x.Paciente)
            .Include(x => x.Medico)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (cita is null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Cita no encontrada");
        }

        cita.Estado = "cancelada";
        await _db.SaveChangesAsync(cancellationToken);

        return MapList(cita);
    }

    private static CitaDTO MapList(Cita cita)
        => new(
            cita.Id,
            cita.Folio,
            cita.PacienteId,
            BuildPacienteNombre(cita.Paciente),
            cita.MedicoId,
            $"{cita.Medico.Nombre} {cita.Medico.Apellidos}".Trim(),
            cita.Medico.Especialidad,
            cita.Fecha.ToString("yyyy-MM-dd"),
            cita.Hora,
            cita.DuracionMin,
            cita.Motivo,
            cita.Tipo,
            cita.Estado,
            cita.Notas);

    private static string BuildPacienteNombre(Paciente paciente)
        => $"{paciente.Nombre} {paciente.ApellidoPaterno} {paciente.ApellidoMaterno}".Replace("  ", " ").Trim();

    private static DateOnly ParseDate(string input, string errorMessage)
    {
        if (DateOnly.TryParseExact(input, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            return parsed;
        }

        throw new ApiException(StatusCodes.Status400BadRequest, errorMessage);
    }

    private static void ValidateEstado(string estado)
    {
        var normalized = estado.Trim().ToLowerInvariant();
        if (!EstadosValidos.Contains(normalized))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "El estado de la cita no es válido");
        }
    }

    private static void ValidateTipo(string tipo)
    {
        var normalized = tipo.Trim().ToLowerInvariant();
        if (!TiposValidos.Contains(normalized))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "El tipo de la cita no es válido");
        }
    }
}
