using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shop.Modules.Catalog.Infrastructure.Storage;

namespace Shop.UnitTests;

public sealed class CloudinaryImageStorageTests
{
    [Fact]
    public void Extrae_el_public_id_de_una_url_segura_de_cloudinary()
    {
        var storage = CrearStorage();

        var publicId = storage.ExtractPublicId(
            "https://res.cloudinary.com/demo/image/upload/v1730000000/tiendamodular/productos/teclado_abc.jpg");

        Assert.Equal("tiendamodular/productos/teclado_abc", publicId);
    }

    [Fact]
    public void Devuelve_null_para_una_url_externa()
    {
        var storage = CrearStorage();

        Assert.Null(storage.ExtractPublicId("https://example.com/imagen.jpg"));
    }

    [Fact]
    public void Reporta_no_configurado_si_falta_una_credencial()
    {
        var options = Options.Create(new CloudinaryOptions
        {
            CloudName = "demo",
            ApiKey = "api-key"
        });
        var storage = new CloudinaryImageStorage(
            options,
            NullLogger<CloudinaryImageStorage>.Instance);

        Assert.False(storage.IsConfigured);
    }

    [Fact]
    public async Task Rechaza_un_archivo_mayor_de_5_mb()
    {
        var storage = CrearStorage();
        await using var contenido = new MemoryStream(new byte[5 * 1024 * 1024 + 1]);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            storage.UploadAsync(contenido, "imagen.jpg"));

        Assert.Contains("5 MB", exception.Message);
    }

    private static CloudinaryImageStorage CrearStorage() =>
        new(
            Options.Create(new CloudinaryOptions
            {
                CloudName = "demo",
                ApiKey = "api-key",
                ApiSecret = "api-secret"
            }),
            NullLogger<CloudinaryImageStorage>.Instance);
}
