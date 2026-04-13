using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MediCare.API.Models.Entities;

[Table("Medicamentos")]
public class Medicamento
{
    public int Id { get; set; }

    public int RecetaId { get; set; }
    public Receta Receta { get; set; } = null!;

    [Required, MaxLength(200)]
    public string Nombre { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Presentacion { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Dosis { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Duracion { get; set; } = string.Empty;

    public int Cantidad { get; set; } = 1;

    [Required, MaxLength(50)]
    public string ViaAdministracion { get; set; } = string.Empty;
}
