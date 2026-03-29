using System.Text.Json;
using Azure.Messaging.ServiceBus;
using BurgerKing.LoyaltyEventProcessor.Models;
using BurgerKing.LoyaltyEventProcessor.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace BurgerKing.LoyaltyEventProcessor.Functions;

public class ProcessLoyaltyEventFunction
{
    private readonly LoyaltyEventProcessorService _processorService;
    private readonly FailedEventService _failedEventService;
    private readonly ILogger<ProcessLoyaltyEventFunction> _logger;

    public ProcessLoyaltyEventFunction(
        LoyaltyEventProcessorService processorService,
        FailedEventService failedEventService,
        ILogger<ProcessLoyaltyEventFunction> logger)
    {
        _processorService = processorService;
        _failedEventService = failedEventService;
        _logger = logger;
    }

    [Function("ProcessSeLoyaltyEvent")]
    public async Task ProcessSeLoyaltyEventAsync(
        [ServiceBusTrigger("loyalty-events-topic", "se-events", Connection = "ServiceBusConnection")]
        ServiceBusReceivedMessage message)
    {
        await ProcessMessageAsync("SE", message);
    }

    [Function("ProcessNoLoyaltyEvent")]
    public async Task ProcessNoLoyaltyEventAsync(
        [ServiceBusTrigger("loyalty-events-topic", "no-events", Connection = "ServiceBusConnection")]
        ServiceBusReceivedMessage message)
    {
        await ProcessMessageAsync("NO", message);
    }

    [Function("ProcessDkLoyaltyEvent")]
    public async Task ProcessDkLoyaltyEventAsync(
        [ServiceBusTrigger("loyalty-events-topic", "dk-events", Connection = "ServiceBusConnection")]
        ServiceBusReceivedMessage message)
    {
        await ProcessMessageAsync("DK", message);
    }

    private async Task ProcessMessageAsync(string countryCode, ServiceBusReceivedMessage message)
    {
        var payload = message.Body.ToString();
        string eventId = Guid.NewGuid().ToString();

        try
        {
            _logger.LogInformation("Processing message from {CountryCode} subscription: {Message}", countryCode, payload);

            var loyaltyEvent = JsonSerializer.Deserialize<LoyaltyEvent>(payload, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) ?? throw new InvalidOperationException("Message payload could not be deserialized to LoyaltyEvent.");

            eventId = loyaltyEvent.EventId;

            var category = "CustomerEvent";
            if (message.ApplicationProperties.TryGetValue("messageCategory", out var categoryValue)
                && categoryValue is string categoryString
                && !string.IsNullOrWhiteSpace(categoryString))
            {
                category = categoryString;
            }

            await _processorService.HandleAsync(loyaltyEvent, category);

            _logger.LogInformation("Message processed successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Processing failed.");
            _logger.LogInformation("Persisting failed message for eventId {EventId}.", eventId);

            await _failedEventService.SaveAsync(
                eventId: eventId,
                payload: payload,
                errorMessage: ex.Message);

            _logger.LogInformation("Rethrowing exception for eventId {EventId} to preserve retry/runtime behavior.", eventId);

            throw;
        }
    }
}

