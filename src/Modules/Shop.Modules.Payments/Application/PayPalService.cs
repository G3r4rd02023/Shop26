using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shop.Contracts.Payments;

namespace Shop.Modules.Payments.Application;

public sealed class PayPalService(
    IHttpClientFactory httpClientFactory,
    IMemoryCache memoryCache,
    IOptionsMonitor<PayPalOptions> options,
    ILogger<PayPalService> logger) : IPayPalGateway
{
    private const string TokenCachePrefix = "paypal:oauth:";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public bool IsConfigured => options.CurrentValue.IsConfigured;
    public string ClientId => options.CurrentValue.ClientId;

    public async Task<PaymentGatewayResult<PayPalOrderCreated>> CreateOrderAsync(
        decimal amount,
        string currency,
        string referenceId,
        CancellationToken cancellationToken = default)
    {
        var settings = options.CurrentValue;
        if (!settings.IsConfigured)
        {
            return PaymentGatewayResult<PayPalOrderCreated>.Failure(
                "PayPal no está configurado. Añade las credenciales Sandbox y USD en la configuración local.");
        }

        if (amount <= 0 ||
            !currency.Equals(settings.Currency, StringComparison.OrdinalIgnoreCase) ||
            !currency.Equals("USD", StringComparison.OrdinalIgnoreCase))
        {
            return PaymentGatewayResult<PayPalOrderCreated>.Failure(
                "El importe o la moneda configurada para PayPal no son válidos.");
        }

        var accessToken = await GetAccessTokenAsync(settings, cancellationToken);
        if (accessToken is null)
        {
            return PaymentGatewayResult<PayPalOrderCreated>.Failure(
                "No se pudo autenticar con PayPal. Inténtalo de nuevo más tarde.");
        }

        var client = httpClientFactory.CreateClient(nameof(PayPalService));
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            new Uri(settings.ApiBaseAddress, "v2/checkout/orders"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.Add("PayPal-Request-Id", $"tienda-{referenceId}");
        request.Content = JsonContent.Create(new
        {
            intent = "CAPTURE",
            purchase_units = new[]
            {
                new
                {
                    reference_id = referenceId,
                    custom_id = referenceId,
                    amount = new
                    {
                        currency_code = settings.Currency,
                        value = amount.ToString("F2", CultureInfo.InvariantCulture)
                    }
                }
            },
            application_context = new
            {
                shipping_preference = "NO_SHIPPING",
                user_action = "PAY_NOW"
            }
        }, options: JsonOptions);

        try
        {
            using var response = await client.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                LogProviderError(response, body);
                return PaymentGatewayResult<PayPalOrderCreated>.Failure(
                    "PayPal no pudo iniciar el pago. Vuelve a intentarlo.");
            }

            using var json = JsonDocument.Parse(body);
            var root = json.RootElement;
            var orderId = root.TryGetProperty("id", out var orderIdElement)
                ? orderIdElement.GetString()
                : null;
            var status = root.TryGetProperty("status", out var statusElement)
                ? statusElement.GetString()
                : null;
            if (string.IsNullOrWhiteSpace(orderId) || string.IsNullOrWhiteSpace(status))
            {
                logger.LogWarning("PayPal devolvió una respuesta de creación incompleta.");
                return PaymentGatewayResult<PayPalOrderCreated>.Failure(
                    "PayPal devolvió una respuesta incompleta. Vuelve a intentarlo.");
            }

            return PaymentGatewayResult<PayPalOrderCreated>.Success(
                new PayPalOrderCreated(orderId, status));
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "No fue posible comunicarse con PayPal al crear la orden.");
            return PaymentGatewayResult<PayPalOrderCreated>.Failure(
                "No fue posible comunicarse con PayPal. Inténtalo de nuevo.");
        }
        catch (JsonException exception)
        {
            logger.LogError(exception, "PayPal devolvió JSON no válido al crear la orden.");
            return PaymentGatewayResult<PayPalOrderCreated>.Failure(
                "PayPal devolvió una respuesta no válida.");
        }
    }

    public async Task<PaymentGatewayResult<PayPalCapture>> CaptureOrderAsync(
        string orderId,
        CancellationToken cancellationToken = default)
    {
        var settings = options.CurrentValue;
        if (!settings.IsConfigured)
        {
            return PaymentGatewayResult<PayPalCapture>.Failure(
                "PayPal no está configurado. Añade las credenciales Sandbox en la configuración local.");
        }

        if (string.IsNullOrWhiteSpace(orderId))
        {
            return PaymentGatewayResult<PayPalCapture>.Failure("La orden de PayPal no es válida.");
        }

        var accessToken = await GetAccessTokenAsync(settings, cancellationToken);
        if (accessToken is null)
        {
            return PaymentGatewayResult<PayPalCapture>.Failure(
                "No se pudo autenticar con PayPal. Inténtalo de nuevo más tarde.");
        }

        var client = httpClientFactory.CreateClient(nameof(PayPalService));
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            new Uri(settings.ApiBaseAddress, $"v2/checkout/orders/{Uri.EscapeDataString(orderId)}/capture"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.Add("PayPal-Request-Id", $"captura-{orderId}");
        request.Content = JsonContent.Create(new { }, options: JsonOptions);

        try
        {
            using var response = await client.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                LogProviderError(response, body);
                return PaymentGatewayResult<PayPalCapture>.Failure(
                    "PayPal no pudo completar el cobro. El pedido sigue pendiente y puedes reintentarlo.");
            }

            using var json = JsonDocument.Parse(body);
            var root = json.RootElement;
            if (!root.TryGetProperty("purchase_units", out var purchaseUnits) ||
                purchaseUnits.ValueKind != JsonValueKind.Array ||
                purchaseUnits.GetArrayLength() == 0 ||
                !purchaseUnits[0].TryGetProperty("payments", out var payments) ||
                !payments.TryGetProperty("captures", out var captures) ||
                captures.ValueKind != JsonValueKind.Array ||
                captures.GetArrayLength() == 0)
            {
                logger.LogWarning("PayPal no devolvió capturas para la orden {OrderId}.", orderId);
                return PaymentGatewayResult<PayPalCapture>.Failure(
                    "PayPal no devolvió una captura de pago. El pedido sigue pendiente.");
            }

            var capture = captures[0];
            var captureId = capture.TryGetProperty("id", out var captureIdElement)
                ? captureIdElement.GetString()
                : null;
            var status = capture.TryGetProperty("status", out var statusElement)
                ? statusElement.GetString()
                : null;
            var hasAmount = capture.TryGetProperty("amount", out var amountElement);
            var currency = hasAmount && amountElement.TryGetProperty("currency_code", out var currencyElement)
                ? currencyElement.GetString()
                : null;
            var amountText = hasAmount && amountElement.TryGetProperty("value", out var valueElement)
                ? valueElement.GetString()
                : null;
            if (string.IsNullOrWhiteSpace(captureId) ||
                string.IsNullOrWhiteSpace(status) ||
                string.IsNullOrWhiteSpace(currency) ||
                !decimal.TryParse(amountText, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount))
            {
                logger.LogWarning("PayPal devolvió una respuesta de captura incompleta para {OrderId}.", orderId);
                return PaymentGatewayResult<PayPalCapture>.Failure(
                    "PayPal devolvió una respuesta de captura incompleta.");
            }

            var responseOrderId = root.TryGetProperty("id", out var responseOrderIdElement)
                ? responseOrderIdElement.GetString()
                : null;
            if (string.IsNullOrWhiteSpace(responseOrderId))
            {
                return PaymentGatewayResult<PayPalCapture>.Failure(
                    "PayPal no devolvió el identificador de la orden capturada.");
            }

            return PaymentGatewayResult<PayPalCapture>.Success(
                new PayPalCapture(responseOrderId, status, captureId, currency, amount));
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "No fue posible comunicarse con PayPal al capturar {OrderId}.", orderId);
            return PaymentGatewayResult<PayPalCapture>.Failure(
                "No fue posible comunicarse con PayPal. El pedido sigue pendiente y puedes reintentarlo.");
        }
        catch (JsonException exception)
        {
            logger.LogError(exception, "PayPal devolvió JSON no válido al capturar {OrderId}.", orderId);
            return PaymentGatewayResult<PayPalCapture>.Failure(
                "PayPal devolvió una respuesta no válida.");
        }
    }

    private async Task<string?> GetAccessTokenAsync(
        PayPalOptions settings,
        CancellationToken cancellationToken)
    {
        var cacheKey = TokenCachePrefix + settings.Mode.ToLowerInvariant();
        if (memoryCache.TryGetValue(cacheKey, out string? cachedToken))
        {
            return cachedToken;
        }

        var client = httpClientFactory.CreateClient(nameof(PayPalService));
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            new Uri(settings.ApiBaseAddress, "v1/oauth2/token"));
        var credentials = Convert.ToBase64String(
            Encoding.UTF8.GetBytes($"{settings.ClientId}:{settings.ClientSecret}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        request.Content = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("grant_type", "client_credentials")
        ]);

        try
        {
            using var response = await client.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                LogProviderError(response, body);
                return null;
            }

            using var json = JsonDocument.Parse(body);
            var token = json.RootElement.TryGetProperty("access_token", out var accessTokenElement)
                ? accessTokenElement.GetString()
                : null;
            var expiresIn = json.RootElement.TryGetProperty("expires_in", out var expires)
                ? expires.GetInt32()
                : 28800;
            if (string.IsNullOrWhiteSpace(token))
            {
                logger.LogWarning("PayPal no devolvió un token OAuth.");
                return null;
            }

            var cacheDuration = TimeSpan.FromSeconds(Math.Max(1, expiresIn - 60));
            memoryCache.Set(cacheKey, token, cacheDuration);
            return token;
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "No fue posible obtener el token OAuth de PayPal.");
            return null;
        }
        catch (JsonException exception)
        {
            logger.LogError(exception, "PayPal devolvió JSON OAuth no válido.");
            return null;
        }
    }

    private void LogProviderError(HttpResponseMessage response, string body) =>
        logger.LogWarning(
            "PayPal respondió {StatusCode}: {Body}",
            (int)response.StatusCode,
            body.Length > 1200 ? body[..1200] : body);
}
