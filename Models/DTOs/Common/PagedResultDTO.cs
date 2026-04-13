namespace MediCare.API.Models.DTOs.Common;

public record PagedResultDTO<T>(
    IReadOnlyCollection<T> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages
);
