using MediCare.API.Data;
using MediCare.API.Middleware;
using MediCare.API.Models.DTOs.Recordatorios;
using MediCare.API.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediCare.API.Services;

public class RecordatorioService
{
    private readonly AppDbContext _db;
    private readonly SmsService _sms;
    private readonly ILogger<RecordatorioService> _logger;

    public RecordatorioService(AppDbContext db, SmsService sms,
        ILogger<RecordatorioService> logger)
    {
        _db = db;
        _sms = sms;
        _logger = logger;
    }

    // ── Envío masivo (llamado por el job) ─────────────────────────────
    public async Task EnviarRecordatoriosPendientesAsync(CancellationToken ct = default)
    {
        var manana = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

        var citas = await _db.Citas
            .AsNoTracking()
            .Include(x => x.Paciente)
            .Include(x => x.Medico)
            .Where(x =>
                x.Fecha == manana &&
                (x.Estado == "programada" || x.Estado == "confirmada") &&
                x.Paciente.Activo &&
                !_db.RecordatoriosEnviados.Any(r => r.CitaId == x.Id))
            .ToListAsync(ct);

        _logger.LogInformation("Job recordatorios: {Count} citas para mañana", citas.Count);

        foreach (var cita in citas)
        {
            await EnviarParaCitaAsync(cita, "sms", ct);
            await Task.Delay(300, ct);
        }
    }

    // ── Envío manual desde el panel ───────────────────────────────────
    public async Task<RecordatorioDTO> EnviarManualAsync(
        int citaId, string canal, CancellationToken ct = default)
    {
        var cita = await _db.Citas
            .Include(x => x.Paciente)
            .Include(x => x.Medico)
            .FirstOrDefaultAsync(x => x.Id == citaId, ct)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Cita no encontrada");

        if (cita.Estado == "cancelada" || cita.Estado == "completada")
            throw new ApiException(StatusCodes.Status400BadRequest,
                "No se puede enviar recordatorio a una cita cancelada o completada");

        var rec = await EnviarParaCitaAsync(cita, canal, ct);
        return MapDto(rec);
    }

    // ── Listar recordatorios de una cita ─────────────────────────────
    public async Task<IReadOnlyCollection<RecordatorioDTO>> GetByCitaAsync(
        int citaId, CancellationToken ct = default)
    {
        var recs = await _db.RecordatoriosEnviados
            .AsNoTracking()
            .Include(x => x.Cita).ThenInclude(x => x.Paciente)
            .Where(x => x.CitaId == citaId)
            .OrderByDescending(x => x.EnviadoAt)
            .ToListAsync(ct);

        return recs.Select(MapDto).ToList();
    }

    // ── Recordatorios por fecha de cita ───────────────────────────────
    public async Task<List<RecordatorioDTO>> GetByFechaAsync(
        string fecha, CancellationToken ct = default)
    {
        if (!DateOnly.TryParseExact(fecha, "yyyy-MM-dd", null,
            System.Globalization.DateTimeStyles.None, out var fechaParsed))
            throw new ApiException(StatusCodes.Status400BadRequest, "Formato de fecha inválido");

        var recs = await _db.RecordatoriosEnviados
            .AsNoTracking()
            .Include(r => r.Cita).ThenInclude(c => c.Paciente)
            .Where(r => r.Cita.Fecha == fechaParsed)
            .OrderByDescending(r => r.EnviadoAt)
            .ToListAsync(ct);

        return recs.Select(MapDto).ToList();
    }

    // ── Stats para el dashboard / reportes ────────────────────────────
    public async Task<RecordatorioStatsDTO> GetStatsAsync(
        DateOnly desde, DateOnly hasta, CancellationToken ct = default)
    {
        var recs = await _db.RecordatoriosEnviados
            .AsNoTracking()
            .Where(x => DateOnly.FromDateTime(x.EnviadoAt) >= desde &&
                        DateOnly.FromDateTime(x.EnviadoAt) <= hasta)
            .ToListAsync(ct);

        var total = recs.Count;
        var confirmados = recs.Count(x => x.Respuesta == "SI");
        var cancelados = recs.Count(x => x.Respuesta == "NO");
        var sinResp = recs.Count(x => x.Respuesta == null);
        var errores = recs.Count(x => x.Estado == "error");
        var pctResp = total > 0
            ? Math.Round((decimal)(confirmados + cancelados) / total * 100, 1)
            : 0m;

        return new RecordatorioStatsDTO(total, confirmados, cancelados, sinResp, errores, pctResp);
    }

