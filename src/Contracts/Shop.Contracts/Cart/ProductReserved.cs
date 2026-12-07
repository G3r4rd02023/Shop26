namespace Shop.Contracts.Cart;

public sealed record ProductReserved(
    string CartToken,
    Guid ProductId,
    int Quantity,
    DateTime OccurredAtUtc);
