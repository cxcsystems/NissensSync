namespace NissensSync.Core.Models;

public class SyncState
{
    public int Id { get; set; }
    public DateTime ExecutedAt { get; set; }
    public string FileHash { get; set; } = string.Empty;
    public bool Success { get; set; }
    public int ItemsSynced { get; set; }
    public string? ErrorMessage { get; set; }
}