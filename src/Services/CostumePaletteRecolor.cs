using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    /// <summary>One palette pair (source → replacement), RGB matched ignoring alpha on the source.</summary>
    public readonly struct CostumePalettePair
    {
        public CostumePalettePair(uint sourceArgb, uint replacementArgb)
        {
            SourceArgb = sourceArgb;
            ReplacementArgb = replacementArgb;
        }

        public uint SourceArgb { get; }
        public uint ReplacementArgb { get; }
    }

    /// <summary>
    /// Reads base <c>paletteSwapPA</c> (or <c>paletteSwap</c>) and recolors BGRA pixels.
    /// Import can pass Misc.as / costume JSON; Amy-style fighters often ship without a pool in the SWF.
    /// </summary>
    public static class CostumePaletteRecolor
    {
        public static IReadOnlyList<CostumePalettePair> ParseBasePalettePa(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return Array.Empty<CostumePalettePair>();

            // Prefer the first push that flags base:true and has paletteSwapPA.
            var baseBlock = Regex.Match(
                text,
                @"\{[^{}]*\bbase\b\s*:\s*true[^{}]*paletteSwapPA\s*:\s*\{(?<pa>[^{}]*)\}",
                RegexOptions.IgnoreCase | RegexOptions.Singleline);
            if (!baseBlock.Success)
            {
                baseBlock = Regex.Match(
                    text,
                    @"paletteSwapPA\s*:\s*\{\s*colors\s*:\s*\[(?<c>[^\]]*)\]\s*,\s*replacements\s*:\s*\[(?<r>[^\]]*)\]",
                    RegexOptions.IgnoreCase | RegexOptions.Singleline);
                if (baseBlock.Success)
                    return ParseArrays(baseBlock.Groups["c"].Value, baseBlock.Groups["r"].Value);
                return Array.Empty<CostumePalettePair>();
            }

            var pa = baseBlock.Groups["pa"].Success ? baseBlock.Groups["pa"].Value : baseBlock.Value;
            var colors = Regex.Match(pa, @"colors\s*:\s*\[(?<c>[^\]]*)\]", RegexOptions.IgnoreCase);
            var reps = Regex.Match(pa, @"replacements\s*:\s*\[(?<r>[^\]]*)\]", RegexOptions.IgnoreCase);
            if (!colors.Success || !reps.Success)
                return Array.Empty<CostumePalettePair>();
            return ParseArrays(colors.Groups["c"].Value, reps.Groups["r"].Value);
        }

        public static IReadOnlyList<CostumePalettePair> LoadFromFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return Array.Empty<CostumePalettePair>();
            var text = File.ReadAllText(path);
            if (path.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    var jo = JToken.Parse(text);
                    // [{base:true, paletteSwapPA:{colors:[], replacements:[]}}, ...]
                    if (jo is JArray arr)
                    {
                        foreach (var item in arr.OfType<JObject>())
                        {
                            if (item["base"]?.Value<bool>() != true) continue;
                            var pa = item["paletteSwapPA"] as JObject ?? item["paletteSwap"] as JObject;
                            if (pa == null) continue;
                            return FromJsonArrays(pa["colors"] as JArray, pa["replacements"] as JArray);
                        }
                    }
                    if (jo is JObject root)
                    {
                        var pa = root["paletteSwapPA"] as JObject ?? root["paletteSwap"] as JObject;
                        if (pa != null)
                            return FromJsonArrays(pa["colors"] as JArray, pa["replacements"] as JArray);
                    }
                }
                catch { /* fall through to text parse */ }
            }
            return ParseBasePalettePa(text);
        }

        public static byte[] ApplyToBgra(byte[] bgra, IReadOnlyList<CostumePalettePair> pairs)
        {
            if (bgra == null)
                return Array.Empty<byte>();
            if (pairs == null || pairs.Count == 0)
                return bgra;
            var map = new Dictionary<int, uint>();
            foreach (var p in pairs)
            {
                var srcRgb = (int)(p.SourceArgb & 0x00FFFFFFu);
                var dst = p.ReplacementArgb;
                // Skip no-ops (same RGB).
                if (srcRgb == (int)(dst & 0x00FFFFFFu))
                    continue;
                map[srcRgb] = dst;
            }
            if (map.Count == 0)
                return bgra;

            var dest = (byte[])bgra.Clone();
            for (var i = 0; i + 3 < dest.Length; i += 4)
            {
                if (dest[i + 3] < 8)
                    continue;
                // BGRA → pack as 0x00RRGGBB for match against Flash ARGB lower 24 bits.
                var rgb = dest[i] | (dest[i + 1] << 8) | (dest[i + 2] << 16);
                if (!map.TryGetValue(rgb, out var argb))
                    continue;
                dest[i] = (byte)(argb & 0xFF);           // B
                dest[i + 1] = (byte)((argb >> 8) & 0xFF);  // G
                dest[i + 2] = (byte)((argb >> 16) & 0xFF); // R
                // Keep original alpha unless replacement specifies opaque Flash color with alpha.
                var a = (byte)((argb >> 24) & 0xFF);
                if (a != 0)
                    dest[i + 3] = a;
            }
            return dest;
        }

        private static IReadOnlyList<CostumePalettePair> FromJsonArrays(JArray? colors, JArray? reps)
        {
            if (colors == null || reps == null)
                return Array.Empty<CostumePalettePair>();
            var n = Math.Min(colors.Count, reps.Count);
            var list = new List<CostumePalettePair>(n);
            for (var i = 0; i < n; i++)
            {
                if (!TryParseUint(colors[i]?.ToString(), out var c)) continue;
                if (!TryParseUint(reps[i]?.ToString(), out var r)) continue;
                list.Add(new CostumePalettePair(c, r));
            }
            return list;
        }

        private static IReadOnlyList<CostumePalettePair> ParseArrays(string colorsCsv, string repsCsv)
        {
            var colors = SplitNums(colorsCsv);
            var reps = SplitNums(repsCsv);
            var n = Math.Min(colors.Count, reps.Count);
            var list = new List<CostumePalettePair>(n);
            for (var i = 0; i < n; i++)
                list.Add(new CostumePalettePair(colors[i], reps[i]));
            return list;
        }

        private static List<uint> SplitNums(string csv)
        {
            var list = new List<uint>();
            foreach (Match m in Regex.Matches(csv ?? "", @"-?\d+|0x[0-9a-fA-F]+"))
            {
                if (TryParseUint(m.Value, out var v))
                    list.Add(v);
            }
            return list;
        }

        private static bool TryParseUint(string? s, out uint value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(s)) return false;
            s = s.Trim().TrimEnd(',');
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                return uint.TryParse(s.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value);
            if (long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var signed))
            {
                value = unchecked((uint)signed);
                return true;
            }
            return false;
        }
    }
}
