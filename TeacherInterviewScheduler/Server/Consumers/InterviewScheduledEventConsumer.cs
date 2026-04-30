using MassTransit;
using Microservices.Contracts.Events;
using SchedulingService.Infrastructure;

namespace SchedulingService.Consumers;

public sealed class InterviewScheduledEventConsumer : IConsumer<InterviewScheduledEvent>
{
    private readonly ILogger<InterviewScheduledEventConsumer> _logger;
    private readonly IMessageDedupStore _dedupStore;

    public InterviewScheduledEventConsumer(
        ILogger<InterviewScheduledEventConsumer> logger,
        IMessageDedupStore dedupStore)
    {
        _logger = logger;
        _dedupStore = dedupStore;
    }

    public Task Consume(ConsumeContext<InterviewScheduledEvent> context)
    {
        var correlationId = context.CorrelationId?.ToString()
            ?? context.Headers.Get<string>("X-Correlation-Id")
            ?? "n/a";
        try
        {
            var m = context.Message;
            var idempotencyKey = context.Headers.Get<string>("IdempotencyKey")
                ?? context.MessageId?.ToString()
                ?? $"InterviewScheduledEvent:{m.InterviewId}";
            if (!_dedupStore.TryClaim(idempotencyKey))
            {
                _logger.LogInformation("ServiceName={ServiceName} EventType={EventType} CorrelationId={CorrelationId} ActionName={ActionName} Duplicate ignored IdempotencyKey={IdempotencyKey}", "SchedulingService", nameof(InterviewScheduledEvent), correlationId, nameof(Consume), idempotencyKey);
                return Task.CompletedTask;
            }

            _logger.LogInformation(
                "ServiceName={ServiceName} EventType={EventType} CorrelationId={CorrelationId} ActionName={ActionName} InterviewScheduled event received InterviewId={InterviewId} StudentId={StudentId} ScheduledAtUtc={ScheduledAtUtc}",
                "SchedulingService",
                nameof(InterviewScheduledEvent),
                correlationId,
                nameof(Consume),
                m.InterviewId,
                m.StudentId,
                m.ScheduledAtUtc);
            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ServiceName={ServiceName} EventType={EventType} CorrelationId={CorrelationId} ActionName={ActionName} Consumer failed", "SchedulingService", nameof(InterviewScheduledEvent), correlationId, nameof(Consume));
            throw;
        }
    }
}
