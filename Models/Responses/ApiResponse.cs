namespace MediCare.API.Models.Responses;

public record ApiResponse<T>(bool Success, T? Data, string? Message);
