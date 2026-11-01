using System;
using System.IO;
using System.IO.Compression;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Turns off smoothed bitmap fills in a SWF (Flash fill styles 0x40/0x41 → 0x42/0x43).
    /// That is the same bit as Animate's "Allow smoothing" on a bitmap fill.
    /// </summary>
    public static class SwfBitmapSmoothing
    {
        /// <summary>Patched fill styles in the rewritten file. Zero when nothing changed.</summary>
        public static int DisableInFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return 0;
            var raw = File.ReadAllBytes(path);
            var (next, changes) = Disable(raw);
            if (changes < 1 || next.Length < 8)
                return 0;
            File.WriteAllBytes(path, next);
            return changes;
        }

        /// <summary>
        /// Walks <paramref name="root"/> for <c>.swf</c>/<c>.ssf</c> and disables smoothed fills.
        /// Returns files touched and total fill styles patched.
        /// </summary>
        public static (int Files, int Fills) DisableUnder(string root)
        {
            var files = 0;
            var fills = 0;
            if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
                return (0, 0);
            foreach (var path in Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories))
            {
                if (!path.EndsWith(".swf", StringComparison.OrdinalIgnoreCase)
                    && !path.EndsWith(".ssf", StringComparison.OrdinalIgnoreCase))
                    continue;
                try
                {
                    var n = DisableInFile(path);
                    if (n < 1)
                        continue;
                    files++;
                    fills += n;
                }
                catch
                {
                    /* skip bad files */
                }
            }
            return (files, fills);
        }

        /// <summary>
        /// Returns a new buffer (same packaging as the input when possible) and the fill count changed.
        /// </summary>
        public static (byte[] Bytes, int Changes) Disable(byte[] raw)
        {
            if (raw == null || raw.Length < 8)
                return (raw ?? Array.Empty<byte>(), 0);

            var packaged = DataFolderCompression.TryUnwrap(raw);
            var source = packaged ?? raw;
            byte[] plain;
            try
            {
                plain = SwfPackage.ToSwf(source);
            }
            catch
            {
                return (raw, 0);
            }

            var working = (byte[])plain.Clone();
            var changes = PatchShapes(working);
            if (changes < 1)
                return (raw, 0);

            working[4] = (byte)working.Length;
            working[5] = (byte)(working.Length >> 8);
            working[6] = (byte)(working.Length >> 16);
            working[7] = (byte)(working.Length >> 24);

            byte[] outSwf;
            if (source.Length >= 3 && source[0] == (byte)'C')
                outSwf = ToCws(working, source[3]);
            else
            {
                working[0] = (byte)'F';
                working[1] = (byte)'W';
                working[2] = (byte)'S';
                outSwf = working;
            }

            if (packaged != null)
                return (DataFolderCompression.Wrap(outSwf), changes);
            return (outSwf, changes);
        }

        private static byte[] ToCws(byte[] fws, byte version)
        {
            using var body = new MemoryStream();
            using (var zlib = new ZLibStream(body, CompressionLevel.Optimal, leaveOpen: true))
                zlib.Write(fws, 8, fws.Length - 8);
            var compressed = body.ToArray();
            var cws = new byte[8 + compressed.Length];
            cws[0] = (byte)'C';
            cws[1] = (byte)'W';
            cws[2] = (byte)'S';
            cws[3] = version;
            cws[4] = (byte)fws.Length;
            cws[5] = (byte)(fws.Length >> 8);
            cws[6] = (byte)(fws.Length >> 16);
            cws[7] = (byte)(fws.Length >> 24);
            Buffer.BlockCopy(compressed, 0, cws, 8, compressed.Length);
            return cws;
        }

        private static int PatchShapes(byte[] swf)
        {
            var changes = 0;
            var pos = 8 + RectByteLength(swf, 8) + 4;
            while (pos + 2 <= swf.Length)
            {
                var codeLen = swf[pos] | (swf[pos + 1] << 8);
                pos += 2;
                var code = codeLen >> 6;
                var len = codeLen & 0x3F;
                if (len == 0x3F)
                {
                    if (pos + 4 > swf.Length)
                        break;
                    len = swf[pos] | (swf[pos + 1] << 8) | (swf[pos + 2] << 16) | (swf[pos + 3] << 24);
                    pos += 4;
                }
                if (code == 0)
                    break;
                if (len < 0 || pos + len > swf.Length)
                    break;
                if (code is 2 or 22 or 32 or 83 or 46 or 84)
                    changes += PatchShapeBody(swf, code, pos, len);
                pos += len;
            }
            return changes;
        }

        private static int PatchShapeBody(byte[] swf, int tag, int pos, int len)
        {
            var end = pos + len;
            if (pos + 2 > end)
                return 0;
            var bits = new Bits(swf, pos + 2, end);
            // DefineShape / Shape2 / Shape3: bounds. Shape4: bounds + edgeBounds + flags.
            // MorphShape: startBounds + endBounds (+ edge for Morph2) + offset.
            if (!bits.ReadRect())
                return 0;
            if (tag is 83 or 46 or 84)
            {
                if (!bits.ReadRect())
                    return 0;
            }
            if (tag == 83)
            {
                if (bits.U8() < 0)
                    return 0;
            }
            if (tag == 84)
            {
                // MorphShape2: startEdgeBounds, endEdgeBounds, flags
                if (!bits.ReadRect() || !bits.ReadRect())
                    return 0;
                if (bits.U8() < 0)
                    return 0;
            }
            if (tag is 46 or 84)
            {
                // offset UI32
                if (bits.BytePos + 4 > end)
                    return 0;
                bits.SkipBytes(4);
            }
            var rgba = tag is 32 or 83 or 46 or 84;
            return PatchFillStyleArray(bits, rgba);
        }

        private static int PatchFillStyleArray(Bits bits, bool rgba)
        {
            var changes = 0;
            var count = bits.U8();
            if (count < 0)
                return 0;
            if (count == 0xFF)
            {
                count = bits.U16();
                if (count < 0)
                    return 0;
            }
            if (count > 4096)
                return 0;
            for (var i = 0; i < count; i++)
            {
                var kindPos = bits.BytePos;
                var kind = bits.U8();
                if (kind < 0)
                    return changes;
                if (kind == 0)
                {
                    bits.SkipBytes(rgba ? 4 : 3);
                }
                else if (kind is 0x10 or 0x12 or 0x13)
                {
                    if (!bits.ReadMatrix())
                        return changes;
                    if (!bits.SkipGradient(rgba, kind == 0x13))
                        return changes;
                }
                else if (kind is 0x40 or 0x41 or 0x42 or 0x43)
                {
                    if (kind == 0x40)
                    {
                        bits.Data[kindPos] = 0x42;
                        changes++;
                    }
                    else if (kind == 0x41)
                    {
                        bits.Data[kindPos] = 0x43;
                        changes++;
                    }
                    if (bits.U16() < 0)
                        return changes;
                    if (!bits.ReadMatrix())
                        return changes;
                }
                else
                {
                    return changes;
                }
            }
            return changes;
        }

        private static int RectByteLength(byte[] swf, int offset)
        {
            if (offset >= swf.Length)
                return 1;
            var nbits = swf[offset] >> 3;
            var bits = 5 + nbits * 4;
            return (bits + 7) / 8;
        }

        private sealed class Bits
        {
            public readonly byte[] Data;
            private int _i;
            private int _n;
            private readonly int _end;

            public Bits(byte[] data, int offset, int end)
            {
                Data = data;
                _i = offset;
                _n = 0;
                _end = end;
            }

            public int BytePos
            {
                get
                {
                    Align();
                    return _i;
                }
            }

            public void Align()
            {
                // Discard the rest of the current byte (SWF bit stream rule).
                if (_n == 0)
                    return;
                _i++;
                _n = 0;
            }

            public void SkipBytes(int n)
            {
                Align();
                _i += n;
            }

            public int Ub(int n)
            {
                var v = 0;
                for (var k = 0; k < n; k++)
                {
                    if (_n == 0)
                    {
                        if (_i >= _end)
                            return 0;
                        _n = 8;
                    }
                    _n--;
                    v = (v << 1) | ((Data[_i] >> _n) & 1);
                    if (_n == 0)
                        _i++;
                }
                return v;
            }

            public int Sb(int n)
            {
                var v = Ub(n);
                if (n > 0 && (v & (1 << (n - 1))) != 0)
                    v -= 1 << n;
                return v;
            }

            public int U8()
            {
                Align();
                if (_i >= _end)
                    return -1;
                return Data[_i++];
            }

            public int U16()
            {
                Align();
                if (_i + 1 >= _end)
                    return -1;
                var v = Data[_i] | (Data[_i + 1] << 8);
                _i += 2;
                return v;
            }

            public bool ReadRect()
            {
                if (_i >= _end)
                    return false;
                var nbits = Ub(5);
                Sb(nbits);
                Sb(nbits);
                Sb(nbits);
                Sb(nbits);
                Align();
                return true;
            }

            public bool ReadMatrix()
            {
                if (_i >= _end && _n == 0)
                    return false;
                if (Ub(1) == 1)
                {
                    var nb = Ub(5);
                    Sb(nb);
                    Sb(nb);
                }
                if (Ub(1) == 1)
                {
                    var nb = Ub(5);
                    Sb(nb);
                    Sb(nb);
                }
                var nt = Ub(5);
                Sb(nt);
                Sb(nt);
                Align();
                return true;
            }

            public bool SkipGradient(bool rgba, bool focal)
            {
                Ub(2);
                Ub(2);
                var n = Ub(4);
                Align();
                var color = rgba ? 4 : 3;
                if (_i + n * (1 + color) > _end)
                    return false;
                _i += n * (1 + color);
                if (focal)
                {
                    if (_i + 2 > _end)
                        return false;
                    _i += 2;
                }
                return true;
            }
        }
    }
}
