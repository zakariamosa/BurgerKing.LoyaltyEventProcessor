using System.Text.Json;
using Azure.Messaging.ServiceBus;
using BurgerKing.LoyaltyEventProcessor.Models;
using Microsoft.Extensions.Configuration;

namespace BurgerKing.LoyaltyEventProcessor.Services;

public class ServiceBusEventPublisher
{
    private readonly ServiceBusClient _client;
    private readonly IConfiguration _configuration;
    private readonly EventTypeMappingService _eventTypeMappingService;

    public ServiceBusEventPublisher(IConfiguration configuration, EventTypeMappingService eventTypeMappingService)
    {
        _configuration = configuration;
        _eventTypeMappingService = eventTypeMappingService;
        _client = new ServiceBusClient(_configuration["ServiceBusConnection"]);
    }

    public async Task PublishAsync(LoyaltyEvent loyaltyEvent, string? category = null)
    {
        var sender = _client.CreateSender("loyalty-events-topic");

        var json = JsonSerializer.Serialize(loyaltyEvent);
        category ??= await _eventTypeMappingService.GetCategoryAsync(loyaltyEvent.EventType);

        var message = new ServiceBusMessage(json);
        message.ApplicationProperties["country"] = loyaltyEvent.Country.ToUpperInvariant();
        message.ApplicationProperties["messageCategory"] = category;

        await sender.SendMessageAsync(message);
    }
}

