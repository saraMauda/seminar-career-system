namespace Microservices.Contracts.Events;

/// <summary>
/// Published when student profile fields relevant to downstream read models change.
/// </summary>
public sealed record StudentProfileSnapshotEvent(
    Guid StudentId,
    string Name,
    string Email,
    string Phone,
    string Address,
    DateTime UpdatedAtUtc);
