using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MediCare.API.Models.Entities;

[Table("Usuarios")]
public class Usuario
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string Apellidos { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required, MaxLength(500)]
    public string PasswordHash { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string Rol { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Especialidad { get; set; }

    [MaxLength(20)]
    public string? Cedula { get; set; }

    public bool Activo { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Cita> Citas { get; set; } = new List<Cita>();
    public ICollection<NotaEvolucion> NotasEvolucion { get; set; } = new List<NotaEvolucion>();
    public ICollection<Receta> Recetas { get; set; } = new List<Receta>();
}
