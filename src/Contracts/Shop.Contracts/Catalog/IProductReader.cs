namespace Shop.Contracts.Catalog;

public interface IProductReader
{
    Task<ProductSummary?> GetByIdAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<ProductSummary?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);
}

public sealed record ProductSummary(
    Guid Id,
    string Name,
    string Slug,
    decimal Price,
    int Stock,
    bool IsActive);
