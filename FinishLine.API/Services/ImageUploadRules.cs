namespace FinishLine.API.Services;

/// <summary>Validation rules shared by every image upload (event banners and profile pictures).</summary>
public static class ImageUploadRules
{
    /// <summary>Largest allowed upload: 5 MB.</summary>
    public const long MaxBytes = 5 * 1024 * 1024;

    private static readonly Dictionary<string, string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp"
    };

    /// <summary>
    /// Checks the file is present, at most 5 MB, and a JPG, PNG or WebP image (by extension and content type).
    /// Returns an error message, or null if the file is valid.
    /// </summary>
    public static string? Validate(IFormFile? file, out string extension, out string contentType)
    {
        extension = string.Empty;
        contentType = string.Empty;

        if (file == null || file.Length == 0)
            return "Please choose an image file to upload.";

        if (file.Length > MaxBytes)
            return "The image is too large. The maximum size is 5 MB.";

        extension = Path.GetExtension(file.FileName);
        if (!AllowedTypes.TryGetValue(extension, out var expectedType))
            return "Only JPG, PNG or WebP images are allowed.";

        if (!string.Equals(file.ContentType, expectedType, StringComparison.OrdinalIgnoreCase)
            && !(expectedType == "image/jpeg" && string.Equals(file.ContentType, "image/jpg", StringComparison.OrdinalIgnoreCase)))
            return "Only JPG, PNG or WebP images are allowed.";

        if (!HasImageSignature(file, expectedType))
            return "The file is not a valid JPG, PNG or WebP image.";

        contentType = expectedType;
        return null;
    }

    // Checks the first bytes of the file so a renamed non-image file is rejected.
    private static bool HasImageSignature(IFormFile file, string contentType)
    {
        Span<byte> header = stackalloc byte[12];
        using var stream = file.OpenReadStream();
        int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
        header = header[..read];

        return contentType switch
        {
            "image/jpeg" => header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            "image/png" => header.Length >= 8 && header[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            "image/webp" => header.Length >= 12 && header[..4].SequenceEqual("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8),
            _ => false
        };
    }
}
