namespace Backend.BusinessLogic.Storage;

// Placeholder implementation — no object-storage bucket or credentials exist yet.
// Any upload attempt fails loudly rather than silently pretending to store a file.
// Replace with a real Cloudflare R2 / S3 client once the bucket is provisioned
// (see code/backend/README.md). Until then, admins set Product.ImageUrl directly to
// an already-hosted image URL.
public class NotConfiguredImageStorageService : IImageStorageService
{
    public Task<string> UploadAsync(string fileName, string contentType, Stream content)
        => throw new InvalidOperationException(
            "Image object storage (R2/S3) is not configured yet. Set Product.ImageUrl to an already-hosted URL, " +
            "or wire a real IImageStorageService implementation. See code/backend/README.md.");
}
