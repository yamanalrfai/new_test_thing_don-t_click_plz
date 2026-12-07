using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Storage;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Storage
{
    public class ProfileImageStorage: IImageService
    {
        private const long MaxImageSize = 2 * 1024 * 1024;
        private static readonly string[] AllowedExtensions =
 [
     ".jpg", ".jpeg", ".png", ".webp"
 ];

        private readonly string _webRootPath;

        public ProfileImageStorage(string webRootPath)
        {
            _webRootPath = Path.GetFullPath(webRootPath);
        }


        // User Images
        public Task<string> SaveUserImageAsync(Stream content, string fileName, long length)
        {
            throw new NotImplementedException();
        }
        public void DeleteUserImage(string? imageUrl)
        {
            throw new NotImplementedException();
        }

        // Vehicle Images

        public async Task<string> SaveVehicleImageAsync(
            Stream content, string fileName, long length)
        {
            if (length == 0 || length > MaxImageSize)
                throw new InvalidFileException(
                    "Image must be less than 2 MB.");

            var ext = Path.GetExtension(fileName).ToLowerInvariant();

            if (!AllowedExtensions.Contains(ext))
                throw new InvalidFileException(
                    "Only jpg, jpeg, png and webp are allowed.");

            var folder = Path.Combine(
                _webRootPath, "images", "vehicles");

            Directory.CreateDirectory(folder);

            var name = $"{Guid.NewGuid()}{ext}";

            await using var file = File.Create(
                Path.Combine(folder, name));

            await content.CopyToAsync(file);

            return "/images/vehicles/" + name;
        }


        public void DeleteVehicleImage(string? imageUrl)
        {
            if (string.IsNullOrEmpty(imageUrl))
                return;

            if (!imageUrl.StartsWith(
                "/images/vehicles/", StringComparison.Ordinal))
                throw new InvalidFileException(
                    "Invalid vehicle image URL.");

            var folder = Path.Combine(
                _webRootPath, "images", "vehicles");

            var path = Path.Combine(
                folder, Path.GetFileName(imageUrl));

            if (File.Exists(path))
                File.Delete(path);
        }



    }
}
