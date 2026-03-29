using System.Net;
using System.Text.Json;
using BurgerKing.LoyaltyEventProcessor.Models;
using BurgerKing.LoyaltyEventProcessor.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace BurgerKing.LoyaltyEventProcessor.Functions;

public class ReceiveLoyaltyEventFunction
{
    private readonly ValidationService _validationService;
    private readonly DeduplicationService _deduplicationService;
    private readonly EventTypeMappingService _eventTypeMappingService;
    private readonly ServiceBusEventPublisher _publisher;
    private readonly ILogger<ReceiveLoyaltyEventFunction> _logger;

    public ReceiveLoyaltyEventFunction(
        ValidationService validationService,
        DeduplicationService deduplicationService,
        EventTypeMappingService eventTypeMappingService,
        ServiceBusEventPublisher publisher,
        ILogger<ReceiveLoyaltyEventFunction> logger)
    {
        _validationService = validationService;
        _deduplicationService = deduplicationService;
        _eventTypeMappingService = eventTypeMappingService;
        _publisher = publisher;
        _logger = logger;
    }

    [Function("ReceiveLoyaltyEvent")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "loyalty-events")] HttpRequestData req)
    {
        _logger.LogInformation("Received loyalty event request.");

        var body = await new StreamReader(req.Body).ReadToEndAsync();
        LoyaltyEvent? loyaltyEvent;

        try
        {
            loyaltyEvent = JsonSerializer.Deserialize<LoyaltyEvent>(body, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch (JsonException)
        {
            var badJsonResponse = req.CreateResponse(HttpStatusCode.BadRequest);
            await badJsonResponse.WriteStringAsync("Invalid JSON payload.");
            return badJsonResponse;
        }

        if (!_validationService.TryValidate(loyaltyEvent, out var error))
        {
            _logger.LogWarning("Validation failed: {Error}", error);

            var badRequestResponse = req.CreateResponse(HttpStatusCode.BadRequest);
            await badRequestResponse.WriteStringAsync(error);
            return badRequestResponse;
        }

        if (await _deduplicationService.ExistsAsync(loyaltyEvent!.EventId))
        {
            _logger.LogInformation("Duplicate event detected: {EventId}", loyaltyEvent.EventId);

            var duplicateResponse = req.CreateResponse(HttpStatusCode.OK);
            await duplicateResponse.WriteStringAsync($"Duplicate event ignored: {loyaltyEvent.EventId}");
            return duplicateResponse;
        }

        await _deduplicationService.SaveAsync(loyaltyEvent);
        var category = await _eventTypeMappingService.GetCategoryAsync(loyaltyEvent.EventType);
        _logger.LogInformation("Resolved category {category} for eventType {eventType}", category, loyaltyEvent.EventType);
        await _publisher.PublishAsync(loyaltyEvent, category);

        _logger.LogInformation("Event published successfully: {EventId}", loyaltyEvent.EventId);

        var okResponse = req.CreateResponse(HttpStatusCode.OK);
        await okResponse.WriteStringAsync("Event accepted.");
        return okResponse;
    }
}

