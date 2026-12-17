using System.Collections.Concurrent;
using FinishLine.API.Services;

namespace FinishLine.API.Tests;

/// <summary>
/// In-memory stand-in for Azure Blob Storage so upload tests run without Azure or Azurite.
/// Records every uploaded and deleted blob so tests can check what happened.
/// </summary>
public class FakeBlobStorageService : IBlobStorageService
{
    public const string BaseUrl = "https://fake.blob.core.windows.net/finishline-images/";

    public ConcurrentDictionary<string, (byte[] Content, string ContentType)> Blobs { get; } = new();
    public ConcurrentBag<string> DeletedUrls { get; } = new();

    public async Task<string> UploadAsync(Stream content, string prefix, string extension, string contentType, CancellationToken ct = default)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        var name = $"{prefix}-{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        Blobs[name] = (buffer.ToArray(), contentType);
        return BaseUrl + name;
    }

    public Task<bool> DeleteAsync(string blobUrl, CancellationToken ct = default)
    {
        DeletedUrls.Add(blobUrl);
        var name = BlobStorageService.GetBlobName(blobUrl);
        return Task.FromResult(name != null && Blobs.TryRemove(name, out _));
    }

    public Task<StoredFile?> OpenReadAsync(string blobName, CancellationToken ct = default) =>
        Task.FromResult(Blobs.TryGetValue(blobName, out var blob)
            ? new StoredFile(new MemoryStream(blob.Content), blob.ContentType)
            : null);
}
