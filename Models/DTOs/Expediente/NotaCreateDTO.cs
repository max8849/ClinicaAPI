using System.ComponentModel.DataAnnotations;

namespace MediCare.API.Models.DTOs.Expediente;

public class NotaCreateDTO
{
    public int? CitaId { get; set; }

    [Required(ErrorMessage = "El medicoId es requerido")]
    public int MedicoId { get; set; }

    [Required(ErrorMessage = "El motivo de consulta es requerido")]
    public string MotivoConsulta { get; set; } = string.Empty;

    [Required(ErrorMessage = "La exploración física es requerida")]
    public string ExploracionFisica { get; set; } = string.Empty;

    [Required(ErrorMessage = "El diagnóstico es requerido")]
    public string Diagnostico { get; set; } = string.Empty;

    [Required(ErrorMessage = "El plan es requerido")]
    public string Plan { get; set; } = string.Empty;

    public decimal? Peso { get; set; }
    public decimal? Talla { get; set; }
    public decimal? Temperatura { get; set; }

    [MaxLength(10)]
    public string? TensionArterial { get; set; }

    public int? FrecuenciaCardiaca { get; set; }
    public int? FrecuenciaRespiratoria { get; set; }
    public int? SaturacionO2 { get; set; }
}
