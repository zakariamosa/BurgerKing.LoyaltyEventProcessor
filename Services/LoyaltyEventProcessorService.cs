using BurgerKing.LoyaltyEventProcessor.Models;
using Microsoft.Extensions.Logging;

namespace BurgerKing.LoyaltyEventProcessor.Services;

public class LoyaltyEventProcessorService
{
    private readonly CustomerProfileService _customerProfileService;
    private readonly ILogger<LoyaltyEventProcessorService> _logger;

    public LoyaltyEventProcessorService(
        CustomerProfileService customerProfileService,
        ILogger<LoyaltyEventProcessorService> logger)
    {
        _customerProfileService = customerProfileService;
        _logger = logger;
    }

    public async Task HandleAsync(LoyaltyEvent loyaltyEvent, string category)
    {
        if (string.Equals(category, "ProfileUpdate", StringComparison.OrdinalIgnoreCase))
        {
            await HandleProfileUpdateAsync(loyaltyEvent);
            return;
        }

        await HandleCustomerEventAsync(loyaltyEvent);
    }

    private async Task HandleProfileUpdateAsync(LoyaltyEvent loyaltyEvent)
    {
        _logger.LogInformation("Handling profile update for customerId {CustomerId}", loyaltyEvent.CustomerId);
        await _customerProfileService.UpsertAsync(loyaltyEvent);
    }

    private async Task HandleCustomerEventAsync(LoyaltyEvent loyaltyEvent)
    {
        _logger.LogInformation("Entering customer event handler for customerId {CustomerId}", loyaltyEvent.CustomerId);

        if (loyaltyEvent.Points.HasValue && loyaltyEvent.Points.Value < 0)
        {
            _logger.LogWarning(
                "Negative points detected for eventId {EventId}, customerId {CustomerId}.",
                loyaltyEvent.EventId,
                loyaltyEvent.CustomerId);
            throw new InvalidOperationException("Negative points are not allowed.");
        }

        await Task.Delay(500);

        if (loyaltyEvent.Points.HasValue)
        {
            await _customerProfileService.UpsertAsync(loyaltyEvent);
        }
    }
}
