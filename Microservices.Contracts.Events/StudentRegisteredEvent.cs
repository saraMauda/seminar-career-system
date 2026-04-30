namespace Microservices.Contracts.Events;

public sealed record StudentRegisteredEvent(
    int StudentId,
    DateTime RegisteredAtUtc);
