using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Options;

namespace FinishLine.API.Services;

/// <summary>Settings from the "BlobStorage" section of appsettings / environment variables.</summary>
public class BlobStorageOptions
{
    public const string SectionName = "BlobStorage";

    /// <summary>Azure Storage connection string. "UseDevelopmentStorage=true" targets the Azurite emulator.</summary>
    public string ConnectionString { get; set; } = "UseDevelopmentStorage=true";

    /// <summary>Container that holds all FinishLine images.</summary>
    public string ContainerName { get; set; } = "finishline-images";
}

/// <summary>
/// Azure Blob Storage implementation of <see cref="IBlobStorageService"/>.
/// The container is private (new storage accounts block public access by default),
/// so images are served to clients through the API instead of direct blob links.
/// </summary>
public class BlobStorageService : IBlobStorageService
{
    private readonly BlobContainerClient _container;
    private readonly ILogger<BlobStorageService> _logger;
    private bool _containerReady;

    public BlobStorageService(BlobServiceClient serviceClient, IOptions<BlobStorageOptions> options, ILogger<BlobStorageService> logger)
    {
        _container = serviceClient.GetBlobContainerClient(options.Value.ContainerName);
        _logger = logger;
    }

    public async Task<string> UploadAsync(Stream content, string prefix, string extension, string contentType, CancellationToken ct = default)
    {
        await EnsureContainerAsync(ct);

        var blobName = $"{prefix}-{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var blob = _container.GetBlobClient(blobName);
        await blob.UploadAsync(content, new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = contentType }
        }, ct);

        _logger.LogInformation("Uploaded blob {BlobName} ({ContentType})", blobName, contentType);
        return blob.Uri.ToString();
    }

    public async Task<bool> DeleteAsync(string blobUrl, CancellationToken ct = default)
    {
        var blobName = GetBlobName(blobUrl);
        if (blobName == null) return false;

        var response = await _container.DeleteBlobIfExistsAsync(blobName, cancellationToken: ct);
        return response.Value;
    }

    public async Task<StoredFile?> OpenReadAsync(string blobName, CancellationToken ct = default)
    {
        try
        {
            var download = await _container.GetBlobClient(blobName).DownloadStreamingAsync(cancellationToken: ct);
            return new StoredFile(download.Value.Content, download.Value.Details.ContentType ?? "application/octet-stream");
        }
        catch (RequestFailedException ex) when (ex.Status == StatusCodes.Status404NotFound)
        {
            return null;
        }
    }

    /// <summary>Gets the blob name (last URL segment) from a blob URL.</summary>
    public static string? GetBlobName(string? blobUrl)
    {
        if (string.IsNullOrWhiteSpace(blobUrl) || !Uri.TryCreate(blobUrl, UriKind.Absolute, out var uri))
            return null;
        var name = Uri.UnescapeDataString(uri.Segments[^1]);
        return string.IsNullOrWhiteSpace(name) ? null : name;
    }

    // Created lazily so the API still starts if storage is temporarily unavailable.
    private async Task EnsureContainerAsync(CancellationToken ct)
    {
        if (_containerReady) return;
        await _container.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: ct);
        _containerReady = true;
    }
}
