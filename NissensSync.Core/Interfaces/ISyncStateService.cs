using NissensSync.Core.Models;

namespace NissensSync.Core.Interfaces;

public interface ISyncStateService
{
    // Historial de ejecuciones
    Task<bool> HasFileChangedAsync(Stream fileStream, CancellationToken ct = default);
    Task SaveResultAsync(SyncState state, CancellationToken ct = default);
    Task<SyncState?> GetLastSuccessfulAsync(CancellationToken ct = default);

    // Tracking por artículo individual
    Task<Dictionary<string, string>> GetAllHashesAsync(CancellationToken ct = default);
    Task UpsertItemAsync(string partNumber, string hash, CancellationToken ct = default);
    Task RemoveItemAsync(string partNumber, CancellationToken ct = default);

    Task ClearAllAsync(CancellationToken ct = default);
}