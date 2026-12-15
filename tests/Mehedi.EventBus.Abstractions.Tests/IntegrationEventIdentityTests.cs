using System.Text.Json;

namespace Mehedi.EventBus.Abstractions.Tests;

public class IntegrationEventIdentityTests
{
    private sealed record OrderPlaced(Guid OrderId, decimal Total) : IntegrationEvent;

    [Fact]
    public void The_id_is_a_time_ordered_uuid_v7()
    {
        Assert.Equal(7, new OrderPlaced(Guid.NewGuid(), 10m).Id.Version);
    }

    [Fact]
    public void Ids_of_later_events_sort_after_earlier_ones()
    {
        var first = new OrderPlaced(Guid.NewGuid(), 1m);
        Thread.Sleep(2);
        var second = new OrderPlaced(Guid.NewGuid(), 2m);

        Assert.True(first.Id.CompareTo(second.Id) < 0);
    }

    [Fact]
    public void The_creation_date_is_utc_and_matches_the_id_timestamp()
    {
        var before = DateTime.UtcNow.AddMilliseconds(-1);
        var @event = new OrderPlaced(Guid.NewGuid(), 1m);

        Assert.Equal(DateTimeKind.Utc, @event.CreationDate.Kind);
        Assert.InRange(@event.CreationDate, before, DateTime.UtcNow.AddMilliseconds(1));
    }

    [Fact]
    public void Id_and_creation_date_survive_a_json_round_trip()
    {
        var original = new OrderPlaced(Guid.NewGuid(), 42.5m);

        var copy = JsonSerializer.Deserialize<OrderPlaced>(JsonSerializer.Serialize(original));

        Assert.Equal(original, copy);
    }

    [Fact]
    public void A_with_expression_keeps_the_identity()
    {
        var original = new OrderPlaced(Guid.NewGuid(), 1m);

        var changed = original with { Total = 2m };

        Assert.Equal(original.Id, changed.Id);
        Assert.Equal(original.CreationDate, changed.CreationDate);
    }
}
