using MassTransit;
using Microservices.Contracts.Events;
using student_profile.BLL.Interfaces;

namespace student_profile.BLL.Services;

public class Staff6EventPublisher : IStaff6EventPublisher
{
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ILogger<Staff6EventPublisher> _logger;

    public Staff6EventPublisher(IPublishEndpoint publishEndpoint, ILogger<Staff6EventPublisher> logger)
    {
        _publishEndpoint = publishEndpoint;
        _logger = logger;
    }

    public async Task PublishStudentAcceptedAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            await _publishEndpoint.Publish(
                new ApplicationStatusChangedEvent(
                    StudentId: userId.ToString(),
                    NewStatus: "Accepted",
                    ChangedAtUtc: DateTime.UtcNow),
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to publish ApplicationStatusChangedEvent for student.accepted UserId={UserId}", userId);
        }
    }
}
