using System.ComponentModel.DataAnnotations;

namespace MediCare.API.Models.DTOs.Citas;

public class CitaCreateDTO
{
    [Required(ErrorMessage = "El pacienteId es requerido")]
    public int PacienteId { get; set; }

    [Required(ErrorMessage = "El medicoId es requerido")]
    public int MedicoId { get; set; }

    [Required(ErrorMessage = "La fecha es requerida")]
    public string Fecha { get; set; } = string.Empty;

    [Required(ErrorMessage = "La hora es requerida")]
    [RegularExpression(@"^\d{2}:\d{2}$", ErrorMessage = "La hora debe tener formato HH:mm")]
    public string Hora { get; set; } = string.Empty;

    [Range(5, 480, ErrorMessage = "La duración debe estar entre 5 y 480 minutos")]
    public int DuracionMin { get; set; } = 30;

    [Required(ErrorMessage = "El motivo es requerido")]
    [MaxLength(500)]
    public string Motivo { get; set; } = string.Empty;

    [Required(ErrorMessage = "El tipo es requerido")]
    [MaxLength(30)]
    public string Tipo { get; set; } = string.Empty;
}
