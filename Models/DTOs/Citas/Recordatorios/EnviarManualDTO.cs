using System.ComponentModel.DataAnnotations;

namespace MediCare.API.Models.DTOs.Recordatorios;

public class EnviarManualDTO
{
    [Required]
    public int CitaId { get; set; }

    [Required]
    [RegularExpression("^(sms|whatsapp)$", ErrorMessage = "Canal debe ser 'sms' o 'whatsapp'")]
    public string Canal { get; set; } = "sms";
}
