namespace MediCare.API.Models.DTOs.Auth;

public record LoginResponseDTO(
    string Token,
    UsuarioDTO Usuario,
    DateTime ExpiresAt
);
