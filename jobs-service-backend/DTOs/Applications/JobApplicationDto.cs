using jobs_service_backend.Data.Enums;

namespace jobs_service_backend.DTOs;

public class JobApplicationsListDto
{
    public int ApplicationId { get; set; }

    /// <summary>
    /// Student profile loaded from local StudentProfileSnapshots read model.
    /// Null when no local snapshot has been synchronized yet.
    /// </summary>
    public StudentProfileDto? Student { get; set; }

    public DateTime AppliedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public ApplicationStatus Status { get; set; }

    public string? CoverLetter { get; set; }

    public string? Notes { get; set; }

    public string? ResumeUrl { get; set; }

    public string? JobWebsiteUrl { get; set; }

    public string? JobImageUrl { get; set; }
}

