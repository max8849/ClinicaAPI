namespace MediCare.API.Models.DTOs.Pacientes;

public record PacienteDetalleDTO(
    int Id,
    string Folio,
    string Nombre,
    string ApellidoPaterno,
    string? ApellidoMaterno,
    int Edad,
    string Sexo,
    string FechaNacimiento,
    string? Curp,
    string Telefono,
    string? Email,
    string? Domicilio,
    string? Colonia,
    string? Ciudad,
    string? CodigoPostal,
    string? GrupoSanguineo,
    string? Alergias,
    string? AntecedentesHF,
    string? AntecedentesNP,
    string? AntecedentesPatologicos,
    bool Activo,
    string CreatedAt,
    string UpdatedAt,
    string? UltimaConsulta,
    int TotalConsultas
);
