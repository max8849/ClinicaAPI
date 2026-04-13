using System.ComponentModel.DataAnnotations;

namespace MediCare.API.Models.DTOs.Expediente;

public class MedicamentoDTO
{
    [Required(ErrorMessage = "El nombre del medicamento es requerido")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "La presentación es requerida")]
    public string Presentacion { get; set; } = string.Empty;

    [Required(ErrorMessage = "La dosis es requerida")]
    public string Dosis { get; set; } = string.Empty;

    [Required(ErrorMessage = "La duración es requerida")]
    public string Duracion { get; set; } = string.Empty;

    [Range(1, 999, ErrorMessage = "La cantidad debe ser mayor a cero")]
    public int Cantidad { get; set; } = 1;

    [Required(ErrorMessage = "La vía de administración es requerida")]
    public string ViaAdministracion { get; set; } = string.Empty;
}
