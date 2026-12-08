using Microsoft.AspNetCore.Mvc;
using Shop.BuildingBlocks.Events;
using Shop.Contracts.Payments;

namespace Shop.Web.Infrastructure.Diagnostics;

/// <summary>
/// Endpoint de diagnóstico para verificar el envío de emails sin pasar por PayPal.
/// Solo se habilita en el entorno de desarrollo.
/// </summary>
[ApiController]
[Route("diagnostico/notificaciones")]
public sealed class OrderPaidDiagnostics(IIntegrationEventBus eventBus) : ControllerBase
{
    [HttpPost("simular-pago")]
    public async Task<IActionResult> SimularPagoAsync(
        [FromBody] OrderPaidSimulacion? simulacion,
        CancellationToken cancellationToken)
    {
        if (simulacion is null)
        {
            return BadRequest("Falta el cuerpo de la simulación.");
        }

        await eventBus.PublishAsync(
            new OrderPaid(
                Guid.NewGuid(),
                simulacion.Number,
                simulacion.CaptureId,
                simulacion.AmountUsd,
                DateTime.UtcNow,
                simulacion.CustomerName,
                simulacion.Email,
                simulacion.CreatedAtUtc,
                "Pagado",
                simulacion.TotalHnl,
                simulacion.Lines
                    .Select(linea => new OrderPaidLine(
                        linea.ProductName,
                        linea.Quantity,
                        linea.UnitPrice,
                        linea.Total))
                    .ToList(),
                simulacion.ShippingAddress),
            cancellationToken);

        return Ok(new { mensaje = "Evento OrderPaid publicado." });
    }
}

public sealed record OrderPaidSimulacion(
    string Number,
    string CaptureId,
    decimal AmountUsd,
    string CustomerName,
    string? Email,
    DateTime CreatedAtUtc,
    decimal TotalHnl,
    IReadOnlyList<OrderPaidSimulacionLinea> Lines,
    string ShippingAddress);

public sealed record OrderPaidSimulacionLinea(
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal Total);
