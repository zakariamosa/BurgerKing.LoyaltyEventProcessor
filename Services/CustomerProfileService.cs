using Azure;
using Azure.Data.Tables;
using BurgerKing.LoyaltyEventProcessor.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace BurgerKing.LoyaltyEventProcessor.Services;

public class CustomerProfileService
{
    private readonly TableClient _tableClient;
    private readonly ILogger<CustomerProfileService> _logger;

    public CustomerProfileService(IConfiguration configuration, ILogger<CustomerProfileService> logger)
    {
        _logger = logger;
        var connectionString = configuration["StorageConnection"];
        _tableClient = new TableClient(connectionString, "CustomerProfile");
        _tableClient.CreateIfNotExists();
    }

    public async Task UpsertAsync(LoyaltyEvent loyaltyEvent)
    {
        var entity = new CustomerProfileEntity
        {
            RowKey = loyaltyEvent.CustomerId,
            CustomerId = loyaltyEvent.CustomerId,
            Email = loyaltyEvent.Email,
            Country = loyaltyEvent.Country,
            Points = loyaltyEvent.Points,
            LastUpdatedUtc = DateTime.UtcNow
        };

        await _tableClient.UpsertEntityAsync(entity);
        _logger.LogInformation("Customer profile upserted for customerId {customerId}", loyaltyEvent.CustomerId);
    }

    public async Task<CustomerProfileEntity?> GetAsync(string customerId)
    {
        try
        {
            var result = await _tableClient.GetEntityAsync<CustomerProfileEntity>("customer", customerId);
            return result.Value;
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }
}
