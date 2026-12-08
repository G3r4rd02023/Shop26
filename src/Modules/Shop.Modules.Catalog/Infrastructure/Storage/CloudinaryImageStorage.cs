using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shop.Contracts.Catalog;
using ContractImageUploadResult = Shop.Contracts.Catalog.ImageUploadResult;

namespace Shop.Modules.Catalog.Infrastructure.Storage;

public sealed class CloudinaryImageStorage : IImageStorage
{
    private readonly CloudinaryOptions options;
    private readonly Cloudinary? cloudinary;
    private readonly ILogger<CloudinaryImageStorage> logger;

    public CloudinaryImageStorage(
        IOptions<CloudinaryOptions> options,
        ILogger<CloudinaryImageStorage> logger)
    {
        this.options = options.Value;
        this.logger = logger;

        if (this.options.IsConfigured)
        {
            cloudinary = new Cloudinary(new Account(
                this.options.CloudName,
                this.options.ApiKey,
                this.options.ApiSecret))
            {
                Api = { Secure = true }
            };
        }
        else
        {
            logger.LogWarning(
                "Cloudinary no está configurado. La subida de imágenes permanecerá deshabilitada.");
        }
    }

    public bool IsConfigured => cloudinary is not null;

    public async Task<ContractImageUploadResult> UploadAsync(
        Stream content,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        if (cloudinary is null)
        {
            throw new InvalidOperationException("Cloudinary no está configurado.");
        }

        if (content.Length > options.MaxFileSizeBytes)
        {
            throw new InvalidOperationException("La imagen no puede superar los 5 MB.");
        }

        var uploadParams = new ImageUploadParams
        {
            File = new FileDescription(fileName, content),
            Folder = options.Folder,
            UniqueFilename = true,
            UseFilename = true,
            Transformation = new Transformation()
                .Width(800)
                .Height(600)
                .Crop("limit")
        };

        var result = await cloudinary.UploadAsync(uploadParams, cancellationToken);
        if (result.Error is not null || result.SecureUrl is null)
        {
            var detalle = result.Error?.Message ?? "Cloudinary no devolvió una URL segura.";
            logger.LogError("Cloudinary rechazó la subida de {FileName}: {Detalle}.", fileName, detalle);

            if (EsErrorDeCredenciales(detalle))
            {
                throw new InvalidOperationException(
                    "Cloudinary rechazó las credenciales configuradas. " +
                    "Revisa CloudName, ApiKey y ApiSecret en la configuración.");
            }

            throw new InvalidOperationException($"Cloudinary no pudo subir la imagen: {detalle}");
        }

        return new ContractImageUploadResult(
            result.SecureUrl.AbsoluteUri,
            result.PublicId);
    }

    public async Task DeleteAsync(
        string publicId,
        CancellationToken cancellationToken = default)
    {
        if (cloudinary is null || string.IsNullOrWhiteSpace(publicId))
        {
            return;
        }

        var result = await cloudinary.DestroyAsync(
            new DeletionParams(publicId)
            {
                ResourceType = ResourceType.Image,
                Invalidate = true
            });

        if (result.Error is not null &&
            !string.Equals(result.Result, "not found", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogError(
                "Cloudinary no pudo eliminar la imagen {PublicId}: {Error}.",
                publicId,
                result.Error.Message);
        }
    }

    private static bool EsErrorDeCredenciales(string detalle) =>
        detalle.Contains("Invalid Signature", StringComparison.OrdinalIgnoreCase) ||
        detalle.Contains("Invalid credentials", StringComparison.OrdinalIgnoreCase) ||
        detalle.Contains("api_secret", StringComparison.OrdinalIgnoreCase) ||
        detalle.Contains("api_key", StringComparison.OrdinalIgnoreCase);

    public string? ExtractPublicId(string imageUrl)    {
        if (!Uri.TryCreate(imageUrl, UriKind.Absolute, out var uri))
        {
            return null;
        }

        var marker = "/upload/";
        var index = uri.AbsolutePath.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
        {
            return null;
        }

        var path = uri.AbsolutePath[(index + marker.Length)..].Trim('/');
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries).ToList();
        if (segments.Count == 0)
        {
            return null;
        }

        if (segments[0].StartsWith("v", StringComparison.OrdinalIgnoreCase) &&
            segments[0].Skip(1).All(char.IsDigit))
        {
            segments.RemoveAt(0);
        }

        if (segments.Count == 0)
        {
            return null;
        }

        var last = segments[^1];
        segments[^1] = Path.GetFileNameWithoutExtension(last);
        return string.Join('/', segments);
    }
}
