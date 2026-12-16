using Mehedi.EventBus.Examples.WebApi.Kyc;

namespace Mehedi.EventBus.Examples.WebApi.Notifications;

/// <summary>A second, independent consumer of the same event.</summary>
public sealed partial class WelcomeEmailHandler(ILogger<WelcomeEmailHandler> logger) : IIntegrationEventHandler<CustomerCreatedEvent>
{
    public Task HandleAsync(CustomerCreatedEvent @event, ConsumeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(context);

        LogWelcomeEmail(@event.Email, context.EventName, context.EventId);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Sending a welcome email to {Email} for {EventName} {EventId}.")]
    private partial void LogWelcomeEmail(string email, string eventName, Guid eventId);
}
