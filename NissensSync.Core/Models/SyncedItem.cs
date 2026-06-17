namespace NissensSync.Core.Models;

public class SyncedItem
{
    public int Id { get; set; }
    public string PartNumber { get; set; } = string.Empty;
    public string Hash { get; set; } = string.Empty;
    public DateTime LastSyncedAt { get; set; }
}