    // ── Procesar respuesta del webhook ────────────────────────────────
    public async Task ProcesarRespuestaAsync(
        string cuerpoMensaje, string telefonoPaciente, CancellationToken ct = default)
    {
        var respuesta = NormalizarRespuesta(cuerpoMensaje);
        if (respuesta is null)
        {
            _logger.LogInformation("Webhook: respuesta no reconocida '{Body}'", cuerpoMensaje);
            return;
        }

        // Limpiar prefijo whatsapp: y código de país
        var telLimpio = telefonoPaciente
            .Replace("whatsapp:", "")
            .Trim();
        telLimpio = new string(telLimpio.Where(char.IsDigit).ToArray());
        if (telLimpio.Length > 10) telLimpio = telLimpio[^10..];

        // Intento 1: buscar por Ref:{citaId} en el cuerpo del mensaje
        var citaId = ExtraerCitaId(cuerpoMensaje);
        RecordatorioEnviado? rec = null;

        if (citaId > 0)
        {
            rec = await _db.RecordatoriosEnviados
                .Where(x => x.CitaId == citaId)
                .OrderByDescending(x => x.EnviadoAt)
                .FirstOrDefaultAsync(ct);
        }

        // Intento 2: si no hay Ref, buscar por teléfono (últimas 48h)
        if (rec is null)
        {
            var limite = DateTime.UtcNow.AddHours(-48);
            rec = await _db.RecordatoriosEnviados
                .Where(x => x.Telefono.Contains(telLimpio) && x.EnviadoAt >= limite)
                .OrderByDescending(x => x.EnviadoAt)
                .FirstOrDefaultAsync(ct);
        }

        if (rec is null)
        {
            _logger.LogWarning("Webhook: no se encontró recordatorio para tel {Tel}", telLimpio);
            return;
        }

        citaId = rec.CitaId;

        // Actualiza el recordatorio
        rec.Respuesta = respuesta;
        rec.RespondidoAt = DateTime.UtcNow;
        rec.Estado = respuesta == "SI" ? "confirmado" : "cancelado";

        // Actualiza el estado de la cita
        var cita = await _db.Citas.FirstOrDefaultAsync(x => x.Id == citaId, ct);
        if (cita is not null)
        {
            if (respuesta == "SI" && cita.Estado is "programada" or "confirmada")
                cita.Estado = "confirmada";
            else if (respuesta == "NO" && cita.Estado is "programada" or "confirmada")
            {
                cita.Estado = "cancelada";
                cita.Notas = (cita.Notas is null ? "" : cita.Notas + " | ")
                             + "Cancelada por el paciente vía recordatorio";
            }
        }

        await _db.SaveChangesAsync(ct);
        _logger.LogInformation(
            "Cita {CitaId} → {Estado} por respuesta '{Resp}' del paciente",
            citaId, cita?.Estado, respuesta);
    }

    // ── Helpers privados ─────────────────────────────────────────────
    private async Task<RecordatorioEnviado> EnviarParaCitaAsync(
        Cita cita, string canal, CancellationToken ct)
    {
        var fecha = cita.Fecha.ToString("dd/MM/yyyy");
        string? sid = null;
        var estado = "enviado";

        try
        {
            sid = await _sms.EnviarRecordatorioAsync(
                cita.Paciente.Telefono,
                cita.Paciente.Nombre,
                $"Dr. {cita.Medico.Apellidos}",
                fecha,
                cita.Hora,
                cita.Id,
                canal);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fallo enviando recordatorio cita {CitaId}", cita.Id);
            estado = "error";
        }

        var rec = new RecordatorioEnviado
        {
            CitaId = cita.Id,
            Telefono = cita.Paciente.Telefono,
            Canal = canal,
            TwilioSid = sid,
            Estado = estado,
            EnviadoAt = DateTime.UtcNow
        };

        _db.RecordatoriosEnviados.Add(rec);
        await _db.SaveChangesAsync(ct);

        rec.Cita = cita;
        return rec;
    }

    private static int ExtraerCitaId(string? body)
    {
        if (string.IsNullOrWhiteSpace(body)) return 0;
        var m = System.Text.RegularExpressions.Regex.Match(
            body, @"Ref:(\d+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        return m.Success && int.TryParse(m.Groups[1].Value, out var id) ? id : 0;
    }

    private static string? NormalizarRespuesta(string? body)
    {
        if (string.IsNullOrWhiteSpace(body)) return null;
        var upper = body.Trim().ToUpperInvariant()
            .Replace("Í", "I").Replace("í", "i");
        return upper is "SI" or "S" or "1" or "YES" or "SÍ" ? "SI"
             : upper is "NO" or "N" or "0" ? "NO"
             : null;
    }

    private static RecordatorioDTO MapDto(RecordatorioEnviado r) => new(
        r.Id,
        r.CitaId,
        r.Cita?.Folio ?? "",
        r.Cita?.Paciente is not null
            ? $"{r.Cita.Paciente.Nombre} {r.Cita.Paciente.ApellidoPaterno}".Trim()
            : "",
        r.Telefono,
        r.Canal,
        r.Estado,
        r.Respuesta,
        r.EnviadoAt.ToString("yyyy-MM-ddTHH:mm:ssZ"),
        r.RespondidoAt?.ToString("yyyy-MM-ddTHH:mm:ssZ"));
}