using Microsoft.Extensions.Caching.Memory;
using System.Collections.Concurrent;

namespace jobs_service_backend.Infrastructure;

public interface IMessageDedupStore
{
    bool TryClaim(string idempotencyKey);
}

public sealed class InMemoryMessageDedupStore : IMessageDedupStore
{
    private static readonly TimeSpan DedupTtl = TimeSpan.FromHours(6);
    private readonly IMemoryCache _cache;
    private readonly ConcurrentDictionary<string, object> _locks = new();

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

        var keyLock = _locks.GetOrAdd(idempotencyKey, static _ => new object());
        lock (keyLock)
        {
            if (_cache.TryGetValue(idempotencyKey, out _))
            {
                return false;
            }

            _cache.Set(idempotencyKey, true, DedupTtl);
            return true;
        }
    }
}

public interface IReadModelReplayService
{
    Task ReplayEvents(CancellationToken cancellationToken = default);
    Task RebuildReadModels(CancellationToken cancellationToken = default);
}

public sealed class JobsReadModelReplayService : IReadModelReplayService
{
    private readonly ILogger<JobsReadModelReplayService> _logger;

    public JobsReadModelReplayService(ILogger<JobsReadModelReplayService> logger)
    {
        _logger = logger;
    }

    public Task ReplayEvents(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("ServiceName={ServiceName} ActionName={ActionName} EventType={EventType}", "JobsService", "ReplayEvents", "N/A");
        return Task.CompletedTask;
    }

    public Task RebuildReadModels(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("ServiceName={ServiceName} ActionName={ActionName} EventType={EventType}", "JobsService", "RebuildReadModels", "StudentProfileSnapshots");
        return Task.CompletedTask;
    }
}
