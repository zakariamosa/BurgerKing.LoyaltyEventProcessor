using Azure;
using Azure.Data.Tables;

namespace BurgerKing.LoyaltyEventProcessor.Models;

public class ProcessedEventEntity : ITableEntity
{
    public string PartitionKey { get; set; } = "events";
    public string RowKey { get; set; } = default!;
    public DateTimeOffset? Timestamp { get; set; }
    public ETag ETag { get; set; }

    public string EventId { get; set; } = default!;
    public string Country { get; set; } = default!;
    public string EventType { get; set; } = default!;
    public DateTime ReceivedAtUtc { get; set; }
}

