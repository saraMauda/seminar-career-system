namespace jobs_service_backend.Data.Entities;

/// <summary>Local read-model row synchronized from StudentProfileSnapshotEvent.</summary>
public class StudentProfileSnapshot
{
    public Guid StudentId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public DateTime UpdatedAtUtc { get; set; }
}
