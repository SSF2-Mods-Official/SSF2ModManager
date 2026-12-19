using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Reads a mod SWF and refuses network calls, a second SWF, and a file write.
    /// A file that is not a readable SWF is refused. A banned name split across two
    /// nearby strings is refused too.
    /// </summary>
    public static class SwfApiScan
    {
        // getDefinitionByName alone is allowed — stock fighters use it for filters /
        // linkages. Abuse that loads a refused API still trips on that API's name.
        public static readonly string[] Refused =
        [
            "URLLoader",
            "URLRequest",
            "URLStream",
            "navigateToURL",
            "Socket",
            "ExternalInterface",
            "FileReference",
            "ApplicationDomain",
            "loadBytes",
            "FileStream",
            "FileMode",
            "flash.filesystem",
            "fromCharCode"
        ];

        private static readonly byte[][] RefusedAscii =
            Refused.Select(Encoding.ASCII.GetBytes).ToArray();

        /// <summary>Changes when the refused names change, so an old pass is scanned again.</summary>
        public static readonly string RulesId = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("|", Refused)))).ToLowerInvariant();

        /// <summary>
        /// Optional UI prompt invoked when a SWF fails the security audit.
        /// Return true to allow this exact file (recorded by SHA-256) and proceed.
        /// Null in headless/test runs, which always refuse.
        /// </summary>
        public static Func<string, IReadOnlyList<string>, bool>? ConfirmProceedOverride { get; set; }

        /// <summary>Optional path override for unit tests.</summary>
        public static string? AllowlistPathOverride { get; set; }

        private static readonly object AllowlistLock = new();
        private static HashSet<string>? _allowlistCache;
        private static string? _allowlistCachePath;

        private static string AllowlistPath() =>
            string.IsNullOrWhiteSpace(AllowlistPathOverride)
                ? Path.Combine(AppPaths.AppDataDir, "security-audit-allowlist.json")
                : AllowlistPathOverride!;

        public static void ResetAllowlistCache()
        {
            lock (AllowlistLock)
            {
                _allowlistCache = null;
                _allowlistCachePath = null;
            }
        }

        private static HashSet<string> LoadAllowlistLocked()
        {
            var path = AllowlistPath();
            if (_allowlistCache != null && string.Equals(_allowlistCachePath, path, StringComparison.OrdinalIgnoreCase))
                return _allowlistCache;

            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (File.Exists(path))
                {
                    var arr = Newtonsoft.Json.Linq.JArray.Parse(File.ReadAllText(path));
                    foreach (var tok in arr)
                    {
                        var h = tok?.ToString()?.Trim();
                        if (!string.IsNullOrWhiteSpace(h))
                            set.Add(h);
                    }
                }
            }
            catch { }

            _allowlistCache = set;
            _allowlistCachePath = path;
            return set;
        }

        private static void SaveAllowlistLocked(HashSet<string> set)
        {
            try
            {
                var path = AllowlistPath();
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrWhiteSpace(dir))
                    Directory.CreateDirectory(dir);
                var arr = new Newtonsoft.Json.Linq.JArray(set.OrderBy(h => h, StringComparer.OrdinalIgnoreCase));
                File.WriteAllText(path, arr.ToString(Newtonsoft.Json.Formatting.Indented));
            }
            catch { }
        }

        private static IReadOnlyList<string> ComputeHashes(byte[] bytes)
        {
            var hashes = new List<string>(2);
            var rawHash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
            hashes.Add(rawHash);
            try
            {
                var unwrapped = SwfPackage.ToSwf(bytes);
                var unwrappedHash = Convert.ToHexString(SHA256.HashData(unwrapped)).ToLowerInvariant();
                if (!string.Equals(unwrappedHash, rawHash, StringComparison.OrdinalIgnoreCase))
                    hashes.Add(unwrappedHash);
            }
            catch { }
            return hashes;
        }

        public static bool IsUserAllowed(byte[] bytes)
        {
            var hashes = ComputeHashes(bytes);
            lock (AllowlistLock)
            {
                var set = LoadAllowlistLocked();
                return hashes.Any(h => set.Contains(h));
            }
        }

        public static bool IsUserAllowedFile(string path, string? precomputedFileSha256 = null)
        {
            if (!string.IsNullOrWhiteSpace(precomputedFileSha256))
            {
                lock (AllowlistLock)
                {
                    if (LoadAllowlistLocked().Contains(precomputedFileSha256.Trim()))
                        return true;
                }
            }
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return false;
            try
            {
                return IsUserAllowed(File.ReadAllBytes(path));
            }
            catch
            {
                return false;
            }
        }

        public static void AllowBytes(byte[] bytes, string? label = null)
        {
            var hashes = ComputeHashes(bytes);
            lock (AllowlistLock)
            {
                var set = LoadAllowlistLocked();
                var added = false;
                foreach (var h in hashes)
                {
                    if (set.Add(h))
                        added = true;
                }
                if (added)
                    SaveAllowlistLocked(set);
            }
        }

        public static void AllowFile(string path, string? label = null)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return;
            AllowBytes(File.ReadAllBytes(path), label ?? Path.GetFileName(path));
        }

        public static IReadOnlyList<string> RefusedIn(string path) =>
            RefusedIn(File.ReadAllBytes(path));

        public static IReadOnlyList<string> RefusedIn(byte[] bytes)
        {
            var found = new List<string>();
            Scan(bytes, found, 0, requireReadable: true);
            return found.Distinct(StringComparer.Ordinal).ToList();
        }

        /// <summary>
        /// Throws when <paramref name="path"/> contains a refused API (unless user-allowed).
        /// Used on download/import before an expansion folder is written.
        /// </summary>
        public static void EnsureClean(string path, string? label = null)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                throw new FileNotFoundException("SWF was not found for the security audit.", path);
            var who = string.IsNullOrWhiteSpace(label) ? Path.GetFileName(path) : label.Trim();
            EnsureClean(File.ReadAllBytes(path), who);
        }

        /// <summary>
        /// Throws when <paramref name="bytes"/> contain a refused API (unless user-allowed).
        /// </summary>
        public static void EnsureClean(byte[] bytes, string? label = null)
        {
            var hits = RefusedIn(bytes);
            if (hits.Count == 0)
                return;
            var who = string.IsNullOrWhiteSpace(label) ? "SWF" : label.Trim();
            if (IsUserAllowed(bytes))
                return;
            if (ConfirmProceedOverride != null && ConfirmProceedOverride(who, hits))
            {
                AllowBytes(bytes, who);
                DebugLogger.Log($"[security] user allowed: {who} ({string.Join(", ", hits)})");
                return;
            }
            throw new InvalidDataException(
                "Security audit refused " + who + ": " + string.Join(", ", hits));
        }

        public static byte[] Decompress(byte[] bytes)
        {
            try { return SwfPackage.ToSwf(bytes); }
            catch
            {
                if (TryPlain(bytes, out var plain))
                    return plain;
                return bytes;
            }
        }

        private static void Scan(byte[] bytes, List<string> found, int depth, bool requireReadable)
        {
            if (!TryUnwrap(bytes, out var plain))
            {
                if (requireReadable)
                    found.Add("unreadable");
                return;
            }
            if (TryCollectScannableRegions(plain, out var regions))
            {
                foreach (var (offset, length) in regions)
                    NoteSpan(plain.AsSpan(offset, length), found);
                if (depth >= 2)
                    return;
                foreach (var (offset, length) in regions)
                {
                    var regionEnd = offset + length;
                    for (var i = offset; i + 8 <= regionEnd; i++)
                    {
                        if (!IsSwfMark(plain, i))
                            continue;
                        if (plain[i + 3] is < 1 or > 60)
                            continue;
                        var nested = new byte[regionEnd - i];
                        Buffer.BlockCopy(plain, i, nested, 0, nested.Length);
                        var nestedHits = new List<string>();
                        // Nested false CWS marks must not poison the outer file with "unreadable".
                        Scan(nested, nestedHits, depth + 1, requireReadable: false);
                        var refused = nestedHits.Where(h => h != "unreadable").ToList();
                        if (refused.Count == 0)
                            continue;
                        found.AddRange(refused);
                        return;
                    }
                }
                return;
            }

            NoteSpan(plain.AsSpan(), found);
            if (depth >= 2)
                return;
            for (var i = 8; i + 3 < plain.Length; i++)
            {
                if (!IsSwfMark(plain, i))
                    continue;
                var nested = new byte[plain.Length - i];
                Buffer.BlockCopy(plain, i, nested, 0, nested.Length);
                var nestedHits = new List<string>();
                // Nested false CWS marks must not poison the outer file with "unreadable".
                Scan(nested, nestedHits, depth + 1, requireReadable: false);
                var refused = nestedHits.Where(h => h != "unreadable").ToList();
                if (refused.Count == 0)
                    continue;
                found.AddRange(refused);
                return;
            }
        }

        private static bool TryCollectScannableRegions(byte[] plain, out List<(int Offset, int Length)> regions)
        {
            regions = new List<(int Offset, int Length)>();
            if (plain.Length < 21 || plain[0] != (byte)'F' || plain[1] != (byte)'W' || plain[2] != (byte)'S')
                return false;

            var pos = 8;
            var nbits = plain[pos] >> 3;
            var rectBytes = (5 + nbits * 4 + 7) / 8;
            pos += rectBytes + 4;
            if (pos <= 8 || pos >= plain.Length)
                return false;

            var sawEnd = false;
            var tagCount = 0;
            while (pos + 2 <= plain.Length)
            {
                var code = plain[pos] | (plain[pos + 1] << 8);
                var type = code >> 6;
                var len = code & 0x3F;
                var hdr = 2;
                if (len == 0x3F)
                {
                    if (pos + 6 > plain.Length)
                        return false;
                    len = plain[pos + 2]
                        | (plain[pos + 3] << 8)
                        | (plain[pos + 4] << 16)
                        | (plain[pos + 5] << 24);
                    hdr = 6;
                }
                if (len < 0 || pos + hdr + len > plain.Length)
                    return false;

                tagCount++;
                var dataStart = pos + hdr;
                pos = dataStart + len;

                if (type == 0)
                {
                    sawEnd = true;
                    break;
                }

                // Skip pure media/geometry tags that cannot contain ActionScript or embedded SWFs.
                if (type is 6 or 8 or 20 or 21 or 35 or 36 or 90   // Bitmaps
                    or 14 or 18 or 19 or 45 or 60 or 61           // Audio/Video
                    or 2 or 10 or 22 or 32 or 46 or 48 or 75 or 83 or 84) // Shapes/Fonts/Morphs
                {
                    continue;
                }

                if (len > 0)
                    regions.Add((dataStart, len));
            }

            return sawEnd || tagCount >= 2;
        }

        private static bool TryUnwrap(byte[] bytes, out byte[] plain)
        {
            try
            {
                plain = SwfPackage.ToSwf(bytes);
                return plain.Length > 0;
            }
            catch
            {
                return TryPlain(bytes, out plain);
            }
        }

        private static void NoteSpan(ReadOnlySpan<byte> span, List<string> found)
        {
            for (var k = 0; k < Refused.Length; k++)
            {
                if (span.IndexOf(RefusedAscii[k]) >= 0)
                    found.Add(Refused[k]);
            }
            var runs = Runs(span);
            for (var i = 0; i < runs.Count; i++)
            {
                for (var j = i + 1; j < runs.Count && runs[j].Start - runs[i].End <= 8; j++)
                {
                    var joined = runs[i].Text + runs[j].Text;
                    foreach (var name in Refused)
                    {
                        if (joined.Contains(name, StringComparison.Ordinal)
                            && !runs[i].Text.Contains(name, StringComparison.Ordinal)
                            && !runs[j].Text.Contains(name, StringComparison.Ordinal))
                            found.Add(name);
                    }
                }
            }
        }

        private static bool TryPlain(byte[] bytes, out byte[] plain)
        {
            plain = bytes;
            if (bytes.Length < 3)
                return false;
            var kind = Encoding.ASCII.GetString(bytes, 0, 3);
            if (kind == "FWS")
                return true;
            if (kind == "ZWS" || bytes.Length < 8 || kind != "CWS")
                return false;
            if (TryZlib(bytes, 8, out plain))
                return true;
            // Some payloads inflate when the 2-byte zlib wrapper is skipped.
            return bytes.Length > 10 && TryDeflate(bytes, 10, out plain);
        }

        private static bool TryZlib(byte[] bytes, int offset, out byte[] plain)
        {
            plain = Array.Empty<byte>();
            try
            {
                using var input = new MemoryStream(bytes, offset, bytes.Length - offset);
                using var zlib = new ZLibStream(input, CompressionMode.Decompress);
                using var output = new MemoryStream();
                zlib.CopyTo(output);
                plain = output.ToArray();
                return plain.Length > 0;
            }
            catch
            {
                return false;
            }
        }

        private static bool TryDeflate(byte[] bytes, int offset, out byte[] plain)
        {
            plain = Array.Empty<byte>();
            try
            {
                using var input = new MemoryStream(bytes, offset, bytes.Length - offset);
                using var deflate = new DeflateStream(input, CompressionMode.Decompress);
                using var output = new MemoryStream();
                deflate.CopyTo(output);
                plain = output.ToArray();
                return plain.Length > 0;
            }
            catch
            {
                return false;
            }
        }

        private static bool IsSwfMark(byte[] bytes, int i) =>
            (bytes[i] == (byte)'F' || bytes[i] == (byte)'C' || bytes[i] == (byte)'Z')
            && bytes[i + 1] == (byte)'W' && bytes[i + 2] == (byte)'S';

        private readonly struct Run
        {
            public Run(int start, int end, string text)
            {
                Start = start;
                End = end;
                Text = text;
            }

            public int Start { get; }
            public int End { get; }
            public string Text { get; }
        }

        private static List<Run> Runs(ReadOnlySpan<byte> bytes)
        {
            var runs = new List<Run>();
            var i = 0;
            while (i < bytes.Length)
            {
                if (bytes[i] < 32 || bytes[i] > 126)
                {
                    i++;
                    continue;
                }
                var start = i;
                while (i < bytes.Length && bytes[i] >= 32 && bytes[i] <= 126)
                    i++;
                if (i - start >= 2 && i - start <= 80)
                    runs.Add(new Run(start, i, Encoding.ASCII.GetString(bytes.Slice(start, i - start))));
            }
            return runs;
        }
    }
}
