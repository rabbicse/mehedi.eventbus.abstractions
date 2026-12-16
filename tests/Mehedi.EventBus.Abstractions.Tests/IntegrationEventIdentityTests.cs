namespace Mehedi.EventBus.Abstractions.Tests;

public class IntegrationEventIdentityTests
{
    [Fact]
    public void The_event_id_is_a_time_ordered_uuid_v7()
    {
        // xxxxxxxx-xxxx-7xxx-[89ab]xxx-xxxxxxxxxxxx (RFC 9562): version 7, variant 10.
        var id = new OrderPlaced(Guid.NewGuid(), 10m).EventId.ToString("D");

        id[14].Should().Be('7');
        id[19].Should().BeOneOf('8', '9', 'a', 'b');
    }

    [Fact]
    public void The_event_id_encodes_the_occurrence_time()
    {
        var @event = new OrderPlaced(Guid.NewGuid(), 1m);

        // The first 48 bits are the Unix time in milliseconds.
        var unixMs = Convert.ToInt64(@event.EventId.ToString("N")[..12], 16);

        unixMs.Should().Be(new DateTimeOffset(@event.OccurredOnUtc).ToUnixTimeMilliseconds());
    }

    [Fact]
    public void Event_ids_are_unique()
    {
        var ids = Enumerable.Range(0, 10_000).Select(_ => new OrderPlaced(Guid.NewGuid(), 1m).EventId).ToHashSet();

        ids.Should().HaveCount(10_000);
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
