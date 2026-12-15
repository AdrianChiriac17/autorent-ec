using System.Globalization;
using AutoRent.Application.Common;

namespace AutoRent.Infrastructure.Storage;

internal sealed record ValidatedImagePayload(byte[] Bytes, string ContentType, string Extension);

internal static class ImageFileValidator
{
    public const int MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

    public static async Task<ValidatedImagePayload> ReadAndValidateAsync(
        Stream content,
        string contentType,
        CancellationToken ct)
    {
        var normalizedType = (contentType ?? string.Empty).Split(';', 2)[0].Trim().ToLowerInvariant();
        if (normalizedType is not ("image/jpeg" or "image/png" or "image/webp"))
        {
            throw AppException.Validation(
                "storage.unsupported_media_type",
                "Only JPEG, PNG, and WebP images are allowed.");
        }

        using var buffer = new MemoryStream();
        var chunk = new byte[16 * 1024];
        var totalRead = 0;
        while (true)
        {
            var read = await content.ReadAsync(chunk, ct);
            if (read == 0)
            {
                break;
            }

            totalRead += read;
            if (totalRead > MaxFileSizeBytes)
            {
                throw AppException.Validation(
                    "storage.file_too_large",
                    "Image file must be 5 MB or smaller.");
            }

            buffer.Write(chunk, 0, read);
        }

        var bytes = buffer.ToArray();
        if (bytes.Length == 0)
        {
            throw AppException.Validation("storage.empty_file", "Uploaded image file is empty.");
        }

        var detected = DetectImageFormat(bytes);
        if (detected is null || !string.Equals(detected.Value.ContentType, normalizedType, StringComparison.Ordinal))
        {
            throw AppException.Validation(
                "storage.invalid_image_signature",
                "File content does not match a valid JPEG, PNG, or WebP image.");
        }

        return new ValidatedImagePayload(bytes, detected.Value.ContentType, detected.Value.Extension);
    }

    public static string BuildCarModelObjectKey(long carModelId, string extension) =>
        string.Format(
            CultureInfo.InvariantCulture,
            "models/{0}/{1}.{2}",
            carModelId,
            Guid.NewGuid().ToString("N"),
            extension);

    private static (string ContentType, string Extension)? DetectImageFormat(ReadOnlySpan<byte> bytes)
    {
        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (bytes.Length >= 8 &&
            bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 &&
            bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A)
        {
            return ("image/png", "png");
        }

        // JPEG: FF D8 FF
        if (bytes.Length >= 3 &&
            bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
        {
            return ("image/jpeg", "jpg");
        }

        // WebP: RIFF....WEBP
        if (bytes.Length >= 12 &&
            bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46 &&
            bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50)
        {
            return ("image/webp", "webp");
        }

        return null;
    }
}
