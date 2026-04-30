using Microsoft.EntityFrameworkCore;
using student_profile.Data.Context;

namespace student_profile.Infrastructure;

public interface IReadModelReplayService
{
    Task ReplayEvents(CancellationToken cancellationToken = default);
    Task RebuildReadModels(CancellationToken cancellationToken = default);
}

public sealed class StudentProfileReadModelReplayService : IReadModelReplayService
{
    private readonly AppDbContext _db;
    private readonly ILogger<StudentProfileReadModelReplayService> _logger;

    public StudentProfileReadModelReplayService(AppDbContext db, ILogger<StudentProfileReadModelReplayService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public Task ReplayEvents(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("ServiceName={ServiceName} ActionName={ActionName} EventType={EventType}", "StudentProfileService", "ReplayEvents", "N/A");
        return Task.CompletedTask;
    }

    public async Task RebuildReadModels(CancellationToken cancellationToken = default)
    {
        var usersCount = await _db.Users.AsNoTracking().CountAsync(cancellationToken);
        _logger.LogInformation("ServiceName={ServiceName} ActionName={ActionName} EventType={EventType} ExistingUsers={ExistingUsers}", "StudentProfileService", "RebuildReadModels", "StudentProfiles", usersCount);
    }
}
