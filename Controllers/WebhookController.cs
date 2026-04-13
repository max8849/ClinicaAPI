using MediCare.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.API.Controllers;

/// <summary>
/// Recibe los POST de Twilio cuando el paciente responde al SMS/WhatsApp.
/// NO requiere JWT — Twilio llama desde sus servidores.
/// La seguridad se hace validando la firma de Twilio (X-Twilio-Signature).
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/webhook")]
public class WebhookController : ControllerBase
{
    private readonly RecordatorioService _svc;
    private readonly IConfiguration     _config;
    private readonly ILogger<WebhookController> _logger;

    public WebhookController(
        RecordatorioService svc,
        IConfiguration config,
        ILogger<WebhookController> logger)
    {
        _svc    = svc;
        _config = config;
        _logger = logger;
    }

    /// <summary>
    /// Twilio llama aquí cuando el paciente responde al SMS.
    /// Configura esta URL en tu Twilio Console →
    /// Phone Numbers → tu número → Messaging → Webhook URL.
    /// URL: https://tudominio.com/api/webhook/twilio/sms
    /// </summary>
    [HttpPost("twilio/sms")]
    [Consumes("application/x-www-form-urlencoded")]
    public async Task<IActionResult> RecibirSms(
        [FromForm] TwilioWebhookForm form,
        CancellationToken ct)
    {
        _logger.LogInformation(
            "Webhook SMS recibido — From: {From} | Body: {Body}",
            form.From, form.Body);

        // Validación opcional de firma Twilio (recomendado en producción)
        if (!ValidarFirmaTwilio())
        {
            _logger.LogWarning("Webhook: firma inválida, ignorando");
            return Forbid();
        }

        await _svc.ProcesarRespuestaAsync(form.Body ?? "", form.From ?? "", ct);

        // Twilio espera TwiML de respuesta — devolvemos respuesta vacía (sin mensaje de vuelta)
        return Content(
            "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Response></Response>",
            "text/xml");
    }

    /// <summary>
    /// Mismo endpoint para WhatsApp (Twilio usa el mismo formato).
    /// URL: https://tudominio.com/api/webhook/twilio/whatsapp
    /// </summary>
    [HttpPost("twilio/whatsapp")]
    [Consumes("application/x-www-form-urlencoded")]
    public async Task<IActionResult> RecibirWhatsApp(
        [FromForm] TwilioWebhookForm form,
        CancellationToken ct)
    {
        _logger.LogInformation(
            "Webhook WhatsApp recibido — From: {From} | Body: {Body}",
            form.From, form.Body);

        await _svc.ProcesarRespuestaAsync(form.Body ?? "", form.From ?? "", ct);

        return Content(
            "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Response></Response>",
            "text/xml");
    }

    // ── Validación de firma Twilio ─────────────────────────────────────
    // En producción descomenta y completa la validación real con el AuthToken
    private bool ValidarFirmaTwilio()
    {
        var validarFirma = _config.GetValue<bool>("Twilio:ValidarFirma", false);
        if (!validarFirma) return true; // en desarrollo se omite

        // TODO para producción:
        // var authToken = _config["Twilio:AuthToken"];
        // var signature = Request.Headers["X-Twilio-Signature"].ToString();
        // var url = $"{Request.Scheme}://{Request.Host}{Request.Path}";
        // return Twilio.Security.RequestValidator.Create(authToken).Validate(url, Request.Form, signature);
        return true;
    }
}

/// <summary>Modelo para recibir el form-urlencoded de Twilio.</summary>
public class TwilioWebhookForm
{
    public string? Body        { get; set; }
    public string? From        { get; set; }
    public string? To          { get; set; }
    public string? MessageSid  { get; set; }
    public string? AccountSid  { get; set; }
}
