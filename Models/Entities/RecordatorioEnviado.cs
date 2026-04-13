using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MediCare.API.Models.Entities;

[Table("RecordatoriosEnviados")]
public class RecordatorioEnviado
{
    public int Id { get; set; }

    public int CitaId { get; set; }
    public Cita Cita { get; set; } = null!;

    [Required, MaxLength(20)]
    public string Telefono { get; set; } = string.Empty;

    /// <summary>"sms" | "whatsapp"</summary>
    [MaxLength(10)]
    public string Canal { get; set; } = "sms";

    public DateTime EnviadoAt { get; set; } = DateTime.UtcNow;

    /// <summary>"SI" | "NO" — se llena cuando el paciente responde</summary>
    [MaxLength(10)]
    public string? Respuesta { get; set; }

    public DateTime? RespondidoAt { get; set; }

    /// <summary>SID devuelto por Twilio — permite rastrear estado de entrega</summary>
    [MaxLength(64)]
    public string? TwilioSid { get; set; }

    /// <summary>enviado | entregado | confirmado | cancelado | sin_respuesta | error</summary>
    [Required, MaxLength(20)]
    public string Estado { get; set; } = "enviado";
}
