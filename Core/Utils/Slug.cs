using System.Text;
using System.Text.RegularExpressions;

namespace Core.Utils
{
    public static class Slug
    {
        // "Login and Add Backpack" -> "login-and-add-backpack"
        public static string Slugify(string? input, int maxLen = 40)
        {
            if (string.IsNullOrWhiteSpace(input)) return "na";
            string s = input.ToLowerInvariant();

            // Turkish chars & common accents → ascii
            s = s.Replace('ı', 'i').Replace('İ', 'i').Replace('ğ', 'g').Replace('Ğ', 'g')
                 .Replace('ü', 'u').Replace('Ü', 'u').Replace('ş', 's').Replace('Ş', 's')
                 .Replace('ö', 'o').Replace('Ö', 'o').Replace('ç', 'c').Replace('Ç', 'c');

            // Keep letters/digits/space/hyphen
            s = Regex.Replace(s, @"[^a-z0-9\-\s]", "");
            s = Regex.Replace(s, @"\s+", "-");
            s = Regex.Replace(s, @"-+", "-").Trim('-');

            if (s.Length > maxLen)
                s = s.Substring(0, maxLen).Trim('-');

            return string.IsNullOrEmpty(s) ? "na" : s;
        }
    }
}
