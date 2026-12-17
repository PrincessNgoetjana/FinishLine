namespace FinishLine.API.Services;

/// <summary>A file read back from blob storage.</summary>
public record StoredFile(Stream Content, string ContentType);

/// <summary>
/// Stores uploaded images (event banners, profile pictures) in Azure Blob Storage.
/// Only the API uses this service - the MVC front end never talks to Azure directly.
/// </summary>
public interface IBlobStorageService
{
    /// <summary>Uploads a file under a new unique name and returns its blob URL.</summary>
    /// <param name="content">The file contents.</param>
    /// <param name="prefix">Short label for the blob name, e.g. "banner" or "profile".</param>
    /// <param name="extension">File extension including the dot, e.g. ".jpg".</param>
    /// <param name="contentType">MIME type, e.g. "image/jpeg".</param>
    /// <param name="ct">Cancellation token.</param>
    Task<string> UploadAsync(Stream content, string prefix, string extension, string contentType, CancellationToken ct = default);

    /// <summary>Deletes the blob at this URL. Returns false if it did not exist.</summary>
    Task<bool> DeleteAsync(string blobUrl, CancellationToken ct = default);

    /// <summary>Opens a blob by name for reading, or returns null if it does not exist.</summary>
    Task<StoredFile?> OpenReadAsync(string blobName, CancellationToken ct = default);
}
