namespace Mehedi.EventBus.Examples.WebApi.Notifications;

/// <summary>A second, independent consumer of the same event. This one uses the producer's contract type.</summary>
public sealed partial class WelcomeEmailHandler(ILogger<WelcomeEmailHandler> logger)
    : IIntegrationEventHandler<Kyc.CustomerCreatedEvent>
{
    public Task HandleAsync(Kyc.CustomerCreatedEvent @event, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(@event);

        LogWelcomeEmail(@event.Email, @event.EventName, @event.Id);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Sending a welcome email to {Email} for {EventName} {EventId}.")]
    private partial void LogWelcomeEmail(string email, string eventName, Guid eventId);
}
