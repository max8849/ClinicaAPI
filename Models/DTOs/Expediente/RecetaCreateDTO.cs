using System.ComponentModel.DataAnnotations;

namespace MediCare.API.Models.DTOs.Expediente;

public class RecetaCreateDTO
{
    [Required(ErrorMessage = "El medicoId es requerido")]
    public int MedicoId { get; set; }

    public int? CitaId { get; set; }
    public int? NotaId { get; set; }

    [Required(ErrorMessage = "El diagnóstico es requerido")]
    public string Diagnostico { get; set; } = string.Empty;

    public string? Indicaciones { get; set; }

    [Required(ErrorMessage = "Se requiere al menos un medicamento")]
    [MinLength(1, ErrorMessage = "Se requiere al menos un medicamento")]
    public List<MedicamentoDTO> Medicamentos { get; set; } = new();
}
