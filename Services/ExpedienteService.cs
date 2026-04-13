using System.Globalization;
using MediCare.API.Data;
using MediCare.API.Extensions;
using MediCare.API.Middleware;
using MediCare.API.Models.DTOs.Expediente;
using MediCare.API.Models.DTOs.Pacientes;
using MediCare.API.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediCare.API.Services;

public class ExpedienteService
{
    private readonly AppDbContext _db;
    private readonly FolioService _folioService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ExpedienteService(AppDbContext db, FolioService folioService, IHttpContextAccessor httpContextAccessor)
    {
        _db = db;
        _folioService = folioService;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<ExpedienteDTO> GetExpedienteAsync(int pacienteId, CancellationToken cancellationToken = default)
    {
        var paciente = await GetPacienteAsync(pacienteId, cancellationToken);
        var notas = await GetNotasAsync(pacienteId, cancellationToken);
        var recetas = await GetRecetasAsync(pacienteId, cancellationToken);

        return new ExpedienteDTO(paciente, notas, recetas);
    }

    public async Task<IReadOnlyCollection<NotaEvolucionDTO>> GetNotasAsync(int pacienteId, CancellationToken cancellationToken = default)
    {
        await EnsurePacienteExistsAsync(pacienteId, cancellationToken);

        var notas = await _db.NotasEvolucion
            .AsNoTracking()
            .Include(x => x.Medico)
            .Where(x => x.PacienteId == pacienteId)
            .OrderByDescending(x => x.Fecha)
            .ThenByDescending(x => x.Hora)
            .ToListAsync(cancellationToken);

        return notas.Select(MapNota).ToList();
    }

    public async Task<NotaEvolucionDTO> CreateNotaAsync(int pacienteId, NotaCreateDTO dto, CancellationToken cancellationToken = default)
    {
        await EnsurePacienteExistsAsync(pacienteId, cancellationToken);

        if (dto.CitaId.HasValue)
        {
            var citaValida = await _db.Citas.AnyAsync(
                x => x.Id == dto.CitaId.Value && x.PacienteId == pacienteId,
                cancellationToken);

            if (!citaValida)
            {
                throw new ApiException(StatusCodes.Status400BadRequest, "La cita indicada no pertenece al paciente");
            }
        }

        var medico = await ResolveSigningMedicoAsync(dto.MedicoId, cancellationToken);

        var talla = dto.Talla;
        var peso = dto.Peso;
        decimal? imc = null;

        if (peso.HasValue && talla.HasValue && talla.Value > 0)
        {
            var tallaMetros = talla.Value / 100m;
            imc = Math.Round(peso.Value / (tallaMetros * tallaMetros), 2, MidpointRounding.AwayFromZero);
        }

        var now = DateTime.Now;
        var nota = new NotaEvolucion
        {
            PacienteId = pacienteId,
            CitaId = dto.CitaId,
            MedicoId = medico.Id,
            Fecha = DateOnly.FromDateTime(now),
            Hora = now.ToString("HH:mm"),
            MotivoConsulta = dto.MotivoConsulta.Trim(),
            ExploracionFisica = dto.ExploracionFisica.Trim(),
            Diagnostico = dto.Diagnostico.Trim(),
            Plan = dto.Plan.Trim(),
            Peso = dto.Peso,
            Talla = dto.Talla,
            Imc = imc,
            Temperatura = dto.Temperatura,
            TensionArterial = Normalize(dto.TensionArterial),
            FrecuenciaCardiaca = dto.FrecuenciaCardiaca,
            FrecuenciaRespiratoria = dto.FrecuenciaRespiratoria,
            SaturacionO2 = dto.SaturacionO2,
            FirmadoPor = $"{medico.Nombre} {medico.Apellidos}".Trim(),
            Cedula = medico.Cedula ?? string.Empty,
            CreatedAt = DateTime.UtcNow
        };

        if (string.IsNullOrWhiteSpace(nota.Cedula))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "El médico firmante no tiene cédula registrada");
        }

        _db.NotasEvolucion.Add(nota);
        await _db.SaveChangesAsync(cancellationToken);

        nota.Medico = medico;

