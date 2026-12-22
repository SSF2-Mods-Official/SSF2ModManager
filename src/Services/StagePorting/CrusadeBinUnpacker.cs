using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace SSF2ModManager.Services.StagePorting
{
    /// <summary>
    /// Decrypts and decompresses Super Smash Bros. Crusade / CMC+ <c>.bin</c> (PAK_File.dll) containers.
    /// </summary>
    public static class CrusadeBinUnpacker
    {
        public static readonly byte[] ModernXorKey = Encoding.ASCII.GetBytes(
            "Ahhh, console video games (or vidcons as I call them), the ultimate medium of expression, " +
            "able to convey any emotion ranging from hatred to love, loyalty to fear, all in front of our eyes. " +
            "Ah, and with lovingly crafted art, music, and the ability to control the action, vidcons are the " +
            "ultimate combination of the high arts. While I tend to play the stoic, I will be the first to " +
            "admit that vidcons have driven me to cry, to scream and shout, to feel actual hate; such is the " +
            "power of this force beyond our wildest reckoning. And here I am, before you, to tempt your tongues " +
            "with the taint of such a tantalizing topic. And the Japanese, the true geniuses behind the world " +
            "of video games. Pah, I throw my scorn upon such incompetents of the West who would mock the true " +
            "art of the Japanese with 'games' such as Baldur's Gate and Madden. Perhaps it is that the West is " +
            "not as intelligent as the East, but this is a matter for another day. Japan has given us such " +
            "masterpieces as the Final Fantasy series, Star Ocean, Wild Arms, and of course, Arc the Lad. Yes, " +
            "some of the finest vidcons in the world were created by Japanese. I come to you today to ask you " +
            "in all earnesty, what is your favorite vidcon? I will reveal mine after the grand debate has " +
            "illustriously begun, but not before the first poster falls victim to my plot of discussion.");

        public static readonly byte[] LegacyXorKey = Encoding.ASCII.GetBytes(
            "runaway_horses_take_us_through_the_night");

        private static readonly byte[][] CandidateKeys =
        {
            ModernXorKey,
            LegacyXorKey,
            Array.Empty<byte>()
        };

        public static bool CanUnpack(string binPath)
        {
            if (string.IsNullOrWhiteSpace(binPath) || !File.Exists(binPath))
                return false;
            try
            {
                var info = new FileInfo(binPath);
                if (info.Length < 16 || info.Length > 256 * 1024 * 1024)
                    return false;
                var headLen = (int)Math.Min(info.Length, 4096);
                var head = new byte[headLen];
                using (var fs = File.OpenRead(binPath))
                    _ = fs.Read(head, 0, headLen);
                foreach (var key in CandidateKeys)
                {
                    var dec = ApplyXor(head, key);
                    if (IsPackMagic(dec) || LooksLikeValidHuffmanHeader(dec, (int)info.Length))
                        return true;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        public static Dictionary<string, byte[]> UnpackFile(string binPath, string? outputDir = null)
        {
            var raw = File.ReadAllBytes(binPath);
            var files = Unpack(raw);
            if (!string.IsNullOrWhiteSpace(outputDir))
            {
                Directory.CreateDirectory(outputDir);
                foreach (var (rel, data) in files)
                {
                    var safeRel = rel.Replace('/', Path.DirectorySeparatorChar).TrimStart(Path.DirectorySeparatorChar);
                    if (string.IsNullOrWhiteSpace(safeRel) || safeRel.Contains("..", StringComparison.Ordinal))
                        continue;
                    var dest = Path.Combine(outputDir, safeRel);
                    Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                    File.WriteAllBytes(dest, data);
                }
            }
            return files;
        }

        public static Dictionary<string, byte[]> Unpack(byte[] rawBin)
        {
            if (rawBin == null || rawBin.Length < 12)
                throw new InvalidDataException("Crusade .bin is empty or too short.");

            foreach (var key in CandidateKeys)
            {
                var dec = ApplyXor(rawBin, key);
                if (IsPackMagic(dec))
                    return ParsePack(dec);

                if (TryHuffDecompress(dec, out var packBytes) && IsPackMagic(packBytes))
                    return ParsePack(packBytes);
            }

            throw new InvalidDataException("Could not decrypt/decompress Crusade .bin (unknown key or corrupt PACK stream).");
        }

        private static byte[] ApplyXor(byte[] data, byte[] key)
        {
            if (key.Length == 0)
                return data;
            var outBytes = new byte[data.Length];
            var kl = key.Length;
            for (var i = 0; i < data.Length; i++)
                outBytes[i] = (byte)(data[i] ^ key[i % kl]);
            return outBytes;
        }

        private static bool IsPackMagic(byte[] data) =>
            data.Length >= 12 && data[0] == (byte)'P' && data[1] == (byte)'A' && data[2] == (byte)'C' && data[3] == (byte)'K';

        private static bool LooksLikeValidHuffmanHeader(byte[] dec, int fullLength)
        {
            if (dec.Length < 8)
                return false;
            int lastBits = dec[0] == 0 ? 8 : dec[0];
            if (lastBits < 1 || lastBits > 8)
                return false;
            var hdrLen = BitConverter.ToUInt32(dec, 1);
            if (hdrLen < 3 || hdrLen > 0x1000 || 5 + hdrLen >= fullLength)
                return false;
            if (5 + hdrLen > dec.Length)
                return false;

            var pos = 5;
            var end = 5 + (int)hdrLen;
            var syms = 0;
            while (pos < end)
            {
                if (pos + 2 > end)
                    return false;
                pos++; // symbol
                int bitLen = dec[pos++];
                if (bitLen < 1 || bitLen > 32)
                    return false;
                var codeBytes = (bitLen + 7) >> 3;
                if (pos + codeBytes > end)
                    return false;
                pos += codeBytes;
                syms++;
            }
            return pos == end && syms > 0;
        }

        public static bool TryHuffDecompress(byte[] dec, out byte[] output)
        {
            output = Array.Empty<byte>();
            if (dec.Length < 8)
                return false;

            int lastBits = dec[0] == 0 ? 8 : dec[0];
            if (lastBits < 1 || lastBits > 8)
                return false;

            var hdrLen = BitConverter.ToUInt32(dec, 1);
            if (hdrLen < 3 || hdrLen > 0x1000 || 5 + hdrLen >= dec.Length)
                return false;

            // Build binary Huffman tree
            var left = new List<int>(512) { -1 };
            var right = new List<int>(512) { -1 };
            var sym = new List<int>(512) { -1 };

            var pos = 5;
            var end = 5 + (int)hdrLen;
            while (pos < end)
            {
                if (pos + 2 > end)
                    return false;
                byte symbol = dec[pos++];
                int bitLen = dec[pos++];
                if (bitLen < 1 || bitLen > 32)
                    return false;

                var node = 0;
                var read = 0;
                while (read < bitLen)
                {
                    if (pos >= end)
                        return false;
                    byte cb = dec[pos++];
                    int chunk = Math.Min(8, bitLen - read);
                    for (var j = 1; j <= chunk; j++)
                    {
                        var bit = (cb >> (8 - j)) & 1;
                        var next = bit == 0 ? left[node] : right[node];
                        if (next == -1)
                        {
                            next = sym.Count;
                            left.Add(-1);
                            right.Add(-1);
                            sym.Add(-1);
                            if (bit == 0) left[node] = next;
                            else right[node] = next;
                        }
                        node = next;
                    }
                    read += chunk;
                }
                sym[node] = symbol;
            }
            if (pos != end)
                return false;

            var streamStart = end;
            using var ms = new MemoryStream(Math.Max(1024, (dec.Length - streamStart) * 2));
            var cur = 0;
            for (var idx = streamStart; idx < dec.Length; idx++)
            {
                byte b = dec[idx];
                int nbits = idx == dec.Length - 1 ? lastBits : 8;
                for (var bitPos = 7; bitPos >= 8 - nbits; bitPos--)
                {
                    cur = ((b >> bitPos) & 1) == 0 ? left[cur] : right[cur];
                    if (cur < 0)
                        return false;
                    var s = sym[cur];
                    if (s >= 0)
                    {
                        ms.WriteByte((byte)s);
                        cur = 0;
                    }
                }
            }

            output = ms.ToArray();
            return output.Length >= 12;
        }

        public static Dictionary<string, byte[]> ParsePack(byte[] pack)
        {
            if (!IsPackMagic(pack))
                throw new InvalidDataException("Decompressed Crusade stream does not start with PACK.");

            var tableOffset = BitConverter.ToUInt32(pack, 4);
            var tableLength = BitConverter.ToUInt32(pack, 8);
            if (tableOffset > pack.Length || tableOffset + tableLength > pack.Length)
                throw new InvalidDataException("PACK directory table is out of bounds.");

            var files = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            var count = (int)(tableLength / 0x40);
            for (var i = 0; i < count; i++)
            {
                var entryOff = (int)tableOffset + i * 0x40;
                var nameLen = 0;
                while (nameLen < 0x38 && pack[entryOff + nameLen] != 0)
                    nameLen++;
                var name = Encoding.Latin1.GetString(pack, entryOff, nameLen)
                    .Replace('\\', '/')
                    .TrimStart('/');
                if (string.IsNullOrWhiteSpace(name))
                    continue;

                var fOff = BitConverter.ToUInt32(pack, entryOff + 0x38);
                var fSize = BitConverter.ToUInt32(pack, entryOff + 0x3C);
                if (fOff > pack.Length || fOff + fSize > pack.Length)
                    continue;

                var slice = new byte[fSize];
                Buffer.BlockCopy(pack, (int)fOff, slice, 0, (int)fSize);
                files[name] = slice;
            }
            return files;
        }
    }
}
