namespace Microservices.Contracts.Events;

public sealed record UserRegisteredEvent(
    int UserId,
    string Email,
    string Role,
    DateTime CreatedAtUtc);
