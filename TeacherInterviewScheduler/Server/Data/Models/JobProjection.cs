namespace SchedulingService.Models;

/// <summary>Event-synchronized read model of Jobs service data.</summary>
public sealed class JobProjection
{
    public int JobId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public int Experience { get; set; }

    public string Requirements { get; set; } = string.Empty;

    public string CompanyName { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public string? JobWebsiteUrl { get; set; }

    public string? JobImageUrl { get; set; }

    public bool IsRemote { get; set; }

    public bool IsPrivate { get; set; }

    public string JobType { get; set; } = string.Empty;

    public string Field { get; set; } = string.Empty;

    public int? SalaryMin { get; set; }

    public int? SalaryMax { get; set; }

    public string Status { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? DeadlineUtc { get; set; }

    public bool IsActive { get; set; }

    /// <summary>JSON array for <see cref="SchedulingService.DTOs.ReadModels.TagDto"/>.</summary>
    public string TagsJson { get; set; } = "[]";

    public DateTime SyncedAtUtc { get; set; }
}
