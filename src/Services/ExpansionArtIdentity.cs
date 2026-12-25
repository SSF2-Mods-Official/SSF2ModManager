using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Art roots resolved from a fighter SWF SymbolClass (not packed ABC key adjacency).
    /// Amy: rosy / rosy_head / sonic_symbol1. Wolf: wolf / wolf_head / Starwolf_Symbol.
    /// </summary>
    public sealed class ExpansionArtIdentity
    {
        public string? LinkageId { get; init; }
        public string? HeadLinkage { get; init; }
        public string? SeriesIcon { get; init; }
        public string? DisplayName { get; init; }
        public bool IsNineB { get; init; }
        public IReadOnlyList<string> SymbolNames { get; init; } = Array.Empty<string>();

        public static ExpansionArtIdentity Resolve(byte[]? swfBytes, string? preferRoot = null) =>
            ExpansionArtIdentityResolver.Resolve(swfBytes, preferRoot);

        public static ExpansionArtIdentity ResolveFile(string path, string? preferRoot = null) =>
            ExpansionArtIdentityResolver.ResolveFile(path, preferRoot);
    }

    public static class ExpansionArtIdentityResolver
    {
        private static readonly Regex UnderscoreSymbol = new(
            @"_symbol",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

        /// <summary>Resolve art identity from SWF bytes (plain or compressed).</summary>
        public static ExpansionArtIdentity Resolve(byte[]? swfBytes, string? preferRoot = null)
        {
            if (swfBytes == null || swfBytes.Length < 8)
                return new ExpansionArtIdentity();

            byte[] plain;
            try { plain = SwfPackage.ToSwf(swfBytes); }
            catch { return new ExpansionArtIdentity(); }

            var symbols = SwfPackage.SymbolClassNames(plain)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var bare = symbols
                .Where(n => n.IndexOf('.') < 0 && n.IndexOf(':') < 0)
                .ToList();
            var set = new HashSet<string>(bare, StringComparer.OrdinalIgnoreCase);

            var display = ReadDisplayName(plain);
            var linkage = PickLinkageRoot(bare, set, preferRoot, display);
            var head = linkage != null && set.Contains(linkage + "_head")
                ? linkage + "_head"
                : null;
            var icon = PickSeriesIcon(bare);
            var nineb = Encoding.ASCII.GetString(plain).IndexOf("getChar1", StringComparison.Ordinal) >= 0;

            return new ExpansionArtIdentity
            {
                LinkageId = linkage,
                HeadLinkage = head,
                SeriesIcon = icon,
                DisplayName = display,
                IsNineB = nineb,
                SymbolNames = symbols
            };
        }

        public static ExpansionArtIdentity ResolveFile(string path, string? preferRoot = null)
        {
            if (string.IsNullOrWhiteSpace(path) || !System.IO.File.Exists(path))
                return new ExpansionArtIdentity();
            return Resolve(System.IO.File.ReadAllBytes(path), preferRoot);
        }

        /// <summary>
        /// Bare SymbolClass name for series icon.
        /// Prefer <c>_Symbol</c>, then underscore-bounded <c>symbol</c>; skip <c>_fla</c> and UNUSED.
        /// </summary>
        public static string? PickSeriesIcon(IEnumerable<string> bareNames)
        {
            var bare = (bareNames ?? Array.Empty<string>())
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Where(n => n.IndexOf('.') < 0 && n.IndexOf(':') < 0)
                .Where(n => n.IndexOf("UNUSED", StringComparison.OrdinalIgnoreCase) < 0)
                .Where(n => !n.StartsWith("Symbol", StringComparison.OrdinalIgnoreCase)
                            || UnderscoreSymbol.IsMatch(n))
                .ToList();

            string? Prefer(Func<string, bool> pred) =>
                bare.FirstOrDefault(pred);

            var hit = Prefer(n => n.IndexOf("_Symbol", StringComparison.OrdinalIgnoreCase) >= 0);
            if (hit != null) return hit;

            hit = Prefer(n => UnderscoreSymbol.IsMatch(n));
            if (hit != null) return hit;

            // Last resort: contains "symbol" but not a naked Symbol123.
            hit = Prefer(n =>
                n.IndexOf("symbol", StringComparison.OrdinalIgnoreCase) >= 0
                && !Regex.IsMatch(n, @"^Symbol\d+$", RegexOptions.IgnoreCase));
            return hit;
        }

        public static string? PickLinkageRoot(
            IReadOnlyList<string> bareNames,
            ISet<string> set,
            string? preferRoot,
            string? displayName)
        {
            var candidates = bareNames
                .Where(n => CharacterCloneService.IsPlainLinkage(n))
                .Where(n => !n.EndsWith("_head", StringComparison.OrdinalIgnoreCase))
                .Where(n => !n.EndsWith("_hud", StringComparison.OrdinalIgnoreCase))
                .Where(n => set.Contains(n + "_head"))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (candidates.Count == 0)
                return null;

            if (!string.IsNullOrWhiteSpace(preferRoot))
            {
                var pref = candidates.FirstOrDefault(c =>
                    c.Equals(preferRoot.Trim(), StringComparison.OrdinalIgnoreCase));
                if (pref != null) return pref;
            }

            if (!string.IsNullOrWhiteSpace(displayName))
            {
                var compact = Regex.Replace(displayName, @"[^A-Za-z0-9]", "");
                var byDisplay = candidates.FirstOrDefault(c =>
                    c.Equals(compact, StringComparison.OrdinalIgnoreCase));
                if (byDisplay != null) return byDisplay;
            }

            // Prefer shorter roots (rosy over rosy_something if both had heads).
            return candidates.OrderBy(c => c.Length).ThenBy(c => c, StringComparer.OrdinalIgnoreCase).First();
        }

        private static string? ReadDisplayName(byte[] plain)
        {
            var fromAbc = SwfPackage.ReadDisplayName(plain);
            if (!string.IsNullOrWhiteSpace(fromAbc))
                return fromAbc;

            var strings = new List<string>();
            for (var i = 0; i < plain.Length;)
            {
                if (plain[i] >= 32 && plain[i] < 127)
                {
                    var start = i;
                    while (i < plain.Length && plain[i] >= 32 && plain[i] < 127)
                        i++;
                    if (i - start >= 2 && i - start <= 80)
                        strings.Add(Encoding.ASCII.GetString(plain, start, i - start));
                }
                else i++;
            }

            for (var n = 0; n + 1 < strings.Count; n++)
            {
                if (strings[n] != "displayName")
                    continue;
                var next = strings[n + 1];
                if (string.IsNullOrWhiteSpace(next)
                    || next.Equals("null", StringComparison.OrdinalIgnoreCase)
                    || IsIdentityOrStatsKey(next))
                    continue;
                return next.Trim();
            }
            return null;
        }

        /// <summary>True when a constant-pool neighbor is another key, not a value.</summary>
        public static bool IsIdentityOrStatsKey(string value)
        {
            if (string.IsNullOrEmpty(value)) return true;
            // Reuse the clone-service guard set via public probe: keys we must never treat as linkage.
            return value is "classAPI" or "statsName" or "displayName" or "linkage_id" or "linkage_id2"
                or "linkage_id_special" or "finalSmashCutin" or "thumbnail" or "seriesIcon"
                or "width" or "height" or "guid" or "resources" or "characters"
                or "persistent" or "normalStats_id" or "specialStats_id" or "jumpSpeed"
                or "jumpSpeedMidair" or "jumpStartup" or "shortHopSpeed" or "max_jumpSpeed"
                or "groundToAirMultiplier" or "dodgeSpeed" or "dodgeDecel" or "gravity"
                or "weight1" or "revivalEffect" or "tiltTossMultiplier";
        }
    }
}
