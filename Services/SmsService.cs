using MediCare.API.Middleware;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;

namespace MediCare.API.Services;

public class SmsService
{
    private readonly string _accountSid;
    private readonly string _authToken;
    private readonly string _fromSms;        // MessagingServiceSid para SMS
    private readonly string _fromWhatsApp;   // número +14155238886 para WhatsApp
    private readonly bool _habilitado;
    private readonly ILogger<SmsService> _logger;

    public SmsService(IConfiguration config, ILogger<SmsService> logger)
    {
        _logger = logger;
        _accountSid = config["Twilio:AccountSid"] ?? string.Empty;
        _authToken = config["Twilio:AuthToken"] ?? string.Empty;
        _fromSms = config["Twilio:FromSms"] ?? string.Empty;
        _fromWhatsApp = config["Twilio:FromWhatsApp"] ?? string.Empty;
        _habilitado = !string.IsNullOrWhiteSpace(_accountSid) &&
                        !string.IsNullOrWhiteSpace(_authToken);

        if (_habilitado)
            TwilioClient.Init(_accountSid, _authToken);
    }

    public async Task<string> EnviarRecordatorioAsync(
        string telefono,
        string nombrePaciente,
        string nombreMedico,
        string fecha,
        string hora,
        int citaId,
        string canal = "sms")
    {
        if (!_habilitado)
        {
            _logger.LogWarning("Twilio no configurado — simulando envío cita {CitaId}", citaId);
            return $"SIMULATED-{citaId}-{DateTime.UtcNow.Ticks}";
        }

        var tel = NormalizarTelefono(telefono, canal);


        var cuerpo = canal == "whatsapp"
            ? $"👋 Hola *{nombrePaciente}*, te recordamos tu cita con *{nombreMedico}* " +
              $"el *{fecha}* a las *{hora}*.\n\n" +
              $"Responde *SI* para confirmar o *NO* para cancelar.\n" +
              $"_(Ref:{citaId})_"
            : $"Hola {nombrePaciente}, tienes cita con {nombreMedico} el {fecha} a las {hora}. " +
              $"Responde SI para confirmar o NO para cancelar. (Ref:{citaId})";

        try
        {
            MessageResource message;

            if (canal == "whatsapp")
            {
                // WhatsApp usa número directo en from
                message = await MessageResource.CreateAsync(
                    to: new PhoneNumber($"whatsapp:{tel}"),
                    from: new PhoneNumber($"whatsapp:{_fromWhatsApp}"),
                    body: cuerpo);
            }
            else
            {
                // SMS usa MessagingServiceSid
                message = await MessageResource.CreateAsync(
                    to: new PhoneNumber(tel),
                    messagingServiceSid: _fromSms,
                    body: cuerpo);
            }

            _logger.LogInformation(
                "Recordatorio enviado — Cita {CitaId} | Canal {Canal} | SID {Sid}",
                citaId, canal, message.Sid);

            return message.Sid;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error Twilio cita {CitaId}", citaId);
            throw new ApiException(StatusCodes.Status502BadGateway,
                $"No se pudo enviar el recordatorio: {ex.Message}");
        }
    }

    private static string NormalizarTelefono(string tel, string canal = "sms")
    {
        // Quita todo excepto dígitos
        var limpio = new string(tel.Where(char.IsDigit).ToArray());

        if (canal == "whatsapp")
        {
            // WhatsApp México siempre necesita +521XXXXXXXXXX
            return limpio switch
            {
                // Ya tiene 521 + 10 dígitos = 13 dígitos
                _ when limpio.StartsWith("521") && limpio.Length == 13 => $"+{limpio}",
                // Tiene 52 + 10 dígitos = 12 dígitos, agrega el 1
                _ when limpio.StartsWith("52") && limpio.Length == 12 => $"+{limpio[..2]}1{limpio[2..]}",
                // Solo 10 dígitos, agrega 521
                _ when limpio.Length == 10 => $"+521{limpio}",
                // Ya tiene + al inicio
                _ => limpio.StartsWith("+") ? tel : $"+{limpio}"
            };
        }
        else
        {
            // SMS México → +52XXXXXXXXXX
            return limpio switch
            {
                _ when limpio.StartsWith("52") && limpio.Length == 12 => $"+{limpio}",
                _ when limpio.Length == 10 => $"+52{limpio}",
                _ => limpio.StartsWith("+") ? tel : $"+{limpio}"
            };
        }
    }
}