using MarketingNotificationService.Services;
using MassTransit;
using Microservices.Contracts.Events;
using Microservices.Contracts.Legacy;

namespace MarketingNotificationService;

public class UserRegisteredEventConsumer : IConsumer<UserRegisteredEvent>
{
    private readonly LandingPageStatsStore _statsStore;
    private readonly StatsProcessingDedupService _dedup;
    private readonly ILogger<UserRegisteredEventConsumer> _logger;

    public UserRegisteredEventConsumer(
        LandingPageStatsStore statsStore,
        StatsProcessingDedupService dedup,
        ILogger<UserRegisteredEventConsumer> logger)
    {
        _statsStore = statsStore;
        _dedup = dedup;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<UserRegisteredEvent> context)
    {
        var correlationId = context.CorrelationId?.ToString()
            ?? context.Headers.Get<string>("X-Correlation-Id")
            ?? "n/a";
        try
        {
            var key = context.Message.UserId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (!await _dedup.TryClaimAsync("user-registered", key, context.CancellationToken))
            {
                _logger.LogInformation("ServiceName={ServiceName} EventType={EventType} CorrelationId={CorrelationId} ActionName={ActionName} Duplicate ignored IdempotencyKey={IdempotencyKey}", "MarketingNotificationService", nameof(UserRegisteredEvent), correlationId, nameof(Consume), key);
                return;
            }

            await _statsStore.IncrementRegisteredAccountCountAsync(context.CancellationToken);
            _logger.LogInformation("ServiceName={ServiceName} EventType={EventType} CorrelationId={CorrelationId} ActionName={ActionName} Landing stats updated after UserId={UserId} registered", "MarketingNotificationService", nameof(UserRegisteredEvent), correlationId, nameof(Consume), context.Message.UserId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ServiceName={ServiceName} EventType={EventType} CorrelationId={CorrelationId} ActionName={ActionName} Consumer failed", "MarketingNotificationService", nameof(UserRegisteredEvent), correlationId, nameof(Consume));
            throw;
        }
    }
}

public class StudentRegisteredEventConsumer : IConsumer<StudentRegisteredEvent>
{
    private readonly LandingPageStatsStore _statsStore;
    private readonly StatsProcessingDedupService _dedup;
    private readonly ILogger<StudentRegisteredEventConsumer> _logger;

    public StudentRegisteredEventConsumer(
        LandingPageStatsStore statsStore,
        StatsProcessingDedupService dedup,
        ILogger<StudentRegisteredEventConsumer> logger)
    {
        _statsStore = statsStore;
        _dedup = dedup;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<StudentRegisteredEvent> context)
    {
        var correlationId = context.CorrelationId?.ToString()
            ?? context.Headers.Get<string>("X-Correlation-Id")
            ?? "n/a";
        try
        {
            var key = context.Message.StudentId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (!await _dedup.TryClaimAsync("student-registered", key, context.CancellationToken))
            {
                _logger.LogInformation("ServiceName={ServiceName} EventType={EventType} CorrelationId={CorrelationId} ActionName={ActionName} Duplicate ignored IdempotencyKey={IdempotencyKey}", "MarketingNotificationService", nameof(StudentRegisteredEvent), correlationId, nameof(Consume), key);
                return;
            }

            await _statsStore.IncrementStudentCountAsync(context.Message.RegisteredAtUtc, context.CancellationToken);
            _logger.LogInformation("ServiceName={ServiceName} EventType={EventType} CorrelationId={CorrelationId} ActionName={ActionName} Updated total students count after StudentId={StudentId}", "MarketingNotificationService", nameof(StudentRegisteredEvent), correlationId, nameof(Consume), context.Message.StudentId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ServiceName={ServiceName} EventType={EventType} CorrelationId={CorrelationId} ActionName={ActionName} Consumer failed", "MarketingNotificationService", nameof(StudentRegisteredEvent), correlationId, nameof(Consume));
            throw;
        }
    }
}

public class ApplicationStatusChangedEventConsumer : IConsumer<ApplicationStatusChangedEvent>
{
    private readonly LandingPageStatsStore _statsStore;
    private readonly StatsProcessingDedupService _dedup;
    private readonly RabbitMQSettings _rabbitMqSettings;
    private readonly ILogger<ApplicationStatusChangedEventConsumer> _logger;

    public ApplicationStatusChangedEventConsumer(
        LandingPageStatsStore statsStore,
        StatsProcessingDedupService dedup,
        RabbitMQSettings rabbitMqSettings,
        ILogger<ApplicationStatusChangedEventConsumer> logger)
    {
        _statsStore = statsStore;
        _dedup = dedup;
        _rabbitMqSettings = rabbitMqSettings;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<ApplicationStatusChangedEvent> context)
    {
        var correlationId = context.CorrelationId?.ToString()
            ?? context.Headers.Get<string>("X-Correlation-Id")
            ?? "n/a";
        try
        {
            var message = context.Message;
            if (!IsHiredStatus(message.NewStatus))
            {
                return;
            }

            var key = $"{message.StudentId}:{message.NewStatus}:{message.ChangedAtUtc:O}";
            if (!await _dedup.TryClaimAsync("application-status-changed", key, context.CancellationToken))
            {
                _logger.LogInformation("ServiceName={ServiceName} EventType={EventType} CorrelationId={CorrelationId} ActionName={ActionName} Duplicate ignored IdempotencyKey={IdempotencyKey}", "MarketingNotificationService", nameof(ApplicationStatusChangedEvent), correlationId, nameof(Consume), key);
                return;
            }

            await _statsStore.RegisterHiredStudentAsync(
                message.StudentId,
                message.ChangedAtUtc,
                context.CancellationToken);

            _logger.LogInformation("ServiceName={ServiceName} EventType={EventType} CorrelationId={CorrelationId} ActionName={ActionName} Processed hired status for StudentId={StudentId}", "MarketingNotificationService", nameof(ApplicationStatusChangedEvent), correlationId, nameof(Consume), message.StudentId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ServiceName={ServiceName} EventType={EventType} CorrelationId={CorrelationId} ActionName={ActionName} Consumer failed", "MarketingNotificationService", nameof(ApplicationStatusChangedEvent), correlationId, nameof(Consume));
            throw;
        }
    }

    private bool IsHiredStatus(string status)
    {
        return _rabbitMqSettings.HiredStatuses.Any(x =>
            string.Equals(x, status, StringComparison.OrdinalIgnoreCase));
    }
}
