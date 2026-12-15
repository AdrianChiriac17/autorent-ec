using System.Net;
using AutoRent.Application.Common;
using AutoRent.Infrastructure.Storage;
using Microsoft.Extensions.Configuration;

namespace AutoRent.UnitTests.Storage;

public sealed class ImageStorageTests
{
    private static readonly byte[] ValidPngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00];
    private static readonly byte[] ValidJpegBytes = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10];
    private static readonly byte[] ValidWebpBytes =
    [
        0x52, 0x49, 0x46, 0x46, 0x24, 0x00, 0x00, 0x00, 0x57, 0x45, 0x42, 0x50,
    ];

    [Fact]
    public void StorageOptions_rejects_publishable_key_for_server_storage()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SUPABASE_URL"] = "https://example.supabase.co",
                ["SUPABASE_SECRET_KEY"] = "sb_publishable_not_allowed_on_server",
            })
            .Build();

        Assert.Throws<InvalidOperationException>(() => StorageOptions.FromConfiguration(config));
    }

    [Fact]
    public void StorageOptions_detects_placeholder_vs_configured_supabase()
    {
        var placeholderConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SUPABASE_URL"] = "https://your-project.supabase.co",
                ["SUPABASE_SECRET_KEY"] = "sb_secret_xxx",
            })
            .Build();

        var placeholder = StorageOptions.FromConfiguration(placeholderConfig);
        Assert.False(placeholder.IsSupabaseConfigured);

        var realConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SUPABASE_URL"] = "https://abc123.supabase.co/",
                ["SUPABASE_SECRET_KEY"] = "sb_secret_real_token_value",
                ["SUPABASE_STORAGE_BUCKET"] = "car-images",
            })
            .Build();

        var real = StorageOptions.FromConfiguration(realConfig);
        Assert.True(real.IsSupabaseConfigured);
        Assert.Equal("https://abc123.supabase.co", real.SupabaseUrl);
        Assert.Equal("car-images", real.SupabaseBucket);
    }

    [Fact]
    public async Task SupabaseImageStorage_uploads_valid_png_with_secret_headers_and_deletes_owned_urls()
    {
        var captured = new List<(HttpMethod Method, string Url, string? ApiKey, string? Auth, string? ContentType)>();
        using var handler = new StubHttpMessageHandler((req, _) =>
        {
            var apiKey = req.Headers.TryGetValues("apikey", out var vals) ? vals.FirstOrDefault() : null;
            captured.Add((
                req.Method,
                req.RequestUri!.ToString(),
                apiKey,
                req.Headers.Authorization?.ToString(),
                req.Content?.Headers.ContentType?.MediaType));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        });
        using var client = new HttpClient(handler);

        var options = new StorageOptions
        {
            SupabaseUrl = "https://proj.supabase.co",
            SupabaseSecretKey = "sb_secret_test_key",
            SupabaseBucket = "car-images",
        };
        var storage = new SupabaseImageStorage(client, options);

        await using var stream = new MemoryStream(ValidPngBytes);
        var uploaded = await storage.UploadCarModelImageAsync(7, stream, "image/png");

        Assert.StartsWith("https://proj.supabase.co/storage/v1/object/public/car-images/models/7/", uploaded.Url, StringComparison.Ordinal);
        Assert.EndsWith(".png", uploaded.Url, StringComparison.Ordinal);
        Assert.Single(captured);
        Assert.Equal(HttpMethod.Post, captured[0].Method);
        Assert.Equal("sb_secret_test_key", captured[0].ApiKey);
        Assert.Equal("Bearer sb_secret_test_key", captured[0].Auth);
        Assert.Equal("image/png", captured[0].ContentType);

        // Seeded local path must be ignored (no outbound HTTP DELETE)
        await storage.DeleteAsync("/images/cars/logan.png");
        Assert.Single(captured);

        // Owned Supabase public URL triggers DELETE against the storage object endpoint
        await storage.DeleteAsync(uploaded.Url);
        Assert.Equal(2, captured.Count);
        Assert.Equal(HttpMethod.Delete, captured[1].Method);
        Assert.Equal($"https://proj.supabase.co/storage/v1/object/car-images/{uploaded.StorageKey}", captured[1].Url);
    }

    [Fact]
    public async Task Upload_rejects_disallowed_mime_and_spoofed_magic_bytes()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"autorent-storage-test-{Guid.NewGuid():N}");
        try
        {
            var storage = new LocalImageStorage(new StorageOptions { LocalRoot = tempRoot });

            await using var svgStream = new MemoryStream("<svg></svg>"u8.ToArray());
            var badMime = await Assert.ThrowsAsync<AppException>(() =>
                storage.UploadCarModelImageAsync(1, svgStream, "image/svg+xml"));
            Assert.Equal("storage.unsupported_media_type", badMime.Code);

            await using var spoofedStream = new MemoryStream("not really a png"u8.ToArray());
            var badSig = await Assert.ThrowsAsync<AppException>(() =>
                storage.UploadCarModelImageAsync(1, spoofedStream, "image/png"));
            Assert.Equal("storage.invalid_image_signature", badSig.Code);
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    [Fact]
    public async Task LocalImageStorage_persists_valid_jpeg_and_webp_and_deletes_cleanly()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"autorent-storage-test-{Guid.NewGuid():N}");
        try
        {
            var storage = new LocalImageStorage(new StorageOptions { LocalRoot = tempRoot });

            await using var jpegStream = new MemoryStream(ValidJpegBytes);
            var jpegResult = await storage.UploadCarModelImageAsync(3, jpegStream, "image/jpeg");
            Assert.StartsWith("/uploads/models/3/", jpegResult.Url, StringComparison.Ordinal);
            Assert.EndsWith(".jpg", jpegResult.Url, StringComparison.Ordinal);

            await using var webpStream = new MemoryStream(ValidWebpBytes);
            var webpResult = await storage.UploadCarModelImageAsync(3, webpStream, "image/webp");
            Assert.EndsWith(".webp", webpResult.Url, StringComparison.Ordinal);

            var expectedPath = Path.Combine(tempRoot, jpegResult.StorageKey.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(expectedPath));

            await storage.DeleteAsync(jpegResult.Url);
            Assert.False(File.Exists(expectedPath));
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            handler(request, cancellationToken);
    }
}
