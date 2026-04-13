using System.ComponentModel.DataAnnotations;

namespace MediCare.API.Models.DTOs.Admin;

public class UsuarioUpdateDTO
{
    [Required(ErrorMessage = "El nombre es requerido")]
    [MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Los apellidos son requeridos")]
    [MaxLength(150)]
    public string Apellidos { get; set; } = string.Empty;

    [Required(ErrorMessage = "El email es requerido")]
    [EmailAddress(ErrorMessage = "El email no es válido")]
    [MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "El rol es requerido")]
    [RegularExpression("^(admin|medico|recepcionista)$",
        ErrorMessage = "El rol debe ser admin, medico o recepcionista")]
    public string Rol { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Especialidad { get; set; }

    [MaxLength(20)]
    public string? Cedula { get; set; }

    public bool Activo { get; set; } = true;
}
