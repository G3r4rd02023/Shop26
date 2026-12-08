using System.Globalization;
using System.Text;
using Shop.Contracts.Notifications;
using Shop.Contracts.Payments;

namespace Shop.Modules.Notifications.Application;

public sealed record OrderConfirmationDetails(
    string OrderNumber,
    string CustomerName,
    string? Email,
    DateTime CreatedAtUtc,
    string Status,
    decimal TotalHnl,
    decimal? TotalUsd,
    IReadOnlyList<OrderConfirmationLine> Lines,
    string ShippingAddress);

public sealed record OrderConfirmationLine(
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal Total);

/// <summary>
/// Convierte los datos publicados en el evento de pedido pagado a los datos de la plantilla.
/// </summary>
public static class OrderConfirmationDetailsFactory
{
    public static OrderConfirmationDetails Create(OrderPaid orderPaid) =>
        new(
            orderPaid.Number,
            orderPaid.CustomerName,
            orderPaid.Email,
            orderPaid.CreatedAtUtc,
            orderPaid.Status,
            orderPaid.TotalHnl,
            orderPaid.AmountUsd,
            orderPaid.Lines
                .Select(linea => new OrderConfirmationLine(
                    linea.ProductName,
                    linea.Quantity,
                    linea.UnitPrice,
                    linea.Total))
                .ToList(),
            orderPaid.ShippingAddress);
}

public static class OrderConfirmationEmailFactory
{
    public static EmailMessage Create(OrderConfirmationDetails details)
    {
        var culture = CultureInfo.GetCultureInfo("es-HN");
        var body = new StringBuilder();

        body.AppendLine($"Hola {details.CustomerName},");
        body.AppendLine();
        body.AppendLine(
            $"Confirmamos la recepción de tu pedido {details.OrderNumber} " +
            $"el {details.CreatedAtUtc.ToLocalTime().ToString("d", culture)}.");
        body.AppendLine();
        body.AppendLine($"Estado del pedido: {details.Status}");
        body.AppendLine();

        body.AppendLine("Productos:");
        foreach (var line in details.Lines)
        {
            body.AppendLine(
                $"- {line.ProductName} × {line.Quantity}: " +
                $"{line.Total.ToString("C", culture)} " +
                $"(precio unitario {line.UnitPrice.ToString("C", culture)})");
        }

        body.AppendLine();
        body.AppendLine($"Total: {details.TotalHnl.ToString("C", culture)}");
        if (details.TotalUsd.HasValue)
        {
            body.AppendLine(
                $"Importe cobrado en dólares: {details.TotalUsd.Value.ToString("C2", CultureInfo.GetCultureInfo("en-US"))}");
        }

        body.AppendLine();
        body.AppendLine("Datos de envío:");
        body.AppendLine(details.ShippingAddress);
        body.AppendLine();
        body.AppendLine("Gracias por comprar en TiendaModular.");

        return new EmailMessage(
            details.Email ?? string.Empty,
            $"Confirmación de tu pedido {details.OrderNumber}",
            body.ToString());
    }
}
