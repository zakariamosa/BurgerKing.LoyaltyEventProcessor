using Azure;
using Azure.Data.Tables;

namespace BurgerKing.LoyaltyEventProcessor.Models;

public class CustomerProfileEntity : ITableEntity
{
    public string PartitionKey { get; set; } = "customer";
    public string RowKey { get; set; } = default!;
    public DateTimeOffset? Timestamp { get; set; }
    public ETag ETag { get; set; }

    public string CustomerId { get; set; } = default!;
    public string Email { get; set; } = default!;
    public string Country { get; set; } = default!;
    public int? Points { get; set; }
    public DateTime LastUpdatedUtc { get; set; }
}
