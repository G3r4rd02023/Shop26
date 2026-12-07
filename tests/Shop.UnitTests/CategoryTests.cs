using Shop.Modules.Catalog.Domain.Entities;

namespace Shop.UnitTests;

public sealed class CategoryTests
{
    [Fact]
    public void Actualizar_categoria_normaliza_nombre_y_slug()
    {
        var category = Category.Create("Tecnología", "tecnologia");

        category.Update(" Hogar ", "HOGAR");

        Assert.Equal("Hogar", category.Name);
        Assert.Equal("hogar", category.Slug);
        Assert.True(category.IsActive);
    }

    [Fact]
    public void Alternar_categoria_cambia_su_estado()
    {
        var category = Category.Create("Tecnología", "tecnologia");

        category.ToggleActive();

        Assert.False(category.IsActive);
    }
}
