using System.ComponentModel.DataAnnotations;

namespace MediCare.API.Models.DTOs.Citas;

public class CitaEstadoUpdateDTO
{
    [Required(ErrorMessage = "El estado es requerido")]
    [MaxLength(30)]
    public string Estado { get; set; } = string.Empty;
}
