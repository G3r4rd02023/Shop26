using Microsoft.EntityFrameworkCore;
using Shop.Contracts.Catalog;
using Shop.Modules.Catalog.Domain.Entities;
using Shop.Modules.Catalog.Infrastructure;

namespace Shop.Modules.Catalog.Application;

public sealed class AdminCatalogService(
    IDbContextFactory<CatalogDbContext> dbContextFactory,
    CategoryCache categoryCache) : IAdminCatalogService
{
    public async Task<IReadOnlyList<AdminCategory>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Categories.AsNoTracking().OrderBy(x => x.Name)
            .Select(x => new AdminCategory(x.Id, x.Name, x.Slug, x.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<AdminCategory?> GetCategoryAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Categories.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new AdminCategory(x.Id, x.Name, x.Slug, x.IsActive))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<AdminCategory> CreateCategoryAsync(SaveCategoryData data, CancellationToken cancellationToken = default)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = Category.Create(data.Name, data.Slug);
        db.Categories.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        categoryCache.Invalidate();
        return new AdminCategory(entity.Id, entity.Name, entity.Slug, entity.IsActive);
    }

    public async Task<bool> UpdateCategoryAsync(Guid id, SaveCategoryData data, CancellationToken cancellationToken = default)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.Categories.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        entity.Update(data.Name, data.Slug);
        await db.SaveChangesAsync(cancellationToken);
        categoryCache.Invalidate();
        return true;
    }

    public async Task<bool> ToggleCategoryAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.Categories.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        entity.ToggleActive();
        await db.SaveChangesAsync(cancellationToken);
        categoryCache.Invalidate();
        return true;
    }

    public async Task<IReadOnlyList<AdminProduct>> GetProductsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Products.AsNoTracking().OrderBy(x => x.Name)
            .Select(x => new AdminProduct(
                x.Id, x.Name, x.Slug, x.Description, x.Price, x.Stock,
                x.ImageUrl, x.CategoryId, x.Category.Name, x.IsActive, x.ImagePublicId))
            .ToListAsync(cancellationToken);
    }

    public async Task<AdminProduct?> GetProductAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Products.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new AdminProduct(
                x.Id, x.Name, x.Slug, x.Description, x.Price, x.Stock,
                x.ImageUrl, x.CategoryId, x.Category.Name, x.IsActive, x.ImagePublicId))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<AdminProduct> CreateProductAsync(SaveProductData data, CancellationToken cancellationToken = default)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await EnsureActiveCategoryAsync(db, data.CategoryId, cancellationToken);
        var entity = Product.Create(
            data.Name, data.Slug, data.Description, data.Price, data.Stock,
            data.ImageUrl, data.CategoryId);
        db.Products.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return await GetProductAsync(entity.Id, cancellationToken)
            ?? throw new InvalidOperationException("No se pudo leer el producto creado.");
    }

    public async Task<bool> UpdateProductAsync(Guid id, SaveProductData data, CancellationToken cancellationToken = default)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.Products.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        await EnsureActiveCategoryAsync(db, data.CategoryId, cancellationToken);
        entity.Update(
            data.Name, data.Slug, data.Description, data.Price, data.Stock,
            data.ImageUrl, data.CategoryId);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ToggleProductAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.Products.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        entity.ToggleActive();
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> UpdateProductImageAsync(
        Guid id,
        string? imageUrl,
        string? imagePublicId,
        CancellationToken cancellationToken = default)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.Products.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        entity.UpdateImage(imageUrl, imagePublicId);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static async Task EnsureActiveCategoryAsync(
        CatalogDbContext db,
        Guid categoryId,
        CancellationToken cancellationToken)
    {
        if (!await db.Categories.AnyAsync(
                x => x.Id == categoryId && x.IsActive, cancellationToken))
        {
            throw new InvalidOperationException(
                "La categoría seleccionada no existe o está inactiva.");
        }
    }
}
