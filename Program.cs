using BurgerKing.LoyaltyEventProcessor.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureServices(services =>
    {
        services.AddSingleton<ValidationService>();
        services.AddSingleton<DeduplicationService>();
        services.AddSingleton<EventTypeMappingService>();
        services.AddSingleton<ServiceBusEventPublisher>();
        services.AddSingleton<CustomerProfileService>();
        services.AddSingleton<LoyaltyEventProcessorService>();
        services.AddSingleton<FailedEventService>();
    })
    .Build();

host.Run();

