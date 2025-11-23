using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace AFHP_NewsSite.Services.Storage
{
    public class AzureBlobStorageService : IBlobStorageService
    {
        private readonly BlobContainerClient _container;

        public AzureBlobStorageService(IConfiguration config)
        {
            var connection = config["BlobStorage:ConnectionString"];
            var containerName = config["BlobStorage:ContainerName"];

            // Connect to the target container
            _container = new BlobContainerClient(connection, containerName);
            // Create container with public read access for blobs (required for article images)
            _container.CreateIfNotExists(PublicAccessType.Blob);
        }

        public async Task<string> UploadAsync(IFormFile file)
        {
            // Build a unique name based on a GUID + original extension
            var ext = Path.GetExtension(file.FileName).ToLower();
            var name = $"{Guid.NewGuid()}{ext}";

            // Reference the target blob
            var blob = _container.GetBlobClient(name);

            // Set the correct content type for the file
            var headers = new BlobHttpHeaders
            {
                ContentType = file.ContentType
            };

            // Upload the file stream
            using var stream = file.OpenReadStream();
            await blob.UploadAsync(stream, headers);

            return blob.Uri.ToString(); // Return the full blob URL
        }

        public async Task<bool> DeleteAsync(string fileUrl)
        {
            if (string.IsNullOrWhiteSpace(fileUrl)) // Skip bad URLs
                return false;

            // Extract the blob name from the URL
            var name = Path.GetFileName(new Uri(fileUrl).AbsolutePath);

            // Remove the blob if it exists
            var blob = _container.GetBlobClient(name);
            var wasDeleted = await blob.DeleteIfExistsAsync();
            return wasDeleted;
        }
    }
}
