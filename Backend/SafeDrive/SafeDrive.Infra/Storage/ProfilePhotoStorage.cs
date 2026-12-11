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

        public string CreateUserImageUrl(string fileName)
        {
            var extension = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
                throw new InvalidFileException("Only jpg, jpeg, png and webp are allowed.");

            return $"/images/users/{Guid.NewGuid():N}{extension}";
        }

        public async Task SaveUserImageAtUrlAsync(Stream content, string imageUrl, long length)
        {
            if (!SafeDrive.Core.Validators.UserImageUrlRules.IsAllowed(imageUrl)
                || string.IsNullOrWhiteSpace(imageUrl))
                throw new InvalidFileException("Invalid generated user photo URL.");
            if (content is null || !content.CanRead || length < 1 || length > MaxImageSize)
                throw new InvalidFileException("Image must be between 1 byte and 2 MB.");

            // Buffer and verify completely before creating the final file.
            using var memory = new MemoryStream();
            await content.CopyToAsync(memory);
            if (memory.Length != length)
                throw new InvalidFileException("Image size does not match declared length.");

            var directory = Path.Combine(_webRootPath, "images", "users");
            Directory.CreateDirectory(directory);
            var target = Path.Combine(directory, Path.GetFileName(imageUrl));
            await File.WriteAllBytesAsync(target, memory.ToArray());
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

        public string CreateVehicleImageUrl(string fileName)
        {
            var extension = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
                throw new InvalidFileException("Only jpg, jpeg, png and webp are allowed.");
            return $"/images/vehicles/{Guid.NewGuid():N}{extension}";
        }

        public async Task SaveVehicleImageAtUrlAsync(Stream content, string imageUrl, long length)
        {
            if (string.IsNullOrWhiteSpace(imageUrl) ||
                !System.Text.RegularExpressions.Regex.IsMatch(imageUrl,
                    @"\A/images/vehicles/[0-9a-f]{32}\.(?:jpg|jpeg|png|webp)\z"))
                throw new InvalidFileException("Invalid generated vehicle photo URL.");
            if (content is null || !content.CanRead || length < 1 || length > MaxImageSize)
                throw new InvalidFileException("Image must be between 1 byte and 2 MB.");

            using var memory = new MemoryStream();
            await content.CopyToAsync(memory);
            if (memory.Length != length)
                throw new InvalidFileException("Image size does not match declared length.");

            var directory = Path.Combine(_webRootPath, "images", "vehicles");
            Directory.CreateDirectory(directory);
            await File.WriteAllBytesAsync(Path.Combine(directory, Path.GetFileName(imageUrl)),
                memory.ToArray());
        }



        public void DeleteVehicleImage(string? imageUrl)
        {
            DeleteImage(imageUrl, "vehicles");
        }

        private async Task<string> SaveImageAsync(Stream content, string fileName, long length, string category)
        {
            if (content is null || !content.CanRead || length < 1 || length > MaxImageSize)
                throw new InvalidFileException("Image must be between 1 byte and 2 MB.");

            var extension = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
                throw new InvalidFileException("Only jpg, jpeg, png and webp are allowed.");

            using var memory = new MemoryStream();
            await content.CopyToAsync(memory);
            if (memory.Length != length)
                throw new InvalidFileException("Image size does not match declared length.");

            var folder = Path.Combine(_webRootPath, "images", category);
            Directory.CreateDirectory(folder);
            var name = $"{Guid.NewGuid():N}{extension}";
            await File.WriteAllBytesAsync(Path.Combine(folder, name), memory.ToArray());
            return $"/images/{category}/{name}";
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
