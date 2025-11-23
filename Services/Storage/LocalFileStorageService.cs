namespace AFHP_NewsSite.Services.Storage
{
    public class LocalFileStorageService : IBlobStorageService
    {
        private readonly string _rootPath;
        private readonly string _folder = "uploads/articles";

        public LocalFileStorageService(IWebHostEnvironment env)
        {
            // Create the folder for "wwwroot/uploads/articles" if it does not exist.
            _rootPath = Path.Combine(env.WebRootPath, _folder); // Adding strings together that is "path safe"
            if (!Directory.Exists(_rootPath))
                Directory.CreateDirectory(_rootPath);
        }

        public async Task<string> UploadAsync(IFormFile file)
        {
            // Generate unique file name
            var ext = Path.GetExtension(file.FileName).ToLower();
            var name = $"{Guid.NewGuid()}{ext}";

            var savePath = Path.Combine(_rootPath, name);

            // Save file to disk
            using (var stream = new FileStream(savePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // Return URL path on same system that points towards the image
            return $"/{_folder}/{name}".Replace("\\", "/");
        }

        public Task<bool> DeleteAsync(string fileUrl)
        {
            if (string.IsNullOrWhiteSpace(fileUrl)) // Skip bad URLs
                return Task.FromResult(false);

            // Extract file name and build string where file exist
            var fileName = Path.GetFileName(fileUrl);
            var filePath = Path.Combine(_rootPath, fileName);

            // Delete file if it exists
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
                return Task.FromResult(true);
            }

            var wasDeleted = Task.FromResult(false);
            return wasDeleted;
        }
    }
}
