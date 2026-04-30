using MassTransit;
using Microservices.Contracts.Events;
using jobs_service_backend.Infrastructure;

namespace jobs_service_backend.Consumers;

public sealed class ApplicationSubmittedEventConsumer : IConsumer<ApplicationSubmittedEvent>
{
    private readonly ILogger<ApplicationSubmittedEventConsumer> _logger;
    private readonly IMessageDedupStore _dedupStore;

    public ApplicationSubmittedEventConsumer(
        ILogger<ApplicationSubmittedEventConsumer> logger,
        IMessageDedupStore dedupStore)
    {
        _logger = logger;
        _dedupStore = dedupStore;
    }

    public Task Consume(ConsumeContext<ApplicationSubmittedEvent> context)
    {
        var correlationId = context.CorrelationId?.ToString()
            ?? context.Headers.Get<string>("X-Correlation-Id")
            ?? "n/a";
        try
        {
            var m = context.Message;
            var idempotencyKey = context.Headers.Get<string>("IdempotencyKey")
                ?? context.MessageId?.ToString()
                ?? $"ApplicationSubmittedEvent:{m.ApplicationId}";
            if (!_dedupStore.TryClaim(idempotencyKey))
            {
                _logger.LogInformation("ServiceName={ServiceName} EventType={EventType} CorrelationId={CorrelationId} ActionName={ActionName} Duplicate ignored IdempotencyKey={IdempotencyKey}", "JobsService", nameof(ApplicationSubmittedEvent), correlationId, nameof(Consume), idempotencyKey);
                return Task.CompletedTask;
            }

            _logger.LogInformation(
                "ServiceName={ServiceName} EventType={EventType} CorrelationId={CorrelationId} ActionName={ActionName} ApplicationSubmitted event received ApplicationId={ApplicationId} JobId={JobId} StudentId={StudentId}",
                "JobsService",
                nameof(ApplicationSubmittedEvent),
                correlationId,
                nameof(Consume),
                m.ApplicationId,
                m.JobId,
                m.StudentId);
            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ServiceName={ServiceName} EventType={EventType} CorrelationId={CorrelationId} ActionName={ActionName} Consumer failed", "JobsService", nameof(ApplicationSubmittedEvent), correlationId, nameof(Consume));
            throw;
        }
    }
}
