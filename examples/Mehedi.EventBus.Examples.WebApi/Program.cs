using Mehedi.EventBus;
using Mehedi.EventBus.Examples.WebApi.Diagnostics;
using Mehedi.EventBus.Examples.WebApi.Kyc;
using Mehedi.EventBus.Examples.WebApi.Notifications;
using Mehedi.EventBus.Examples.WebApi.Ordering;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<KnownCustomers>();

// Swap AddInMemory() for a broker transport (for example AddKafka() from Mehedi.EventBus.Kafka);
// events, handlers and filters stay the same.
builder.Services
    .AddEventBus(bus => bus
        .AddConsumeFilter<TimingFilter>()
        .AddHandler<CustomerCreatedEvent, CustomerCreatedHandler>()
        .AddHandler<CustomerCreatedEvent, WelcomeEmailHandler>())
    .AddInMemory();

var app = builder.Build();

app.MapKyc();
app.MapOrdering();

await app.RunAsync();
