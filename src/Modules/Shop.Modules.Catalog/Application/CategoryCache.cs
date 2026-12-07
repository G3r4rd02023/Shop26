using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Shop.Modules.Catalog.Infrastructure;

namespace Shop.Modules.Catalog.Application;

public sealed class CategoryCache(
    IMemoryCache memoryCache,
    IDbContextFactory<CatalogDbContext> dbContextFactory)
{
    private const string CacheKey = "catalog:categories";

    public void Invalidate() => memoryCache.Remove(CacheKey);

    public async Task<IReadOnlyList<CatalogCategory>> GetAsync(
        CancellationToken cancellationToken)
    {
        if (memoryCache.TryGetValue(CacheKey, out IReadOnlyList<CatalogCategory>? categories) &&
            categories is not null)
        {
            return categories;
        }

        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        categories = await dbContext.Categories
            .AsNoTracking()
            .Where(category => category.IsActive)
            .OrderBy(category => category.Name)
            .Select(category => new CatalogCategory(category.Id, category.Name, category.Slug))
            .ToListAsync(cancellationToken);

        memoryCache.Set(CacheKey, categories, TimeSpan.FromMinutes(10));
        return categories;
    }
}
