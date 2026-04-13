using MediCare.API.Data;
using MediCare.API.Middleware;
using MediCare.API.Models.DTOs.Reportes;
using Microsoft.EntityFrameworkCore;

namespace MediCare.API.Services;

public class ReporteService
{
    private readonly AppDbContext _db;

    public ReporteService(AppDbContext db)
    {
        _db = db;
    }

    // ── Reporte de citas por rango de fechas ─────────────────────────
    public async Task<ReporteCitasDTO> GetReporteCitasAsync(
        DateOnly desde,
        DateOnly hasta,
        int? medicoId,
        CancellationToken ct = default)
    {
        if (hasta < desde)
            throw new ApiException(StatusCodes.Status400BadRequest,
                "La fecha 'hasta' debe ser mayor o igual a 'desde'");

        var query = _db.Citas
            .AsNoTracking()
            .Include(x => x.Medico)
            .Where(x => x.Fecha >= desde && x.Fecha <= hasta);

        if (medicoId.HasValue && medicoId.Value > 0)
            query = query.Where(x => x.MedicoId == medicoId.Value);

        var citas = await query.ToListAsync(ct);

        var total = citas.Count;
        var completadas = citas.Count(x => x.Estado == "completada");
        var canceladas = citas.Count(x => x.Estado == "cancelada");
        var noAsistio = citas.Count(x => x.Estado == "no_asistio");
        var pendientes = citas.Count(x => x.Estado is "programada" or "confirmada");
        var pctComplete = total > 0 ? Math.Round((decimal)completadas / total * 100, 1) : 0;

        var porDia = citas
            .GroupBy(x => x.Fecha)
            .OrderBy(g => g.Key)
            .Select(g => new CitasPorDiaDTO(
                g.Key.ToString("yyyy-MM-dd"),
                g.Count(),
                g.Count(x => x.Estado == "completada"),
                g.Count(x => x.Estado == "cancelada")))
            .ToList();

        var porMedico = citas
            .GroupBy(x => new { x.MedicoId, Nombre = $"{x.Medico.Nombre} {x.Medico.Apellidos}".Trim(), x.Medico.Especialidad })
            .OrderByDescending(g => g.Count())
            .Select(g => new CitasPorMedicoDTO(
                g.Key.MedicoId,
                g.Key.Nombre,
                g.Key.Especialidad,
                g.Count(),
                g.Count(x => x.Estado == "completada"),
                g.Count(x => x.Estado == "cancelada")))
            .ToList();

        var porTipo = citas
            .GroupBy(x => x.Tipo)
            .OrderByDescending(g => g.Count())
            .Select(g => new CitasPorTipoDTO(g.Key, g.Count()))
            .ToList();

        var porEstado = citas
            .GroupBy(x => x.Estado)
            .OrderByDescending(g => g.Count())
            .Select(g => new CitasPorEstadoDTO(g.Key, g.Count()))
            .ToList();

        return new ReporteCitasDTO(
            desde.ToString("yyyy-MM-dd"),
            hasta.ToString("yyyy-MM-dd"),
            total, completadas, canceladas, noAsistio, pendientes, pctComplete,
            porDia, porMedico, porTipo, porEstado);
    }

    // ── Reporte de pacientes ─────────────────────────────────────────
    public async Task<ReportePacientesDTO> GetReportePacientesAsync(CancellationToken ct = default)
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var inicioMes = new DateOnly(hoy.Year, hoy.Month, 1);
        var inicioAnio = new DateOnly(hoy.Year, 1, 1);

        var pacientes = await _db.Pacientes.AsNoTracking().ToListAsync(ct);

        var activos = pacientes.Count(x => x.Activo);
        var inactivos = pacientes.Count(x => !x.Activo);
        var nuevosMes = pacientes.Count(x => DateOnly.FromDateTime(x.CreatedAt) >= inicioMes);
        var nuevosAnio = pacientes.Count(x => DateOnly.FromDateTime(x.CreatedAt) >= inicioAnio);

        var porSexo = pacientes
            .Where(x => x.Activo)
            .GroupBy(x => x.Sexo)
            .Select(g => new PacientesPorSexoDTO(g.Key == "F" ? "Femenino" : "Masculino", g.Count()))
            .ToList();

