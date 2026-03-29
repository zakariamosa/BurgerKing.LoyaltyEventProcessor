namespace BurgerKing.LoyaltyEventProcessor.Models;

public class LoyaltyEvent
{
    public string EventId { get; set; } = default!;
    public string CustomerId { get; set; } = default!;
    public string Email { get; set; } = default!;
    public string Country { get; set; } = default!;
    public string EventType { get; set; } = default!;
    public int? Points { get; set; }
    public DateTime Timestamp { get; set; }
}

