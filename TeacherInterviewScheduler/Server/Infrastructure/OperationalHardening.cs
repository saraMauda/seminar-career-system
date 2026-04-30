using Microsoft.Extensions.Caching.Memory;
using Microsoft.EntityFrameworkCore;
using SchedulingService.Data;

namespace SchedulingService.Infrastructure;

public interface IMessageDedupStore
{
    bool TryClaim(string idempotencyKey);
}

public sealed class InMemoryMessageDedupStore : IMessageDedupStore
{
    private static readonly TimeSpan DedupTtl = TimeSpan.FromHours(6);
    private readonly IMemoryCache _cache;

    public InMemoryMessageDedupStore(IMemoryCache cache)
    {
        _cache = cache;
    }

    public bool TryClaim(string idempotencyKey)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return true;
        }

        if (_cache.TryGetValue(idempotencyKey, out _))
        {
            return false;
        }

        _cache.Set(idempotencyKey, true, DedupTtl);
        return true;
    }
}

public interface IReadModelReplayService
{
    Task ReplayEvents(CancellationToken cancellationToken = default);
    Task RebuildReadModels(CancellationToken cancellationToken = default);
}

public sealed class SchedulingReadModelReplayService : IReadModelReplayService
{
    private readonly SchedulingDbContext _db;
    private readonly ILogger<SchedulingReadModelReplayService> _logger;

    public SchedulingReadModelReplayService(SchedulingDbContext db, ILogger<SchedulingReadModelReplayService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public Task ReplayEvents(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("ServiceName={ServiceName} ActionName={ActionName} EventType={EventType}", "SchedulingService", "ReplayEvents", "N/A");
        return Task.CompletedTask;
    }

    public async Task RebuildReadModels(CancellationToken cancellationToken = default)
    {
        var currentCount = await _db.JobProjections.AsNoTracking().CountAsync(cancellationToken);
        _logger.LogInformation("ServiceName={ServiceName} ActionName={ActionName} EventType={EventType} ExistingProjections={ExistingProjections}", "SchedulingService", "RebuildReadModels", "JobProjections", currentCount);
    }
}
