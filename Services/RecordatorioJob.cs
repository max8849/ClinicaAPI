namespace MediCare.API.Services;

/// <summary>
/// Background job que corre todos los días a las 8:00 PM
/// y manda recordatorios SMS a los pacientes con cita al día siguiente.
/// </summary>
public class RecordatorioJob : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RecordatorioJob> _logger;
    private readonly IConfiguration _config;

    public RecordatorioJob(
        IServiceScopeFactory scopeFactory,
        ILogger<RecordatorioJob> logger,
        IConfiguration config)
    {
        _scopeFactory = scopeFactory;
        _logger       = logger;
        _config       = config;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        _logger.LogInformation("RecordatorioJob iniciado");

        while (!ct.IsCancellationRequested)
        {
            var horaEnvio = ObtenerProximaEjecucion();
            var espera    = horaEnvio - DateTime.Now;

            if (espera > TimeSpan.Zero)
            {
                _logger.LogInformation(
                    "RecordatorioJob: próxima ejecución en {Espera:hh\\:mm\\:ss} ({Hora})",
                    espera, horaEnvio.ToString("dd/MM HH:mm"));
                await Task.Delay(espera, ct);
            }

            if (ct.IsCancellationRequested) break;

            await EjecutarAsync(ct);
        }
    }

    private async Task EjecutarAsync(CancellationToken ct)
    {
        _logger.LogInformation("RecordatorioJob: ejecutando envío de recordatorios...");
        try
        {
            // Scope necesario porque RecordatorioService es Scoped
            using var scope = _scopeFactory.CreateScope();
            var svc = scope.ServiceProvider.GetRequiredService<RecordatorioService>();
            await svc.EnviarRecordatoriosPendientesAsync(ct);
            _logger.LogInformation("RecordatorioJob: envío completado");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "RecordatorioJob: error durante el envío");
        }
    }

    /// <summary>
    /// Calcula la próxima vez que debe correr el job (8:00 PM por defecto,
    /// configurable en appsettings con Recordatorios:HoraEnvio).
    /// </summary>
    private DateTime ObtenerProximaEjecucion()
    {
        var hora = _config.GetValue<int>("Recordatorios:HoraEnvio", 20); // 20 = 8pm
        var ahora = DateTime.Now;
        var hoy = ahora.Date.AddHours(hora);
        return ahora < hoy ? hoy : hoy.AddDays(1);
    }
}
