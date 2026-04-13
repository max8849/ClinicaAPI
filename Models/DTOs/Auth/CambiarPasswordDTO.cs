using System.ComponentModel.DataAnnotations;

namespace MediCare.API.Models.DTOs.Auth;

public class CambiarPasswordDTO
{
    [Required(ErrorMessage = "La contraseña actual es requerida")]
    public string PasswordActual { get; set; } = string.Empty;

    [Required(ErrorMessage = "La nueva contraseña es requerida")]
    [MinLength(8, ErrorMessage = "La nueva contraseña debe tener mínimo 8 caracteres")]
    public string NuevaPassword { get; set; } = string.Empty;
}
