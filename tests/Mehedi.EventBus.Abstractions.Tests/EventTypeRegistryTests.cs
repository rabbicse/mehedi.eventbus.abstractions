namespace Mehedi.EventBus.Abstractions.Tests;

public class EventTypeRegistryTests
{
    [Fact]
    public void An_event_is_registered_under_its_attribute_name()
    {
        var registry = new EventTypeRegistry().Add<OrderPlaced>();

        registry.GetName(typeof(OrderPlaced)).Should().Be("tests.order-placed.v1");
        registry.TryGetType("tests.order-placed.v1", out var type).Should().BeTrue();
        type.Should().Be<OrderPlaced>();
    }

    [Fact]
    public void An_explicit_name_wins_over_the_attribute() =>
        new EventTypeRegistry().Add<OrderPlaced>("custom.name.v2").GetName(typeof(OrderPlaced)).Should().Be("custom.name.v2");

    [Fact]
    public void Registering_the_same_event_twice_is_harmless() =>
        new EventTypeRegistry().Add<OrderPlaced>().Add<OrderPlaced>().Names.Should().ContainSingle();

    [Fact]
    public void An_event_without_a_name_is_rejected() =>
        FluentActions.Invoking(() => new EventTypeRegistry().Add<Unnamed>())
            .Should().Throw<ArgumentException>().WithMessage("*EventName*");

    [Fact]
    public void Two_events_cannot_share_a_name() =>
        FluentActions.Invoking(() => new EventTypeRegistry().Add<OrderPlaced>("same.v1").Add<OrderCancelled>("same.v1"))
            .Should().Throw<InvalidOperationException>();

    [Fact]
    public void A_type_that_is_not_an_integration_event_is_rejected() =>
        FluentActions.Invoking(() => new EventTypeRegistry().Add(typeof(string), "x.v1"))
            .Should().Throw<ArgumentException>();

    [Fact]
    public void An_unknown_name_is_not_found() =>
        new EventTypeRegistry().TryGetType("nope.v1", out _).Should().BeFalse();

    [Fact]
    public void Asking_the_name_of_an_unregistered_type_explains_how_to_register_it() =>
        FluentActions.Invoking(() => new EventTypeRegistry().GetName(typeof(OrderPlaced)))
            .Should().Throw<InvalidOperationException>().WithMessage("*AddEvent<OrderPlaced>*");
}
