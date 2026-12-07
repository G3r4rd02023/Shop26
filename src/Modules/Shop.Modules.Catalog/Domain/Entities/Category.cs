namespace Shop.Modules.Catalog.Domain.Entities;

public sealed class Category
{
    private Category()
    {
    }

    private Category(Guid id, string name, string slug)
    {
        Id = id;
        Name = name;
        Slug = slug;
        IsActive = true;
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }

    public ICollection<Product> Products { get; private set; } = new List<Product>();

    public static Category Create(string name, string slug, Guid? id = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("El nombre de la categoría es obligatorio.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(slug))
        {
            throw new ArgumentException("El slug de la categoría es obligatorio.", nameof(slug));
        }

        return new Category(id ?? Guid.NewGuid(), name.Trim(), slug.Trim().ToLowerInvariant());
    }

    public void Update(string name, string slug)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("El nombre de la categoría es obligatorio.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(slug))
        {
            throw new ArgumentException("El slug de la categoría es obligatorio.", nameof(slug));
        }

        Name = name.Trim();
        Slug = slug.Trim().ToLowerInvariant();
    }

    public void ToggleActive() => IsActive = !IsActive;
}
