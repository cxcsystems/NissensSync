using Microsoft.EntityFrameworkCore;
using NissensSync.Core.Models;

namespace NissensSync.Worker.Data;

public class SyncDbContext : DbContext
{
    public SyncDbContext(DbContextOptions<SyncDbContext> options) : base(options) { }

    public DbSet<SyncState> SyncStates => Set<SyncState>();
    public DbSet<SyncedItem> SyncedItems => Set<SyncedItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SyncState>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.ExecutedAt).IsRequired();
            e.Property(x => x.FileHash).HasMaxLength(64).IsRequired();
            e.Property(x => x.ErrorMessage).HasMaxLength(2000);
        });

        modelBuilder.Entity<SyncedItem>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.PartNumber).IsUnique();
            e.Property(x => x.PartNumber).HasMaxLength(100).IsRequired();
            e.Property(x => x.Hash).HasMaxLength(32).IsRequired();
            e.Property(x => x.LastSyncedAt).IsRequired();
        });
    }
}