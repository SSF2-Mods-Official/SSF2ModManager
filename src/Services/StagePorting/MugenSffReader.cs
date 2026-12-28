using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace SSF2ModManager.Services.StagePorting
{
    /// <summary>
    /// Reads M.U.G.E.N / IKEMEN GO <c>.sff</c> sprite archives (both SFF v1 PCX and SFF v2 Raw/RLE8/RLE5/LZ5/PNG8/PNG24/PNG32).
    /// </summary>
    public sealed class MugenSffArchive
    {
        public sealed class SpriteEntry
        {
            public int Group { get; init; }
            public int Item { get; init; }
            public int Width { get; init; }
            public int Height { get; init; }
            public int AxisX { get; init; }
            public int AxisY { get; init; }
            public bool IsIndexed { get; init; }
            public byte[]? IndexedPixels { get; init; }
            public uint[]? PaletteRgba { get; init; } // 0xAARRGGBB
            public byte[]? BgraPixels { get; init; }  // 32bpp BGRA for truecolor sprites
            public bool HasAlphaChannel { get; init; }

            /// <summary>
            /// Renders this sprite to a 32bpp ARGB <see cref="Bitmap"/>.
            /// When <paramref name="mask"/> is true and the sprite is indexed, palette index 0 is made transparent.
            /// </summary>
            public Bitmap? ToBitmap(bool mask)
            {
                if (Width <= 0 || Height <= 0)
                    return null;

                var bmp = new Bitmap(Width, Height, PixelFormat.Format32bppArgb);
                var rect = new Rectangle(0, 0, Width, Height);
                var data = bmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                try
                {
                    var rowBytes = Width * 4;
                    var row = new byte[rowBytes];

                    if (IsIndexed && IndexedPixels != null && PaletteRgba != null)
                    {
                        for (var y = 0; y < Height; y++)
                        {
                            var srcRow = y * Width;
                            for (var x = 0; x < Width; x++)
                            {
                                var idx = srcRow + x < IndexedPixels.Length ? IndexedPixels[srcRow + x] : (byte)0;
                                var dstOff = x * 4;
                                if (mask && idx == 0)
                                {
                                    row[dstOff] = 0;
                                    row[dstOff + 1] = 0;
                                    row[dstOff + 2] = 0;
                                    row[dstOff + 3] = 0;
                                }
                                else
                                {
                                    var argb = idx < PaletteRgba.Length ? PaletteRgba[idx] : 0xFF000000u;
                                    row[dstOff] = (byte)(argb & 0xFF);         // B
                                    row[dstOff + 1] = (byte)((argb >> 8) & 0xFF);  // G
                                    row[dstOff + 2] = (byte)((argb >> 16) & 0xFF); // R
                                    row[dstOff + 3] = (byte)((argb >> 24) & 0xFF); // A
                                }
                            }
                            Marshal.Copy(row, 0, IntPtr.Add(data.Scan0, y * data.Stride), rowBytes);
                        }
                    }
                    else if (BgraPixels != null)
                    {
                        for (var y = 0; y < Height; y++)
                        {
                            var srcOff = y * rowBytes;
                            if (srcOff + rowBytes > BgraPixels.Length)
                                break;
                            if (!mask && !HasAlphaChannel)
                            {
                                Buffer.BlockCopy(BgraPixels, srcOff, row, 0, rowBytes);
                                for (var x = 0; x < Width; x++)
                                    row[x * 4 + 3] = 255;
                                Marshal.Copy(row, 0, IntPtr.Add(data.Scan0, y * data.Stride), rowBytes);
                            }
                            else
                            {
                                Marshal.Copy(BgraPixels, srcOff, IntPtr.Add(data.Scan0, y * data.Stride), rowBytes);
                            }
                        }
                    }
                }
                finally
                {
                    bmp.UnlockBits(data);
                }

                return bmp;
            }
        }

        private readonly Dictionary<(int Group, int Item), SpriteEntry> _sprites = new();
        private readonly List<SpriteEntry> _ordered = new();

        public int VersionMajor { get; private set; }
        public int SpriteCount => _ordered.Count;
        public IReadOnlyList<SpriteEntry> Sprites => _ordered;

        public SpriteEntry? GetSprite(int group, int item) =>
            _sprites.TryGetValue((group, item), out var s) ? s : null;

        public static MugenSffArchive Load(string path)
        {
            var bytes = File.ReadAllBytes(path);
            return Load(bytes);
        }

        public static MugenSffArchive Load(byte[] data)
        {
            if (data.Length < 32)
                throw new InvalidDataException("SFF file is too small.");

            // Check signature: "ElecbyteSpr\0"
            var sig = Encoding.ASCII.GetString(data, 0, 11);
            if (!string.Equals(sig, "ElecbyteSpr", StringComparison.Ordinal))
                throw new InvalidDataException($"Invalid SFF signature: '{sig}'.");

            // Version bytes at offset 12..15: verlo3, verlo2, verlo1, verhi
            int verhi = data[15];
            var archive = new MugenSffArchive { VersionMajor = verhi };

            if (verhi == 1)
                archive.ParseV1(data);
            else if (verhi == 2)
                archive.ParseV2(data);
            else
                throw new NotSupportedException($"Unsupported SFF version {verhi}.{data[14]}.{data[13]}.{data[12]}.");

            return archive;
        }

        // =========================================================================
        // SFF v1 (WinMUGEN / MUGEN 1.0 - PCX subfiles)
        // =========================================================================

        private void ParseV1(byte[] data)
        {
            if (data.Length < 512)
                throw new InvalidDataException("SFF v1 header is truncated.");

            var imageCount = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(20, 4));
            var firstOffset = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(24, 4));

            var entries = new List<SpriteEntry?>();
            uint[]? sharedPalette = null;
            uint[]? lastPalette = null;

            long offset = firstOffset;
            var visited = new HashSet<long>();
            var maxSprites = Math.Min(imageCount > 0 ? imageCount : 65536u, 65536u);

            for (var i = 0; i < maxSprites && offset > 0 && offset + 32 <= data.Length; i++)
            {
                if (!visited.Add(offset))
                    break;

                var hdr = data.AsSpan((int)offset, 32);
                var nextOffset = BinaryPrimitives.ReadUInt32LittleEndian(hdr.Slice(0, 4));
                var dataLength = BinaryPrimitives.ReadUInt32LittleEndian(hdr.Slice(4, 4));
                var axisX = BinaryPrimitives.ReadInt16LittleEndian(hdr.Slice(8, 2));
                var axisY = BinaryPrimitives.ReadInt16LittleEndian(hdr.Slice(10, 2));
                var group = BinaryPrimitives.ReadUInt16LittleEndian(hdr.Slice(12, 2));
                var item = BinaryPrimitives.ReadUInt16LittleEndian(hdr.Slice(14, 2));
                var linkedIdx = BinaryPrimitives.ReadUInt16LittleEndian(hdr.Slice(16, 2));
                var samePal = hdr[18] != 0;

                SpriteEntry? entry = null;
                var payloadStart = (int)offset + 32;

                if (dataLength == 0)
                {
                    // Linked sprite
                    if (linkedIdx < entries.Count && entries[linkedIdx] != null)
                    {
                        var src = entries[linkedIdx]!;
                        entry = new SpriteEntry
                        {
                            Group = group,
                            Item = item,
                            Width = src.Width,
                            Height = src.Height,
                            AxisX = axisX,
                            AxisY = axisY,
                            IsIndexed = src.IsIndexed,
                            IndexedPixels = src.IndexedPixels,
                            PaletteRgba = src.PaletteRgba,
                            BgraPixels = src.BgraPixels,
                            HasAlphaChannel = src.HasAlphaChannel
                        };
                    }
                }
                else
                {
                    var availLen = (int)Math.Min(dataLength, (uint)(data.Length - payloadStart));
                    if (nextOffset > offset + 32 && nextOffset <= data.Length)
                    {
                        var spanLen = (int)(nextOffset - (offset + 32));
                        if (spanLen > 0 && spanLen < availLen)
                            availLen = spanLen;
                    }

                    if (availLen >= 128)
                    {
                        var pcxSpan = data.AsSpan(payloadStart, availLen);
                        entry = DecodePcx(pcxSpan, group, item, axisX, axisY, samePal, lastPalette ?? sharedPalette, out var parsedPal);
                        if (parsedPal != null)
                        {
                            lastPalette = parsedPal;
                            sharedPalette ??= parsedPal;
                        }
                    }
                }

                entries.Add(entry);
                if (entry != null)
                {
                    _ordered.Add(entry);
                    _sprites.TryAdd((group, item), entry);
                }

                if (nextOffset == 0 || nextOffset <= offset)
                    break;
                offset = nextOffset;
            }
        }

        private static SpriteEntry? DecodePcx(
            ReadOnlySpan<byte> pcx,
            int group,
            int item,
            int axisX,
            int axisY,
            bool samePalette,
            uint[]? inheritedPalette,
            out uint[]? outPalette)
        {
            outPalette = null;
            if (pcx.Length < 128 || pcx[0] != 0x0A)
                return null;

            var bpp = pcx[3];
            var xMin = BinaryPrimitives.ReadUInt16LittleEndian(pcx.Slice(4, 2));
            var yMin = BinaryPrimitives.ReadUInt16LittleEndian(pcx.Slice(6, 2));
            var xMax = BinaryPrimitives.ReadUInt16LittleEndian(pcx.Slice(8, 2));
            var yMax = BinaryPrimitives.ReadUInt16LittleEndian(pcx.Slice(10, 2));
            var width = xMax - xMin + 1;
            var height = yMax - yMin + 1;
            if (width <= 0 || height <= 0 || width > 16384 || height > 16384)
                return null;

            var planes = pcx[65];
            var bytesPerLine = BinaryPrimitives.ReadUInt16LittleEndian(pcx.Slice(66, 2));
            if (bytesPerLine == 0)
                bytesPerLine = (ushort)width;

            // Palette handling for 8-bit 1-plane PCX
            var rleEnd = pcx.Length;
            uint[]? palette = null;
            if (bpp == 8 && planes == 1)
            {
                if (!samePalette && pcx.Length >= 128 + 769 && pcx[pcx.Length - 769] == 0x0C)
                {
                    palette = ReadRgb768Palette(pcx.Slice(pcx.Length - 768, 768));
                    rleEnd = pcx.Length - 769;
                }
                else if (!samePalette && pcx.Length >= 128 + 768)
                {
                    // Some tools omit the 0x0C marker; check if we have 768 trailing bytes and no inherited palette
                    if (inheritedPalette == null)
                    {
                        palette = ReadRgb768Palette(pcx.Slice(pcx.Length - 768, 768));
                        rleEnd = pcx.Length - 768;
                    }
                    else
                    {
                        palette = inheritedPalette;
                    }
                }
                else
                {
                    palette = inheritedPalette ?? BuildGrayscalePalette();
                }

                outPalette = palette;
            }

            // Decode PCX RLE scanlines
            var scanlineLen = bytesPerLine * Math.Max(1, (int)planes);
            var totalDecoded = scanlineLen * height;
            var decoded = new byte[totalDecoded];
            var srcPos = 128;
            var dstPos = 0;

            while (srcPos < rleEnd && dstPos < totalDecoded)
            {
                var b = pcx[srcPos++];
                if ((b & 0xC0) == 0xC0)
                {
                    var count = b & 0x3F;
                    if (srcPos >= rleEnd)
                        break;
                    var val = pcx[srcPos++];
                    var end = Math.Min(dstPos + count, totalDecoded);
                    while (dstPos < end)
                        decoded[dstPos++] = val;
                }
                else
                {
                    decoded[dstPos++] = b;
                }
            }

            if (bpp == 8 && planes == 1)
            {
                var pixels = new byte[width * height];
                for (var y = 0; y < height; y++)
                {
                    var srcRow = y * bytesPerLine;
                    var dstRow = y * width;
                    var copyLen = Math.Min(width, Math.Min(bytesPerLine, decoded.Length - srcRow));
                    if (copyLen > 0)
                        Buffer.BlockCopy(decoded, srcRow, pixels, dstRow, copyLen);
                }

                return new SpriteEntry
                {
                    Group = group,
                    Item = item,
                    Width = width,
                    Height = height,
                    AxisX = axisX,
                    AxisY = axisY,
                    IsIndexed = true,
                    IndexedPixels = pixels,
                    PaletteRgba = palette
                };
            }

            if (bpp == 8 && planes == 3)
            {
                var bgra = new byte[width * height * 4];
                for (var y = 0; y < height; y++)
                {
                    var rowBase = y * bytesPerLine * 3;
                    var rOff = rowBase;
                    var gOff = rowBase + bytesPerLine;
                    var bOff = rowBase + bytesPerLine * 2;
                    var dstRow = y * width * 4;
                    for (var x = 0; x < width; x++)
                    {
                        bgra[dstRow + x * 4] = bOff + x < decoded.Length ? decoded[bOff + x] : (byte)0;
                        bgra[dstRow + x * 4 + 1] = gOff + x < decoded.Length ? decoded[gOff + x] : (byte)0;
                        bgra[dstRow + x * 4 + 2] = rOff + x < decoded.Length ? decoded[rOff + x] : (byte)0;
                        bgra[dstRow + x * 4 + 3] = 255;
                    }
                }

                return new SpriteEntry
                {
                    Group = group,
                    Item = item,
                    Width = width,
                    Height = height,
                    AxisX = axisX,
                    AxisY = axisY,
                    IsIndexed = false,
                    BgraPixels = bgra,
                    HasAlphaChannel = false
                };
            }

            return null;
        }

        private static uint[] ReadRgb768Palette(ReadOnlySpan<byte> rgb)
        {
            var pal = new uint[256];
            for (var i = 0; i < 256; i++)
            {
                var r = rgb[i * 3];
                var g = rgb[i * 3 + 1];
                var b = rgb[i * 3 + 2];
                pal[i] = 0xFF000000u | ((uint)r << 16) | ((uint)g << 8) | b;
            }
            return pal;
        }

        private static uint[] BuildGrayscalePalette()
        {
            var pal = new uint[256];
            for (var i = 0; i < 256; i++)
                pal[i] = 0xFF000000u | ((uint)i << 16) | ((uint)i << 8) | (uint)i;
            return pal;
        }

        // =========================================================================
        // SFF v2 (MUGEN 1.1 / IKEMEN GO)
        // =========================================================================

        private void ParseV2(byte[] data)
        {
            if (data.Length < 68)
                throw new InvalidDataException("SFF v2 header is truncated.");

            var verlo1 = data[14]; // 0 = 2.000, 1 = 2.010
            var spriteOffset = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(36, 4));
            var numSprites = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(40, 4));
            var paletteOffset = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(44, 4));
            var numPalettes = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(48, 4));
            var ldataOffset = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(52, 4));
            var ldataLength = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(56, 4));
            var tdataOffset = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(60, 4));
            var tdataLength = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(64, 4));

            // 1. Read palette table (16 bytes per node)
            var palettes = new List<uint[]>((int)Math.Min(numPalettes, 4096));
            for (uint p = 0; p < numPalettes; p++)
            {
                var pOff = (long)paletteOffset + p * 16L;
                if (pOff + 16 > data.Length)
                    break;

                var pHdr = data.AsSpan((int)pOff, 16);
                var numColors = BinaryPrimitives.ReadUInt16LittleEndian(pHdr.Slice(4, 2));
                var linkedIdx = BinaryPrimitives.ReadUInt16LittleEndian(pHdr.Slice(6, 2));
                var pDataOff = BinaryPrimitives.ReadUInt32LittleEndian(pHdr.Slice(8, 4));
                var pDataLen = BinaryPrimitives.ReadUInt32LittleEndian(pHdr.Slice(12, 4));

                if (pDataLen == 0)
                {
                    palettes.Add(linkedIdx < palettes.Count ? palettes[linkedIdx] : BuildGrayscalePalette());
                    continue;
                }

                var absOff = (long)ldataOffset + pDataOff;
                if (absOff < 0 || absOff >= data.Length)
                {
                    palettes.Add(BuildGrayscalePalette());
                    continue;
                }

                var pal = new uint[256];
                var availColors = (int)Math.Min(256, Math.Min(numColors > 0 ? numColors : 256, (data.Length - absOff) / 4));
                var anyNonZeroAlpha = false;
                if (verlo1 >= 1)
                {
                    for (var c = 0; c < availColors; c++)
                    {
                        if (data[absOff + c * 4 + 3] != 0)
                        {
                            anyNonZeroAlpha = true;
                            break;
                        }
                    }
                }

                for (var c = 0; c < availColors; c++)
                {
                    var r = data[absOff + c * 4];
                    var g = data[absOff + c * 4 + 1];
                    var b = data[absOff + c * 4 + 2];
                    var a = (verlo1 >= 1 && anyNonZeroAlpha) ? data[absOff + c * 4 + 3] : (byte)255;
                    pal[c] = ((uint)a << 24) | ((uint)r << 16) | ((uint)g << 8) | b;
                }
                palettes.Add(pal);
            }

            // 2. Read sprite table (28 bytes per node)
            var entries = new List<SpriteEntry?>((int)Math.Min(numSprites, 65536));
            for (uint s = 0; s < numSprites; s++)
            {
                var sOff = (long)spriteOffset + s * 28L;
                if (sOff + 28 > data.Length)
                    break;

                var sHdr = data.AsSpan((int)sOff, 28);
                var group = BinaryPrimitives.ReadUInt16LittleEndian(sHdr.Slice(0, 2));
                var item = BinaryPrimitives.ReadUInt16LittleEndian(sHdr.Slice(2, 2));
                var width = BinaryPrimitives.ReadUInt16LittleEndian(sHdr.Slice(4, 2));
                var height = BinaryPrimitives.ReadUInt16LittleEndian(sHdr.Slice(6, 2));
                var axisX = BinaryPrimitives.ReadInt16LittleEndian(sHdr.Slice(8, 2));
                var axisY = BinaryPrimitives.ReadInt16LittleEndian(sHdr.Slice(10, 2));
                var linkedIdx = BinaryPrimitives.ReadUInt16LittleEndian(sHdr.Slice(12, 2));
                var fmt = sHdr[14];
                var coldepth = sHdr[15];
                var sDataOff = BinaryPrimitives.ReadUInt32LittleEndian(sHdr.Slice(16, 4));
                var sDataLen = BinaryPrimitives.ReadUInt32LittleEndian(sHdr.Slice(20, 4));
                var palIdx = BinaryPrimitives.ReadUInt16LittleEndian(sHdr.Slice(24, 2));
                var flags = BinaryPrimitives.ReadUInt16LittleEndian(sHdr.Slice(26, 2));

                SpriteEntry? entry = null;

                if (sDataLen == 0)
                {
                    if (linkedIdx < entries.Count && entries[linkedIdx] != null)
                    {
                        var src = entries[linkedIdx]!;
                        var pal = palIdx < palettes.Count ? palettes[palIdx] : src.PaletteRgba;
                        entry = new SpriteEntry
                        {
                            Group = group,
                            Item = item,
                            Width = src.Width,
                            Height = src.Height,
                            AxisX = axisX,
                            AxisY = axisY,
                            IsIndexed = src.IsIndexed,
                            IndexedPixels = src.IndexedPixels,
                            PaletteRgba = src.IsIndexed ? pal : null,
                            BgraPixels = src.BgraPixels,
                            HasAlphaChannel = src.HasAlphaChannel
                        };
                    }
                }
                else
                {
                    var baseOff = (flags & 1) != 0 ? (long)tdataOffset : (long)ldataOffset;
                    var absOff = baseOff + sDataOff;
                    if (absOff >= 0 && absOff < data.Length)
                    {
                        var len = (int)Math.Min(sDataLen, (uint)(data.Length - absOff));
                        var slice = data.AsSpan((int)absOff, len);
                        var pal = palIdx < palettes.Count ? palettes[palIdx] : BuildGrayscalePalette();
                        entry = DecodeV2Sprite(slice, group, item, width, height, axisX, axisY, fmt, coldepth, pal);
                    }
                }

                entries.Add(entry);
                if (entry != null)
                {
                    _ordered.Add(entry);
                    _sprites.TryAdd((group, item), entry);
                }
            }
        }

        private static SpriteEntry? DecodeV2Sprite(
            ReadOnlySpan<byte> slice,
            int group,
            int item,
            int width,
            int height,
            int axisX,
            int axisY,
            byte fmt,
            byte coldepth,
            uint[] palette)
        {
            if (width <= 0 || height <= 0 || slice.Length == 0)
                return null;

            switch (fmt)
            {
                case 0: // Raw uncompressed
                {
                    if (coldepth == 32)
                    {
                        var expected = width * height * 4;
                        var bgra = new byte[expected];
                        var n = Math.Min(expected, slice.Length);
                        for (var i = 0; i + 3 < n; i += 4)
                        {
                            bgra[i] = slice[i + 2];     // B
                            bgra[i + 1] = slice[i + 1]; // G
                            bgra[i + 2] = slice[i];     // R
                            bgra[i + 3] = slice[i + 3]; // A
                        }
                        return new SpriteEntry
                        {
                            Group = group, Item = item, Width = width, Height = height,
                            AxisX = axisX, AxisY = axisY, IsIndexed = false,
                            BgraPixels = bgra, HasAlphaChannel = true
                        };
                    }
                    var pixels = new byte[width * height];
                    slice.Slice(0, Math.Min(pixels.Length, slice.Length)).CopyTo(pixels);
                    return new SpriteEntry
                    {
                        Group = group, Item = item, Width = width, Height = height,
                        AxisX = axisX, AxisY = axisY, IsIndexed = true,
                        IndexedPixels = pixels, PaletteRgba = palette
                    };
                }

                case 2: // RLE8
                {
                    if (slice.Length < 4) return null;
                    var pixels = DecodeRle8(slice.Slice(4), width * height);
                    return new SpriteEntry
                    {
                        Group = group, Item = item, Width = width, Height = height,
                        AxisX = axisX, AxisY = axisY, IsIndexed = true,
                        IndexedPixels = pixels, PaletteRgba = palette
                    };
                }

                case 3: // RLE5
                {
                    if (slice.Length < 4) return null;
                    var pixels = DecodeRle5(slice.Slice(4), width * height);
                    return new SpriteEntry
                    {
                        Group = group, Item = item, Width = width, Height = height,
                        AxisX = axisX, AxisY = axisY, IsIndexed = true,
                        IndexedPixels = pixels, PaletteRgba = palette
                    };
                }

                case 4: // LZ5
                {
                    if (slice.Length < 4) return null;
                    var pixels = DecodeLz5(slice.Slice(4), width * height);
                    return new SpriteEntry
                    {
                        Group = group, Item = item, Width = width, Height = height,
                        AxisX = axisX, AxisY = axisY, IsIndexed = true,
                        IndexedPixels = pixels, PaletteRgba = palette
                    };
                }

                case 10: // PNG8 (indexed PNG using SFF palette)
                {
                    var pngSpan = StripOptionalSizePrefix(slice);
                    return DecodePng8(pngSpan, group, item, width, height, axisX, axisY, palette);
                }

                case 11: // PNG24
                case 12: // PNG32
                {
                    var pngSpan = StripOptionalSizePrefix(slice);
                    return DecodePngTrueColor(pngSpan, group, item, axisX, axisY, hasAlpha: fmt == 12);
                }

                default:
                    return null;
            }
        }

        private static ReadOnlySpan<byte> StripOptionalSizePrefix(ReadOnlySpan<byte> slice)
        {
            // SFF v2 PNG blocks start with a 4-byte uncompressed length before the 89 50 4E 47 PNG signature.
            if (slice.Length >= 12 && slice[4] == 0x89 && slice[5] == 0x50 && slice[6] == 0x4E && slice[7] == 0x47)
                return slice.Slice(4);
            return slice;
        }

        private static byte[] DecodeRle8(ReadOnlySpan<byte> src, int expectedLen)
        {
            var dst = new byte[expectedLen];
            var i = 0;
            var outPos = 0;
            while (i < src.Length && outPos < expectedLen)
            {
                var ch = src[i++];
                if ((ch & 0xC0) == 0x40)
                {
                    var runLen = ch & 0x3F;
                    if (i >= src.Length)
                        break;
                    var color = src[i++];
                    var end = Math.Min(outPos + runLen, expectedLen);
                    while (outPos < end)
                        dst[outPos++] = color;
                }
                else
                {
                    dst[outPos++] = ch;
                }
            }
            return dst;
        }

        private static byte[] DecodeRle5(ReadOnlySpan<byte> src, int expectedLen)
        {
            var dst = new byte[expectedLen];
            var i = 0;
            var outPos = 0;
            while (i + 1 < src.Length && outPos < expectedLen)
            {
                int rl = src[i++];
                int dl = src[i++];
                byte color = 0;
                if ((dl & 0x80) != 0)
                {
                    if (i >= src.Length) break;
                    color = src[i++];
                }

                var end = Math.Min(outPos + rl, expectedLen);
                while (outPos < end)
                    dst[outPos++] = color;

                var dataLen = dl & 0x7F;
                for (var k = 0; k < dataLen && i < src.Length && outPos < expectedLen; k++)
                {
                    var oneRun = src[i++];
                    var col = (byte)(oneRun & 0x1F);
                    var run = oneRun >> 5;
                    var rEnd = Math.Min(outPos + run, expectedLen);
                    while (outPos < rEnd)
                        dst[outPos++] = col;
                }
            }
            return dst;
        }

        private static byte[] DecodeLz5(ReadOnlySpan<byte> src, int expectedLen)
        {
            var dst = new byte[expectedLen];
            var i = 0;
            var outPos = 0;
            var rbc = 0;
            var rb = 0;

            while (i < src.Length && outPos < expectedLen)
            {
                var ct = src[i++];
                for (var bit = 0; bit < 8 && i < src.Length && outPos < expectedLen; bit++)
                {
                    if ((ct & (1 << bit)) == 0)
                    {
                        // RLE packet
                        var b = src[i++];
                        var count = b >> 5;
                        var color = (byte)(b & 0x1F);
                        if (count == 0)
                        {
                            if (i >= src.Length) break;
                            count = src[i++] + 8;
                        }
                        var end = Math.Min(outPos + count, expectedLen);
                        while (outPos < end)
                            dst[outPos++] = color;
                    }
                    else
                    {
                        // LZ packet
                        var b = src[i++];
                        var len = b & 0x3F;
                        int offset;
                        if (len == 0)
                        {
                            // Long LZ
                            if (i + 1 >= src.Length) break;
                            offset = ((b & 0xC0) << 2) | src[i++];
                            offset += 1;
                            len = src[i++] + 3;
                        }
                        else
                        {
                            // Short LZ
                            len += 1;
                            if (rbc < 3)
                            {
                                rb = (rb << 2) | (b >> 6);
                                rbc++;
                                if (i >= src.Length) break;
                                offset = src[i++] + 1;
                            }
                            else
                            {
                                offset = ((rb << 2) | (b >> 6)) + 1;
                                rb = 0;
                                rbc = 0;
                            }
                        }

                        var copyFrom = outPos - offset;
                        for (var k = 0; k < len && outPos < expectedLen; k++)
                        {
                            dst[outPos++] = (copyFrom >= 0 && copyFrom < outPos) ? dst[copyFrom] : (byte)0;
                            copyFrom++;
                        }
                    }
                }
            }

            return dst;
        }

        private static SpriteEntry? DecodePng8(
            ReadOnlySpan<byte> pngBytes,
            int group,
            int item,
            int expectedW,
            int expectedH,
            int axisX,
            int axisY,
            uint[] palette)
        {
            try
            {
                using var ms = new MemoryStream(pngBytes.ToArray());
                using var bmp = new Bitmap(ms);
                var w = bmp.Width;
                var h = bmp.Height;

                if (bmp.PixelFormat == PixelFormat.Format8bppIndexed)
                {
                    var pixels = new byte[w * h];
                    var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format8bppIndexed);
                    try
                    {
                        for (var y = 0; y < h; y++)
                            Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), pixels, y * w, w);
                    }
                    finally
                    {
                        bmp.UnlockBits(data);
                    }

                    return new SpriteEntry
                    {
                        Group = group, Item = item, Width = w, Height = h,
                        AxisX = axisX, AxisY = axisY, IsIndexed = true,
                        IndexedPixels = pixels, PaletteRgba = palette
                    };
                }

                // Fallback if GDI+ promoted it to 32bpp
                return ExtractTrueColorFromBitmap(bmp, group, item, axisX, axisY, hasAlpha: true);
            }
            catch
            {
                return null;
            }
        }

        private static SpriteEntry? DecodePngTrueColor(
            ReadOnlySpan<byte> pngBytes,
            int group,
            int item,
            int axisX,
            int axisY,
            bool hasAlpha)
        {
            try
            {
                using var ms = new MemoryStream(pngBytes.ToArray());
                using var bmp = new Bitmap(ms);
                return ExtractTrueColorFromBitmap(bmp, group, item, axisX, axisY, hasAlpha);
            }
            catch
            {
                return null;
            }
        }

        private static SpriteEntry ExtractTrueColorFromBitmap(
            Bitmap bmp,
            int group,
            int item,
            int axisX,
            int axisY,
            bool hasAlpha)
        {
            var w = bmp.Width;
            var h = bmp.Height;
            var bgra = new byte[w * h * 4];
            var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                var rowBytes = w * 4;
                for (var y = 0; y < h; y++)
                    Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), bgra, y * rowBytes, rowBytes);
            }
            finally
            {
                bmp.UnlockBits(data);
            }

            return new SpriteEntry
            {
                Group = group,
                Item = item,
                Width = w,
                Height = h,
                AxisX = axisX,
                AxisY = axisY,
                IsIndexed = false,
                BgraPixels = bgra,
                HasAlphaChannel = hasAlpha
            };
        }
    }
}
