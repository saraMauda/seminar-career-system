namespace Microservices.Contracts.Legacy;

public record ServiceSettings
{
    public string ServiceName { get; init; } = string.Empty;
}
