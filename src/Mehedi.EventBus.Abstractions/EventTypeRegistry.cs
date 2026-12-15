using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace Mehedi.EventBus;

/// <summary>
/// Maps event wire names to CLR types and back. Only registered types are ever deserialized, so a message cannot make
/// a consumer create an arbitrary type, and an event a service does not know is simply skipped.
/// </summary>
public sealed class EventTypeRegistry
{
    private readonly Dictionary<string, Type> _typesByName = new(StringComparer.Ordinal);
    private readonly Dictionary<Type, string> _namesByType = [];

    /// <summary>The registered wire names.</summary>
    public IReadOnlyCollection<string> Names => _typesByName.Keys;

    /// <summary>Registers <typeparamref name="TEvent"/> under its <see cref="EventNameAttribute"/> name, or <paramref name="name"/>.</summary>
    public EventTypeRegistry Add<TEvent>(string? name = null) where TEvent : IntegrationEvent => Add(typeof(TEvent), name);

    /// <summary>Registers <paramref name="eventType"/> under its <see cref="EventNameAttribute"/> name, or <paramref name="name"/>.</summary>
    /// <exception cref="ArgumentException">The type is not a concrete integration event, or it has no name.</exception>
    /// <exception cref="InvalidOperationException">The name or the type is already registered differently.</exception>
    public EventTypeRegistry Add(Type eventType, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(eventType);
        if (!typeof(IntegrationEvent).IsAssignableFrom(eventType) || eventType.IsAbstract || eventType.IsGenericTypeDefinition)
        {
            throw new ArgumentException($"{eventType} is not a concrete {nameof(IntegrationEvent)}.", nameof(eventType));
        }

        name ??= eventType.GetCustomAttribute<EventNameAttribute>()?.Name
                 ?? throw new ArgumentException(
                     $"{eventType} has no wire name. Add [EventName(\"service.event-name.v1\")] or pass a name.",
                     nameof(eventType));

        if (_typesByName.TryGetValue(name, out var existingType))
        {
            return existingType == eventType
                ? this
                : throw new InvalidOperationException($"The event name '{name}' is already used by {existingType}.");
        }

        if (_namesByType.TryGetValue(eventType, out var existingName))
        {
            throw new InvalidOperationException($"{eventType} is already registered as '{existingName}'.");
        }

        _typesByName.Add(name, eventType);
        _namesByType.Add(eventType, name);
        return this;
    }

    /// <summary>The wire name of <paramref name="eventType"/>.</summary>
    /// <exception cref="InvalidOperationException">The type is not registered.</exception>
    public string GetName(Type eventType) =>
        _namesByType.TryGetValue(eventType, out var name)
            ? name
            : throw new InvalidOperationException(
                $"{eventType} is not a registered integration event. Register it with AddEvent<{eventType.Name}>().");

    /// <summary>Finds the type registered under <paramref name="name"/>.</summary>
    public bool TryGetType(string name, [NotNullWhen(true)] out Type? eventType) =>
        _typesByName.TryGetValue(name, out eventType);
}
