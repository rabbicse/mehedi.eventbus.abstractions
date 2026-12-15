namespace Mehedi.EventBus;

/// <summary>A transport failed to send or receive a message.</summary>
public class EventBusException : Exception
{
    public EventBusException()
    {
    }

    public EventBusException(string message) : base(message)
    {
    }

    public EventBusException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
