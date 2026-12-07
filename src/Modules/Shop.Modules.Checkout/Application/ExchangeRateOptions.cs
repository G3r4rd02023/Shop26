namespace Shop.Modules.Checkout.Application;

public sealed class ExchangeRateOptions
{
    public const string SectionName = "Pricing";

    /// <summary>Un dólar estadounidense expresado en lempiras. Cero significa que no está configurado.</summary>
    public decimal ExchangeRateHnlPerUsd { get; set; }
}
