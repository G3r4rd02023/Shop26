using Shop.Modules.Catalog.Domain.Entities;

namespace Shop.UnitTests;

public sealed class ProductTests
{
    [Fact]
    public void Crear_producto_redondea_precio_y_normaliza_slug()
    {
        var product = Product.Create(
            " Auriculares ",
            "AURICULARES",
            "Descripción",
            59.999m,
            3,
            null,
            Guid.NewGuid());

        Assert.Equal("Auriculares", product.Name);
        Assert.Equal("auriculares", product.Slug);
        Assert.Equal(60.00m, product.Price);
        Assert.Equal(3, product.Stock);
    }

    [Fact]
    public void Crear_producto_rechaza_precio_no_positivo()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            Product.Create(
                "Producto",
                "producto",
                "Descripción",
                0,
                1,
                null,
                Guid.NewGuid()));

        Assert.Equal("price", exception.ParamName);
    }

    [Fact]
    public void Crear_producto_rechaza_stock_negativo()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            Product.Create(
                "Producto",
                "producto",
                "Descripción",
                10,
                -1,
                null,
                Guid.NewGuid()));

        Assert.Equal("stock", exception.ParamName);
    }
}
