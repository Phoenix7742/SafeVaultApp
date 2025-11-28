using System.Text.RegularExpressions;

namespace SafeVaultApp.Services
{
    public class InputSanitizer
    {
        // Remove control characters and strip tags; keep a conservative whitelist
        private static readonly Regex TagRegex = new Regex("<.*?>", RegexOptions.Compiled);
        private static readonly Regex ControlChars = new Regex(@"[\u0000-\u001F\u007F]+", RegexOptions.Compiled);

        public string SanitizePlainText(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;
            var cleaned = ControlChars.Replace(input, string.Empty);
            cleaned = TagRegex.Replace(cleaned, string.Empty);
            // Optionally further normalize whitespace and remove suspicious sequences
            return cleaned.Trim();
        }
    }
}