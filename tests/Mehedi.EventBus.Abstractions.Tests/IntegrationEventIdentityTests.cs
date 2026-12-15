using System.Text.Json;

namespace Mehedi.EventBus.Abstractions.Tests;

public class IntegrationEventIdentityTests
{
    private sealed record OrderPlaced(Guid OrderId, decimal Total) : IntegrationEvent;

    [Fact]
    public void The_event_id_is_nonempty()
    {
        Assert.NotEqual(Guid.Empty, new OrderPlaced(Guid.NewGuid(), 10m).EventId);
    }

    [Fact]
    public void Occurred_on_is_utc_and_close_to_the_current_time()
    {
        var before = DateTime.UtcNow.AddMilliseconds(-1);
        var @event = new OrderPlaced(Guid.NewGuid(), 1m);

        Assert.Equal(DateTimeKind.Utc, @event.OccurredOnUtc.Kind);
        Assert.InRange(@event.OccurredOnUtc, before, DateTime.UtcNow.AddMilliseconds(1));
    }

    [Fact]
    public void Event_id_and_occurred_on_survive_a_json_round_trip()
    {
        var original = new OrderPlaced(Guid.NewGuid(), 42.5m);

        var copy = JsonSerializer.Deserialize<OrderPlaced>(JsonSerializer.Serialize(original));

        Assert.Equal(original, copy);
    }

    [Fact]
    public void A_with_expression_keeps_the_event_identity()
    {
        var original = new OrderPlaced(Guid.NewGuid(), 1m);

        var changed = original with { Total = 2m };

        Assert.Equal(original.EventId, changed.EventId);
        Assert.Equal(original.OccurredOnUtc, changed.OccurredOnUtc);
    }
}