        return MapNota(nota);
    }

    public async Task<IReadOnlyCollection<RecetaDTO>> GetRecetasAsync(int pacienteId, CancellationToken cancellationToken = default)
    {
        await EnsurePacienteExistsAsync(pacienteId, cancellationToken);

        var recetas = await _db.Recetas
            .AsNoTracking()
            .Include(x => x.Medico)
            .Include(x => x.Medicamentos)
            .Where(x => x.PacienteId == pacienteId)
            .OrderByDescending(x => x.Fecha)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);

        return recetas.Select(MapReceta).ToList();
    }

    public async Task<RecetaDTO> CreateRecetaAsync(int pacienteId, RecetaCreateDTO dto, CancellationToken cancellationToken = default)
    {
        await EnsurePacienteExistsAsync(pacienteId, cancellationToken);

        if (dto.CitaId.HasValue)
        {
            var citaValida = await _db.Citas.AnyAsync(
                x => x.Id == dto.CitaId.Value && x.PacienteId == pacienteId,
                cancellationToken);

            if (!citaValida)
            {
                throw new ApiException(StatusCodes.Status400BadRequest, "La cita indicada no pertenece al paciente");
            }
        }

        if (dto.NotaId.HasValue)
        {
            var notaValida = await _db.NotasEvolucion.AnyAsync(
                x => x.Id == dto.NotaId.Value && x.PacienteId == pacienteId,
                cancellationToken);

            if (!notaValida)
            {
                throw new ApiException(StatusCodes.Status400BadRequest, "La nota indicada no pertenece al paciente");
            }
        }

        var medico = await ResolveSigningMedicoAsync(dto.MedicoId, cancellationToken);

        await using var transaction = await _db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable,
            cancellationToken);

        var folio = await _folioService.GenerateRecetaFolioAsync(cancellationToken);

        var receta = new Receta
        {
            Folio = folio,
            PacienteId = pacienteId,
            MedicoId = medico.Id,
            CitaId = dto.CitaId,
            NotaId = dto.NotaId,
            Fecha = DateOnly.FromDateTime(DateTime.Now),
            Diagnostico = dto.Diagnostico.Trim(),
            Indicaciones = Normalize(dto.Indicaciones),
            FirmadoPor = $"{medico.Nombre} {medico.Apellidos}".Trim(),
            Cedula = medico.Cedula ?? string.Empty,
            Impresa = false,
            CreatedAt = DateTime.UtcNow,
            Medicamentos = dto.Medicamentos.Select(m => new Medicamento
            {
                Nombre = m.Nombre.Trim(),
                Presentacion = m.Presentacion.Trim(),
                Dosis = m.Dosis.Trim(),
                Duracion = m.Duracion.Trim(),
                Cantidad = m.Cantidad,
                ViaAdministracion = m.ViaAdministracion.Trim()
            }).ToList()
        };

        if (string.IsNullOrWhiteSpace(receta.Cedula))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "El médico firmante no tiene cédula registrada");
        }

        _db.Recetas.Add(receta);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        receta.Medico = medico;

        return MapReceta(receta);
    }

    public async Task<RecetaDTO> MarcarImpresaAsync(int recetaId, bool impresa, CancellationToken cancellationToken = default)
    {
        var receta = await _db.Recetas
            .Include(x => x.Medico)
            .Include(x => x.Medicamentos)
            .FirstOrDefaultAsync(x => x.Id == recetaId, cancellationToken);

        if (receta is null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Receta no encontrada");
        }

        receta.Impresa = impresa;
        await _db.SaveChangesAsync(cancellationToken);

        return MapReceta(receta);
    }

    private async Task<PacienteDetalleDTO> GetPacienteAsync(int pacienteId, CancellationToken cancellationToken)
    {
        var paciente = await _db.Pacientes
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == pacienteId && x.Activo, cancellationToken);

        if (paciente is null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Paciente no encontrado");
        }

        var totalConsultas = await _db.Citas.CountAsync(
            x => x.PacienteId == pacienteId && x.Estado != "cancelada",
            cancellationToken);

        var ultimaConsulta = await _db.Citas
            .AsNoTracking()
            .Where(x => x.PacienteId == pacienteId && x.Estado == "completada")
            .OrderByDescending(x => x.Fecha)
            .Select(x => (DateOnly?)x.Fecha)
            .FirstOrDefaultAsync(cancellationToken);

        return new PacienteDetalleDTO(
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
            ultimaConsulta?.ToString("yyyy-MM-dd"),
            totalConsultas
        );
    }

    private async Task EnsurePacienteExistsAsync(int pacienteId, CancellationToken cancellationToken)
    {
        var exists = await _db.Pacientes.AnyAsync(x => x.Id == pacienteId && x.Activo, cancellationToken);
        if (!exists)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Paciente no encontrado");
        }
    }

    private async Task<Usuario> ResolveSigningMedicoAsync(int requestedMedicoId, CancellationToken cancellationToken)
    {
        var user = _httpContextAccessor.HttpContext?.User
                   ?? throw new ApiException(StatusCodes.Status401Unauthorized, "No autorizado");

        var currentRole = user.GetUserRole().ToLowerInvariant();
        var currentUserId = user.GetUserId();

        var medicoId = currentRole == "medico" ? currentUserId : requestedMedicoId;
        if (medicoId <= 0)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "El medicoId es requerido");
        }

        var medico = await _db.Usuarios.FirstOrDefaultAsync(
            x => x.Id == medicoId && x.Activo && x.Rol == "medico",
            cancellationToken);

        if (medico is null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Médico no encontrado");
        }

        return medico;
    }

    private static NotaEvolucionDTO MapNota(NotaEvolucion nota)
        => new(
            nota.Id,
            nota.PacienteId,
            nota.CitaId,
            nota.MedicoId,
            $"{nota.Medico.Nombre} {nota.Medico.Apellidos}".Trim(),
            nota.Fecha.ToString("yyyy-MM-dd"),
            nota.Hora,
            nota.MotivoConsulta,
            nota.ExploracionFisica,
            nota.Diagnostico,
            nota.Plan,
            nota.Peso,
            nota.Talla,
            nota.Imc,
            nota.Temperatura,
            nota.TensionArterial,
            nota.FrecuenciaCardiaca,
            nota.FrecuenciaRespiratoria,
            nota.SaturacionO2,
            nota.FirmadoPor,
            nota.Cedula,
            nota.CreatedAt.ToString("yyyy-MM-ddTHH:mm:ssZ"));

    private static RecetaDTO MapReceta(Receta receta)
        => new(
            receta.Id,
            receta.Folio,
            receta.PacienteId,
            receta.MedicoId,
            $"{receta.Medico.Nombre} {receta.Medico.Apellidos}".Trim(),
            receta.CitaId,
            receta.NotaId,
            receta.Fecha.ToString("yyyy-MM-dd"),
            receta.Diagnostico,
            receta.Indicaciones,
            receta.FirmadoPor,
            receta.Cedula,
            receta.Impresa,
            receta.CreatedAt.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            receta.Medicamentos.Select(m => new MedicamentoDetalleDTO(
                m.Id,
                m.Nombre,
                m.Presentacion,
                m.Dosis,
                m.Duracion,
                m.Cantidad,
                m.ViaAdministracion)).ToList());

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

    private static string? Normalize(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
