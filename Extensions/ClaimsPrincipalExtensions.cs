using System.Security.Claims;
using MediCare.API.Middleware;

namespace MediCare.API.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        if (int.TryParse(value, out var id))
        {
            return id;
        }

        throw new ApiException(StatusCodes.Status401Unauthorized, "No autorizado");
    }

    public static string GetUserRole(this ClaimsPrincipal user)
        => user.FindFirstValue(ClaimTypes.Role) ?? user.FindFirstValue("role") ?? string.Empty;

    public static string GetFullName(this ClaimsPrincipal user)
        => user.FindFirstValue("nombre") ?? string.Empty;

    public static string? GetCedula(this ClaimsPrincipal user)
        => user.FindFirstValue("cedula");
}
