using MediCare.API.Models.DTOs.Pacientes;

namespace MediCare.API.Models.DTOs.Expediente;

public record ExpedienteDTO(
    PacienteDetalleDTO Paciente,
    IReadOnlyCollection<NotaEvolucionDTO> Notas,
    IReadOnlyCollection<RecetaDTO> Recetas
);
