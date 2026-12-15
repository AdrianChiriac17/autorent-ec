using AutoRent.Application.Abstractions;

namespace AutoRent.Infrastructure.Storage;

/// <summary>
/// Local disk fallback for image uploads when Supabase Storage is not configured (offline dev / CI / tests).
/// </summary>
public sealed class LocalImageStorage(StorageOptions options) : IImageStorage
{
    private const string UrlPrefix = "/uploads/";

    public async Task<StoredImageResult> UploadCarModelImageAsync(
        long carModelId,
        Stream content,
        string contentType,
        CancellationToken ct = default)
    {
        var validated = await ImageFileValidator.ReadAndValidateAsync(content, contentType, ct);
        var objectKey = ImageFileValidator.BuildCarModelObjectKey(carModelId, validated.Extension);

        var rootFull = Path.GetFullPath(options.LocalRoot);
        var targetFull = Path.GetFullPath(Path.Combine(rootFull, objectKey.Replace('/', Path.DirectorySeparatorChar)));
        EnsureInsideRoot(rootFull, targetFull);

        var directory = Path.GetDirectoryName(targetFull);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await File.WriteAllBytesAsync(targetFull, validated.Bytes, ct);
        return new StoredImageResult($"{UrlPrefix}{objectKey}", objectKey);
    }

    public Task DeleteAsync(string imageUrl, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(imageUrl) ||
            !imageUrl.StartsWith(UrlPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return Task.CompletedTask;
        }

        var relative = imageUrl[UrlPrefix.Length..].TrimStart('/');
        if (string.IsNullOrWhiteSpace(relative))
        {
            return Task.CompletedTask;
        }

        var rootFull = Path.GetFullPath(options.LocalRoot);
        var targetFull = Path.GetFullPath(Path.Combine(rootFull, relative.Replace('/', Path.DirectorySeparatorChar)));
        if (IsInsideRoot(rootFull, targetFull) && File.Exists(targetFull))
        {
            File.Delete(targetFull);
        }

        return Task.CompletedTask;
    }

    private static void EnsureInsideRoot(string rootFull, string targetFull)
    {
        if (!IsInsideRoot(rootFull, targetFull))
        {
            throw new InvalidOperationException("Resolved upload path escapes the configured storage root.");
        }
    }

    private static bool IsInsideRoot(string rootFull, string targetFull)
    {
        var normalizedRoot = rootFull.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
        return targetFull.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase);
    }
}
