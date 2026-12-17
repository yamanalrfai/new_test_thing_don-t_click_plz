using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Security;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text;

namespace SafeDrive.Infra.Security
{
    public class JwtTokenService (IOptions<JWTsetting> options): ITokenService
    {
        public const string VersionClaim = "token_version";

        public (string Token, DateTime ExpireAt) CreateToken(User user)
        {
            var jwt = options.Value;

            var expreAt = DateTime.UtcNow.AddHours(jwt.ExpiresInHours);
            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = jwt.Issuer,
                Audience = jwt.Audience,
                Expires = expreAt,
                Subject = new ClaimsIdentity
                ([
                    new Claim(ClaimTypes.NameIdentifier , user.Id.ToString()),
                    new Claim(ClaimTypes.Email , user.Email),
                    new Claim(ClaimTypes.Role, user.Role.Name),
                    new Claim(VersionClaim, user.TokenVersion.ToString(System.Globalization.CultureInfo.InvariantCulture))

                ]),

                SigningCredentials = new SigningCredentials
                (new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)), SecurityAlgorithms.HmacSha256)



            };

            return (new JsonWebTokenHandler().CreateToken(descriptor), expreAt);

        }
    }
}
