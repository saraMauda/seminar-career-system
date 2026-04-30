using System.ComponentModel.DataAnnotations;

namespace MarketingNotificationService.Data.Entities;

/// <summary>Prevents duplicate side-effects when the same domain event is redelivered.</summary>
public class StatsProcessingDedup
{
    [MaxLength(64)]
    public string EventKind { get; set; } = string.Empty;

    [MaxLength(128)]
    public string EntityKey { get; set; } = string.Empty;

    public DateTime FirstProcessedAtUtc { get; set; }
}
