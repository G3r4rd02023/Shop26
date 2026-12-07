using Microsoft.EntityFrameworkCore;
using Shop.BuildingBlocks.Events;
using Shop.BuildingBlocks.Results;
using Shop.Contracts.Cart;
using Shop.Contracts.Catalog;
using Shop.Modules.Cart.Domain.Entities;
using Shop.Modules.Cart.Infrastructure;
using CartEntity = Shop.Modules.Cart.Domain.Entities.Cart;

namespace Shop.Modules.Cart.Application;

public sealed class CartService(
    IDbContextFactory<CartDbContext> dbContextFactory,
    IProductReader productReader,
    IIntegrationEventBus eventBus) : ICartReader
{
    public async Task<Result<CartView>> AddAsync(
        string token,
        Guid productId,
        int quantity,
        CancellationToken cancellationToken = default)
    {
        if (quantity is < 1 or > 99)
        {
            return Result<CartView>.Failure("La cantidad debe estar entre 1 y 99.");
        }

        var product = await productReader.GetByIdAsync(productId, cancellationToken);
        if (product is null || !product.IsActive)
        {
            return Result<CartView>.Failure("El producto no está disponible.");
        }

        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var cart = await GetOrCreateCartAsync(db, token, cancellationToken);
        var line = cart.FindLine(productId);
        var requestedQuantity = (line?.Quantity ?? 0) + quantity;

        if (requestedQuantity > 99)
        {
            return Result<CartView>.Failure("La cantidad máxima por producto es 99.");
        }

        if (requestedQuantity > product.Stock)
        {
            return Result<CartView>.Failure(
                $"Solo hay {product.Stock} unidad(es) disponibles de este producto.");
        }

        if (line is null)
        {
            var newLine = CartLine.Create(
                cart.Id,
                product.Id,
                product.Name,
                product.Price,
                quantity);

            // Se registra explícitamente como Added: al descubrirse a través de la
            // colección de un carrito ya existente, EF la marcaría como Modified
            // (su clave Guid ya tiene valor) e intentaría un UPDATE inexistente.
            cart.Lines.Add(newLine);
            db.CartLines.Add(newLine);
        }
        else
        {
            line.Increase(quantity);
        }

        cart.Touch();
        await db.SaveChangesAsync(cancellationToken);
        await eventBus.PublishAsync(
            new ProductReserved(token, productId, quantity, DateTime.UtcNow),
            cancellationToken);

        return Result<CartView>.Success(ToView(cart));
    }

    public async Task<Result<CartView>> UpdateQuantityAsync(
        string token,
        Guid lineId,
        int quantity,
        CancellationToken cancellationToken = default)
    {
        if (quantity is < 1 or > 99)
        {
            return Result<CartView>.Failure("La cantidad debe estar entre 1 y 99.");
        }

        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var cart = await FindCartAsync(db, token, cancellationToken);
        var line = cart?.Lines.SingleOrDefault(item => item.Id == lineId);
        if (cart is null || line is null)
        {
            return Result<CartView>.Failure("La línea del carrito no existe.");
        }

        var product = await productReader.GetByIdAsync(line.ProductId, cancellationToken);
        if (product is null || !product.IsActive)
        {
            return Result<CartView>.Failure("El producto ya no está disponible.");
        }

        if (quantity > product.Stock)
        {
            return Result<CartView>.Failure(
                $"Solo hay {product.Stock} unidad(es) disponibles de este producto.");
        }

        line.ChangeQuantity(quantity);
        cart.Touch();
        await db.SaveChangesAsync(cancellationToken);
        return Result<CartView>.Success(ToView(cart));
    }

    public async Task<Result<CartView>> RemoveAsync(
        string token,
        Guid lineId,
        CancellationToken cancellationToken = default)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var cart = await FindCartAsync(db, token, cancellationToken);
        var line = cart?.Lines.SingleOrDefault(item => item.Id == lineId);
        if (cart is null || line is null)
        {
            return Result<CartView>.Failure("La línea del carrito no existe.");
        }

        cart.Lines.Remove(line);
        db.CartLines.Remove(line);
        cart.Touch();
        await db.SaveChangesAsync(cancellationToken);
        return Result<CartView>.Success(ToView(cart));
    }

    public async Task<CartView> ClearAsync(
        string token,
        CancellationToken cancellationToken = default)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var cart = await LoadCartAsync(db, token, cancellationToken);
        if (cart is null)
        {
            return EmptyView(token);
        }

        db.CartLines.RemoveRange(cart.Lines);
        cart.Lines.Clear();
        cart.Touch();
        await db.SaveChangesAsync(cancellationToken);
        return ToView(cart);
    }

    public async Task<CartSnapshot> GetAsync(
        string cartToken,
        CancellationToken cancellationToken = default)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var cart = await FindCartAsync(db, cartToken, cancellationToken);
        if (cart is null)
        {
            return new CartSnapshot(Guid.Empty, cartToken, [], 0);
        }

        var view = ToView(cart);
        return new CartSnapshot(
            view.Id,
            view.Token,
            view.Lines.Select(line => new CartLineSnapshot(
                line.Id,
                line.ProductId,
                line.ProductName,
                line.UnitPrice,
                line.Quantity,
                line.Total)).ToList(),
            view.Total);
    }

    public async Task<CartView> GetViewAsync(
        string token,
        CancellationToken cancellationToken = default)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var cart = await FindCartAsync(db, token, cancellationToken);
        return cart is null ? EmptyView(token) : ToView(cart);
    }

    private static async Task<CartEntity> GetOrCreateCartAsync(
        CartDbContext db,
        string token,
        CancellationToken cancellationToken)
    {
        var cart = await LoadCartAsync(db, token, cancellationToken);
        if (cart is not null)
        {
            if (cart.ExpiresAt <= DateTime.UtcNow)
            {
                db.CartLines.RemoveRange(cart.Lines);
                cart.Lines.Clear();
                cart.Touch();
            }

            return cart;
        }

        cart = CartEntity.Create(token);
        db.Carts.Add(cart);
        return cart;
    }

    private static Task<CartEntity?> LoadCartAsync(
        CartDbContext db,
        string token,
        CancellationToken cancellationToken) =>
        db.Carts
            .Include(cart => cart.Lines)
            .SingleOrDefaultAsync(cart => cart.CartToken == token, cancellationToken);

    private static Task<CartEntity?> FindCartAsync(
        CartDbContext db,
        string token,
        CancellationToken cancellationToken) =>
        db.Carts
            .Include(cart => cart.Lines)
            .SingleOrDefaultAsync(
                cart => cart.CartToken == token && cart.ExpiresAt > DateTime.UtcNow,
                cancellationToken);

    private static CartView ToView(CartEntity cart) =>
        new(
            cart.Id,
            cart.CartToken,
            cart.Lines
                .OrderBy(line => line.ProductName)
                .Select(line => new CartLineView(
                    line.Id,
                    line.ProductId,
                    line.ProductName,
                    line.UnitPrice,
                    line.Quantity,
                    line.Total))
                .ToList(),
            cart.Lines.Sum(line => line.Total));

    private static CartView EmptyView(string token) =>
        new(Guid.Empty, token, [], 0);
}
