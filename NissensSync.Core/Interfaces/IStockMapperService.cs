using NissensSync.Core.Models;

namespace NissensSync.Core.Interfaces;

public interface IStockMapperService
{
    RfStockItem Map(NissensRecord record);
    IReadOnlyList<RfStockItem> MapAll(IEnumerable<NissensRecord> records);
}