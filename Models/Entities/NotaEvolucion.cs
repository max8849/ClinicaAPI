using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MediCare.API.Models.Entities;

[Table("NotasEvolucion")]
public class NotaEvolucion
{
    public int Id { get; set; }

    public int PacienteId { get; set; }
    public Paciente Paciente { get; set; } = null!;

    public int? CitaId { get; set; }
    public Cita? Cita { get; set; }

    public int MedicoId { get; set; }
    public Usuario Medico { get; set; } = null!;

    public DateOnly Fecha { get; set; }

    [Required, MaxLength(5)]
    public string Hora { get; set; } = string.Empty;

    [Required]
    public string MotivoConsulta { get; set; } = string.Empty;

    [Required]
    public string ExploracionFisica { get; set; } = string.Empty;

    [Required]
    public string Diagnostico { get; set; } = string.Empty;

    [Required]
    public string Plan { get; set; } = string.Empty;

    [Column(TypeName = "decimal(5,2)")]
    public decimal? Peso { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal? Talla { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal? Imc { get; set; }

    [Column(TypeName = "decimal(4,1)")]
    public decimal? Temperatura { get; set; }

    [MaxLength(10)]
    public string? TensionArterial { get; set; }

    public int? FrecuenciaCardiaca { get; set; }
    public int? FrecuenciaRespiratoria { get; set; }
    public int? SaturacionO2 { get; set; }

    [Required, MaxLength(200)]
    public string FirmadoPor { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string Cedula { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Receta> Recetas { get; set; } = new List<Receta>();
}
