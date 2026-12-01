using SafeDrive.Core.Storage;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Storage
{
    public class ProfileImageStorage: IImageService
    {
        public void DeleteUserImage(string? imageUrl)
        {
            throw new NotImplementedException();
        }
        public Task<string> SaveUserImageAsync(Stream content, string fileName, long length)
        {
            throw new NotImplementedException();
        }
   
    }
}
