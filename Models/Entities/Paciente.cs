using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MediCare.API.Models.Entities;

[Table("Pacientes")]
public class Paciente
{
    public int Id { get; set; }

    [Required, MaxLength(15)]
    public string Folio { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string ApellidoPaterno { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? ApellidoMaterno { get; set; }

    public DateOnly FechaNacimiento { get; set; }

    [Required, MaxLength(1)]
    public string Sexo { get; set; } = string.Empty;

    [MaxLength(18)]
    public string? Curp { get; set; }

    [Required, MaxLength(20)]
    public string Telefono { get; set; } = string.Empty;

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

    public bool Activo { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Cita> Citas { get; set; } = new List<Cita>();
    public ICollection<NotaEvolucion> NotasEvolucion { get; set; } = new List<NotaEvolucion>();
    public ICollection<Receta> Recetas { get; set; } = new List<Receta>();
}
