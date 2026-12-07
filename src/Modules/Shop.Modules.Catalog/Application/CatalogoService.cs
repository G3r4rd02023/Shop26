using Microsoft.EntityFrameworkCore;
using Shop.Modules.Catalog.Infrastructure;

namespace Shop.Modules.Catalog.Application;

public sealed class CatalogoService(
    IDbContextFactory<CatalogDbContext> dbContextFactory,
    CategoryCache categoryCache)
{
    public async Task<CatalogPage> SearchAsync(
        string? search,
        Guid? categoryId,
        int page = 1,
        int pageSize = 12,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var query = dbContext.Products
            .AsNoTracking()
            .Where(product => product.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchTerm = $"%{search.Trim()}%";
            query = query.Where(product =>
                EF.Functions.Like(product.Name, searchTerm) ||
                EF.Functions.Like(product.Description, searchTerm));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(product => product.CategoryId == categoryId.Value);
        }

        var totalItems = await query.CountAsync(cancellationToken);
        var products = await query
            .OrderBy(product => product.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(product => new CatalogProduct(
                product.Id,
                product.Name,
                product.Slug,
                product.Description,
                product.Price,
                product.Stock,
                product.ImageUrl,
                product.CategoryId,
                product.Category.Name))
            .ToListAsync(cancellationToken);

        var totalPages = totalItems == 0 ? 0 : (int)Math.Ceiling(totalItems / (double)pageSize);
        return new CatalogPage(products, page, pageSize, totalItems, totalPages);
    }

    public async Task<CatalogProduct?> GetBySlugAsync(
        string slug,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await dbContext.Products
            .AsNoTracking()
            .Where(product => product.IsActive && product.Slug == slug)
            .Select(product => new CatalogProduct(
                product.Id,
                product.Name,
                product.Slug,
                product.Description,
                product.Price,
                product.Stock,
                product.ImageUrl,
                product.CategoryId,
                product.Category.Name))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public Task<IReadOnlyList<CatalogCategory>> GetCategoriesAsync(
        CancellationToken cancellationToken = default) =>
        categoryCache.GetAsync(cancellationToken);
}
