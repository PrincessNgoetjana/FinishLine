namespace FinishLine.Web.Infrastructure;

/// <summary>
/// Turns the image URLs returned by the API (BannerImageUrl, ProfilePictureUrl) into URLs the browser can load.
/// The API stores the blob's own URL, but the blob container is private, so the browser must load images
/// through the API's GET /api/images/{blobName} endpoint. The result is always
/// "{ApiSettings:PublicBaseUrl}/api/images/{blobName}". This class only builds links; it never talks to Azure.
/// </summary>
public class ImageUrlResolver
{
    private readonly string _publicBaseUrl;

    /// <param name="publicBaseUrl">
    /// The API address as the browser sees it. This differs from ApiSettings:BaseUrl in Docker, where the
    /// server calls http://host.docker.internal:5003 but the browser has to use http://localhost:5003.
    /// </param>
    public ImageUrlResolver(string publicBaseUrl)
    {
        _publicBaseUrl = publicBaseUrl.TrimEnd('/');
    }

    /// <summary>
    /// Returns the browser URL for a stored image, or null when there is no image. Accepts a full blob URL
    /// (Azurite or Azure), an API image URL, a relative "/api/images/..." path or a bare blob name.
    /// </summary>
    public string? Resolve(string? storedUrl)
    {
        if (string.IsNullOrWhiteSpace(storedUrl)) return null;

        var path = Uri.TryCreate(storedUrl, UriKind.Absolute, out var absolute) ? absolute.AbsolutePath : storedUrl;
        path = path.Split('?', '#')[0].TrimEnd('/');
        var blobName = Uri.UnescapeDataString(path[(path.LastIndexOf('/') + 1)..]);
        if (string.IsNullOrWhiteSpace(blobName)) return null;

        return $"{_publicBaseUrl}/api/images/{Uri.EscapeDataString(blobName)}";
    }
}
