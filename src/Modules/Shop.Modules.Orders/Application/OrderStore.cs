using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Shop.Contracts.Orders;
using Shop.Modules.Orders.Domain.Entities;
using Shop.Modules.Orders.Domain.ValueObjects;
using Shop.Modules.Orders.Infrastructure;

namespace Shop.Modules.Orders.Application;

internal sealed class OrderStore(IDbContextFactory<OrdersDbContext> dbContextFactory)
    : IOrderWriter, IOrderReader, IOrderPaymentStore, IOrderHistoryReader, IUserOrderPaymentStore
{
    public async Task<OrderDetails> CreateAsync(
        DbConnection connection,
        DbTransaction transaction,
        CreateOrderData order,
        CancellationToken cancellationToken = default)
    {
        var direccion = DireccionEnvio.Crear(
            order.ShippingAddress.Name,
            order.ShippingAddress.AddressLine1,
            order.ShippingAddress.AddressLine2,
            order.ShippingAddress.City,
            order.ShippingAddress.PostalCode,
            order.ShippingAddress.Country,
            order.ShippingAddress.Phone,
            order.ShippingAddress.Email);

        var lineas = order.Lines
            .Select(linea => LineaPedido.Crear(
                linea.ProductId,
                linea.ProductName,
                linea.UnitPrice,
                linea.Quantity))
            .ToList();
        var pedido = Pedido.Crear(order.CartToken, order.UserId, direccion, lineas);

        var options = new DbContextOptionsBuilder<OrdersDbContext>()
            .UseSqlServer(connection)
            .Options;
        await using var db = new OrdersDbContext(options);
        await db.Database.UseTransactionAsync(transaction, cancellationToken);
        db.Pedidos.Add(pedido);
        await db.SaveChangesAsync(cancellationToken);

        return ToDetails(pedido);
    }

    public async Task<OrderDetails?> GetByNumberAsync(
        string number,
        string cartToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(cartToken) || !TryParseNumber(number, out var sequence))
        {
            return null;
        }

        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var pedido = await db.Pedidos
            .AsNoTracking()
            .Include(item => item.Lineas)
            .SingleOrDefaultAsync(
                item => item.Secuencia == sequence && item.TokenCarrito == cartToken,
                cancellationToken);

        return pedido is null ? null : ToDetails(pedido);
    }

    public async Task<IReadOnlyList<OrderDetails>> GetByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var pedidos = await db.Pedidos
            .AsNoTracking()
            .Include(item => item.Lineas)
            .Where(item => item.UserId == userId)
            .OrderByDescending(item => item.FechaCreacionUtc)
            .ToListAsync(cancellationToken);
        return pedidos.Select(ToDetails).ToList();
    }

    public async Task<OrderDetails?> GetByUserIdAndNumberAsync(
        string userId,
        string number,
        CancellationToken cancellationToken = default)
    {
        if (!TryParseNumber(number, out var sequence))
        {
            return null;
        }

        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var pedido = await db.Pedidos
            .AsNoTracking()
            .Include(item => item.Lineas)
            .SingleOrDefaultAsync(
                item => item.UserId == userId && item.Secuencia == sequence,
                cancellationToken);
        return pedido is null ? null : ToDetails(pedido);
    }

    public async Task<bool> RegisterPayPalOrderAsync(
        string number,
        string cartToken,
        string paypalOrderId,
        decimal exchangeRateHnlPerUsd,
        decimal amountUsd,
        CancellationToken cancellationToken = default)
    {
        if (!TryParseNumber(number, out var sequence))
        {
            return false;
        }

        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var pedido = await db.Pedidos.SingleOrDefaultAsync(
            item => item.Secuencia == sequence &&
                    item.TokenCarrito == cartToken &&
                    item.Estado == EstadoPedido.PendienteDePago,
            cancellationToken);
        if (pedido is null)
        {
            return false;
        }

        pedido.RegistrarOrdenPaypal(paypalOrderId, exchangeRateHnlPerUsd, amountUsd);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> MarkPaidAsync(
        string number,
        string cartToken,
        string paypalOrderId,
        string captureId,
        decimal amountUsd,
        string currency,
        CancellationToken cancellationToken = default)
    {
        if (!TryParseNumber(number, out var sequence))
        {
            return false;
        }

        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var pedido = await db.Pedidos.SingleOrDefaultAsync(
            item => item.Secuencia == sequence &&
                    item.TokenCarrito == cartToken &&
                    item.Estado == EstadoPedido.PendienteDePago,
            cancellationToken);
        if (pedido is null)
        {
            return false;
        }

        pedido.MarcarPagado(paypalOrderId, captureId, amountUsd, currency);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> RegisterPayPalOrderForUserAsync(
        string userId,
        string number,
        string paypalOrderId,
        decimal exchangeRateHnlPerUsd,
        decimal amountUsd,
        CancellationToken cancellationToken = default)
    {
        if (!TryParseNumber(number, out var sequence))
        {
            return false;
        }

        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var pedido = await db.Pedidos.SingleOrDefaultAsync(
            item => item.Secuencia == sequence &&
                    item.UserId == userId &&
                    item.Estado == EstadoPedido.PendienteDePago,
            cancellationToken);
        if (pedido is null)
        {
            return false;
        }

        pedido.RegistrarOrdenPaypal(paypalOrderId, exchangeRateHnlPerUsd, amountUsd);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> MarkPaidForUserAsync(
        string userId,
        string number,
        string paypalOrderId,
        string captureId,
        decimal amountUsd,
        string currency,
        CancellationToken cancellationToken = default)
    {
        if (!TryParseNumber(number, out var sequence))
        {
            return false;
        }

        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var pedido = await db.Pedidos.SingleOrDefaultAsync(
            item => item.Secuencia == sequence &&
                    item.UserId == userId &&
                    item.Estado == EstadoPedido.PendienteDePago,
            cancellationToken);
        if (pedido is null)
        {
            return false;
        }

        pedido.MarcarPagado(paypalOrderId, captureId, amountUsd, currency);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static bool TryParseNumber(string number, out long sequence)
    {
        sequence = 0;
        return number.StartsWith("PED-", StringComparison.OrdinalIgnoreCase) &&
               long.TryParse(number.AsSpan(4), out sequence) &&
               sequence > 0;
    }

    private static OrderDetails ToDetails(Pedido pedido) =>
        new(
            pedido.Id,
            pedido.Numero,
            pedido.Estado.ToString(),
            new OrderAddressData(
                pedido.DireccionEnvio.Nombre,
                pedido.DireccionEnvio.Linea1,
                pedido.DireccionEnvio.Linea2,
                pedido.DireccionEnvio.Ciudad,
                pedido.DireccionEnvio.CodigoPostal,
                pedido.DireccionEnvio.Pais,
                pedido.DireccionEnvio.Telefono,
                pedido.DireccionEnvio.Correo),
            pedido.Lineas.Select(linea => new OrderLineDetails(
                linea.ProductoId,
                linea.NombreProducto,
                linea.PrecioUnitario,
                linea.Cantidad,
                linea.Total)).ToList(),
            pedido.Total,
            pedido.FechaCreacionUtc,
            pedido.PaypalOrderId,
            pedido.TasaHnlPorUsd,
            pedido.ImportePaypalUsd,
            pedido.ReferenciaPago);
}
