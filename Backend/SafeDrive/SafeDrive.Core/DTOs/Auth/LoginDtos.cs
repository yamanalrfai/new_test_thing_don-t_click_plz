using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.DTOs.Auth
{
    public class LoginDto
    {
        public record LogonRequestDto(string email, string password);
        public record LoginResponseDto(string Token, DateTime expireAt);

    }
}
