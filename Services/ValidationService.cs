using BurgerKing.LoyaltyEventProcessor.Models;

namespace BurgerKing.LoyaltyEventProcessor.Services;

public class ValidationService
{
    private static readonly HashSet<string> AllowedCountries = new(StringComparer.OrdinalIgnoreCase)
    {
        "SE", "NO", "DK"
    };

    public bool TryValidate(LoyaltyEvent? model, out string error)
    {
        if (model is null)
        {
            error = "Payload is missing or invalid.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(model.EventId))
        {
            error = "eventId is required.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(model.CustomerId))
        {
            error = "customerId is required.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(model.Email))
        {
            error = "email is required.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(model.Country) || !AllowedCountries.Contains(model.Country))
        {
            error = "country must be one of SE, NO, DK.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(model.EventType))
        {
            error = "eventType is required.";
            return false;
        }

        if (model.Timestamp == default)
        {
            error = "timestamp is required.";
            return false;
        }

        error = string.Empty;
        return true;
    }
}

