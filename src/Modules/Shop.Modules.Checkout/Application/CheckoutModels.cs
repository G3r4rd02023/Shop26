using System.ComponentModel.DataAnnotations;

namespace Shop.Modules.Checkout.Application;

public sealed record CheckoutLineReview(
    Guid LineId,
    Guid ProductId,
    string ProductName,
    decimal CartUnitPrice,
    decimal? CurrentUnitPrice,
    int Quantity,
    int AvailableStock,
    string? Warning)
{
    public decimal LineTotal => (CurrentUnitPrice ?? CartUnitPrice) * Quantity;
    public bool CanPurchase => Warning is null;
}

public sealed record CheckoutSummary(
    IReadOnlyList<CheckoutLineReview> Lines,
    decimal Total,
    IReadOnlyList<string> Warnings)
{
    public bool CanConfirm => Lines.Count > 0 && Warnings.Count == 0;
}

public sealed class ShippingAddressForm
{
    [Required(ErrorMessage = "El nombre completo es obligatorio.")]
    [StringLength(200, ErrorMessage = "El nombre no puede superar los 200 caracteres.")]
    [Display(Name = "Nombre completo")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "La dirección es obligatoria.")]
    [StringLength(300, ErrorMessage = "La dirección no puede superar los 300 caracteres.")]
    [Display(Name = "Dirección")]
    public string AddressLine1 { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "La segunda línea no puede superar los 300 caracteres.")]
    [Display(Name = "Apartamento, suite, etc. (opcional)")]
    public string? AddressLine2 { get; set; }

    [Required(ErrorMessage = "La ciudad es obligatoria.")]
    [StringLength(120, ErrorMessage = "La ciudad no puede superar los 120 caracteres.")]
    [Display(Name = "Ciudad")]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "El código postal es obligatorio.")]
    [StringLength(30, ErrorMessage = "El código postal no puede superar los 30 caracteres.")]
    [Display(Name = "Código postal")]
    public string PostalCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "El país es obligatorio.")]
    [StringLength(100, ErrorMessage = "El país no puede superar los 100 caracteres.")]
    [Display(Name = "País")]
    public string Country { get; set; } = string.Empty;

    [Required(ErrorMessage = "El teléfono es obligatorio.")]
    [Phone(ErrorMessage = "Introduce un número de teléfono válido.")]
    [StringLength(40, ErrorMessage = "El teléfono no puede superar los 40 caracteres.")]
    [Display(Name = "Teléfono")]
    public string Phone { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Introduce un correo electrónico válido.")]
    [StringLength(256, ErrorMessage = "El correo no puede superar los 256 caracteres.")]
    [Display(Name = "Correo electrónico")]
    public string? Email { get; set; }
}
