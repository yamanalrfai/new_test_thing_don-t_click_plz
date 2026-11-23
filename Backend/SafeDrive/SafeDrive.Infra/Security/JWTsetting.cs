using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Security
{
    public class JWTsetting
    {
        public string Key { get; set; }
        public string Issuer { get; set; }

        public string Audience { get; set; }

        public double ExpiresInHours { get; set; }
    }
}
