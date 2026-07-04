namespace Backend.BusinessLogic.Storage;

// Seam for product image uploads to object storage (Cloudflare R2 / S3-compatible).
// Images must NEVER be stored on the app-server disk (CLAUDE.md) — this abstraction
// exists so the real R2/S3 client can be dropped in without touching callers.
public interface IImageStorageService
{
    // Uploads the given content and returns the public URL to persist on the Product.
    Task<string> UploadAsync(string fileName, string contentType, Stream content);
}
