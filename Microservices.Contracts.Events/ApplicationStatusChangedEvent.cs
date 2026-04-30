namespace Microservices.Contracts.Events;

public sealed record ApplicationStatusChangedEvent(
    string StudentId,
    string NewStatus,
    DateTime ChangedAtUtc);
