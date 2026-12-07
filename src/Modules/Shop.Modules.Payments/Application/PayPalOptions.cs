namespace Shop.Modules.Payments.Application;

public sealed class PayPalOptions
{
    public const string SectionName = "PayPal";

    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string Mode { get; set; } = "Sandbox";
    public string Currency { get; set; } = "USD";

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ClientId) &&
        !string.IsNullOrWhiteSpace(ClientSecret) &&
        (Mode.Equals("Sandbox", StringComparison.OrdinalIgnoreCase) ||
         Mode.Equals("Live", StringComparison.OrdinalIgnoreCase)) &&
        Currency.Equals("USD", StringComparison.OrdinalIgnoreCase);

    public Uri ApiBaseAddress => Mode.Equals("Live", StringComparison.OrdinalIgnoreCase)
        ? new Uri("https://api-m.paypal.com/")
        : new Uri("https://api-m.sandbox.paypal.com/");
}
