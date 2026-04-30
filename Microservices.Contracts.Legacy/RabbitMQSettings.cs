namespace Microservices.Contracts.Legacy;

public record RabbitMQSettings
{
    public string Host { get; init; } = "localhost";

    /// <summary>Statuses that count as hired for landing-page placement stats.</summary>
    public string[] HiredStatuses { get; init; } = ["Hired"];
}
