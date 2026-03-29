using Azure;
using Azure.Data.Tables;
using BurgerKing.LoyaltyEventProcessor.Models;
using Microsoft.Extensions.Configuration;

namespace BurgerKing.LoyaltyEventProcessor.Services;

public class DeduplicationService
{
    private readonly TableClient _tableClient;

    public DeduplicationService(IConfiguration configuration)
    {
        var connectionString = configuration["StorageConnection"];
        _tableClient = new TableClient(connectionString, "ProcessedEvents");
        _tableClient.CreateIfNotExists();
    }

    public async Task<bool> ExistsAsync(string eventId)
    {
        try
        {
            var result = await _tableClient.GetEntityAsync<ProcessedEventEntity>("events", eventId);
            return result.Value is not null;
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return false;
        }
    }

    public async Task SaveAsync(LoyaltyEvent loyaltyEvent)
    {
        var entity = new ProcessedEventEntity
        {
            RowKey = loyaltyEvent.EventId,
            EventId = loyaltyEvent.EventId,
            Country = loyaltyEvent.Country,
            EventType = loyaltyEvent.EventType,
            ReceivedAtUtc = DateTime.UtcNow
        };

        await _tableClient.UpsertEntityAsync(entity);
    }
}

