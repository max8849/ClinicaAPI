using MediCare.API.Data;
using Microsoft.EntityFrameworkCore;

namespace MediCare.API.Services;

public class FolioService
{
    private readonly AppDbContext _db;

    public FolioService(AppDbContext db)
    {
        _db = db;
    }

    public Task<string> GeneratePacienteFolioAsync(CancellationToken cancellationToken = default)
        => GenerateAsync(_db.Pacientes.Select(x => (int?)x.Id), "PAC", cancellationToken);

    public Task<string> GenerateCitaFolioAsync(CancellationToken cancellationToken = default)
        => GenerateAsync(_db.Citas.Select(x => (int?)x.Id), "CIT", cancellationToken);

    public Task<string> GenerateRecetaFolioAsync(CancellationToken cancellationToken = default)
        => GenerateAsync(_db.Recetas.Select(x => (int?)x.Id), "RX", cancellationToken);

    private static async Task<string> GenerateAsync(
        IQueryable<int?> source,
        string prefix,
        CancellationToken cancellationToken)
    {
        var maxId = await source.MaxAsync(cancellationToken) ?? 0;
        return $"{prefix}-{maxId + 1:D4}";
    }
}
