using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Storage;

public interface IImageService
{
    Task<string> SaveUserImageAsync(
        Stream content,
        string fileName,
        long length);

    void DeleteUserImage(string? imageUrl);


    // Two-phase user upload: reserve URL; persist DB reference; then write file.
    string CreateUserImageUrl(string fileName);
    Task SaveUserImageAtUrlAsync(Stream content, string imageUrl, long length);

    // Vehicle Images
    Task<string> SaveVehicleImageAsync(
        Stream content,
        string fileName,
        long length);

    void DeleteVehicleImage(string? imageUrl);
    string CreateVehicleImageUrl(string fileName);
    Task SaveVehicleImageAtUrlAsync(Stream content, string imageUrl, long length);
}