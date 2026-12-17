using System.Text.RegularExpressions;

namespace SSF2ModManager.Services
{
    /// <summary>Download Mods list helpers for HTML-to-plain-text cleanup and GameBanana root-category mapping.</summary>
    public static class BrowseModFilter
    {
        private static readonly Regex HtmlTagRegex = new("<[^>]+>", RegexOptions.Compiled);
        private static readonly Regex WhitespaceRegex = new(@"\s+", RegexOptions.Compiled);

        public static string PlainText(string? html) =>
            string.IsNullOrEmpty(html)
                ? ""
                : System.Net.WebUtility.HtmlDecode(WhitespaceRegex.Replace(HtmlTagRegex.Replace(html, " "), " ")).Trim();
        public static string KindFor(string? rootCategory) => (rootCategory ?? "").Trim().ToLowerInvariant() switch
        {
            "characters" => "character",
            "maps" => "stage",
            "sounds" or "music" => "music",
            _ => "mod"
        };
    }
}
