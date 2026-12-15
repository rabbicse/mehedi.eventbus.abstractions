using Mehedi.EventBus.Examples.WebApi.Kyc;
using Mehedi.EventBus.Examples.WebApi.Notifications;
using Mehedi.EventBus.Examples.WebApi.Ordering;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<KnownCustomers>();

// Swap AddInMemoryEventBus for a real transport (for example Mehedi.EventBus.Kafka); the handlers stay the same.
builder.Services.AddInMemoryEventBus()
    .AddHandler<Mehedi.EventBus.Examples.WebApi.Ordering.CustomerCreatedEvent, CustomerCreatedHandler>()
    .AddHandler<Mehedi.EventBus.Examples.WebApi.Kyc.CustomerCreatedEvent, WelcomeEmailHandler>();

var app = builder.Build();

app.MapKyc();
app.MapOrdering();

await app.RunAsync();
