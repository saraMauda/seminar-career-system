using jobs_service_backend.Data;
using jobs_service_backend.Data.Entities;
using jobs_service_backend.Infrastructure;
using MassTransit;
using Microservices.Contracts.Events;
using Microsoft.EntityFrameworkCore;

namespace jobs_service_backend.Consumers;

public sealed class StudentProfileSnapshotEventConsumer : IConsumer<StudentProfileSnapshotEvent>
{
    private readonly AppDbContext _db;
    private readonly ILogger<StudentProfileSnapshotEventConsumer> _logger;
    private readonly IMessageDedupStore _dedupStore;

    public StudentProfileSnapshotEventConsumer(
        AppDbContext db,
        ILogger<StudentProfileSnapshotEventConsumer> logger,
        IMessageDedupStore dedupStore)
    {
        _db = db;
        _logger = logger;
        _dedupStore = dedupStore;
    }

    public async Task Consume(ConsumeContext<StudentProfileSnapshotEvent> context)
    {
        var correlationId = context.CorrelationId?.ToString()
            ?? context.Headers.Get<string>("X-Correlation-Id")
            ?? "n/a";
        try
        {
            var m = context.Message;
            var idempotencyKey = context.Headers.Get<string>("IdempotencyKey")
                ?? context.MessageId?.ToString()
                ?? $"StudentProfileSnapshotEvent:{m.StudentId}:{m.UpdatedAtUtc:O}";
            if (!_dedupStore.TryClaim(idempotencyKey))
            {
                _logger.LogInformation("ServiceName={ServiceName} EventType={EventType} CorrelationId={CorrelationId} ActionName={ActionName} Duplicate ignored IdempotencyKey={IdempotencyKey}", "JobsService", nameof(StudentProfileSnapshotEvent), correlationId, nameof(Consume), idempotencyKey);
                return;
            }

            var row = await _db.StudentProfileSnapshots
                .FirstOrDefaultAsync(s => s.StudentId == m.StudentId, context.CancellationToken);

            if (row is null)
            {
                row = new StudentProfileSnapshot { StudentId = m.StudentId };
                _db.StudentProfileSnapshots.Add(row);
            }

            row.Name = m.Name;
            row.Email = m.Email;
            row.Phone = m.Phone;
            row.Address = m.Address;
            row.UpdatedAtUtc = m.UpdatedAtUtc;

            await _db.SaveChangesAsync(context.CancellationToken);
            _logger.LogDebug("ServiceName={ServiceName} EventType={EventType} CorrelationId={CorrelationId} ActionName={ActionName} Student profile snapshot upserted StudentId={StudentId}", "JobsService", nameof(StudentProfileSnapshotEvent), correlationId, nameof(Consume), m.StudentId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ServiceName={ServiceName} EventType={EventType} CorrelationId={CorrelationId} ActionName={ActionName} Consumer failed", "JobsService", nameof(StudentProfileSnapshotEvent), correlationId, nameof(Consume));
            throw;
        }
    }
}
