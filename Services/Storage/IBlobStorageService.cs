namespace AFHP_NewsSite.Services.Storage
{
    /// <summary>
    /// Defines basic file storage operations for article images.
    /// </summary>
    public interface IBlobStorageService
    {
        /// <summary>
        /// Uploads the given file and returns its public URL.
        /// </summary>
        Task<string> UploadAsync(IFormFile file);

        /// <summary>
        /// Deletes a stored file if it exists.
        /// </summary>
        Task<bool> DeleteAsync(string fileUrl);
    }
}
