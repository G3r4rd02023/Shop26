namespace Shop.Modules.Catalog.Domain.Entities;

public sealed class Product
{
    private Product()
    {
    }

    private Product(
        Guid id,
        string name,
        string slug,
        string description,
        decimal price,
        int stock,
        string? imageUrl,
        Guid categoryId)
    {
        Id = id;
        Name = name;
        Slug = slug;
        Description = description;
        Price = price;
        Stock = stock;
        ImageUrl = imageUrl;
        CategoryId = categoryId;
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public int Stock { get; private set; }
    public string? ImageUrl { get; private set; }
    public Guid CategoryId { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public Category Category { get; private set; } = null!;

    public static Product Create(
        string name,
        string slug,
        string description,
        decimal price,
        int stock,
        string? imageUrl,
        Guid categoryId,
        Guid? id = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("El nombre del producto es obligatorio.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(slug))
        {
            throw new ArgumentException("El slug del producto es obligatorio.", nameof(slug));
        }

        if (price <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(price), "El precio debe ser mayor que cero.");
        }

        if (stock < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(stock), "El stock no puede ser negativo.");
        }

        if (categoryId == Guid.Empty)
        {
            throw new ArgumentException("La categoría es obligatoria.", nameof(categoryId));
        }

        return new Product(
            id ?? Guid.NewGuid(),
            name.Trim(),
            slug.Trim().ToLowerInvariant(),
            description.Trim(),
            decimal.Round(price, 2),
            stock,
            string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim(),
            categoryId);
    }

    public void Deactivate() => IsActive = false;

    public void Update(
        string name,
        string slug,
        string description,
        decimal price,
        int stock,
        string? imageUrl,
        Guid categoryId)
    {
        Validate(name, slug, price, stock, categoryId);
        Name = name.Trim();
        Slug = slug.Trim().ToLowerInvariant();
        Description = description.Trim();
        Price = decimal.Round(price, 2);
        Stock = stock;
        ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim();
        CategoryId = categoryId;
    }

    public void ToggleActive() => IsActive = !IsActive;

    private static void Validate(
        string name,
        string slug,
        decimal price,
        int stock,
        Guid categoryId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("El nombre del producto es obligatorio.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(slug))
        {
            throw new ArgumentException("El slug del producto es obligatorio.", nameof(slug));
        }

        if (price <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(price), "El precio debe ser mayor que cero.");
        }

        if (stock < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(stock), "El stock no puede ser negativo.");
        }

        if (categoryId == Guid.Empty)
        {
            throw new ArgumentException("La categoría es obligatoria.", nameof(categoryId));
        }
    }
}
