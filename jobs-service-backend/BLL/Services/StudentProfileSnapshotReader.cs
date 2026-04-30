using jobs_service_backend.DTOs;
using jobs_service_backend.Data;
using Microsoft.EntityFrameworkCore;

namespace jobs_service_backend.BLL.Services;

public sealed class StudentProfileSnapshotReader : IStudentProfileSnapshotReader
{
    private readonly AppDbContext _db;
    private readonly ILogger<StudentProfileSnapshotReader> _logger;

    public StudentProfileSnapshotReader(AppDbContext db, ILogger<StudentProfileSnapshotReader> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<StudentProfileDto?> TryGetAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        var row = await _db.StudentProfileSnapshots
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.StudentId == studentId, cancellationToken);

        if (row is null)
        {
            _logger.LogWarning("ServiceName={ServiceName} ActionName={ActionName} EventType={EventType} Missing StudentProfileSnapshot StudentId={StudentId}", "JobsService", nameof(TryGetAsync), "ReadModelQuery", studentId);
            return null;
        }

        return new StudentProfileDto
        {
            Name = row.Name,
            Email = row.Email,
            Phone = row.Phone,
            Address = row.Address
        };
    }
}
