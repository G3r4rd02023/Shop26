namespace Shop.Modules.Catalog.Application;

public sealed record CatalogProduct(
    Guid Id,
    string Name,
    string Slug,
    string Description,
    decimal Price,
    int Stock,
    string? ImageUrl,
    Guid CategoryId,
    string CategoryName);

public sealed record CatalogCategory(Guid Id, string Name, string Slug);

public sealed record CatalogPage(
    IReadOnlyList<CatalogProduct> Products,
    int Page,
    int PageSize,
    int TotalItems,
    int TotalPages)
{
    public bool HasPreviousPage => Page > 1;
    public bool HasNextPage => Page < TotalPages;
}
