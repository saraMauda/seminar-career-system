namespace Microservices.Contracts.Events;

public sealed record InterviewScheduledEvent(
    long InterviewId,
    long StudentId,
    DateTime ScheduledAtUtc);
