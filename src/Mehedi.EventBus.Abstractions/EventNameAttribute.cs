namespace Mehedi.EventBus;

/// <summary>The stable wire name of an integration event, such as <c>kyc.customer-verified.v1</c>.</summary>
/// <remarks>Use a lowercase <c>service.event-name.vN</c> form and never change a published name: add a new version instead.</remarks>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class EventNameAttribute : Attribute
{
    public EventNameAttribute(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
    }

    public string Name { get; }
}
