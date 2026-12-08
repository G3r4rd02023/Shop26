using System.Data.Common;

namespace Shop.Contracts.Orders;

public sealed record OrderAddressData(
    string Name,
    string AddressLine1,
    string? AddressLine2,
    string City,
    string PostalCode,
    string Country,
    string Phone,
    string? Email = null);

public sealed record OrderLineData(
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity);

public sealed record CreateOrderData(
    string CartToken,
    string? UserId,
    OrderAddressData ShippingAddress,
    IReadOnlyList<OrderLineData> Lines);

public sealed record OrderLineDetails(
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal Total);

public sealed record OrderDetails(
    Guid Id,
    string Number,
    string Status,
    OrderAddressData ShippingAddress,
    IReadOnlyList<OrderLineDetails> Lines,
    decimal Total,
    DateTime CreatedAtUtc,
    string? PaypalOrderId,
    decimal? ExchangeRateHnlPerUsd,
    decimal? PaypalAmountUsd,
    string? PaymentReference);

public interface IOrderWriter
{
    Task<OrderDetails> CreateAsync(
        DbConnection connection,
        DbTransaction transaction,
        CreateOrderData order,
        CancellationToken cancellationToken = default);
}

public interface IOrderReader
{
    Task<OrderDetails?> GetByNumberAsync(
        string number,
        string cartToken,
        CancellationToken cancellationToken = default);

}

public interface IOrderHistoryReader
{
    Task<IReadOnlyList<OrderDetails>> GetByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<OrderDetails?> GetByUserIdAndNumberAsync(
        string userId,
        string number,
        CancellationToken cancellationToken = default);
}

public interface IOrderPaymentStore
{
    Task<bool> RegisterPayPalOrderAsync(
        string number,
        string cartToken,
        string paypalOrderId,
        decimal exchangeRateHnlPerUsd,
        decimal amountUsd,
        CancellationToken cancellationToken = default);

    Task<bool> MarkPaidAsync(
        string number,
        string cartToken,
        string paypalOrderId,
        string captureId,
        decimal amountUsd,
        string currency,
        CancellationToken cancellationToken = default);
}

public interface IUserOrderPaymentStore
{
    Task<bool> RegisterPayPalOrderForUserAsync(
        string userId,
        string number,
        string paypalOrderId,
        decimal exchangeRateHnlPerUsd,
        decimal amountUsd,
        CancellationToken cancellationToken = default);

    Task<bool> MarkPaidForUserAsync(
        string userId,
        string number,
        string paypalOrderId,
        string captureId,
        decimal amountUsd,
        string currency,
        CancellationToken cancellationToken = default);
}
