using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Turns an imported .swf or .ssf into a plain SWF.
    /// A .ssf may be a compressed SWF, a zlib package with the 8-byte length header, or both.
    /// </summary>
    public static class SwfPackage
    {
        public static byte[] ToSwf(byte[] raw)
        {
            if (raw == null || raw.Length < 8)
                throw new InvalidDataException("That file is not a SWF or an SSF2 .ssf package.");
            if (IsSwf(raw))
                return UnpackSwf(raw);

            var packaged = DataFolderCompression.TryUnwrap(raw);
            if (packaged != null)
                return ToSwf(packaged);

            try
            {
                using var input = new MemoryStream(raw);
                using var zlib = new ZLibStream(input, CompressionMode.Decompress, leaveOpen: true);
                using var inflated = new MemoryStream();
                zlib.CopyTo(inflated);
                var body = inflated.ToArray();
                if (IsSwf(body) || DataFolderCompression.TryUnwrap(body) != null)
                    return ToSwf(body);
            }
            catch (InvalidDataException)
            {
                throw;
            }
            catch
            {
            }

            throw new InvalidDataException("That file is not a SWF or an SSF2 .ssf package.");
        }

        private static byte[] UnpackSwf(byte[] raw)
        {
            if (raw[0] == (byte)'F')
                return raw;
            if (raw[0] == (byte)'C')
                return Inflate(raw, zlib: true);
            if (raw[0] == (byte)'Z')
                throw new InvalidDataException("That SWF is LZMA-compressed (ZWS). Save it as FWS or CWS, then import it.");
            return raw;
        }

        private static byte[] Inflate(byte[] raw, bool zlib)
        {
            using var payload = new MemoryStream(raw, 8, raw.Length - 8, writable: false);
            using Stream inflater = zlib
                ? new ZLibStream(payload, CompressionMode.Decompress, leaveOpen: true)
                : new DeflateStream(payload, CompressionMode.Decompress, leaveOpen: true);
            using var body = new MemoryStream();
            inflater.CopyTo(body);
            var data = body.ToArray();
            var swf = new byte[8 + data.Length];
            swf[0] = (byte)'F';
            swf[1] = (byte)'W';
            swf[2] = (byte)'S';
            swf[3] = raw[3];
            var length = swf.Length;
            swf[4] = (byte)length;
            swf[5] = (byte)(length >> 8);
            swf[6] = (byte)(length >> 16);
            swf[7] = (byte)(length >> 24);
            Buffer.BlockCopy(data, 0, swf, 8, data.Length);
            return swf;
        }

        /// <summary>
        /// FFDec only opens FWS, CWS, and ZWS. An .ssf package is written as a plain SWF in <paramref name="workDirectory"/>.
        /// </summary>
        public static string EnsurePlainSwf(string sourcePath, string workDirectory)
        {
            var raw = File.ReadAllBytes(sourcePath);
            if (IsSwf(raw))
                return sourcePath;
            Directory.CreateDirectory(workDirectory);
            var dest = Path.Combine(workDirectory, Path.GetFileNameWithoutExtension(sourcePath) + ".swf");
            File.WriteAllBytes(dest, ToSwf(raw));
            return dest;
        }

        private static bool IsSwf(byte[] raw)
        {
            return raw.Length >= 8
                && (raw[0] == (byte)'F' || raw[0] == (byte)'C' || raw[0] == (byte)'Z')
                && raw[1] == (byte)'W'
                && raw[2] == (byte)'S';
        }

        /// <summary>
        /// True for a Beta or 0.9b stage SWF: has a <c>backgrounds</c> list, exports a <c>stage_*</c>
        /// SymbolClass (other than <c>stage_effects</c>), registers <c>"stage"</c> (and not a mode/character),
        /// or carries 0.9b <c>cameraParameters</c>.
        /// </summary>
        public static bool IsStage(byte[] swf)
        {
            if (IndexOf(swf, "backgrounds"u8) >= 0)
                return true;
            if (SymbolClassNames(swf).Any(n =>
                    n.StartsWith("stage_", StringComparison.Ordinal)
                    && n.Length > "stage_".Length
                    && !n.Equals("stage_effects", StringComparison.Ordinal)))
                return true;
            var regs = RegisterCalls(swf);
            if (regs.Any(r => r.Key == "stage")
                && !regs.Any(r => r.Key is "mode" or "characters"))
                return true;
            return IndexOf(swf, "cameraParameters"u8) >= 0
                && IndexOf(swf, "jumpSpeed"u8) < 0
                && IndexOf(swf, "statsName"u8) < 0;
        }

        public static bool IsCharacter(byte[] swf) =>
            !IsStage(swf) && (IndexOf(swf, "jumpSpeed"u8) >= 0 || IndexOf(swf, "statsName"u8) >= 0);

        /// <summary>
        /// SymbolClass name stored for character id 0. That is the document class.
        /// <c>Main</c> is a beta file. A name ending in <c>MainTimeline</c> is a Flash timeline export.
        /// </summary>
        public static string? DocumentClass(byte[] raw)
        {
            byte[] swf;
            try
            {
                swf = ToSwf(raw);
            }
            catch
            {
                return null;
            }
            if (swf.Length < 12 || swf[0] != (byte)'F')
                return null;

            var pos = 8;
            if (!SkipRect(swf, ref pos))
                return null;
            pos += 4;
            if (pos > swf.Length)
                return null;

            string? found = null;
            while (pos + 2 <= swf.Length)
            {
                var code = swf[pos] | (swf[pos + 1] << 8);
                pos += 2;
                var type = code >> 6;
                var length = code & 0x3F;
                if (length == 0x3F)
                {
                    if (pos + 4 > swf.Length)
                        return found;
                    length = swf[pos]
                        | (swf[pos + 1] << 8)
                        | (swf[pos + 2] << 16)
                        | (swf[pos + 3] << 24);
                    pos += 4;
                }
                if (length < 0 || pos + length > swf.Length)
                    return found;
                if (type == 0)
                    break;
                if (type == 76)
                    found = SymbolClassDocument(swf, pos, length) ?? found;
                pos += length;
            }
            return found;
        }

        /// <summary>
        /// DefineBinaryData bytes for the SymbolClass name that contains <paramref name="namePart"/>.
        /// That is the <c>mappingsJSON</c> blob inside the mappings SWF.
        /// </summary>
        public static byte[]? ExportedBinary(byte[] raw, string namePart)
        {
            byte[] swf;
            try
            {
                swf = ToSwf(raw);
            }
            catch
            {
                return null;
            }
            if (swf.Length < 12 || swf[0] != (byte)'F')
                return null;

            var pos = 8;
            if (!SkipRect(swf, ref pos))
                return null;
            pos += 4;
            if (pos > swf.Length)
                return null;

            var blobs = new Dictionary<int, byte[]>();
            var names = new Dictionary<int, string>();
            while (pos + 2 <= swf.Length)
            {
                var code = swf[pos] | (swf[pos + 1] << 8);
                pos += 2;
                var type = code >> 6;
                var length = code & 0x3F;
                if (length == 0x3F)
                {
                    if (pos + 4 > swf.Length)
                        return null;
                    length = swf[pos]
                        | (swf[pos + 1] << 8)
                        | (swf[pos + 2] << 16)
                        | (swf[pos + 3] << 24);
                    pos += 4;
                }
                if (length < 0 || pos + length > swf.Length)
                    return null;
                if (type == 0)
                    break;
                if (type == 87 && length >= 6)
                {
                    var id = swf[pos] | (swf[pos + 1] << 8);
                    var data = new byte[length - 6];
                    Buffer.BlockCopy(swf, pos + 6, data, 0, data.Length);
                    blobs[id] = data;
                }
                else if (type == 76)
                {
                    foreach (var pair in ReadSymbolClassPairs(swf, pos, length))
                        names[pair.Id] = pair.Name;
                }
                pos += length;
            }

            foreach (var pair in names)
            {
                if (pair.Value.Contains(namePart, StringComparison.OrdinalIgnoreCase)
                    && blobs.TryGetValue(pair.Key, out var data))
                    return data;
            }
            return null;
        }

        /// <summary>Every class name in SymbolClass tags. These are the names a loaded SWF exports.</summary>
        public static IReadOnlyList<string> SymbolClassNames(byte[] raw) =>
            SymbolClassMap(raw).Keys.ToList();

        /// <summary>
        /// Bare / dotted SymbolClass name → character id. Binary parse (no JPEXS).
        /// Later tags win when the same name appears twice.
        /// </summary>
        public static Dictionary<string, int> SymbolClassMap(byte[] raw)
        {
            var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            byte[] swf;
            try { swf = ToSwf(raw); }
            catch { return map; }
            if (swf.Length < 12 || swf[0] != (byte)'F')
                return map;

            var pos = 8;
            if (!SkipRect(swf, ref pos))
                return map;
            pos += 4;
            if (pos > swf.Length)
                return map;

            while (pos + 2 <= swf.Length)
            {
                var code = swf[pos] | (swf[pos + 1] << 8);
                pos += 2;
                var type = code >> 6;
                var length = code & 0x3F;
                if (length == 0x3F)
                {
                    if (pos + 4 > swf.Length)
                        return map;
                    length = swf[pos]
                        | (swf[pos + 1] << 8)
                        | (swf[pos + 2] << 16)
                        | (swf[pos + 3] << 24);
                    pos += 4;
                }
                if (length < 0 || pos + length > swf.Length)
                    return map;
                if (type == 0)
                    break;
                if (type == 76)
                {
                    foreach (var pair in ReadSymbolClassPairs(swf, pos, length))
                    {
                        if (!string.IsNullOrWhiteSpace(pair.Name))
                            map[pair.Name] = pair.Id;
                    }
                }
                pos += length;
            }
            return map;
        }

        /// <summary>
        /// Each <c>register("key", "value")</c> call in the SWF's ABC, in code order. Value is null when the second
        /// argument is not a string literal (<c>register("stage", draculascastle)</c>).
        /// </summary>
        public static IReadOnlyList<(string Key, string? Value)> RegisterCalls(byte[] raw)
        {
            var calls = new List<(string, string?)>();
            byte[] swf;
            try { swf = ToSwf(raw); }
            catch { return calls; }
            if (swf.Length < 12 || swf[0] != (byte)'F')
                return calls;
            var pos = 8;
            if (!SkipRect(swf, ref pos))
                return calls;
            pos += 4;
            while (pos + 2 <= swf.Length)
            {
                var code = swf[pos] | (swf[pos + 1] << 8);
                pos += 2;
                var type = code >> 6;
                var length = code & 0x3F;
                if (length == 0x3F)
                {
                    if (pos + 4 > swf.Length)
                        break;
                    length = swf[pos] | (swf[pos + 1] << 8) | (swf[pos + 2] << 16) | (swf[pos + 3] << 24);
                    pos += 4;
                }
                if (length < 0 || pos + length > swf.Length || type == 0)
                    break;
                if (type == 82 || type == 72)
                {
                    var abc = pos;
                    var end = pos + length;
                    if (type == 82)
                    {
                        abc += 4;
                        while (abc < end && swf[abc] != 0)
                            abc++;
                        abc++;
                    }
                    try { ReadRegisterCalls(swf, abc, end, calls); }
                    catch (IndexOutOfRangeException) { }
                }
                pos += length;
            }
            return calls;
        }

        private static void ReadRegisterCalls(byte[] b, int p, int end, List<(string, string?)> calls)
        {
            int U30()
            {
                int result = 0, shift = 0;
                for (var i = 0; i < 5; i++)
                {
                    var v = b[p++];
                    result |= (v & 0x7F) << shift;
                    if ((v & 0x80) == 0)
                        break;
                    shift += 7;
                }
                return result;
            }

            p += 4;
            for (int i = 1, n = U30(); i < n; i++) U30();
            for (int i = 1, n = U30(); i < n; i++) U30();
            var doubles = U30();
            p += Math.Max(0, doubles - 1) * 8;
            var stringCount = U30();
            var strings = new string[Math.Max(1, stringCount)];
            for (var i = 1; i < stringCount; i++)
            {
                var len = U30();
                strings[i] = System.Text.Encoding.UTF8.GetString(b, p, len);
                p += len;
            }
            var nsCount = U30();
            for (var i = 1; i < nsCount; i++) { p++; U30(); }
            var setCount = U30();
            for (var i = 1; i < setCount; i++) { for (int j = 0, c = U30(); j < c; j++) U30(); }
            var register = new HashSet<int>();
            var nameCount = U30();
            for (var i = 1; i < nameCount; i++)
            {
                var kind = b[p++];
                var name = 0;
                switch (kind)
                {
                    case 0x07: case 0x0D: U30(); name = U30(); break;
                    case 0x0F: case 0x10: name = U30(); break;
                    case 0x11: case 0x12: break;
                    case 0x09: case 0x0E: name = U30(); U30(); break;
                    case 0x1B: case 0x1C: U30(); break;
                    case 0x1D: U30(); for (int j = 0, c = U30(); j < c; j++) U30(); break;
                    default: return;
                }
                if (name > 0 && name < strings.Length && strings[name] == "register")
                    register.Add(i);
            }
            if (register.Count == 0)
                return;

            string? Str(int index) => index > 0 && index < strings.Length ? strings[index] : null;
            while (p < end - 2)
            {
                if (b[p] != 0x5D)
                {
                    p++;
                    continue;
                }
                var at = p;
                p++;
                if (!register.Contains(U30()) || p >= end || b[p] != 0x2C)
                {
                    p = at + 1;
                    continue;
                }
                p++;
                var key = Str(U30());
                string? value = null;
                if (p < end && b[p] == 0x2C)
                {
                    p++;
                    value = Str(U30());
                }
                if (key != null)
                    calls.Add((key, value));
            }
        }

        /// <summary>
        /// Reads the actual AVM2 <c>displayName</c> string assigned in <c>DoABC</c> bytecode
        /// (object literal <c>displayName: "Silver"</c> or <c>setproperty/initproperty displayName</c>),
        /// avoiding false matches from adjacent constant-pool strings.
        /// </summary>
        public static string? ReadDisplayName(byte[] raw)
        {
            byte[] swf;
            try { swf = ToSwf(raw); }
            catch { return null; }
            if (swf.Length < 12)
                return null;
            var nbits = (swf[8] >> 3) & 0x1F;
            var pos = 8 + (5 + nbits * 4 + 7) / 8 + 4;
            while (pos + 2 <= swf.Length)
            {
                var head = swf[pos] | (swf[pos + 1] << 8);
                pos += 2;
                var type = head >> 6;
                var length = head & 0x3F;
                if (length == 0x3F)
                {
                    if (pos + 4 > swf.Length)
                        break;
                    length = swf[pos] | (swf[pos + 1] << 8) | (swf[pos + 2] << 16) | (swf[pos + 3] << 24);
                    pos += 4;
                }
                if (type == 0 || length < 0 || pos + length > swf.Length)
                    break;
                if (type == 82 || type == 72)
                {
                    var abc = pos;
                    var end = pos + length;
                    if (type == 82)
                    {
                        abc += 4;
                        while (abc < end && swf[abc] != 0)
                            abc++;
                        abc++;
                    }
                    try
                    {
                        var found = ReadDisplayNameFromAbc(swf, abc, end);
                        if (!string.IsNullOrWhiteSpace(found))
                            return found;
                    }
                    catch (IndexOutOfRangeException) { }
                }
                pos += length;
            }
            return null;
        }

        private static string? ReadDisplayNameFromAbc(byte[] b, int p, int end)
        {
            int U30()
            {
                int result = 0, shift = 0;
                for (var i = 0; i < 5; i++)
                {
                    var v = b[p++];
                    result |= (v & 0x7F) << shift;
                    if ((v & 0x80) == 0)
                        break;
                    shift += 7;
                }
                return result;
            }

            p += 4;
            for (int i = 1, n = U30(); i < n; i++) U30();
            for (int i = 1, n = U30(); i < n; i++) U30();
            var doubles = U30();
            p += Math.Max(0, doubles - 1) * 8;
            var stringCount = U30();
            var strings = new string[Math.Max(1, stringCount)];
            var displayNameStrIdx = -1;
            for (var i = 1; i < stringCount; i++)
            {
                var len = U30();
                strings[i] = System.Text.Encoding.UTF8.GetString(b, p, len);
                if (displayNameStrIdx < 0 && strings[i] == "displayName")
                    displayNameStrIdx = i;
                p += len;
            }
            if (displayNameStrIdx < 0)
                return null;

            var nsCount = U30();
            for (var i = 1; i < nsCount; i++) { p++; U30(); }
            var setCount = U30();
            for (var i = 1; i < setCount; i++) { for (int j = 0, c = U30(); j < c; j++) U30(); }

            var displayNameMultinames = new HashSet<int>();
            var nameCount = U30();
            for (var i = 1; i < nameCount; i++)
            {
                var kind = b[p++];
                var name = 0;
                switch (kind)
                {
                    case 0x07: case 0x0D: U30(); name = U30(); break;
                    case 0x0F: case 0x10: name = U30(); break;
                    case 0x11: case 0x12: break;
                    case 0x09: case 0x0E: name = U30(); U30(); break;
                    case 0x1B: case 0x1C: U30(); break;
                    case 0x1D: U30(); for (int j = 0, c = U30(); j < c; j++) U30(); break;
                    default: return null;
                }
                if (name == displayNameStrIdx)
                    displayNameMultinames.Add(i);
            }

            string? Str(int index) => index > 0 && index < strings.Length ? strings[index] : null;
            static bool IsPlausibleDisplayName(string? s)
            {
                if (string.IsNullOrWhiteSpace(s)) return false;
                var t = s!.Trim();
                if (t.Length < 1 || t.Length > 48) return false;
                if (t.Equals("null", StringComparison.OrdinalIgnoreCase)) return false;
                if (ExpansionArtIdentityResolver.IsIdentityOrStatsKey(t)) return false;
                return true;
            }

            while (p < end - 3)
            {
                if (b[p] != 0x2C) // pushstring
                {
                    p++;
                    continue;
                }
                var at = p;
                p++;
                var idx1 = U30();
                if (p >= end)
                    break;

                // Pattern A: object literal key/value — pushstring "displayName", pushstring <value>
                if (idx1 == displayNameStrIdx && b[p] == 0x2C)
                {
                    p++;
                    var val = Str(U30());
                    if (IsPlausibleDisplayName(val))
                        return val!.Trim();
                    p = at + 1;
                    continue;
                }

                // Pattern B: property assignment — pushstring <value>, setproperty(0x61)/initproperty(0x68) displayName
                if (displayNameMultinames.Count > 0 && (b[p] == 0x61 || b[p] == 0x68))
                {
                    p++;
                    var mn = U30();
                    if (displayNameMultinames.Contains(mn))
                    {
                        var val = Str(idx1);
                        if (IsPlausibleDisplayName(val))
                            return val!.Trim();
                    }
                    p = at + 1;
                    continue;
                }

                p = at + 1;
            }
            return null;
        }

        public static bool IsBetaDocument(string? documentClass) =>
            !string.IsNullOrEmpty(documentClass)
            && (documentClass.Equals("Main", StringComparison.Ordinal)
                || documentClass.EndsWith(".Main", StringComparison.Ordinal));

        public static bool IsTimelineDocument(string? documentClass) =>
            !string.IsNullOrEmpty(documentClass)
            && (documentClass.Equals("MainTimeline", StringComparison.Ordinal)
                || documentClass.EndsWith(".MainTimeline", StringComparison.Ordinal));

        /// <summary>
        /// <c>knuckles</c> from <c>knuckles_fla.MainTimeline</c>. Null when the document is not a timeline fla.
        /// </summary>
        public static string? TimelineFlaRoot(string? documentClass)
        {
            if (string.IsNullOrEmpty(documentClass))
                return null;
            const string suffix = "_fla.MainTimeline";
            if (!documentClass.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                return null;
            var root = documentClass[..^suffix.Length];
            var dot = root.LastIndexOf('.');
            if (dot >= 0)
                root = root[(dot + 1)..];
            return string.IsNullOrWhiteSpace(root) ? null : root;
        }

        /// <summary>
        /// Timeline packages that are never a 1-Click character or stage (CSS misc, menus, audio).
        /// </summary>
        public static bool IsIgnoredTimelineRoot(string? flaRoot)
        {
            if (string.IsNullOrWhiteSpace(flaRoot))
                return false;
            if (flaRoot.Equals("misc", StringComparison.OrdinalIgnoreCase)
                || flaRoot.Equals("misc2", StringComparison.OrdinalIgnoreCase)
                || flaRoot.Equals("ssf2_audio", StringComparison.OrdinalIgnoreCase)
                || flaRoot.Equals("mappings", StringComparison.OrdinalIgnoreCase))
                return true;
            return flaRoot.StartsWith("menu_", StringComparison.OrdinalIgnoreCase);
        }

        private static bool SkipRect(byte[] swf, ref int pos)
        {
            if (pos >= swf.Length)
                return false;
            var nbits = swf[pos] >> 3;
            var totalBits = 5 + nbits * 4;
            pos += (totalBits + 7) / 8;
            return pos <= swf.Length;
        }

        private static List<(int Id, string Name)> ReadSymbolClassPairs(byte[] swf, int offset, int length)
        {
            var pairs = new List<(int, string)>();
            if (length < 2)
                return pairs;
            var end = offset + length;
            var count = swf[offset] | (swf[offset + 1] << 8);
            var p = offset + 2;
            for (var i = 0; i < count; i++)
            {
                if (p + 2 > end)
                    break;
                var id = swf[p] | (swf[p + 1] << 8);
                p += 2;
                var nameStart = p;
                while (p < end && swf[p] != 0)
                    p++;
                if (p >= end)
                    break;
                if (p > nameStart)
                    pairs.Add((id, Encoding.UTF8.GetString(swf, nameStart, p - nameStart)));
                p++;
            }
            return pairs;
        }

        private static List<string> ReadSymbolClassNames(byte[] swf, int offset, int length)
        {
            var names = new List<string>();
            if (length < 2)
                return names;
            var end = offset + length;
            var count = swf[offset] | (swf[offset + 1] << 8);
            var p = offset + 2;
            for (var i = 0; i < count; i++)
            {
                if (p + 2 > end)
                    break;
                p += 2;
                var nameStart = p;
                while (p < end && swf[p] != 0)
                    p++;
                if (p >= end)
                    break;
                if (p > nameStart)
                    names.Add(Encoding.UTF8.GetString(swf, nameStart, p - nameStart));
                p++;
            }
            return names;
        }

        private static string? SymbolClassDocument(byte[] swf, int offset, int length)
        {
            if (length < 2)
                return null;
            var end = offset + length;
            var count = swf[offset] | (swf[offset + 1] << 8);
            var p = offset + 2;
            string? found = null;
            for (var i = 0; i < count; i++)
            {
                if (p + 2 > end)
                    break;
                var charId = swf[p] | (swf[p + 1] << 8);
                p += 2;
                var nameStart = p;
                while (p < end && swf[p] != 0)
                    p++;
                if (p >= end)
                    break;
                if (charId == 0)
                    found = Encoding.UTF8.GetString(swf, nameStart, p - nameStart);
                p++;
            }
            return found;
        }

        private static int IndexOf(byte[] haystack, ReadOnlySpan<byte> needle)
        {
            if (haystack == null || needle.Length == 0 || haystack.Length < needle.Length)
                return -1;
            for (var i = 0; i <= haystack.Length - needle.Length; i++)
            {
                if (haystack.AsSpan(i, needle.Length).SequenceEqual(needle))
                    return i;
            }
            return -1;
        }

        /// <summary>
        /// Every SymbolClass (character id, export name) pair, in tag order. Duplicates are kept.
        /// </summary>
        public static IReadOnlyList<(int Id, string Name)> SymbolClassEntries(byte[] raw)
        {
            var list = new List<(int, string)>();
            byte[] swf;
            try { swf = ToSwf(raw); }
            catch { return list; }
            if (swf.Length < 12 || swf[0] != (byte)'F')
                return list;
            foreach (var tag in ReadTags(swf))
            {
                if (tag.Type != 76)
                    continue;
                foreach (var pair in ReadSymbolClassPairs(swf, tag.PayloadOffset, tag.Length))
                    list.Add(pair);
            }
            return list;
        }

        /// <summary>Character ids that have a DefineSound tag.</summary>
        public static HashSet<int> DefineSoundIds(byte[] raw)
        {
            var ids = new HashSet<int>();
            byte[] swf;
            try { swf = ToSwf(raw); }
            catch { return ids; }
            if (swf.Length < 12 || swf[0] != (byte)'F')
                return ids;
            foreach (var tag in ReadTags(swf))
            {
                if (tag.Type != 14 || tag.Length < 2)
                    continue;
                ids.Add(swf[tag.PayloadOffset] | (swf[tag.PayloadOffset + 1] << 8));
            }
            return ids;
        }

        /// <summary>
        /// When a Sound and a non-Sound share one SymbolClass name (common after a fighter rename),
        /// rename the Sound export to <c>{name}_snd</c> so <c>getLibraryMC</c> binds the document,
        /// not the Sound (Error #2136).
        /// </summary>
        public static (byte[] Swf, int Renamed) DisambiguateDuplicateDocumentSounds(byte[] raw)
        {
            var swf = ToSwf(raw);
            if (swf.Length < 12 || swf[0] != (byte)'F')
                return (raw, 0);

            var sounds = DefineSoundIds(swf);
            var entries = SymbolClassEntries(swf);
            if (entries.Count == 0 || sounds.Count == 0)
                return (swf, 0);

            var byName = entries
                .GroupBy(e => e.Name, StringComparer.Ordinal)
                .Where(g => g.Count() > 1)
                .ToList();
            if (byName.Count == 0)
                return (swf, 0);

            var renameId = new Dictionary<int, string>();
            foreach (var group in byName)
            {
                var soundIds = group.Where(e => sounds.Contains(e.Id)).Select(e => e.Id).Distinct().ToList();
                var otherIds = group.Where(e => !sounds.Contains(e.Id)).Select(e => e.Id).Distinct().ToList();
                if (soundIds.Count == 0 || otherIds.Count == 0)
                    continue;
                var next = group.Key + "_snd";
                var used = new HashSet<string>(entries.Select(e => e.Name), StringComparer.Ordinal);
                foreach (var id in renameId.Values)
                    used.Add(id);
                var n = 2;
                while (used.Contains(next))
                {
                    next = group.Key + "_snd" + n;
                    n++;
                }
                foreach (var id in soundIds)
                {
                    renameId[id] = next;
                    used.Add(next);
                }
            }
            if (renameId.Count == 0)
                return (swf, 0);

            var tags = ReadTags(swf).ToList();
            using var body = new MemoryStream();
            body.Write(swf, 0, 8);
            var pos = 8;
            if (!SkipRect(swf, ref pos))
                return (swf, 0);
            body.Write(swf, 8, pos - 8);
            body.Write(swf, pos, 4);

            var renamed = 0;
            foreach (var tag in tags)
            {
                if (tag.Type == 76)
                {
                    var pairs = ReadSymbolClassPairs(swf, tag.PayloadOffset, tag.Length);
                    var changed = false;
                    for (var i = 0; i < pairs.Count; i++)
                    {
                        if (!renameId.TryGetValue(pairs[i].Id, out var to) || to == pairs[i].Name)
                            continue;
                        pairs[i] = (pairs[i].Id, to);
                        changed = true;
                        renamed++;
                    }
                    if (changed)
                    {
                        WriteSymbolClassTag(body, pairs);
                        continue;
                    }
                }
                WriteRawTag(body, tag.Type, swf, tag.PayloadOffset, tag.Length);
            }

            var data = body.ToArray();
            var length = data.Length;
            data[4] = (byte)length;
            data[5] = (byte)(length >> 8);
            data[6] = (byte)(length >> 16);
            data[7] = (byte)(length >> 24);
            return (data, renamed);
        }

        /// <summary>Writes <paramref name="bytes"/> through <see cref="DisambiguateDuplicateDocumentSounds"/> when needed.</summary>
        public static int DisambiguateDuplicateDocumentSoundsInFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return 0;
            var raw = File.ReadAllBytes(path);
            var (swf, renamed) = DisambiguateDuplicateDocumentSounds(raw);
            if (renamed <= 0)
                return 0;
            File.WriteAllBytes(path, swf);
            return renamed;
        }

        private readonly struct SwfTag
        {
            public int Type { get; init; }
            public int PayloadOffset { get; init; }
            public int Length { get; init; }
        }

        private static IEnumerable<SwfTag> ReadTags(byte[] swf)
        {
            var pos = 8;
            if (!SkipRect(swf, ref pos))
                yield break;
            pos += 4;
            while (pos + 2 <= swf.Length)
            {
                var code = swf[pos] | (swf[pos + 1] << 8);
                var type = code >> 6;
                var length = code & 0x3F;
                var header = 2;
                if (length == 0x3F)
                {
                    if (pos + 6 > swf.Length)
                        yield break;
                    length = swf[pos + 2]
                        | (swf[pos + 3] << 8)
                        | (swf[pos + 4] << 16)
                        | (swf[pos + 5] << 24);
                    header = 6;
                }
                if (length < 0 || pos + header + length > swf.Length)
                    yield break;
                yield return new SwfTag
                {
                    Type = type,
                    PayloadOffset = pos + header,
                    Length = length
                };
                pos += header + length;
                if (type == 0)
                    yield break;
            }
        }

        private static void WriteRawTag(MemoryStream body, int type, byte[] swf, int payloadOffset, int length)
        {
            if (length < 0x3F)
            {
                var code = (type << 6) | length;
                body.WriteByte((byte)code);
                body.WriteByte((byte)(code >> 8));
            }
            else
            {
                var code = (type << 6) | 0x3F;
                body.WriteByte((byte)code);
                body.WriteByte((byte)(code >> 8));
                body.WriteByte((byte)length);
                body.WriteByte((byte)(length >> 8));
                body.WriteByte((byte)(length >> 16));
                body.WriteByte((byte)(length >> 24));
            }
            if (length > 0)
                body.Write(swf, payloadOffset, length);
        }

        private static void WriteSymbolClassTag(MemoryStream body, IReadOnlyList<(int Id, string Name)> pairs)
        {
            using var payload = new MemoryStream();
            payload.WriteByte((byte)pairs.Count);
            payload.WriteByte((byte)(pairs.Count >> 8));
            foreach (var (id, name) in pairs)
            {
                payload.WriteByte((byte)id);
                payload.WriteByte((byte)(id >> 8));
                var bytes = Encoding.UTF8.GetBytes(name ?? "");
                payload.Write(bytes, 0, bytes.Length);
                payload.WriteByte(0);
            }
            var data = payload.ToArray();
            WriteRawTag(body, 76, data, 0, data.Length);
        }
    }
}
