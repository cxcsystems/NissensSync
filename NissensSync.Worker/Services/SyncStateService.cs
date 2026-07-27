using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NissensSync.Core.Interfaces;
using NissensSync.Core.Models;
using NissensSync.Worker.Data;

namespace NissensSync.Worker.Services;

public class SyncStateService : ISyncStateService
{
    private readonly IDbContextFactory<SyncDbContext> _dbFactory;
    private readonly ILogger<SyncStateService> _logger;
    private string? _lastKnownHash;

    public SyncStateService(IDbContextFactory<SyncDbContext> dbFactory, ILogger<SyncStateService> logger)
    {
        _dbFactory = dbFactory;
        _logger = logger;
    }

    public async Task<bool> HasFileChangedAsync(Stream fileStream, CancellationToken ct = default)
    {
        var hash = await ComputeHashAsync(fileStream, ct);
        fileStream.Position = 0;

        if (_lastKnownHash is null)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            var last = await db.SyncStates
                .Where(s => s.Success)
                .OrderByDescending(s => s.ExecutedAt)
                .FirstOrDefaultAsync(ct);

            _lastKnownHash = last?.FileHash;
        }

        if (_lastKnownHash == hash)
        {
            _logger.LogInformation("El fichero no ha cambiado (hash: {Hash}). Sync omitido.", hash);
            return false;
        }

        _logger.LogInformation("Fichero cambiado. Hash anterior: {Old} → Nuevo: {New}",
            _lastKnownHash ?? "(ninguno)", hash);

        _lastKnownHash = hash;
        return true;
    }

    public async Task SaveResultAsync(SyncState state, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        db.SyncStates.Add(state);
        await db.SaveChangesAsync(ct);
    }

    public async Task<SyncState?> GetLastSuccessfulAsync(CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.SyncStates
            .Where(s => s.Success)
            .OrderByDescending(s => s.ExecutedAt)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<Dictionary<string, string>> GetAllHashesAsync(CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.SyncedItems
            .ToDictionaryAsync(x => x.PartNumber, x => x.Hash, ct);
    }

    public async Task UpsertItemAsync(string partNumber, string hash, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var existing = await db.SyncedItems
            .FirstOrDefaultAsync(x => x.PartNumber == partNumber, ct);

        if (existing is null)
        {
            db.SyncedItems.Add(new SyncedItem
            {
                PartNumber = partNumber,
                Hash = hash,
                LastSyncedAt = DateTime.UtcNow
            });
        }
        else
        {
            existing.Hash = hash;
            existing.LastSyncedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(ct);
    }

    public async Task RemoveItemAsync(string partNumber, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var existing = await db.SyncedItems
            .FirstOrDefaultAsync(x => x.PartNumber == partNumber, ct);

        if (existing is not null)
        {
            db.SyncedItems.Remove(existing);
            await db.SaveChangesAsync(ct);
            _logger.LogInformation("Artículo {PartNumber} eliminado de SyncedItems (stock=0).", partNumber);
        }
    }

    public async Task ClearAllAsync(CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        await db.SyncedItems.ExecuteDeleteAsync(ct);
        _logger.LogInformation("Tabla SyncedItems vaciada.");
    }

    public static string ComputeItemHash(string partNumber, int stock, decimal price)
    {
        var raw = $"{partNumber}|{stock}|{price}";
        var hash = MD5.HashData(System.Text.Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(hash);
    }

    private static async Task<string> ComputeHashAsync(Stream stream, CancellationToken ct)
    {
        var hash = await MD5.HashDataAsync(stream, ct);
        return Convert.ToHexString(hash);
    }
}