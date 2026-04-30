namespace Microservices.Contracts.Events;

public sealed record ApplicationSubmittedEvent(
    int ApplicationId,
    int JobId,
    Guid StudentId,
    DateTime SubmittedAtUtc);
