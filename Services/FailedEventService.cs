using Azure.Data.Tables;
using BurgerKing.LoyaltyEventProcessor.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace BurgerKing.LoyaltyEventProcessor.Services;

public class FailedEventService
{
    private readonly TableClient _tableClient;
    private readonly ILogger<FailedEventService> _logger;

    public FailedEventService(IConfiguration configuration, ILogger<FailedEventService> logger)
    {
        _logger = logger;
        var connectionString = configuration["StorageConnection"];
        _tableClient = new TableClient(connectionString, "FailedEvents");
        _tableClient.CreateIfNotExists();
    }

    public async Task SaveAsync(string eventId, string payload, string errorMessage)
    {
        _logger.LogInformation("Saving failed event for eventId {EventId} into FailedEvents.", eventId);

        var entity = new FailedEventEntity
        {
            RowKey = Guid.NewGuid().ToString(),
            EventId = eventId,
            Payload = payload,
            ErrorMessage = errorMessage,
            FailedAtUtc = DateTime.UtcNow
        };

        await _tableClient.AddEntityAsync(entity);
        _logger.LogInformation("Failed event saved for eventId {EventId}.", eventId);
    }
}

