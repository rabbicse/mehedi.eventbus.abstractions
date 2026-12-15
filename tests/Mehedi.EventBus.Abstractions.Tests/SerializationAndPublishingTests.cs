using System.Diagnostics;
using System.Text;
using Mehedi.EventBus.Diagnostics;

namespace Mehedi.EventBus.Abstractions.Tests;

public class SerializationAndPublishingTests
{
    private static readonly OrderPlaced Event = new(Guid.NewGuid(), 12.5m)
    {
        EventId = Guid.NewGuid(),
        OccurredOnUtc = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
    };

    [Fact]
    public void Events_are_camel_case_json_including_the_id_and_time()
    {
        var json = Encoding.UTF8.GetString(new JsonEventSerializer().Serialize(Event, typeof(OrderPlaced)));

        json.Should().Contain("\"orderId\"").And.Contain("\"eventId\"").And.Contain("\"occurredOnUtc\"");
    }

    [Fact]
    public void An_event_survives_a_round_trip()
    {
        var serializer = new JsonEventSerializer();

        serializer.Deserialize(serializer.Serialize(Event, typeof(OrderPlaced)), typeof(OrderPlaced)).Should().Be(Event);
    }

    [Fact]
    public void A_message_carries_the_name_id_time_key_and_topic()
    {
        var factory = new EventMessageFactory(new EventTypeRegistry().Add<OrderPlaced>(), new JsonEventSerializer());

        var message = factory.Create("orders", Event.OrderId.ToString(), Event, activity: null);

        message.Topic.Should().Be("orders");
        message.Key.Should().Be(Event.OrderId.ToString());
        message.EventName.Should().Be("tests.order-placed.v1");
        message.EventId.Should().Be(Event.EventId);
        message.OccurredOnUtc.Should().Be(Event.OccurredOnUtc);
        message.Headers.Should().BeEmpty();
    }

    [Fact]
    public void A_message_carries_the_current_trace_context()
    {
        using var activity = new Activity("test").SetIdFormat(ActivityIdFormat.W3C).Start();
        activity.TraceStateString = "vendor=1";
        var factory = new EventMessageFactory(new EventTypeRegistry().Add<OrderPlaced>(), new JsonEventSerializer());

        var message = factory.Create("orders", "k", Event, activity);

        message.Headers[EventHeaders.TraceParent].Should().Be(activity.Id);
        message.Headers[EventHeaders.TraceState].Should().Be("vendor=1");
    }

    [Fact]
    public void A_trace_context_written_to_headers_can_be_read_back()
    {
        using var activity = new Activity("test").SetIdFormat(ActivityIdFormat.W3C).Start();

        TraceContext.TryGetParent(TraceContext.ToHeaders(activity), out var parent).Should().BeTrue();

        parent.TraceId.Should().Be(activity.TraceId);
        parent.SpanId.Should().Be(activity.SpanId);
        parent.IsRemote.Should().BeTrue();
    }

    [Fact]
    public void Headers_without_a_trace_context_give_no_parent() =>
        TraceContext.TryGetParent(new Dictionary<string, string>(), out _).Should().BeFalse();

    [Fact]
    public async Task The_publisher_sends_the_message_to_the_producer()
    {
        var producer = new RecordingProducer();
        var publisher = new EventPublisher(producer, new EventMessageFactory(new EventTypeRegistry().Add<OrderPlaced>(), new JsonEventSerializer()));

        await publisher.PublishAsync("orders", "key-1", Event, TestContext.Current.CancellationToken);

        producer.Sent.Should().ContainSingle().Which.EventName.Should().Be("tests.order-placed.v1");
    }

    private sealed class RecordingProducer : IEventProducer
    {
        public List<OutgoingMessage> Sent { get; } = [];

        public Task PublishAsync(OutgoingMessage message, CancellationToken cancellationToken = default)
        {
            Sent.Add(message);
            return Task.CompletedTask;
        }
    }
}
