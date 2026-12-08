namespace Shop.Contracts.Catalog;

public sealed record AdminCategory(Guid Id, string Name, string Slug, bool IsActive);

public sealed record AdminProduct(
    Guid Id,
    string Name,
    string Slug,
    string Description,
    decimal Price,
    int Stock,
    string? ImageUrl,
    Guid CategoryId,
    string CategoryName,
    bool IsActive,
    string? ImagePublicId);

public sealed record SaveCategoryData(string Name, string Slug);

public sealed record SaveProductData(
    string Name,
    string Slug,
    string Description,
    decimal Price,
    int Stock,
    string? ImageUrl,
    Guid CategoryId);

public interface IAdminCatalogService
{
    Task<IReadOnlyList<AdminCategory>> GetCategoriesAsync(CancellationToken cancellationToken = default);
    Task<AdminCategory?> GetCategoryAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AdminCategory> CreateCategoryAsync(SaveCategoryData data, CancellationToken cancellationToken = default);
    Task<bool> UpdateCategoryAsync(Guid id, SaveCategoryData data, CancellationToken cancellationToken = default);
    Task<bool> ToggleCategoryAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminProduct>> GetProductsAsync(CancellationToken cancellationToken = default);
    Task<AdminProduct?> GetProductAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AdminProduct> CreateProductAsync(SaveProductData data, CancellationToken cancellationToken = default);
    Task<bool> UpdateProductAsync(Guid id, SaveProductData data, CancellationToken cancellationToken = default);
    Task<bool> ToggleProductAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> UpdateProductImageAsync(
        Guid id,
        string? imageUrl,
        string? imagePublicId,
        CancellationToken cancellationToken = default);
}
