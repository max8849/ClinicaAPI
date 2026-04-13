namespace MediCare.API.Models.DTOs.Expediente;

public record RecetaDTO(
    int Id,
    string Folio,
    int PacienteId,
    int MedicoId,
    string MedicoNombre,
    int? CitaId,
    int? NotaId,
    string Fecha,
    string Diagnostico,
    string? Indicaciones,
    string FirmadoPor,
    string Cedula,
    bool Impresa,
    string CreatedAt,
    IReadOnlyCollection<MedicamentoDetalleDTO> Medicamentos
);

public record MedicamentoDetalleDTO(
    int Id,
    string Nombre,
    string Presentacion,
    string Dosis,
    string Duracion,
    int Cantidad,
    string ViaAdministracion
);
