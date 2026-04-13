using System.Globalization;
using MediCare.API.Data;
using MediCare.API.Middleware;
using MediCare.API.Models.DTOs.Citas;
using MediCare.API.Models.DTOs.Common;
using MediCare.API.Models.DTOs.Pacientes;
using MediCare.API.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediCare.API.Services;

public class PacienteService
{
    private readonly AppDbContext _db;
    private readonly FolioService _folioService;

    public PacienteService(AppDbContext db, FolioService folioService)
    {
        _db = db;
        _folioService = folioService;
    }

    public async Task<PagedResultDTO<PacienteListDTO>> GetPagedAsync(
        string? q,
        string? sexo,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        page = page <= 0 ? 1 : page;
        pageSize = pageSize <= 0 ? 20 : Math.Min(pageSize, 100);

        var query = _db.Pacientes
            .AsNoTracking()
            .Where(x => x.Activo)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(x =>
                x.Folio.Contains(term) ||
                x.Nombre.Contains(term) ||
                x.ApellidoPaterno.Contains(term) ||
                (x.ApellidoMaterno != null && x.ApellidoMaterno.Contains(term)) ||
                (x.Curp != null && x.Curp.Contains(term)) ||
                x.Telefono.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(sexo))
        {
            var sx = sexo.Trim().ToUpperInvariant();
            query = query.Where(x => x.Sexo == sx);
        }

        var total = await query.CountAsync(cancellationToken);

        var pacientes = await query
            .OrderBy(x => x.ApellidoPaterno)
            .ThenBy(x => x.ApellidoMaterno)
            .ThenBy(x => x.Nombre)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new
            {
                Paciente = x,
                TotalConsultas = _db.Citas.Count(c => c.PacienteId == x.Id && c.Estado != "cancelada"),
                UltimaConsulta = _db.Citas
                    .Where(c => c.PacienteId == x.Id && c.Estado == "completada")
                    .OrderByDescending(c => c.Fecha)
                    .Select(c => (DateOnly?)c.Fecha)
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        var items = pacientes
            .Select(x => new PacienteListDTO(
                x.Paciente.Id,
                x.Paciente.Folio,
                x.Paciente.Nombre,
                x.Paciente.ApellidoPaterno,
                x.Paciente.ApellidoMaterno,
                CalculateAge(x.Paciente.FechaNacimiento),
                x.Paciente.Sexo,
                x.Paciente.Telefono,
                x.Paciente.Email,
                x.Paciente.Alergias,
                x.UltimaConsulta?.ToString("yyyy-MM-dd"),
                x.TotalConsultas))
            .ToList();

        var totalPagesPac = (int)Math.Ceiling(total / (double)pageSize);
        return new PagedResultDTO<PacienteListDTO>(items, total, page, pageSize, totalPagesPac);
    }

    public async Task<PacienteDetalleDTO> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var paciente = await _db.Pacientes
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.Activo, cancellationToken);

        if (paciente is null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Paciente no encontrado");
        }

        var totalConsultas = await _db.Citas.CountAsync(
            x => x.PacienteId == paciente.Id && x.Estado != "cancelada",
            cancellationToken);

        var ultimaConsulta = await _db.Citas
            .AsNoTracking()
            .Where(x => x.PacienteId == paciente.Id && x.Estado == "completada")
            .OrderByDescending(x => x.Fecha)
            .Select(x => (DateOnly?)x.Fecha)
            .FirstOrDefaultAsync(cancellationToken);

