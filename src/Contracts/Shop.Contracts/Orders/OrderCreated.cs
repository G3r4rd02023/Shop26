namespace Shop.Contracts.Orders;

public sealed record OrderCreated(
    Guid OrderId,
    string Number,
    decimal Total,
    DateTime OccurredAtUtc);
