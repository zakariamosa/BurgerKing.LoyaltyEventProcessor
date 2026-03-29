using Azure;
using Azure.Data.Tables;

namespace BurgerKing.LoyaltyEventProcessor.Models;

public class FailedEventEntity : ITableEntity
{
    public string PartitionKey { get; set; } = "failed";
    public string RowKey { get; set; } = default!;
    public DateTimeOffset? Timestamp { get; set; }
    public ETag ETag { get; set; }

    public string EventId { get; set; } = default!;
    public string Payload { get; set; } = default!;
    public string ErrorMessage { get; set; } = default!;
    public DateTime FailedAtUtc { get; set; }
}

