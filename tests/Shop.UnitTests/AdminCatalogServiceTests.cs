using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Shop.Contracts.Catalog;
using Shop.Modules.Catalog.Application;
using Shop.Modules.Catalog.Infrastructure;

namespace Shop.UnitTests;

public sealed class AdminCatalogServiceTests
{
    [Fact]
    public async Task Crear_categoria_y_producto_los_persiste_con_sus_datos()
    {
        var service = CrearServicio();

        var categoria = await service.CreateCategoryAsync(
            new SaveCategoryData(" Tecnología ", "TECNOLOGIA"));
        var producto = await service.CreateProductAsync(
            new SaveProductData(
                "Auriculares",
                "AURICULARES",
                "Sonido nítido",
                59.999m,
                5,
                "https://example.com/foto.jpg",
                categoria.Id));

        Assert.Equal("Tecnología", categoria.Name);
        Assert.Equal("tecnologia", categoria.Slug);
        Assert.Equal("auriculares", producto.Slug);
        Assert.Equal(60.00m, producto.Price);
        Assert.Equal("Tecnología", producto.CategoryName);
        Assert.True(producto.IsActive);
    }

    [Fact]
    public async Task Editar_y_alternar_categoria_actualiza_el_listado()
    {
        var service = CrearServicio();
        var categoria = await service.CreateCategoryAsync(new SaveCategoryData("Hogar", "hogar"));

        var actualizada = await service.UpdateCategoryAsync(
            categoria.Id,
            new SaveCategoryData("Hogar y cocina", "HOGAR-COCINA"));
        var alternada = await service.ToggleCategoryAsync(categoria.Id);

        var listado = await service.GetCategoriesAsync();
        Assert.True(actualizada);
        Assert.True(alternada);
        var guardada = Assert.Single(listado);
        Assert.Equal("Hogar y cocina", guardada.Name);
        Assert.Equal("hogar-cocina", guardada.Slug);
        Assert.False(guardada.IsActive);
    }

    [Fact]
    public async Task Editar_y_alternar_producto_actualiza_sus_datos()
    {
        var service = CrearServicio();
        var categoria = await service.CreateCategoryAsync(new SaveCategoryData("Hogar", "hogar"));
        var producto = await service.CreateProductAsync(
            new SaveProductData("Lámpara", "lampara", "Luz cálida", 10m, 3, null, categoria.Id));

        var actualizado = await service.UpdateProductAsync(
            producto.Id,
            new SaveProductData(
                "Lámpara de mesa",
                "LAMPARA-MESA",
                "Luz cálida regulable",
                15.5m,
                9,
                "https://example.com/lampara.jpg",
                categoria.Id));
        var alternado = await service.ToggleProductAsync(producto.Id);

        var guardado = await service.GetProductAsync(producto.Id);
        Assert.True(actualizado);
        Assert.True(alternado);
        Assert.NotNull(guardado);
        Assert.Equal("Lámpara de mesa", guardado!.Name);
        Assert.Equal(15.5m, guardado.Price);
        Assert.Equal(9, guardado.Stock);
        Assert.False(guardado.IsActive);
    }

    [Fact]
    public async Task Actualizar_datos_sin_cambiar_la_url_conserva_el_public_id_de_la_imagen()
    {
        var service = CrearServicio();
        var categoria = await service.CreateCategoryAsync(new SaveCategoryData("Hogar", "hogar"));
        var imageUrl = "https://res.cloudinary.com/demo/image/upload/producto.jpg";
        var producto = await service.CreateProductAsync(
            new SaveProductData("Lámpara", "lampara", "Luz cálida", 10m, 3, imageUrl, categoria.Id));
        await service.UpdateProductImageAsync(producto.Id, imageUrl, "productos/lampara");

        await service.UpdateProductAsync(
            producto.Id,
            new SaveProductData(
                "Lámpara de mesa", "lampara", "Luz cálida", 10m, 3, imageUrl, categoria.Id));

        var guardado = await service.GetProductAsync(producto.Id);
        Assert.Equal("productos/lampara", guardado!.ImagePublicId);
    }

    [Fact]
    public async Task Cambiar_la_url_de_imagen_limpia_el_public_id_anterior()
    {
        var service = CrearServicio();
        var categoria = await service.CreateCategoryAsync(new SaveCategoryData("Hogar", "hogar"));
        var producto = await service.CreateProductAsync(
            new SaveProductData(
                "Lámpara",
                "lampara",
                "Luz cálida",
                10m,
                3,
                "https://res.cloudinary.com/demo/image/upload/producto.jpg",
                categoria.Id));
        await service.UpdateProductImageAsync(
            producto.Id,
            producto.ImageUrl,
            "productos/lampara");

        await service.UpdateProductAsync(
            producto.Id,
            new SaveProductData(
                "Lámpara", "lampara", "Luz cálida", 10m, 3,
                "https://example.com/nueva-imagen.jpg", categoria.Id));

        var guardado = await service.GetProductAsync(producto.Id);
        Assert.Null(guardado!.ImagePublicId);
    }

    [Fact]
    public async Task No_permite_crear_producto_en_categoria_inactiva()
    {
        var service = CrearServicio();
        var categoria = await service.CreateCategoryAsync(new SaveCategoryData("Hogar", "hogar"));
        await service.ToggleCategoryAsync(categoria.Id);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateProductAsync(
                new SaveProductData("Lámpara", "lampara", "Luz", 10m, 1, null, categoria.Id)));

        Assert.Contains("inactiva", exception.Message);
        Assert.Empty(await service.GetProductsAsync());
    }

    [Fact]
    public async Task Devuelve_falso_si_la_categoria_no_existe()
    {
        var service = CrearServicio();

        Assert.False(await service.UpdateCategoryAsync(
            Guid.NewGuid(), new SaveCategoryData("X", "x")));
        Assert.False(await service.ToggleCategoryAsync(Guid.NewGuid()));
        Assert.False(await service.UpdateProductAsync(
            Guid.NewGuid(),
            new SaveProductData("X", "x", "x", 1m, 1, null, Guid.NewGuid())));
    }

    private static AdminCatalogService CrearServicio()
    {
        var databaseName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<CatalogDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;
        var factory = new InMemoryFactory(options);
        var cache = new MemoryCache(new MemoryCacheOptions());
        return new AdminCatalogService(factory, new CategoryCache(cache, factory));
    }

    private sealed class InMemoryFactory(DbContextOptions<CatalogDbContext> options)
        : IDbContextFactory<CatalogDbContext>
    {
        public CatalogDbContext CreateDbContext() => new(options);

        public Task<CatalogDbContext> CreateDbContextAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult(CreateDbContext());
    }
}
