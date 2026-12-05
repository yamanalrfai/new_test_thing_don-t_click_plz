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
}