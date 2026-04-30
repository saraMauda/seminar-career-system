using Microsoft.EntityFrameworkCore;
using MarketingNotificationService.Data;

namespace MarketingNotificationService.Infrastructure;

public interface IReadModelReplayService
{
    Task ReplayEvents(CancellationToken cancellationToken = default);
    Task RebuildReadModels(CancellationToken cancellationToken = default);
}

public sealed class MarketingReadModelReplayService : IReadModelReplayService
{
    private readonly AppDbContext _db;
    private readonly ILogger<MarketingReadModelReplayService> _logger;

    public MarketingReadModelReplayService(AppDbContext db, ILogger<MarketingReadModelReplayService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public Task ReplayEvents(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("ServiceName={ServiceName} ActionName={ActionName} EventType={EventType}", "MarketingNotificationService", "ReplayEvents", "N/A");
        return Task.CompletedTask;
    }

    public async Task RebuildReadModels(CancellationToken cancellationToken = default)
    {
        var eventsProcessed = await _db.StatsProcessingDedups.AsNoTracking().CountAsync(cancellationToken);
        _logger.LogInformation("ServiceName={ServiceName} ActionName={ActionName} EventType={EventType} EventsProcessed={EventsProcessed}", "MarketingNotificationService", "RebuildReadModels", "LandingStats", eventsProcessed);
    }
}
