using System.ComponentModel.DataAnnotations;

namespace MediCare.API.Models.DTOs.Admin;

public class ResetPasswordDTO
{
    [Required(ErrorMessage = "La nueva contraseña es requerida")]
    [MinLength(8, ErrorMessage = "La contraseña debe tener mínimo 8 caracteres")]
    public string NuevaPassword { get; set; } = string.Empty;
}
