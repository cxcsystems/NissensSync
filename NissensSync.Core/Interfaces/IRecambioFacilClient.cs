using NissensSync.Core.Models;

namespace NissensSync.Core.Interfaces;

public interface IRecambioFacilClient
{
    Task<RfApiResponse> UploadStockAsync(IEnumerable<RfStockItem> items, CancellationToken ct = default);
    Task<string> GetMarcasAsync(CancellationToken ct = default);
    Task<bool> ExistsAsync(string partNumber, CancellationToken ct = default);
    Task<bool> InsertItemAsync(RfStockItem item, CancellationToken ct = default);
    Task<bool> UpdateItemAsync(RfStockItem item, CancellationToken ct = default);
    Task<bool> DeleteItemAsync(string partNumber, CancellationToken ct = default);
    Task<int> ResolverIdMarcaAsync(CancellationToken ct = default);
}