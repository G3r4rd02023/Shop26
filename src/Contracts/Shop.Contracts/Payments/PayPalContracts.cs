namespace Shop.Contracts.Payments;

public sealed record PaymentGatewayResult<T>(
    bool IsSuccess,
    T? Value,
    string? Error)
{
    public static PaymentGatewayResult<T> Success(T value) => new(true, value, null);
    public static PaymentGatewayResult<T> Failure(string error) => new(false, default, error);
}

public sealed record PayPalOrderCreated(string OrderId, string Status);

public sealed record PayPalCapture(
    string OrderId,
    string Status,
    string CaptureId,
    string Currency,
    decimal Amount);

public interface IPayPalGateway
{
    bool IsConfigured { get; }
    string ClientId { get; }

    Task<PaymentGatewayResult<PayPalOrderCreated>> CreateOrderAsync(
        decimal amount,
        string currency,
        string referenceId,
        CancellationToken cancellationToken = default);

    Task<PaymentGatewayResult<PayPalCapture>> CaptureOrderAsync(
        string orderId,
        CancellationToken cancellationToken = default);
}

public sealed record OrderPaid(
    Guid OrderId,
    string Number,
    string CaptureId,
    decimal AmountUsd,
    DateTime OccurredAtUtc,
    string CustomerName,
    string? Email,
    DateTime CreatedAtUtc,
    string Status,
    decimal TotalHnl,
    IReadOnlyList<OrderPaidLine> Lines,
    string ShippingAddress);

public sealed record OrderPaidLine(
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal Total);
