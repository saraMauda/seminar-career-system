namespace Microservices.Contracts.Events;

public sealed record JobCreatedEvent(
    int JobId,
    DateTime CreatedAtUtc);