        return MapDetalle(paciente, totalConsultas, ultimaConsulta?.ToString("yyyy-MM-dd"));
    }

    public async Task<PacienteDetalleDTO> CreateAsync(PacienteCreateDTO dto, CancellationToken cancellationToken = default)
    {
        var fechaNacimiento = ParseDate(dto.FechaNacimiento, "La fecha de nacimiento debe tener formato YYYY-MM-DD");

        await using var transaction = await _db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable,
            cancellationToken);

        var folio = await _folioService.GeneratePacienteFolioAsync(cancellationToken);

        var paciente = new Paciente
        {
            Folio = folio,
            Nombre = dto.Nombre.Trim(),
            ApellidoPaterno = dto.ApellidoPaterno.Trim(),
            ApellidoMaterno = Normalize(dto.ApellidoMaterno),
            FechaNacimiento = fechaNacimiento,
            Sexo = dto.Sexo.Trim().ToUpperInvariant(),
            Curp = Normalize(dto.Curp),
            Telefono = dto.Telefono.Trim(),
            Email = Normalize(dto.Email),
            Domicilio = Normalize(dto.Domicilio),
            Colonia = Normalize(dto.Colonia),
            Ciudad = Normalize(dto.Ciudad),
            CodigoPostal = Normalize(dto.CodigoPostal),
            GrupoSanguineo = Normalize(dto.GrupoSanguineo),
            Alergias = Normalize(dto.Alergias),
            AntecedentesHF = Normalize(dto.AntecedentesHF),
            AntecedentesNP = Normalize(dto.AntecedentesNP),
            AntecedentesPatologicos = Normalize(dto.AntecedentesPatologicos),
            Activo = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _db.Pacientes.Add(paciente);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return MapDetalle(paciente, 0, null);
    }

    public async Task<PacienteDetalleDTO> UpdateAsync(int id, PacienteUpdateDTO dto, CancellationToken cancellationToken = default)
    {
        var paciente = await _db.Pacientes.FirstOrDefaultAsync(x => x.Id == id && x.Activo, cancellationToken);

        if (paciente is null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Paciente no encontrado");
        }

        paciente.Nombre = dto.Nombre.Trim();
        paciente.ApellidoPaterno = dto.ApellidoPaterno.Trim();
        paciente.ApellidoMaterno = Normalize(dto.ApellidoMaterno);
        paciente.FechaNacimiento = ParseDate(dto.FechaNacimiento, "La fecha de nacimiento debe tener formato YYYY-MM-DD");
        paciente.Sexo = dto.Sexo.Trim().ToUpperInvariant();
        paciente.Curp = Normalize(dto.Curp);
        paciente.Telefono = dto.Telefono.Trim();
        paciente.Email = Normalize(dto.Email);
        paciente.Domicilio = Normalize(dto.Domicilio);
        paciente.Colonia = Normalize(dto.Colonia);
        paciente.Ciudad = Normalize(dto.Ciudad);
        paciente.CodigoPostal = Normalize(dto.CodigoPostal);
        paciente.GrupoSanguineo = Normalize(dto.GrupoSanguineo);
        paciente.Alergias = Normalize(dto.Alergias);
        paciente.AntecedentesHF = Normalize(dto.AntecedentesHF);
        paciente.AntecedentesNP = Normalize(dto.AntecedentesNP);
        paciente.AntecedentesPatologicos = Normalize(dto.AntecedentesPatologicos);
        paciente.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        var totalConsultas = await _db.Citas.CountAsync(
            x => x.PacienteId == paciente.Id && x.Estado != "cancelada",
            cancellationToken);

        var ultimaConsulta = await _db.Citas
            .Where(x => x.PacienteId == paciente.Id && x.Estado == "completada")
            .OrderByDescending(x => x.Fecha)
            .Select(x => (DateOnly?)x.Fecha)
            .FirstOrDefaultAsync(cancellationToken);

        return MapDetalle(paciente, totalConsultas, ultimaConsulta?.ToString("yyyy-MM-dd"));
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var paciente = await _db.Pacientes.FirstOrDefaultAsync(x => x.Id == id && x.Activo, cancellationToken);

        if (paciente is null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Paciente no encontrado");
        }

        paciente.Activo = false;
        paciente.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<CitaDTO>> GetCitasByPacienteAsync(int pacienteId, CancellationToken cancellationToken = default)
    {
        var exists = await _db.Pacientes.AnyAsync(x => x.Id == pacienteId && x.Activo, cancellationToken);
        if (!exists)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Paciente no encontrado");
        }

        var citas = await _db.Citas
            .AsNoTracking()
            .Include(x => x.Paciente)
            .Include(x => x.Medico)
            .Where(x => x.PacienteId == pacienteId)
            .OrderByDescending(x => x.Fecha)
            .ThenByDescending(x => x.Hora)
            .ToListAsync(cancellationToken);

        return citas.Select(x => new CitaDTO(
            x.Id,
            x.Folio,
            x.PacienteId,
            $"{x.Paciente.Nombre} {x.Paciente.ApellidoPaterno} {x.Paciente.ApellidoMaterno}".Replace("  ", " ").Trim(),
            x.MedicoId,
            $"{x.Medico.Nombre} {x.Medico.Apellidos}".Trim(),
            x.Medico.Especialidad,
            x.Fecha.ToString("yyyy-MM-dd"),
            x.Hora,
            x.DuracionMin,
            x.Motivo,
            x.Tipo,
            x.Estado,
            x.Notas)).ToList();
    }

    private static PacienteDetalleDTO MapDetalle(Paciente paciente, int totalConsultas, string? ultimaConsulta)
        => new(
            paciente.Id,
            paciente.Folio,
            paciente.Nombre,
            paciente.ApellidoPaterno,
            paciente.ApellidoMaterno,
            CalculateAge(paciente.FechaNacimiento),
            paciente.Sexo,
            paciente.FechaNacimiento.ToString("yyyy-MM-dd"),
            paciente.Curp,
            paciente.Telefono,
            paciente.Email,
            paciente.Domicilio,
            paciente.Colonia,
            paciente.Ciudad,
            paciente.CodigoPostal,
            paciente.GrupoSanguineo,
            paciente.Alergias,
            paciente.AntecedentesHF,
            paciente.AntecedentesNP,
            paciente.AntecedentesPatologicos,
            paciente.Activo,
            paciente.CreatedAt.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            paciente.UpdatedAt.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            ultimaConsulta,
            totalConsultas);

    private static int CalculateAge(DateOnly birthDate)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var age = today.Year - birthDate.Year;
        if (birthDate > today.AddYears(-age))
        {
            age--;
        }

        return age;
    }

    private static DateOnly ParseDate(string input, string errorMessage)
    {
        if (DateOnly.TryParseExact(input, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            return parsed;
        }

        throw new ApiException(StatusCodes.Status400BadRequest, errorMessage);
    }

    private static string? Normalize(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
