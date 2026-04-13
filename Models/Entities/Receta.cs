using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MediCare.API.Models.Entities;

[Table("Recetas")]
public class Receta
{
    public int Id { get; set; }

    [Required, MaxLength(15)]
    public string Folio { get; set; } = string.Empty;

    public int PacienteId { get; set; }
    public Paciente Paciente { get; set; } = null!;

    public int MedicoId { get; set; }
    public Usuario Medico { get; set; } = null!;

    public int? CitaId { get; set; }
    public Cita? Cita { get; set; }

    public int? NotaId { get; set; }
    public NotaEvolucion? Nota { get; set; }

    public DateOnly Fecha { get; set; }

    [Required]
    public string Diagnostico { get; set; } = string.Empty;

    public string? Indicaciones { get; set; }

    [Required, MaxLength(200)]
    public string FirmadoPor { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string Cedula { get; set; } = string.Empty;

    public bool Impresa { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Medicamento> Medicamentos { get; set; } = new List<Medicamento>();
}
