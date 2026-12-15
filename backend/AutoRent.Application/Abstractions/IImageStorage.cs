namespace AutoRent.Application.Abstractions;

public sealed record StoredImageResult(string Url, string StorageKey);

/// <summary>
/// Persists uploaded car model images (Supabase Storage in cloud setups, local disk fallback offline/in tests).
/// </summary>
public interface IImageStorage
{
    Task<StoredImageResult> UploadCarModelImageAsync(
        long carModelId,
        Stream content,
        string contentType,
        CancellationToken ct = default);

    Task DeleteAsync(string imageUrl, CancellationToken ct = default);
}
