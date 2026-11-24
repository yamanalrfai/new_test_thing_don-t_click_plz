using SafeDrive.Core.Entities.User;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Security
{
    public interface ITokenService
    {
        (String Token, DateTime ExpireAt) CreateToken(User user);
    }
}