        var porEdad = pacientes
            .Where(x => x.Activo)
            .Select(x => CalculateAge(x.FechaNacimiento))
            .GroupBy(edad => edad switch
            {
                < 1 => "Menor de 1 año",
                < 5 => "1 - 4 años",
                < 12 => "5 - 11 años",
                < 18 => "12 - 17 años",
                < 30 => "18 - 29 años",
                < 45 => "30 - 44 años",
                < 60 => "45 - 59 años",
                < 75 => "60 - 74 años",
                _ => "75+ años"
            })
            .Select(g => new PacientesPorEdadDTO(g.Key, g.Count()))
            .OrderBy(x => x.Rango)
            .ToList();

        // Últimos 12 meses
        var porMes = pacientes
            .Where(x => x.CreatedAt >= DateTime.Today.AddMonths(-11).Date.AddDays(1 - DateTime.Today.Day))
            .GroupBy(x => new { x.CreatedAt.Year, x.CreatedAt.Month })
            .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
            .Select(g => new PacientesPorMesDTO(
                g.Key.Year,
                g.Key.Month,
                new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMM yyyy"),
                g.Count()))
            .ToList();

        // Top diagnósticos de notas
        var topDiag = await _db.NotasEvolucion
            .AsNoTracking()
            .Select(x => x.Diagnostico)
            .ToListAsync(ct);

        var topDiagResult = topDiag
            .GroupBy(d => d, StringComparer.OrdinalIgnoreCase)
            .Select(g => new TopDiagnosticoDTO(g.Key, g.Count()))
            .OrderByDescending(x => x.Frecuencia)
            .Take(10)
            .ToList();

        // Top alergias
        var topAlergias = pacientes
            .Where(x => x.Activo && !string.IsNullOrWhiteSpace(x.Alergias)
                     && x.Alergias != "Ninguna" && x.Alergias != "Ninguna conocida")
            .SelectMany(x => x.Alergias!.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .GroupBy(a => a, StringComparer.OrdinalIgnoreCase)
            .Select(g => new TopAlergiaDTO(g.Key, g.Count()))
            .OrderByDescending(x => x.Frecuencia)
            .Take(10)
            .ToList();

        return new ReportePacientesDTO(
            activos, inactivos, nuevosMes, nuevosAnio,
            porSexo, porEdad, porMes, topDiagResult, topAlergias);
    }

    // ── Reporte de médicos ───────────────────────────────────────────
    public async Task<ReporteMedicosDTO> GetReporteMedicosAsync(
        DateOnly desde,
        DateOnly hasta,
        CancellationToken ct = default)
    {
        if (hasta < desde)
            throw new ApiException(StatusCodes.Status400BadRequest,
                "La fecha 'hasta' debe ser mayor o igual a 'desde'");

        var medicos = await _db.Usuarios
            .AsNoTracking()
            .Where(x => x.Rol == "medico")
            .ToListAsync(ct);

        var citas = await _db.Citas
            .AsNoTracking()
            .Where(x => x.Fecha >= desde && x.Fecha <= hasta)
            .ToListAsync(ct);

        var notas = await _db.NotasEvolucion
            .AsNoTracking()
            .Where(x => x.Fecha >= desde && x.Fecha <= hasta)
            .GroupBy(x => x.MedicoId)
            .Select(g => new { MedicoId = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var recetas = await _db.Recetas
            .AsNoTracking()
            .Where(x => x.Fecha >= desde && x.Fecha <= hasta)
            .GroupBy(x => x.MedicoId)
            .Select(g => new { MedicoId = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var rendimiento = medicos.Select(m =>
        {
            var citasM = citas.Where(c => c.MedicoId == m.Id).ToList();
            var total = citasM.Count;
            var completadas = citasM.Count(c => c.Estado == "completada");
            var canceladas = citasM.Count(c => c.Estado == "cancelada");
            var noAsistio = citasM.Count(c => c.Estado == "no_asistio");
            var asistencia = total > 0 ? Math.Round((decimal)completadas / total * 100, 1) : 0m;
            var totalNotas = notas.FirstOrDefault(n => n.MedicoId == m.Id)?.Count ?? 0;
            var totalRx = recetas.FirstOrDefault(r => r.MedicoId == m.Id)?.Count ?? 0;

            return new RendimientoMedicoDTO(
                m.Id,
                $"{m.Nombre} {m.Apellidos}".Trim(),
                m.Especialidad,
                total, completadas, canceladas, noAsistio, asistencia,
                totalNotas, totalRx);
        })
        .OrderByDescending(x => x.TotalCitas)
        .ToList();

        return new ReporteMedicosDTO(medicos.Count, rendimiento);
    }

    private static int CalculateAge(DateOnly birth)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var age = today.Year - birth.Year;
        if (birth > today.AddYears(-age)) age--;
        return age;
    }
}