using Microsoft.EntityFrameworkCore;
using Shop.Contracts.Catalog;

namespace Shop.Modules.Catalog.Infrastructure;

internal sealed class ProductReader(
    IDbContextFactory<CatalogDbContext> dbContextFactory) : IProductReader
{
    public async Task<ProductSummary?> GetByIdAsync(
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await dbContext.Products
            .AsNoTracking()
            .Where(product => product.Id == productId && product.IsActive)
            .Select(product => new ProductSummary(
                product.Id,
                product.Name,
                product.Slug,
                product.Price,
                product.Stock,
                product.IsActive))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<ProductSummary?> GetBySlugAsync(
        string slug,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await dbContext.Products
            .AsNoTracking()
            .Where(product => product.Slug == slug && product.IsActive)
            .Select(product => new ProductSummary(
                product.Id,
                product.Name,
                product.Slug,
                product.Price,
                product.Stock,
                product.IsActive))
            .SingleOrDefaultAsync(cancellationToken);
    }
}
