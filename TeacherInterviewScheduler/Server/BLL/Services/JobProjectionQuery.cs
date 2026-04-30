using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SchedulingService.DTOs.ReadModels;
using SchedulingService.Data;
using SchedulingService.Models;

namespace SchedulingService.BLL.Services;

public interface IJobProjectionQuery
{
    Task<JobDto?> GetJobAsync(int jobId, CancellationToken cancellationToken = default);

    Task<bool> HasAnyJobAsync(CancellationToken cancellationToken = default);
}

public sealed class JobProjectionQuery : IJobProjectionQuery
{
    private static readonly JsonSerializerOptions TagJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly SchedulingDbContext _db;
    private readonly ILogger<JobProjectionQuery> _logger;

    public JobProjectionQuery(SchedulingDbContext db, ILogger<JobProjectionQuery> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<JobDto?> GetJobAsync(int jobId, CancellationToken cancellationToken = default)
    {
        var row = await _db.Set<JobProjection>()
            .AsNoTracking()
            .FirstOrDefaultAsync(j => j.JobId == jobId && j.IsActive, cancellationToken);

        if (row is null)
        {
            _logger.LogWarning("ServiceName={ServiceName} ActionName={ActionName} EventType={EventType} Missing JobProjection JobId={JobId}", "SchedulingService", nameof(GetJobAsync), "ReadModelQuery", jobId);
            return null;
        }

        List<TagDto> tags;
        try
        {
            tags = JsonSerializer.Deserialize<List<TagDto>>(row.TagsJson, TagJsonOptions) ?? new List<TagDto>();
        }
        catch
        {
            tags = new List<TagDto>();
        }

        return new JobDto
        {
            JobId = row.JobId,
            Title = row.Title,
            Description = row.Description,
            Experience = row.Experience,
            Requirements = row.Requirements,
            CompanyName = row.CompanyName,
            Location = row.Location,
            JobWebsiteUrl = row.JobWebsiteUrl,
            JobImageUrl = row.JobImageUrl,
            IsRemote = row.IsRemote,
            IsPrivate = row.IsPrivate,
            JobType = row.JobType,
            Field = row.Field,
            SalaryMin = row.SalaryMin,
            SalaryMax = row.SalaryMax,
            Status = row.Status,
            CreatedAt = row.CreatedAtUtc,
            Deadline = row.DeadlineUtc,
            Tags = tags
        };
    }

    public Task<bool> HasAnyJobAsync(CancellationToken cancellationToken = default)
    {
        return _db.Set<JobProjection>().AsNoTracking().AnyAsync(j => j.IsActive, cancellationToken);
    }
}
