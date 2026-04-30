namespace Microservices.Contracts.Legacy;

/// <summary>Legacy integration shape retained for transitional HTTP or tooling.</summary>
public record UserRegistered(int UserId, string Email, string Password, string Role);
