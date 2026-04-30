using jobs_service_backend.DTOs;

namespace jobs_service_backend.BLL.Services;

public interface IStudentProfileSnapshotReader
{
    /// <summary>Returns a DTO from the local read model if present.</summary>
    Task<StudentProfileDto?> TryGetAsync(Guid studentId, CancellationToken cancellationToken = default);
}
