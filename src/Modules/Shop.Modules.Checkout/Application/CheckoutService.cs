using Shop.BuildingBlocks.Events;
using Shop.BuildingBlocks.Results;
using Shop.Contracts.Cart;
using Shop.Contracts.Catalog;
using Shop.Contracts.Orders;
using Shop.Contracts.Payments;
using Shop.Contracts.Persistence;
using Microsoft.Extensions.Options;

namespace Shop.Modules.Checkout.Application;

public sealed class CheckoutService(
    ICartReader cartReader,
    ICartCheckoutAccess cartCheckoutAccess,
    IProductReader productReader,
    IProductWriter productWriter,
    IOrderWriter orderWriter,
    IOrderReader orderReader,
    IOrderPaymentStore orderPaymentStore,
    IPayPalGateway payPalGateway,
    IOptions<ExchangeRateOptions> exchangeRateOptions,
    ISharedDatabaseTransactionFactory transactionFactory,
    IIntegrationEventBus eventBus)
{
    public bool PayPalDisponible =>
        payPalGateway.IsConfigured &&
        exchangeRateOptions.Value.ExchangeRateHnlPerUsd > 0;

    public string PayPalClientId => payPalGateway.ClientId;

    public async Task<Result<CheckoutSummary>> IniciarAsync(
        string cartToken,
        CancellationToken cancellationToken = default)
    {
        var cart = await cartReader.GetAsync(cartToken, cancellationToken);
        if (cart.Lines.Count == 0)
        {
            return Result<CheckoutSummary>.Failure("Tu carrito está vacío.");
        }

        var lines = new List<CheckoutLineReview>();
        var warnings = new List<string>();
        foreach (var line in cart.Lines)
        {
            var product = await productReader.GetByIdAsync(line.ProductId, cancellationToken);
            string? warning = null;
            decimal? currentPrice = null;
            var stock = product?.Stock ?? 0;

            if (product is null || !product.IsActive)
            {
                warning = $"“{line.ProductName}” ya no está disponible.";
            }
            else
            {
                currentPrice = product.Price;
                if (product.Price != line.UnitPrice)
                {
                    warning = $"El precio de “{product.Name}” cambió de {line.UnitPrice:C} a {product.Price:C}.";
                }
                else if (product.Stock < line.Quantity)
                {
                    warning = $"Solo quedan {product.Stock} unidad(es) de “{product.Name}”; revisa la cantidad.";
                }
            }

            if (warning is not null)
            {
                warnings.Add(warning);
            }

            lines.Add(new CheckoutLineReview(
                line.Id,
                line.ProductId,
                product?.Name ?? line.ProductName,
                line.UnitPrice,
                currentPrice,
                line.Quantity,
                stock,
                warning));
        }

        var total = lines.Sum(line => line.LineTotal);
        return Result<CheckoutSummary>.Success(new CheckoutSummary(lines, total, warnings));
    }

    public async Task<Result<OrderDetails>> ConfirmarAsync(
        string cartToken,
        ShippingAddressForm address,
        string? userId = null,
        CancellationToken cancellationToken = default)
    {
        var revision = await IniciarAsync(cartToken, cancellationToken);
        if (revision.IsFailure)
        {
            return Result<OrderDetails>.Failure(revision.Error!);
        }

        if (!revision.Value!.CanConfirm)
        {
            return Result<OrderDetails>.Failure(
                "Hay cambios en los precios o en las existencias. Revisa el resumen antes de confirmar.");
        }

        await using var sharedTransaction = await transactionFactory.BeginAsync(cancellationToken);
        var cart = await cartCheckoutAccess.GetForUpdateAsync(
            sharedTransaction.Connection,
            sharedTransaction.Transaction,
            cartToken,
            cancellationToken);

        if (cart is null || cart.Lines.Count == 0)
        {
            return Result<OrderDetails>.Failure("Tu carrito está vacío o ha expirado.");
        }

        if (!SameCart(cart, revision.Value.Lines))
        {
            return Result<OrderDetails>.Failure(
                "El carrito cambió durante el checkout. Recarga la página y revisa el resumen.");
        }

        var orderLines = new List<OrderLineData>();
        foreach (var reviewedLine in revision.Value.Lines)
        {
            var currentProduct = await productReader.GetByIdAsync(
                reviewedLine.ProductId,
                cancellationToken);
            if (currentProduct is null ||
                !currentProduct.IsActive ||
                currentProduct.Price != reviewedLine.CurrentUnitPrice)
            {
                return Result<OrderDetails>.Failure(
                    $"El producto “{reviewedLine.ProductName}” cambió. Vuelve a revisar el checkout.");
            }

            var stockReduced = await productWriter.DecrementStockAsync(
                sharedTransaction.Connection,
                sharedTransaction.Transaction,
                currentProduct.Id,
                reviewedLine.Quantity,
                currentProduct.Price,
                cancellationToken);
            if (!stockReduced)
            {
                return Result<OrderDetails>.Failure(
                    $"No hay existencias suficientes de “{currentProduct.Name}” o su precio cambió. Revisa el checkout.");
            }

            orderLines.Add(new OrderLineData(
                currentProduct.Id,
                currentProduct.Name,
                currentProduct.Price,
                reviewedLine.Quantity));
        }

        var order = await orderWriter.CreateAsync(
            sharedTransaction.Connection,
            sharedTransaction.Transaction,
            new CreateOrderData(
                cartToken,
                userId,
                new OrderAddressData(
                    address.Name,
                    address.AddressLine1,
                    address.AddressLine2,
                    address.City,
                    address.PostalCode,
                    address.Country,
                    address.Phone,
                    address.Email),
                orderLines),
            cancellationToken);

        await cartCheckoutAccess.ClearAsync(
            sharedTransaction.Connection,
            sharedTransaction.Transaction,
            cartToken,
            cancellationToken);
        await sharedTransaction.CommitAsync(cancellationToken);

        await eventBus.PublishAsync(
            new OrderCreated(order.Id, order.Number, order.Total, DateTime.UtcNow),
            cancellationToken);

        return Result<OrderDetails>.Success(order);
    }

    public async Task<PaymentUiResult> CrearOrdenPaypalAsync(
        string numeroPedido,
        string cartToken,
        string? userId = null,
        CancellationToken cancellationToken = default)
    {
        var pedido = userId is null
            ? await orderReader.GetByNumberAsync(numeroPedido, cartToken, cancellationToken)
            : await ObtenerPedidoDeUsuarioAsync(userId, numeroPedido, cancellationToken);
        if (pedido is null)
        {
            return PaymentUiResult.Failure("No encontramos el pedido solicitado.");
        }

        if (pedido.Status != "PendienteDePago")
        {
            return PaymentUiResult.Failure("Este pedido ya no está pendiente de pago.");
        }

        if (!payPalGateway.IsConfigured)
        {
            return PaymentUiResult.Failure(
                "PayPal no está configurado. Añade las credenciales Sandbox a la configuración local.");
        }

        var exchangeRate = decimal.Round(
            pedido.ExchangeRateHnlPerUsd ?? exchangeRateOptions.Value.ExchangeRateHnlPerUsd,
            6,
            MidpointRounding.AwayFromZero);
        if (exchangeRate <= 0)
        {
            return PaymentUiResult.Failure(
                "No se configuró la tasa de conversión de lempiras a dólares.");
        }

        var amountUsd = pedido.PaypalAmountUsd
            ?? decimal.Round(pedido.Total / exchangeRate, 2, MidpointRounding.AwayFromZero);
        if (amountUsd <= 0)
        {
            return PaymentUiResult.Failure(
                "El total del pedido es demasiado pequeño para procesarse en dólares.");
        }

        // Si el cliente vuelve a intentar después de un rechazo, el mismo pedido
        // conserva la orden y el importe originales para no duplicar cobros.
        if (!string.IsNullOrWhiteSpace(pedido.PaypalOrderId))
        {
            return PaymentUiResult.OrderCreated(
                pedido.PaypalOrderId,
                amountUsd,
                exchangeRate);
        }

        var gatewayResult = await payPalGateway.CreateOrderAsync(
            amountUsd,
            "USD",
            pedido.Number,
            cancellationToken);
        if (!gatewayResult.IsSuccess || gatewayResult.Value is null)
        {
            return PaymentUiResult.Failure(
                gatewayResult.Error ?? "No se pudo iniciar el pago con PayPal.");
        }

        var registered = userId is null
            ? await orderPaymentStore.RegisterPayPalOrderAsync(
                pedido.Number, cartToken, gatewayResult.Value.OrderId,
                exchangeRate, amountUsd, cancellationToken)
            : await ObtenerPagoDeUsuarioStore().RegisterPayPalOrderForUserAsync(
                userId, pedido.Number, gatewayResult.Value.OrderId,
                exchangeRate, amountUsd, cancellationToken);
        if (!registered)
        {
            return PaymentUiResult.Failure(
                "No se pudo asociar la orden de PayPal con el pedido. Recarga e inténtalo nuevamente.");
        }

        return PaymentUiResult.OrderCreated(
            gatewayResult.Value.OrderId,
            amountUsd,
            exchangeRate);
    }

    public async Task<PaymentUiResult> CapturarPagoPaypalAsync(
        string numeroPedido,
        string cartToken,
        string paypalOrderIdAprobada,
        string? userId = null,
        CancellationToken cancellationToken = default)
    {
        var pedido = userId is null
            ? await orderReader.GetByNumberAsync(numeroPedido, cartToken, cancellationToken)
            : await ObtenerPedidoDeUsuarioAsync(userId, numeroPedido, cancellationToken);
        if (pedido is null)
        {
            return PaymentUiResult.Failure("No encontramos el pedido solicitado.");
        }

        if (pedido.Status == "Pagado")
        {
            return PaymentUiResult.Paid(
                pedido.PaymentReference ?? string.Empty,
                pedido.PaypalAmountUsd ?? 0);
        }

        if (pedido.Status != "PendienteDePago" ||
            string.IsNullOrWhiteSpace(pedido.PaypalOrderId) ||
            !pedido.PaypalAmountUsd.HasValue)
        {
            return PaymentUiResult.Failure(
                "El pedido no tiene una orden de PayPal pendiente.");
        }

        if (!string.Equals(
                pedido.PaypalOrderId,
                paypalOrderIdAprobada,
                StringComparison.Ordinal))
        {
            return PaymentUiResult.Failure(
                "La orden aprobada en PayPal no corresponde con la de este pedido.");
        }

        var captureResult = await payPalGateway.CaptureOrderAsync(
            pedido.PaypalOrderId,
            cancellationToken);
        if (!captureResult.IsSuccess || captureResult.Value is null)
        {
            return PaymentUiResult.Failure(
                captureResult.Error ?? "PayPal no pudo completar el cobro. Puedes reintentarlo.");
        }

        var capture = captureResult.Value;
        if (!string.Equals(capture.OrderId, pedido.PaypalOrderId, StringComparison.Ordinal))
        {
            return PaymentUiResult.Failure(
                "La respuesta de pago no corresponde a la orden de este pedido.");
        }

        if (!string.Equals(capture.Status, "COMPLETED", StringComparison.OrdinalIgnoreCase))
        {
            return PaymentUiResult.Failure(
                "PayPal no confirmó el pago. El pedido sigue pendiente y puedes reintentarlo.");
        }

        if (!string.Equals(capture.Currency, "USD", StringComparison.OrdinalIgnoreCase) ||
            decimal.Round(capture.Amount, 2, MidpointRounding.AwayFromZero) != pedido.PaypalAmountUsd.Value)
        {
            return PaymentUiResult.Failure(
                "El importe o la moneda recibidos de PayPal no coinciden con el pedido.");
        }

        var paid = userId is null
            ? await orderPaymentStore.MarkPaidAsync(
                pedido.Number, cartToken, pedido.PaypalOrderId,
                capture.CaptureId, capture.Amount, capture.Currency, cancellationToken)
            : await ObtenerPagoDeUsuarioStore().MarkPaidForUserAsync(
                userId, pedido.Number, pedido.PaypalOrderId,
                capture.CaptureId, capture.Amount, capture.Currency, cancellationToken);
        if (!paid)
        {
            var refreshedOrder = userId is null
                ? await orderReader.GetByNumberAsync(pedido.Number, cartToken, cancellationToken)
                : await ObtenerPedidoDeUsuarioAsync(userId, pedido.Number, cancellationToken);
            if (refreshedOrder?.Status == "Pagado" &&
                refreshedOrder.PaymentReference == capture.CaptureId)
            {
                return PaymentUiResult.Paid(capture.CaptureId, capture.Amount);
            }

            return PaymentUiResult.Failure(
                "El pago se capturó, pero no se pudo actualizar el pedido. Conserva esta referencia y contacta con soporte: " +
                capture.CaptureId);
        }

        await eventBus.PublishAsync(
            new OrderPaid(
                pedido.Id,
                pedido.Number,
                capture.CaptureId,
                capture.Amount,
                DateTime.UtcNow,
                pedido.ShippingAddress.Name,
                pedido.ShippingAddress.Email,
                pedido.CreatedAtUtc,
                pedido.Status,
                pedido.Total,
                pedido.Lines
                    .Select(linea => new OrderPaidLine(
                        linea.ProductName,
                        linea.Quantity,
                        linea.UnitPrice,
                        linea.Total))
                    .ToList(),
                ConstruirDireccionEnvio(pedido.ShippingAddress)),
            cancellationToken);

        return PaymentUiResult.Paid(capture.CaptureId, capture.Amount);
    }

    private static string ConstruirDireccionEnvio(OrderAddressData direccion)
    {
        var lineas = new List<string> { direccion.Name, direccion.AddressLine1 };
        if (!string.IsNullOrWhiteSpace(direccion.AddressLine2))
        {
            lineas.Add(direccion.AddressLine2);
        }

        lineas.Add($"{direccion.City}, {direccion.PostalCode}");
        lineas.Add(direccion.Country);
        lineas.Add($"Teléfono: {direccion.Phone}");
        return string.Join(Environment.NewLine, lineas);
    }

    private static bool SameCart(
        CartSnapshot current,
        IReadOnlyList<CheckoutLineReview> reviewed)
    {
        if (current.Lines.Count != reviewed.Count)
        {
            return false;
        }

        var reviewedById = reviewed.ToDictionary(line => line.LineId);
        return current.Lines.All(line =>
            reviewedById.TryGetValue(line.Id, out var previous) &&
            previous.ProductId == line.ProductId &&
            previous.Quantity == line.Quantity &&
            previous.CartUnitPrice == line.UnitPrice);
    }

    private Task<OrderDetails?> ObtenerPedidoDeUsuarioAsync(
        string userId,
        string number,
        CancellationToken cancellationToken) =>
        (orderReader as IOrderHistoryReader)?.GetByUserIdAndNumberAsync(
            userId, number, cancellationToken)
        ?? Task.FromResult<OrderDetails?>(null);

    private IUserOrderPaymentStore ObtenerPagoDeUsuarioStore() =>
        orderPaymentStore as IUserOrderPaymentStore
        ?? throw new InvalidOperationException(
            "El almacenamiento de pagos por usuario no está configurado.");
}

public sealed record PaymentUiResult(
    bool Success,
    string? Message,
    string? OrderId,
    decimal? AmountUsd,
    decimal? ExchangeRateHnlPerUsd,
    string? CaptureId)
{
    public static PaymentUiResult Failure(string message) =>
        new(false, message, null, null, null, null);

    public static PaymentUiResult OrderCreated(string orderId, decimal amountUsd, decimal rate) =>
        new(true, null, orderId, amountUsd, rate, null);

    public static PaymentUiResult Paid(string captureId, decimal amountUsd) =>
        new(true, null, null, amountUsd, null, captureId);
}
