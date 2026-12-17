namespace FinishLine.API.Services;

public static class BlobStorageExtensions
{
    /// <summary>
    /// Deletes an old image if there is one. Best-effort: a leftover blob is logged
    /// but never fails the user's request.
    /// </summary>
    public static async Task TryDeleteAsync(this IBlobStorageService blobs, string? blobUrl, ILogger logger)
    {
        if (string.IsNullOrEmpty(blobUrl)) return;
        try { await blobs.DeleteAsync(blobUrl); }
        catch (Exception ex) { logger.LogWarning(ex, "Could not delete old blob {BlobUrl}", blobUrl); }
    }
}
