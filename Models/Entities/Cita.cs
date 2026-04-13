using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MediCare.API.Models.Entities;

[Table("Citas")]
public class Cita
{
    public int Id { get; set; }

    [Required, MaxLength(15)]
    public string Folio { get; set; } = string.Empty;

    public int PacienteId { get; set; }
    public Paciente Paciente { get; set; } = null!;

    public int MedicoId { get; set; }
    public Usuario Medico { get; set; } = null!;

    public DateOnly Fecha { get; set; }

    [Required, MaxLength(5)]
    public string Hora { get; set; } = string.Empty;

    public int DuracionMin { get; set; } = 30;

    [Required, MaxLength(500)]
    public string Motivo { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string Tipo { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string Estado { get; set; } = "programada";

    public string? Notas { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<NotaEvolucion> NotasEvolucion { get; set; } = new List<NotaEvolucion>();
    public ICollection<Receta> Recetas { get; set; } = new List<Receta>();
}
