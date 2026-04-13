using System.ComponentModel.DataAnnotations;

namespace MediCare.API.Models.DTOs.Pacientes;

public class PacienteCreateDTO
{
    [Required(ErrorMessage = "El nombre es requerido")]
    [MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El apellido paterno es requerido")]
    [MaxLength(100)]
    public string ApellidoPaterno { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? ApellidoMaterno { get; set; }

    [Required(ErrorMessage = "La fecha de nacimiento es requerida")]
    public string FechaNacimiento { get; set; } = string.Empty;

    [Required(ErrorMessage = "El sexo es requerido")]
    [RegularExpression("^(M|F)$", ErrorMessage = "El sexo debe ser 'M' o 'F'")]
    public string Sexo { get; set; } = string.Empty;

    [MaxLength(18)]
    public string? Curp { get; set; }

    [Required(ErrorMessage = "El teléfono es requerido")]
    [MaxLength(20)]
    public string Telefono { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "El email no es válido")]
    [MaxLength(200)]
    public string? Email { get; set; }

    [MaxLength(200)]
    public string? Domicilio { get; set; }

    [MaxLength(100)]
    public string? Colonia { get; set; }

    [MaxLength(100)]
    public string? Ciudad { get; set; }

    [MaxLength(10)]
    public string? CodigoPostal { get; set; }

    [MaxLength(5)]
    public string? GrupoSanguineo { get; set; }

    [MaxLength(500)]
    public string? Alergias { get; set; }

    public string? AntecedentesHF { get; set; }
    public string? AntecedentesNP { get; set; }
    public string? AntecedentesPatologicos { get; set; }
}
