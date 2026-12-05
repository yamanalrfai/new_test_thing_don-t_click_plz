using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace SafeDrive.Core.Validators
{
    public static class UserImageUrlRules
    {
        private static readonly Regex Allowed = new(
            @"\A/images/users/[0-9a-f]{32}\.(?:jpg|jpeg|png|webp)\z",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        public static bool IsAllowed(string? url) =>
            url is null || Allowed.IsMatch(url);
    }

}
