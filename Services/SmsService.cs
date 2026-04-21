namespace MediCare.API.Services;

// Twilio deshabilitado — servicio stub para mantener compatibilidad de compilación.
public class SmsService
{
    private readonly ILogger<SmsService> _logger;

    public SmsService(ILogger<SmsService> logger)
    {
        _logger = logger;
    }

    public Task<string> EnviarRecordatorioAsync(
        string telefono, string nombrePaciente, string nombreMedico,
        string fecha, string hora, int citaId, string canal = "sms")
    {
        _logger.LogInformation(
            "Recordatorio por SMS deshabilitado — Cita {CitaId} | Canal {Canal} | Tel {Tel}",
            citaId, canal, telefono);
        return Task.FromResult($"DISABLED-{citaId}-{DateTime.UtcNow.Ticks}");
    }
}
