namespace Mehedi.EventBus.Abstractions.Tests;

public class IntegrationEventIdentityTests
{
    [Fact]
    public void The_event_id_is_a_time_ordered_uuid_v7()
    {
        var text = new OrderPlaced(Guid.NewGuid(), 10m).EventId.ToString("D");

        text[14].Should().Be('7');                 // version
        text[19].Should().BeOneOf('8', '9', 'a', 'b'); // RFC 9562 variant
    }

    [Fact]
    public void The_event_id_carries_the_occurrence_time_in_milliseconds()
    {
        var @event = new OrderPlaced(Guid.NewGuid(), 10m);
        var hex = @event.EventId.ToString("N")[..12];

        var milliseconds = Convert.ToInt64(hex, 16);

        milliseconds.Should().Be(new DateTimeOffset(@event.OccurredOnUtc).ToUnixTimeMilliseconds());
    }

    [Fact]
    public void Ids_of_later_events_sort_after_earlier_ones()
    {
        var first = new OrderPlaced(Guid.NewGuid(), 1m);
        Thread.Sleep(2);
        var second = new OrderPlaced(Guid.NewGuid(), 2m);

        first.EventId.CompareTo(second.EventId).Should().BeNegative();
    }

    [Fact]
    public void The_occurrence_time_is_utc_and_current()
    {
        var before = DateTime.UtcNow.AddMilliseconds(-1);

        var @event = new OrderPlaced(Guid.NewGuid(), 1m);

        @event.OccurredOnUtc.Kind.Should().Be(DateTimeKind.Utc);
        @event.OccurredOnUtc.Should().BeOnOrAfter(before).And.BeOnOrBefore(DateTime.UtcNow.AddMilliseconds(1));
    }

    [Fact]
    public void Identity_survives_a_serializer_round_trip()
    {
        var serializer = new JsonEventSerializer();
        var original = new OrderPlaced(Guid.NewGuid(), 42.5m);

        var copy = serializer.Deserialize(serializer.Serialize(original, typeof(OrderPlaced)), typeof(OrderPlaced));

        copy.Should().Be(original);
    }

    [Fact]
    public void A_with_expression_keeps_the_identity()
    {
        var original = new OrderPlaced(Guid.NewGuid(), 1m);

        var changed = original with { Total = 2m };

        changed.EventId.Should().Be(original.EventId);
        changed.OccurredOnUtc.Should().Be(original.OccurredOnUtc);
    }
}
