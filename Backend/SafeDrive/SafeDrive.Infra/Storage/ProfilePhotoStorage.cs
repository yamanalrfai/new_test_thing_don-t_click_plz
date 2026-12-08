using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Storage;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Storage
{
    public class ProfilePhotoStorage: IImageService
    {
        private const long MaxImageSize = 2 * 1024 * 1024;
        private static readonly string[] AllowedExtensions =
 [
     ".jpg", ".jpeg", ".png", ".webp"
 ];

        private readonly string _webRootPath;

        public ProfilePhotoStorage(string webRootPath)
        {
            _webRootPath = Path.GetFullPath(webRootPath);
        }


        // User Images
        public Task<string> SaveUserImageAsync(Stream content, string fileName, long length)
        {
            return SaveImageAsync(content, fileName, length, "users");
        }
        public void DeleteUserImage(string? imageUrl)
        {
            DeleteImage(imageUrl, "users");
        }

        // Vehicle Images

        public async Task<string> SaveVehicleImageAsync(
            Stream content, string fileName, long length)
        {
            return await SaveImageAsync(content, fileName, length, "vehicles");
        }


        public void DeleteVehicleImage(string? imageUrl)
        {
            DeleteImage(imageUrl, "vehicles");
        }

        private async Task<string> SaveImageAsync(Stream content, string fileName, long length, string category)
        {
            if (content is null || !content.CanRead || length <= 0 || length > MaxImageSize)
                throw new InvalidFileException("Image must be between 1 byte and 2 MB.");

            var ext = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
                throw new InvalidFileException("Only jpg, jpeg, png and webp are allowed.");

            var folder = Path.Combine(_webRootPath, "images", category);
            Directory.CreateDirectory(folder);
            var name = $"{Guid.NewGuid():N}{ext}";
            var path = Path.Combine(folder, name);
            try
            {
                await using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    var buffer = new byte[81920];
                    long copied = 0;
                    int read;
                    while ((read = await content.ReadAsync(buffer)) > 0)
                    {
                        copied += read;
                        if (copied > MaxImageSize || copied > length)
                            throw new InvalidFileException("Image exceeds the declared size limit.");
                        await file.WriteAsync(buffer.AsMemory(0, read));
                    }
                    if (copied != length)
                        throw new InvalidFileException("Image size does not match the declared length.");
                }
                return $"/images/{category}/{name}";
            }
            catch
            {
                if (File.Exists(path)) File.Delete(path);
                throw;
            }
        }

        private void DeleteImage(string? imageUrl, string category)
        {
            if (string.IsNullOrEmpty(imageUrl)) return;
            var prefix = $"/images/{category}/";
            if (!imageUrl.StartsWith(prefix, StringComparison.Ordinal) ||
                imageUrl.Length <= prefix.Length ||
                imageUrl[prefix.Length..].IndexOfAny(['/', '\\', ':']) >= 0)
                throw new InvalidFileException($"Invalid {category} image URL.");
            var folder = Path.GetFullPath(Path.Combine(_webRootPath, "images", category));
            var path = Path.GetFullPath(Path.Combine(folder, imageUrl[prefix.Length..]));
            if (!path.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                throw new InvalidFileException($"Invalid {category} image URL.");
            if (File.Exists(path)) File.Delete(path);
        }



    }
}
