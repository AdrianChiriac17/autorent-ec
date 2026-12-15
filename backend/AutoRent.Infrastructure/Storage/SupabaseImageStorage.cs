using System.Net;
using System.Net.Http.Headers;
using AutoRent.Application.Abstractions;
using AutoRent.Application.Common;

namespace AutoRent.Infrastructure.Storage;

/// <summary>
/// Uploads and deletes car model images directly against Supabase Storage's REST API
/// using a server-side secret key (<c>sb_secret_*</c> or legacy <c>service_role</c>).
/// </summary>
public sealed class SupabaseImageStorage(HttpClient httpClient, StorageOptions options) : IImageStorage
{
    public async Task<StoredImageResult> UploadCarModelImageAsync(
        long carModelId,
        Stream content,
        string contentType,
        CancellationToken ct = default)
    {
        if (!options.IsSupabaseConfigured)
        {
            throw AppException.BusinessRule(
                "storage.not_configured",
                "Supabase Storage is not configured. Set SUPABASE_URL and SUPABASE_SECRET_KEY.");
        }

        var validated = await ImageFileValidator.ReadAndValidateAsync(content, contentType, ct);
        var objectKey = ImageFileValidator.BuildCarModelObjectKey(carModelId, validated.Extension);

        var uploadUrl = $"{options.SupabaseUrl}/storage/v1/object/{options.SupabaseBucket}/{objectKey}";
        using var request = new HttpRequestMessage(HttpMethod.Post, uploadUrl);
        AttachAuthHeaders(request);
        request.Headers.Add("x-upsert", "true");
        request.Content = new ByteArrayContent(validated.Bytes);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue(validated.ContentType);

        using var response = await httpClient.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw AppException.BusinessRule(
                "storage.upload_failed",
                $"Supabase Storage upload failed ({(int)response.StatusCode}): {body}");
        }

        var publicUrl = $"{PublicPrefix}{objectKey}";
        return new StoredImageResult(publicUrl, objectKey);
    }

    public async Task DeleteAsync(string imageUrl, CancellationToken ct = default)
    {
        if (!options.IsSupabaseConfigured || string.IsNullOrWhiteSpace(imageUrl))
        {
            return;
        }

        if (!imageUrl.StartsWith(PublicPrefix, StringComparison.OrdinalIgnoreCase))
        {
            // Seeded local assets (/images/cars/...) or external URLs are not owned by this bucket.
            return;
        }

        var objectKey = imageUrl[PublicPrefix.Length..].TrimStart('/');
        if (string.IsNullOrWhiteSpace(objectKey))
        {
            return;
        }

        var deleteUrl = $"{options.SupabaseUrl}/storage/v1/object/{options.SupabaseBucket}/{objectKey}";
        using var request = new HttpRequestMessage(HttpMethod.Delete, deleteUrl);
        AttachAuthHeaders(request);

        using var response = await httpClient.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode && response.StatusCode != HttpStatusCode.NotFound)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw AppException.BusinessRule(
                "storage.delete_failed",
                $"Supabase Storage delete failed ({(int)response.StatusCode}): {body}");
        }
    }

    private string PublicPrefix => $"{options.SupabaseUrl}/storage/v1/object/public/{options.SupabaseBucket}/";

    private void AttachAuthHeaders(HttpRequestMessage request)
    {
        request.Headers.Add("apikey", options.SupabaseSecretKey);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.SupabaseSecretKey);
    }
}
