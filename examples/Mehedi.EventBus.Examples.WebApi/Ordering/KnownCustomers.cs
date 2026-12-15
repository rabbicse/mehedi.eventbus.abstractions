using System.Collections.Concurrent;

namespace Mehedi.EventBus.Examples.WebApi.Ordering;

/// <summary>The ordering service's local read model of customers, built from events.</summary>
public sealed class KnownCustomers
{
    private readonly ConcurrentDictionary<Guid, KnownCustomer> _customers = new();

    public sealed record KnownCustomer(Guid CustomerId, string DisplayName, DateTime KnownSince);

    /// <summary>An upsert, so a redelivered event changes nothing.</summary>
    public void Upsert(KnownCustomer customer) => _customers[customer.CustomerId] = customer;

    public KnownCustomer? Find(Guid customerId) => _customers.GetValueOrDefault(customerId);

    public IReadOnlyCollection<KnownCustomer> All() => [.. _customers.Values.OrderBy(c => c.KnownSince)];
}
