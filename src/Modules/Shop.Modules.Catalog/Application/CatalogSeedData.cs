using Microsoft.EntityFrameworkCore;
using Shop.Modules.Catalog.Domain.Entities;
using Shop.Modules.Catalog.Infrastructure;

namespace Shop.Modules.Catalog.Application;

public static class CatalogSeedData
{
    public static async Task SeedAsync(
        CatalogDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        if (await dbContext.Categories.AnyAsync(cancellationToken))
        {
            return;
        }

        var tecnologia = Category.Create("Tecnología", "tecnologia", Guid.Parse("10000000-0000-0000-0000-000000000001"));
        var hogar = Category.Create("Hogar", "hogar", Guid.Parse("10000000-0000-0000-0000-000000000002"));
        var oficina = Category.Create("Oficina", "oficina", Guid.Parse("10000000-0000-0000-0000-000000000003"));

        dbContext.Categories.AddRange(tecnologia, hogar, oficina);
        dbContext.Products.AddRange(
            Product.Create("Auriculares inalámbricos", "auriculares-inalambricos", "Sonido nítido y batería de larga duración para tu día.", 59.90m, 18, "https://picsum.photos/seed/auriculares/640/480", tecnologia.Id, Guid.Parse("20000000-0000-0000-0000-000000000001")),
            Product.Create("Teclado mecánico compacto", "teclado-mecanico-compacto", "Teclado compacto con iluminación y switches silenciosos.", 89.00m, 12, "https://picsum.photos/seed/teclado/640/480", tecnologia.Id, Guid.Parse("20000000-0000-0000-0000-000000000002")),
            Product.Create("Ratón ergonómico", "raton-ergonomico", "Diseñado para trabajar cómodamente durante todo el día.", 34.50m, 25, "https://picsum.photos/seed/raton/640/480", tecnologia.Id, Guid.Parse("20000000-0000-0000-0000-000000000003")),
            Product.Create("Lámpara de escritorio LED", "lampara-escritorio-led", "Iluminación regulable para estudiar o trabajar.", 42.75m, 9, "https://picsum.photos/seed/lampara/640/480", hogar.Id, Guid.Parse("20000000-0000-0000-0000-000000000004")),
            Product.Create("Organizador de cables", "organizador-cables", "Mantén tu escritorio ordenado y sin cables a la vista.", 12.90m, 40, "https://picsum.photos/seed/cables/640/480", hogar.Id, Guid.Parse("20000000-0000-0000-0000-000000000005")),
            Product.Create("Taza térmica", "taza-termica", "Conserva tus bebidas calientes durante más tiempo.", 24.95m, 16, "https://picsum.photos/seed/taza/640/480", hogar.Id, Guid.Parse("20000000-0000-0000-0000-000000000006")),
            Product.Create("Cuaderno premium", "cuaderno-premium", "Cuaderno de tapa dura con papel de alta calidad.", 15.50m, 30, "https://picsum.photos/seed/cuaderno/640/480", oficina.Id, Guid.Parse("20000000-0000-0000-0000-000000000007")),
            Product.Create("Bolígrafo de tinta gel", "boligrafo-tinta-gel", "Escritura suave y precisa para tus notas diarias.", 4.80m, 75, "https://picsum.photos/seed/boligrafo/640/480", oficina.Id, Guid.Parse("20000000-0000-0000-0000-000000000008")),
            Product.Create("Soporte para portátil", "soporte-portatil", "Eleva la pantalla y mejora tu postura de trabajo.", 38.00m, 14, "https://picsum.photos/seed/soporte/640/480", oficina.Id, Guid.Parse("20000000-0000-0000-0000-000000000009")),
            Product.Create("Mochila urbana", "mochila-urbana", "Mochila resistente con compartimento acolchado.", 64.99m, 7, "https://picsum.photos/seed/mochila/640/480", oficina.Id, Guid.Parse("20000000-0000-0000-0000-000000000010")));

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
