using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Discord-style Download Mods search: <c>from:</c>, <c>after:</c>, <c>before:</c>,
    /// comma-separated filters, <c>YYYY-MM-DD..YYYY-MM-DD</c> ranges, pasted GameBanana / YouTube links, plus free text.
    /// </summary>
    public sealed class BrowseSearchQuery
    {
        private static readonly Regex Range = new(
            @"^(?<a>\d{4}(?:[-/]\d{1,2}(?:[-/]\d{1,2})?)?)\s*\.\.\s*(?<b>\d{4}(?:[-/]\d{1,2}(?:[-/]\d{1,2})?)?)$",
            RegexOptions.Compiled);

        private static readonly Regex GameBananaMod = new(
            @"gamebanana\.com/(?:mods|wips|sound|sprays|scripts|guis|tools|concepts|requests)/(?<id>\d+)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex GameBananaInSsf2mm = new(
            @"ssf2mm:[^\s]*?,(?:Mod|mod),(?<id>\d+)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex YoutubeId = new(
            @"(?:youtube\.com/watch\?[^\s]*?v=|youtu\.be/)(?<id>[A-Za-z0-9_-]{6,})",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static BrowseSearchQuery Empty { get; } = new("", Array.Empty<string>(), null, null, null, null);

        public BrowseSearchQuery(
            string freeText,
            IReadOnlyList<string> fromAuthors,
            DateTime? after,
            DateTime? before,
            int? linkGameBananaModId = null,
            string? linkYoutubeId = null)
        {
            FreeText = freeText ?? "";
            FromAuthors = fromAuthors ?? Array.Empty<string>();
            After = after;
            Before = before;
            LinkGameBananaModId = linkGameBananaModId;
            LinkYoutubeId = linkYoutubeId;
        }

        public string FreeText { get; }
        /// <summary>Any match (OR). Empty means no author filter.</summary>
        public IReadOnlyList<string> FromAuthors { get; }
        /// <summary>Inclusive calendar day (local).</summary>
        public DateTime? After { get; }
        /// <summary>Exclusive calendar day (local) — same as Discord <c>before:</c>.</summary>
        public DateTime? Before { get; }
        /// <summary>From a pasted GameBanana mod URL or <c>ssf2mm:…,Mod,&lt;id&gt;</c>.</summary>
        public int? LinkGameBananaModId { get; }
        /// <summary>From a pasted YouTube watch / youtu.be URL.</summary>
        public string? LinkYoutubeId { get; }

        public bool IsEmpty =>
            FreeText.Length == 0
            && FromAuthors.Count == 0
            && After == null
            && Before == null
            && LinkGameBananaModId == null
            && string.IsNullOrEmpty(LinkYoutubeId);

        /// <summary>Legacy single-author view for older call sites / tests.</summary>
        public string? FromAuthor => FromAuthors.Count == 0 ? null : FromAuthors[0];

        public static BrowseSearchQuery Parse(string? raw)
        {
            var text = (raw ?? "").Trim();
            if (text.Length == 0)
                return Empty;

            TryExtractLinks(text, out var linkGb, out var linkYt);

            var from = new List<string>();
            DateTime? after = null;
            DateTime? before = null;
            var freeParts = new List<string>();

            foreach (var token in SplitTokens(text))
            {
                if (token.Length == 0)
                    continue;

                if (LooksLikeModLink(token))
                    continue;

                var colon = token.IndexOf(':');
                if (colon > 0)
                {
                    var key = token[..colon].Trim().ToLowerInvariant();
                    var value = token[(colon + 1)..].Trim();
                    if (key is "from" or "after" or "before" or "date")
                    {
                        ApplyKey(key, value, from, ref after, ref before);
                        continue;
                    }
                }

                if (TryParseRange(token, out var rangeAfter, out var rangeBefore))
                {
                    after = MaxDay(after, rangeAfter);
                    before = MinDay(before, rangeBefore);
                    continue;
                }

                freeParts.Add(token);
            }

            var free = string.Join(" ", freeParts).Trim();
            return new BrowseSearchQuery(free, from, after, before, linkGb, linkYt);
        }

        /// <summary>Pulls GameBanana mod id and/or YouTube id from a pasted URL or ssf2mm link.</summary>
        public static void TryExtractLinks(string text, out int? gameBananaModId, out string? youtubeId)
        {
            gameBananaModId = null;
            youtubeId = null;
            if (string.IsNullOrWhiteSpace(text))
                return;
            var gb = GameBananaMod.Match(text);
            if (!gb.Success)
                gb = GameBananaInSsf2mm.Match(text);
            if (gb.Success && int.TryParse(gb.Groups["id"].Value, out var id) && id > 0)
                gameBananaModId = id;
            var yt = YoutubeId.Match(text);
            if (yt.Success)
                youtubeId = yt.Groups["id"].Value;
        }

        private static bool LooksLikeModLink(string token)
        {
            if (token.Contains("gamebanana.com", StringComparison.OrdinalIgnoreCase))
                return true;
            if (token.StartsWith("ssf2mm:", StringComparison.OrdinalIgnoreCase))
                return true;
            if (token.Contains("youtube.com/", StringComparison.OrdinalIgnoreCase)
                || token.Contains("youtu.be/", StringComparison.OrdinalIgnoreCase))
                return true;
            return false;
        }

        private static void ApplyKey(
            string key, string value, List<string> from, ref DateTime? after, ref DateTime? before)
        {
            if (key == "from")
            {
                foreach (var part in SplitCsvRespectingQuotes(value))
                {
                    var name = Unquote(part);
                    if (name.Length > 0)
                        from.Add(name);
                }
                return;
            }

            if (key == "date" && TryParseRange(value, out var ra, out var rb))
            {
                after = MaxDay(after, ra);
                before = MinDay(before, rb);
                return;
            }

            // after:2024-01-01..2025-01-01 (or date:) applies both ends
            if (TryParseRange(value, out var rangeAfter, out var rangeBefore))
            {
                after = MaxDay(after, rangeAfter);
                before = MinDay(before, rangeBefore);
                return;
            }

            if (!TryParseDay(value, out var day))
                return;
            if (key == "after")
                after = MaxDay(after, day);
            else if (key == "before")
                before = MinDay(before, day);
        }

        /// <summary>
        /// Split on whitespace, or on commas that introduce another filter / range.
        /// Keeps <c>from:Alice,Bob</c> as one token; splits <c>from:Alice, after:…</c>.
        /// </summary>
        public static IEnumerable<string> SplitTokens(string text)
        {
            var cur = new StringBuilder();
            var inQuotes = false;
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                    cur.Append(c);
                    continue;
                }
                if (!inQuotes && char.IsWhiteSpace(c))
                {
                    if (cur.Length > 0)
                    {
                        yield return cur.ToString().Trim();
                        cur.Clear();
                    }
                    continue;
                }
                if (!inQuotes && c == ',' && LooksLikeFilterBoundary(text, i + 1))
                {
                    if (cur.Length > 0)
                    {
                        yield return cur.ToString().Trim();
                        cur.Clear();
                    }
                    continue;
                }
                cur.Append(c);
            }
            if (cur.Length > 0)
                yield return cur.ToString().Trim();
        }

        private static bool LooksLikeFilterBoundary(string text, int index)
        {
            while (index < text.Length && char.IsWhiteSpace(text[index]))
                index++;
            if (index >= text.Length)
                return false;
            var rest = text[index..];
            if (rest.StartsWith("from:", StringComparison.OrdinalIgnoreCase)
                || rest.StartsWith("after:", StringComparison.OrdinalIgnoreCase)
                || rest.StartsWith("before:", StringComparison.OrdinalIgnoreCase)
                || rest.StartsWith("date:", StringComparison.OrdinalIgnoreCase))
                return true;
            var end = index;
            while (end < text.Length && !char.IsWhiteSpace(text[end]) && text[end] != ',')
                end++;
            return TryParseRange(text[index..end], out _, out _);
        }

        private static IEnumerable<string> SplitCsvRespectingQuotes(string value)
        {
            var cur = new StringBuilder();
            var inQuotes = false;
            foreach (var c in value)
            {
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                    cur.Append(c);
                    continue;
                }
                if (c == ',' && !inQuotes)
                {
                    yield return cur.ToString();
                    cur.Clear();
                    continue;
                }
                cur.Append(c);
            }
            if (cur.Length > 0)
                yield return cur.ToString();
        }

        private static string Unquote(string value)
        {
            value = (value ?? "").Trim();
            if (value.Length >= 2 && value[0] == '"' && value[^1] == '"')
                return value[1..^1].Trim();
            return value;
        }

        public static bool TryParseRange(string value, out DateTime afterInclusive, out DateTime beforeExclusive)
        {
            afterInclusive = default;
            beforeExclusive = default;
            value = Unquote((value ?? "").Trim());
            var m = Range.Match(value);
            if (!m.Success)
                return false;
            if (!TryParseDay(m.Groups["a"].Value, out afterInclusive))
                return false;
            if (!TryParseDay(m.Groups["b"].Value, out var end))
                return false;
            // End day is inclusive in "start..end" writing → exclusive before = end+1
            beforeExclusive = end.Date.AddDays(1);
            return true;
        }

        public static string FromAuthorToken(string author)
        {
            author = (author ?? "").Trim();
            if (author.Length == 0)
                return "";
            if (author.Contains(' ') || author.Contains(':') || author.Contains(','))
                return "from:\"" + author.Replace("\"", "") + "\"";
            return "from:" + author;
        }

        private static readonly string[] DayFormats =
        [
            "yyyy-MM-dd", "yyyy/MM/dd", "yyyy-M-d", "yyyy/M/d",
            "MM/dd/yyyy", "M/d/yyyy", "dd/MM/yyyy", "d/M/yyyy",
            "yyyy-MM", "yyyy/MM", "yyyy"
        ];

        public static bool TryParseDay(string value, out DateTime day)
        {
            day = default;
            value = Unquote(value ?? "");
            if (value.Length == 0)
                return false;
            if (!DateTime.TryParseExact(value, DayFormats, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeLocal | DateTimeStyles.AllowWhiteSpaces, out day))
            {
                if (!DateTime.TryParse(value, CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeLocal | DateTimeStyles.AllowWhiteSpaces, out day))
                    return false;
            }
            day = day.Date;
            return true;
        }

        private static DateTime? MaxDay(DateTime? current, DateTime next) =>
            current == null || next > current ? next : current;

        private static DateTime? MinDay(DateTime? current, DateTime next) =>
            current == null || next < current ? next : current;

        public bool MatchesAuthor(string authorName)
        {
            if (FromAuthors.Count == 0)
                return true;
            var name = authorName ?? "";
            foreach (var want in FromAuthors)
            {
                if (name.Contains(want, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public bool MatchesFreeText(string name, string authorName, string categoryLabel)
        {
            if (FreeText.Length == 0)
                return true;
            return name.Contains(FreeText, StringComparison.OrdinalIgnoreCase)
                || authorName.Contains(FreeText, StringComparison.OrdinalIgnoreCase)
                || categoryLabel.Contains(FreeText, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>True when no date filter, or the row day is in range. Missing dates fail when a date filter is set.</summary>
        public bool MatchesDate(DateTime? rowDay)
        {
            if (After == null && Before == null)
                return true;
            if (rowDay == null)
                return false;
            var d = rowDay.Value.Date;
            if (After != null && d < After.Value.Date)
                return false;
            if (Before != null && d >= Before.Value.Date)
                return false;
            return true;
        }

        /// <summary>
        /// When a link was pasted, the row must match that GameBanana mod id or YouTube id.
        /// No link filter → always true.
        /// </summary>
        public bool MatchesLink(int gameBananaModId, string? pageUrl, string? archiveId, string? youtubeId)
        {
            if (LinkGameBananaModId == null && string.IsNullOrEmpty(LinkYoutubeId))
                return true;
            if (LinkGameBananaModId != null && gameBananaModId == LinkGameBananaModId.Value)
                return true;
            if (!string.IsNullOrEmpty(LinkYoutubeId))
            {
                if (string.Equals(youtubeId, LinkYoutubeId, StringComparison.OrdinalIgnoreCase))
                    return true;
                if (string.Equals(archiveId, LinkYoutubeId, StringComparison.OrdinalIgnoreCase))
                    return true;
                if (!string.IsNullOrEmpty(pageUrl)
                    && pageUrl.Contains(LinkYoutubeId, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            if (LinkGameBananaModId != null
                && !string.IsNullOrEmpty(pageUrl)
                && pageUrl.Contains("/" + LinkGameBananaModId.Value, StringComparison.Ordinal))
                return true;
            return false;
        }
    }
}
