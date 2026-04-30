using MassTransit;
using Microservices.Contracts.Events;
using Microsoft.Extensions.Logging;
using student_profile.DTOs;

namespace student_profile.BLL.Services;

internal static class StudentProfileSnapshotPublishing
{
    public static async Task TryPublishAsync(
        IPublishEndpoint publishEndpoint,
        ILogger logger,
        StudentProfileDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            await publishEndpoint.Publish(
                new StudentProfileSnapshotEvent(
                    dto.UserId,
                    dto.Name ?? string.Empty,
                    dto.Email ?? string.Empty,
                    dto.Phone ?? string.Empty,
                    dto.Address ?? string.Empty,
                    DateTime.UtcNow),
                cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to publish StudentProfileSnapshotEvent for UserId={UserId}", dto.UserId);
        }
    }

    public static async Task TryPublishAsync(
        IPublishEndpoint publishEndpoint,
        ILogger logger,
        PersonalDetailsDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            await publishEndpoint.Publish(
                new StudentProfileSnapshotEvent(
                    dto.UserId,
                    dto.Name ?? string.Empty,
                    dto.Email ?? string.Empty,
                    dto.Phone ?? string.Empty,
                    dto.Address ?? string.Empty,
                    DateTime.UtcNow),
                cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to publish StudentProfileSnapshotEvent for UserId={UserId}", dto.UserId);
        }
    }
}
