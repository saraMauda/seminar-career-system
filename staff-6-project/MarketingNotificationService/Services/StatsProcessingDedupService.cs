using MarketingNotificationService.Data;
using MarketingNotificationService.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace MarketingNotificationService.Services;

public sealed class StatsProcessingDedupService
{
    private readonly AppDbContext _db;

    public StatsProcessingDedupService(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Returns true if this is the first time we process (EventKind, EntityKey).</summary>
    public async Task<bool> TryClaimAsync(string eventKind, string entityKey, CancellationToken cancellationToken = default)
    {
        try
        {
            _db.Set<StatsProcessingDedup>().Add(new StatsProcessingDedup
            {
                EventKind = eventKind,
                EntityKey = entityKey,
                FirstProcessedAtUtc = DateTime.UtcNow
            });
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            return false;
        }
    }
}
