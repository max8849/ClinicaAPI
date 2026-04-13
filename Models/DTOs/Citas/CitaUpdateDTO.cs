using System.ComponentModel.DataAnnotations;

namespace MediCare.API.Models.DTOs.Citas;

public class CitaUpdateDTO : CitaCreateDTO
{
    [Required(ErrorMessage = "El estado es requerido")]
    [MaxLength(30)]
    public string Estado { get; set; } = "programada";

    public string? Notas { get; set; }
}
