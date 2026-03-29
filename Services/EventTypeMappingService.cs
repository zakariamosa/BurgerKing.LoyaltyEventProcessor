using Azure;
using Azure.Data.Tables;
using Microsoft.Extensions.Configuration;

namespace BurgerKing.LoyaltyEventProcessor.Services;

public class EventTypeMappingService
{
    private const string DefaultCategory = "CustomerEvent";
    private readonly TableClient _tableClient;

    public EventTypeMappingService(IConfiguration configuration)
    {
        var connectionString = configuration["StorageConnection"];
        _tableClient = new TableClient(connectionString, "EventTypeMappings");
        _tableClient.CreateIfNotExists();
    }

    public async Task<string> GetCategoryAsync(string eventType)
    {
        if (string.IsNullOrWhiteSpace(eventType))
        {
            return DefaultCategory;
        }

        try
        {
            var result = await _tableClient.GetEntityAsync<TableEntity>("mapping", eventType);
            var entity = result.Value;

            var isActive = entity.TryGetValue("IsActive", out var isActiveValue)
                && isActiveValue is bool active
                && active;

            if (!isActive)
            {
                return DefaultCategory;
            }

            if (entity.TryGetValue("MessageCategory", out var categoryValue)
                && categoryValue is string category
                && !string.IsNullOrWhiteSpace(category))
            {
                return category;
            }

            return DefaultCategory;
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return DefaultCategory;
        }
    }
}
