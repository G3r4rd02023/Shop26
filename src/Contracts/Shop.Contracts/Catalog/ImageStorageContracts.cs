namespace Shop.Contracts.Catalog;

public sealed record ImageUploadResult(string Url, string PublicId);

public interface IImageStorage
{
    bool IsConfigured { get; }

    Task<ImageUploadResult> UploadAsync(
        Stream content,
        string fileName,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        string publicId,
        CancellationToken cancellationToken = default);

    string? ExtractPublicId(string imageUrl);
}
