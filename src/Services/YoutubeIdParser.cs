using System.Collections.Generic;
using System.Text.RegularExpressions;
using SSF2ModManager.Models;

namespace SSF2ModManager.Services
{
    /// <summary>Pull YouTube video ids from HTML/text (GameBanana descriptions, etc.).</summary>
    public static class YoutubeIdParser
    {
        private static readonly Regex IdInUrl = new(
            @"(?:youtube\.com/(?:watch\?(?:[^""'\s<>]*&)?v=|embed/|shorts/|live/)|youtu\.be/)([A-Za-z0-9_-]{11})",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static IEnumerable<string> ExtractIds(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
                yield break;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (Match m in IdInUrl.Matches(text))
            {
                var id = m.Groups[1].Value;
                if (seen.Add(id))
                    yield return id;
            }
        }

        /// <summary>
        /// Ids from description HTML plus GameBanana <c>_aEmbeddedMedia</c> URLs
        /// (Office FNAF embeds the video there, not in <c>_sText</c>).
        /// </summary>
        public static IEnumerable<string> ExtractIdsFromMod(GameBananaMod? mod)
        {
            if (mod == null)
                yield break;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in ExtractIds(mod.FullText))
            {
                if (seen.Add(id))
                    yield return id;
            }
            if (mod.EmbeddedMedia == null)
                yield break;
            foreach (var item in mod.EmbeddedMedia)
            {
                foreach (var id in ExtractIds(item))
                {
                    if (seen.Add(id))
                        yield return id;
                }
            }
        }
    }
}
