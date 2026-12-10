using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Normalizes conflicting or mismatched exported SymbolClass linkages inside character SWFs
    /// on download/import (e.g. leftover stock HUD portraits like <c>kirby_head</c> -> <c>&lt;id&gt;_head</c>,
    /// and mismatched Final Smash HUD symbols like <c>sukapon_hud</c> -> <c>&lt;id&gt;_hud</c>).
    /// </summary>
    public static class SwfLinkageNormalizer
    {
        private static readonly HashSet<string> UiSuffixes = new(StringComparer.OrdinalIgnoreCase)
        {
            "head", "pa", "stock", "select", "charselect", "allstar", "classic", "trophy"
        };

        public static bool NormalizeCharacterSwf(string swfPath, string? packId, out List<string> rewrites)
        {
            rewrites = new List<string>();
            if (string.IsNullOrWhiteSpace(swfPath) || !File.Exists(swfPath) || string.IsNullOrWhiteSpace(packId))
                return false;

            packId = packId.Trim();
            byte[] fws;
            try
            {
                fws = SwfPackage.ToSwf(File.ReadAllBytes(swfPath));
            }
            catch
            {
                return false;
            }
            if (fws.Length < 12 || fws[0] != (byte)'F' || fws[1] != (byte)'W' || fws[2] != (byte)'S')
                return false;

            if (!TryReadSwfHeader(fws, out var version, out var rectBytes, out var frameRate, out var frameCount, out var tagsStart))
                return false;

            if (!TryReadTags(fws, tagsStart, out var tags))
                return false;

            // Pass 1: collect all exported SymbolClass names
            var exportedSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var exportedList = new List<string>();
            foreach (var (type, payload) in tags)
            {
                if (type != 76) continue;
                foreach (var (_, name) in ReadSymbolClass(payload))
                {
                    if (exportedSet.Add(name))
                        exportedList.Add(name);
                }
            }
            if (exportedList.Count == 0)
                return false;

            var renames = new Dictionary<string, string>(StringComparer.Ordinal);

            // Rule 1: Rename leftover stock-character UI/HUD exports (e.g. kirby_head -> <packId>_head)
            foreach (var sym in exportedList)
            {
                var us = sym.LastIndexOf('_');
                if (us <= 0 || us >= sym.Length - 1)
                    continue;
                var prefix = sym[..us];
                var suffix = sym[(us + 1)..];
                if (!UiSuffixes.Contains(suffix))
                    continue;
                if (!CharacterFolderNormalize.IsVanillaRosterId(prefix))
                    continue;
                if (prefix.Equals(packId, StringComparison.OrdinalIgnoreCase))
                    continue;
                var target = packId + "_" + suffix.ToLowerInvariant();
                if (!exportedSet.Contains(target))
                {
                    renames[sym] = target;
                    exportedSet.Add(target);
                }
            }

            // Rule 2: Fix mismatched Final Smash HUD linkage (e.g. sukapon_hud -> <packId>_hud)
            var wantHud = packId + "_hud";
            if (!exportedSet.Contains(wantHud))
            {
                string? singleHud = null;
                var hudCount = 0;
                foreach (var sym in exportedList)
                {
                    if (sym.EndsWith("_hud", StringComparison.OrdinalIgnoreCase))
                    {
                        singleHud = sym;
                        hudCount++;
                    }
                }
                if (hudCount == 1 && singleHud != null && !renames.ContainsKey(singleHud))
                {
                    renames[singleHud] = wantHud;
                }
            }

            if (renames.Count == 0)
                return false;

            // Pass 2: rewrite SymbolClass (76) and DoABC (82/72) constant string pools
            var outTags = new List<(int type, byte[] payload)>(tags.Count);
            foreach (var (type, payload) in tags)
            {
                if (type == 76)
                {
                    outTags.Add((type, RewriteSymbolClass(payload, renames)));
                }
                else if (type == 82)
                {
                    outTags.Add((type, RewriteDoAbc(payload, hasHeader: true, renames)));
                }
                else if (type == 72)
                {
                    outTags.Add((type, RewriteDoAbc(payload, hasHeader: false, renames)));
                }
                else
                {
                    outTags.Add((type, payload));
                }
            }

            var newFws = BuildFws(version, rectBytes, frameRate, frameCount, outTags);
            var newCws = CompressCws(newFws);
            File.WriteAllBytes(swfPath, newCws);

            foreach (var kv in renames)
                rewrites.Add($"{kv.Key}->{kv.Value}");
            DebugLogger.Log($"[charfolder] linkage-normalize id={packId} rewrites={string.Join(",", rewrites)}");
            return true;
        }

        private static bool TryReadSwfHeader(byte[] swf, out byte version, out byte[] rectBytes, out ushort frameRate, out ushort frameCount, out int tagsStart)
        {
            version = swf[3];
            rectBytes = Array.Empty<byte>();
            frameRate = 0;
            frameCount = 0;
            tagsStart = 0;
            if (swf.Length < 12) return false;
            var nbits = swf[8] >> 3;
            var totalBits = 5 + nbits * 4;
            var rectLen = (totalBits + 7) / 8;
            if (8 + rectLen + 4 > swf.Length) return false;
            rectBytes = new byte[rectLen];
            Buffer.BlockCopy(swf, 8, rectBytes, 0, rectLen);
            var p = 8 + rectLen;
            frameRate = (ushort)(swf[p] | (swf[p + 1] << 8));
            frameCount = (ushort)(swf[p + 2] | (swf[p + 3] << 8));
            tagsStart = p + 4;
            return true;
        }

        private static bool TryReadTags(byte[] swf, int pos, out List<(int type, byte[] payload)> tags)
        {
            tags = new List<(int, byte[])>();
            while (pos + 2 <= swf.Length)
            {
                var code = swf[pos] | (swf[pos + 1] << 8);
                pos += 2;
                var type = code >> 6;
                var length = code & 0x3F;
                if (length == 0x3F)
                {
                    if (pos + 4 > swf.Length) return false;
                    length = swf[pos] | (swf[pos + 1] << 8) | (swf[pos + 2] << 16) | (swf[pos + 3] << 24);
                    pos += 4;
                }
                if (length < 0 || pos + length > swf.Length) return false;
                if (type == 0) break;
                var payload = new byte[length];
                Buffer.BlockCopy(swf, pos, payload, 0, length);
                tags.Add((type, payload));
                pos += length;
            }
            return true;
        }

        private static List<(ushort id, string name)> ReadSymbolClass(byte[] payload)
        {
            var list = new List<(ushort, string)>();
            if (payload.Length < 2) return list;
            var count = payload[0] | (payload[1] << 8);
            var pos = 2;
            for (var i = 0; i < count && pos + 2 <= payload.Length; i++)
            {
                var id = (ushort)(payload[pos] | (payload[pos + 1] << 8));
                pos += 2;
                var end = Array.IndexOf(payload, (byte)0, pos);
                if (end < 0) break;
                var name = Encoding.UTF8.GetString(payload, pos, end - pos);
                list.Add((id, name));
                pos = end + 1;
            }
            return list;
        }

        private static byte[] RewriteSymbolClass(byte[] payload, Dictionary<string, string> renames)
        {
            var items = ReadSymbolClass(payload);
            if (items.Count == 0) return payload;
            using var ms = new MemoryStream(payload.Length + 64);
            ms.WriteByte((byte)(items.Count & 0xFF));
            ms.WriteByte((byte)((items.Count >> 8) & 0xFF));
            foreach (var (id, name) in items)
            {
                var next = renames.TryGetValue(name, out var mapped) ? mapped : name;
                ms.WriteByte((byte)(id & 0xFF));
                ms.WriteByte((byte)((id >> 8) & 0xFF));
                var bytes = Encoding.UTF8.GetBytes(next);
                ms.Write(bytes, 0, bytes.Length);
                ms.WriteByte(0);
            }
            return ms.ToArray();
        }

        private static byte[] RewriteDoAbc(byte[] payload, bool hasHeader, Dictionary<string, string> renames)
        {
            try
            {
                var abcOffset = 0;
                if (hasHeader)
                {
                    if (payload.Length < 6) return payload;
                    var nul = Array.IndexOf(payload, (byte)0, 4);
                    if (nul < 0) return payload;
                    abcOffset = nul + 1;
                }
                if (abcOffset + 4 > payload.Length) return payload;

                var p = abcOffset + 4; // skip minor_version (2) + major_version (2)
                // int_count (u30): if > 0, count - 1 s32 entries
                var intCount = ReadU30(payload, ref p);
                for (var i = 1; i < intCount; i++) ReadS32(payload, ref p);
                // uint_count (u30)
                var uintCount = ReadU30(payload, ref p);
                for (var i = 1; i < uintCount; i++) ReadU30(payload, ref p);
                // double_count (u30)
                var dblCount = ReadU30(payload, ref p);
                if (dblCount > 1) p += (dblCount - 1) * 8;
                if (p > payload.Length) return payload;

                var strPoolStart = p;
                var strCount = ReadU30(payload, ref p);
                if (strCount <= 1) return payload;

                var strings = new List<string>(strCount - 1);
                var anyChanged = false;
                for (var i = 1; i < strCount; i++)
                {
                    var len = ReadU30(payload, ref p);
                    if (len < 0 || p + len > payload.Length) return payload;
                    var s = Encoding.UTF8.GetString(payload, p, len);
                    p += len;
                    if (renames.TryGetValue(s, out var mapped))
                    {
                        s = mapped;
                        anyChanged = true;
                    }
                    strings.Add(s);
                }
                if (!anyChanged) return payload;

                var strPoolEnd = p;
                using var ms = new MemoryStream(payload.Length + 64);
                ms.Write(payload, 0, strPoolStart);
                WriteU30(ms, (uint)strCount);
                foreach (var s in strings)
                {
                    var sb = Encoding.UTF8.GetBytes(s);
                    WriteU30(ms, (uint)sb.Length);
                    ms.Write(sb, 0, sb.Length);
                }
                ms.Write(payload, strPoolEnd, payload.Length - strPoolEnd);
                return ms.ToArray();
            }
            catch
            {
                return payload;
            }
        }

        private static int ReadU30(byte[] buf, ref int pos)
        {
            var result = 0;
            for (var shift = 0; shift < 35; shift += 7)
            {
                if (pos >= buf.Length) throw new EndOfStreamException();
                var b = buf[pos++];
                result |= (b & 0x7F) << shift;
                if ((b & 0x80) == 0) return result;
            }
            return result;
        }

        private static void ReadS32(byte[] buf, ref int pos)
        {
            for (var i = 0; i < 5; i++)
            {
                if (pos >= buf.Length) throw new EndOfStreamException();
                if ((buf[pos++] & 0x80) == 0) return;
            }
        }

        private static void WriteU30(Stream s, uint val)
        {
            while (val >= 0x80)
            {
                s.WriteByte((byte)((val & 0x7F) | 0x80));
                val >>= 7;
            }
            s.WriteByte((byte)val);
        }

        private static byte[] BuildFws(byte version, byte[] rectBytes, ushort frameRate, ushort frameCount, List<(int type, byte[] payload)> tags)
        {
            using var ms = new MemoryStream(65536);
            ms.WriteByte((byte)'F');
            ms.WriteByte((byte)'W');
            ms.WriteByte((byte)'S');
            ms.WriteByte(version);
            ms.Write(new byte[4], 0, 4); // placeholder for length
            ms.Write(rectBytes, 0, rectBytes.Length);
            ms.WriteByte((byte)(frameRate & 0xFF));
            ms.WriteByte((byte)(frameRate >> 8));
            ms.WriteByte((byte)(frameCount & 0xFF));
            ms.WriteByte((byte)(frameCount >> 8));

            foreach (var (type, payload) in tags)
                WriteTag(ms, type, payload);
            WriteTag(ms, 0, Array.Empty<byte>()); // End tag

            var bytes = ms.ToArray();
            var len = bytes.Length;
            bytes[4] = (byte)(len & 0xFF);
            bytes[5] = (byte)((len >> 8) & 0xFF);
            bytes[6] = (byte)((len >> 16) & 0xFF);
            bytes[7] = (byte)((len >> 24) & 0xFF);
            return bytes;
        }

        private static void WriteTag(Stream ms, int type, byte[] payload)
        {
            if (payload.Length < 0x3F)
            {
                var code = (type << 6) | payload.Length;
                ms.WriteByte((byte)(code & 0xFF));
                ms.WriteByte((byte)(code >> 8));
            }
            else
            {
                var code = (type << 6) | 0x3F;
                ms.WriteByte((byte)(code & 0xFF));
                ms.WriteByte((byte)(code >> 8));
                var len = payload.Length;
                ms.WriteByte((byte)(len & 0xFF));
                ms.WriteByte((byte)((len >> 8) & 0xFF));
                ms.WriteByte((byte)((len >> 16) & 0xFF));
                ms.WriteByte((byte)((len >> 24) & 0xFF));
            }
            if (payload.Length > 0)
                ms.Write(payload, 0, payload.Length);
        }

        private static byte[] CompressCws(byte[] fws)
        {
            using var ms = new MemoryStream(fws.Length);
            ms.WriteByte((byte)'C');
            ms.WriteByte((byte)'W');
            ms.WriteByte((byte)'S');
            ms.WriteByte(fws[3]);
            ms.Write(fws, 4, 4); // uncompressed length
            using (var zlib = new ZLibStream(ms, CompressionLevel.Optimal, leaveOpen: true))
                zlib.Write(fws, 8, fws.Length - 8);
            return ms.ToArray();
        }
    }
}
