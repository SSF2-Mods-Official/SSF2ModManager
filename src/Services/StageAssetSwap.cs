using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SSF2ModManager.Services
{
    /// <summary>One bitmap tag in a stage file. The character id is the number shapes point at, not a linkage name.</summary>
    public sealed class StageImageTag
    {
        public StageImageTag(int characterId, int width, int height, byte[]? bgra)
        {
            CharacterId = characterId;
            Width = width;
            Height = height;
            Bgra = bgra;
        }

        public int CharacterId { get; }
        public int Width { get; }
        public int Height { get; }
        public byte[]? Bgra { get; }
    }

    /// <summary>Reads image tags from a stage file and replaces their pixels in a buffer.</summary>
    public static class StageAssetSwap
    {
        public static List<StageImageTag> List(byte[] fileBytes)
        {
            var list = new List<StageImageTag>();
            if (!TryPlain(fileBytes, out var swf))
                return list;
            Walk(swf, (code, body) =>
            {
                if (!TryImage(code, body, out var id, out var width, out var height, out var bgra))
                    return;
                list.Add(new StageImageTag(id, width, height, bgra));
            });
            return list;
        }

        /// <summary>
        /// Returns a new SWF whose image tags use <paramref name="replacements"/> when the size matches.
        /// The input bytes are not changed.
        /// </summary>
        public static byte[] Swap(byte[] fileBytes, IReadOnlyDictionary<int, StageImageTag> replacements)
        {
            if (!TryPlain(fileBytes, out var swf))
                return fileBytes ?? Array.Empty<byte>();
            var header = HeaderLength(swf);
            if (header < 8 || header > swf.Length)
                return swf;
            using var output = new MemoryStream();
            output.Write(swf, 0, header);
            Walk(swf, (code, body) =>
            {
                if (TryImage(code, body, out var id, out var width, out var height, out _)
                    && replacements != null
                    && replacements.TryGetValue(id, out var next)
                    && next.Bgra != null
                    && next.Width == width
                    && next.Height == height
                    && width > 0
                    && next.Bgra.Length >= width * height * 4)
                {
                    WriteTag(output, 36, LosslessBody(id, width, height, next.Bgra));
                }
                else
                {
                    WriteTag(output, code, body);
                }
            });
            var bytes = output.ToArray();
            var length = bytes.Length;
            bytes[4] = (byte)length;
            bytes[5] = (byte)(length >> 8);
            bytes[6] = (byte)(length >> 16);
            bytes[7] = (byte)(length >> 24);
            return bytes;
        }

        public static StageImageTag? Find(byte[] fileBytes, int characterId)
        {
            foreach (var tag in List(fileBytes))
            {
                if (tag.CharacterId == characterId)
                    return tag;
            }
            return null;
        }

        /// <summary>Highest DefineBits character id in the file (0 when none).</summary>
        public static int MaxBitmapId(byte[] fileBytes) =>
            List(fileBytes).Select(t => t.CharacterId).DefaultIfEmpty(0).Max();

        /// <summary>
        /// Append a DefineBitsLossless2 tag before End, then retarget every PlaceObject2/3 that
        /// placed <paramref name="oldCharacterId"/> to the new bits id — including PlaceObjects
        /// nested inside DefineSprite (Buu <c>icon</c> sprite 18 places shape 17 inside the sprite).
        /// </summary>
        public static byte[] AppendBitsAndRetargetPlace(
            byte[] fileBytes, int oldCharacterId, int width, int height, byte[] bgra)
        {
            if (!TryPlain(fileBytes, out var swf))
                return fileBytes ?? Array.Empty<byte>();
            var newId = Math.Max(MaxBitmapId(swf) + 1, oldCharacterId + 1);
            var header = HeaderLength(swf);
            var retargets = 0;
            using var output = new MemoryStream();
            output.Write(swf, 0, header);
            Walk(swf, (code, body) =>
            {
                if (code == 0)
                {
                    WriteTag(output, 36, LosslessBody(newId, width, height, bgra));
                    WriteTag(output, 0, Array.Empty<byte>());
                    return;
                }
                if (code == 39 && body != null && body.Length >= 4)
                {
                    // DefineSprite: spriteId + frameCount + nested tags — retarget PlaceObjects in-body.
                    var next = (byte[])body.Clone();
                    retargets += RetargetPlacesInSpriteBody(next, 4, next.Length, oldCharacterId, newId);
                    WriteTag(output, code, next);
                    return;
                }
                if (TryRetargetPlaceTag(code, body, oldCharacterId, newId, out var rewritten))
                {
                    retargets++;
                    WriteTag(output, code, rewritten!);
                    return;
                }
                WriteTag(output, code, body ?? Array.Empty<byte>());
            });
            _ = retargets;
            var bytes = output.ToArray();
            var length = bytes.Length;
            bytes[4] = (byte)length;
            bytes[5] = (byte)(length >> 8);
            bytes[6] = (byte)(length >> 16);
            bytes[7] = (byte)(length >> 24);
            return bytes;
        }


        private static int RetargetPlacesInSpriteBody(
            byte[] body, int start, int end, int oldCharacterId, int newCharacterId)
        {
            var n = 0;
            var pos = start;
            while (pos + 2 <= end)
            {
                var codeLen = body[pos] | (body[pos + 1] << 8);
                var code = codeLen >> 6;
                var len = codeLen & 0x3F;
                var head = 2;
                if (len == 0x3F)
                {
                    if (pos + 6 > end) break;
                    len = body[pos + 2] | (body[pos + 3] << 8) | (body[pos + 4] << 16) | (body[pos + 5] << 24);
                    head = 6;
                }
                if (code == 0)
                    break;
                if (len < 0 || pos + head + len > end)
                    break;
                if (code is 26 or 70)
                {
                    var tagBody = new byte[len];
                    Buffer.BlockCopy(body, pos + head, tagBody, 0, len);
                    if (TryRetargetPlaceTag(code, tagBody, oldCharacterId, newCharacterId, out var rewritten)
                        && rewritten != null && rewritten.Length == len)
                    {
                        Buffer.BlockCopy(rewritten, 0, body, pos + head, len);
                        n++;
                    }
                }
                pos += head + len;
            }
            return n;
        }

        private static bool TryRetargetPlaceTag(
            int code, byte[]? body, int oldCharacterId, int newCharacterId, out byte[]? rewritten)
        {
            rewritten = null;
            if (body == null || body.Length < 3)
                return false;
            // PlaceObject2 (26) / PlaceObject3 (70): HasCharacter = 0x02.
            if (code is not (26 or 70))
                return false;
            var flags = body[0];
            if ((flags & 0x02) == 0)
                return false;
            var q = code == 70 ? 2 : 1;
            if (q + 2 > body.Length)
                return false;
            // depth UI16
            q += 2;
            if (code == 70)
            {
                var flags2 = body[1];
                var hasClassName = (flags2 & 0x02) != 0
                                   || ((flags2 & 0x01) != 0 && (flags & 0x02) != 0);
                if (hasClassName)
                {
                    while (q < body.Length && body[q] != 0) q++;
                    q++;
                }
            }
            if (q + 2 > body.Length)
                return false;
            var cid = body[q] | (body[q + 1] << 8);
            if (cid != oldCharacterId)
                return false;
            rewritten = (byte[])body.Clone();
            rewritten[q] = (byte)newCharacterId;
            rewritten[q + 1] = (byte)(newCharacterId >> 8);
            return true;
        }

        private static bool TryPlain(byte[]? fileBytes, out byte[] swf)
        {
            swf = Array.Empty<byte>();
            if (fileBytes == null || fileBytes.Length < 8)
                return false;
            try
            {
                swf = SwfPackage.ToSwf(fileBytes);
            }
            catch
            {
                return false;
            }
            return swf.Length >= 8 && swf[0] == (byte)'F';
        }

        private static int HeaderLength(byte[] swf)
        {
            var rect = swf.Length > 8 ? (swf[8] >> 3) : 0;
            var rectBytes = (5 + rect * 4 + 7) / 8;
            return 8 + rectBytes + 4;
        }

        private static void Walk(byte[] swf, Action<int, byte[]> visit)
        {
            var pos = HeaderLength(swf);
            while (pos + 2 <= swf.Length)
            {
                var codeLen = swf[pos] | (swf[pos + 1] << 8);
                var code = codeLen >> 6;
                var len = codeLen & 0x3F;
                var head = 2;
                if (len == 0x3F)
                {
                    if (pos + 6 > swf.Length)
                        break;
                    len = swf[pos + 2] | (swf[pos + 3] << 8) | (swf[pos + 4] << 16) | (swf[pos + 5] << 24);
                    head = 6;
                }
                if (code == 0)
                {
                    visit(0, Array.Empty<byte>());
                    break;
                }
                if (len < 0 || pos + head + len > swf.Length)
                    break;
                var body = new byte[len];
                Buffer.BlockCopy(swf, pos + head, body, 0, len);
                visit(code, body);
                pos += head + len;
            }
        }

        private static bool TryImage(int code, byte[] body, out int id, out int width, out int height, out byte[]? bgra)
        {
            id = 0;
            width = 0;
            height = 0;
            bgra = null;
            if (body == null || body.Length < 2)
                return false;
            if (code is not (6 or 20 or 21 or 35 or 36))
                return false;
            id = body[0] | (body[1] << 8);
            if (code is 20 or 36)
                return TryLossless(body, out width, out height, out bgra);
            if (code == 21 && body.Length > 2)
                return TryJpeg(body, 2, body.Length - 2, out width, out height, out bgra);
            if (code == 35 && body.Length > 6)
            {
                var alpha = body[2] | (body[3] << 8) | (body[4] << 16) | (body[5] << 24);
                var jpegLen = Math.Min(Math.Max(alpha, 0), body.Length - 6);
                return TryJpeg(body, 6, jpegLen, out width, out height, out bgra);
            }
            return true;
        }

        private static bool TryLossless(byte[] body, out int width, out int height, out byte[]? bgra)
        {
            width = 0;
            height = 0;
            bgra = null;
            if (body.Length < 7 || body[2] != 5)
                return body.Length >= 2;
            width = body[3] | (body[4] << 8);
            height = body[5] | (body[6] << 8);
            if (width < 1 || height < 1 || width > 8192 || height > 8192)
                return true;
            try
            {
                using var input = new MemoryStream(body, 7, body.Length - 7, writable: false);
                using var zlib = new ZLibStream(input, CompressionMode.Decompress, leaveOpen: true);
                using var raw = new MemoryStream();
                zlib.CopyTo(raw);
                var pix = raw.ToArray();
                var count = width * height;
                if (pix.Length < count * 4)
                    return true;
                bgra = new byte[count * 4];
                for (var i = 0; i < count; i++)
                {
                    var s = i * 4;
                    bgra[s] = pix[s + 3];
                    bgra[s + 1] = pix[s + 2];
                    bgra[s + 2] = pix[s + 1];
                    bgra[s + 3] = pix[s];
                }
            }
            catch
            {
                bgra = null;
            }
            return true;
        }

        private static bool TryJpeg(byte[] body, int offset, int length, out int width, out int height, out byte[]? bgra)
        {
            width = 0;
            height = 0;
            bgra = null;
            if (length < 4 || offset + length > body.Length)
                return true;
            try
            {
                using var stream = new MemoryStream(body, offset, length, writable: false);
                var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                if (decoder.Frames.Count == 0)
                    return true;
                var frame = decoder.Frames[0];
                width = frame.PixelWidth;
                height = frame.PixelHeight;
                var converted = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
                bgra = new byte[width * height * 4];
                converted.CopyPixels(bgra, width * 4, 0);
            }
            catch
            {
                bgra = null;
            }
            return true;
        }

        private static byte[] LosslessBody(int id, int width, int height, byte[] bgra)
        {
            var count = width * height;
            var argb = new byte[count * 4];
            for (var i = 0; i < count; i++)
            {
                var s = i * 4;
                argb[s] = bgra[s + 3];
                argb[s + 1] = bgra[s + 2];
                argb[s + 2] = bgra[s + 1];
                argb[s + 3] = bgra[s];
            }
            using var raw = new MemoryStream();
            using (var zlib = new ZLibStream(raw, CompressionLevel.Optimal, leaveOpen: true))
                zlib.Write(argb, 0, argb.Length);
            var compressed = raw.ToArray();
            var body = new byte[7 + compressed.Length];
            body[0] = (byte)id;
            body[1] = (byte)(id >> 8);
            body[2] = 5;
            body[3] = (byte)width;
            body[4] = (byte)(width >> 8);
            body[5] = (byte)height;
            body[6] = (byte)(height >> 8);
            Buffer.BlockCopy(compressed, 0, body, 7, compressed.Length);
            return body;
        }

        /// <summary>
        /// Expand DefineText <c>textBounds</c> and recenter <c>textMatrix</c> translateX so a long
        /// importText label is not clipped to the donor (Buu/"BUU") box. Top-level tag length may grow.
        /// Same math as <c>MenuSlotService.RecenterSelectChipDefineText</c>.
        /// </summary>
        public static byte[] RecenterDefineText(
            byte[] fileBytes, int characterId, int advanceSum, int localCenter = 407)
        {
            if (fileBytes == null || advanceSum <= 0 || characterId < 1)
                return fileBytes ?? Array.Empty<byte>();
            if (!TryPlain(fileBytes, out var swf))
                return fileBytes;
            var tx = (int)Math.Round(localCenter - advanceSum / 2.0);
            var xmin = tx - 10;
            var xmax = tx + advanceSum + 220;
            var header = HeaderLength(swf);
            using var output = new MemoryStream();
            output.Write(swf, 0, header);
            var hits = 0;
            Walk(swf, (code, body) =>
            {
                // DefineText=11, DefineText2=33
                if (code is 11 or 33
                    && body != null
                    && body.Length >= 4
                    && TryRewriteDefineTextBounds(body, characterId, xmin, xmax, tx, out var rewritten)
                    && rewritten != null)
                {
                    hits++;
                    WriteTag(output, code, rewritten);
                    return;
                }
                WriteTag(output, code, body ?? Array.Empty<byte>());
            });
            if (hits == 0)
                return fileBytes;
            var bytes = output.ToArray();
            var length = bytes.Length;
            bytes[4] = (byte)length;
            bytes[5] = (byte)(length >> 8);
            bytes[6] = (byte)(length >> 16);
            bytes[7] = (byte)(length >> 24);
            return bytes;
        }

        /// <summary>Read DefineText textBounds + textMatrix translateX for fixtures.</summary>
        public static bool TryReadDefineTextBounds(
            byte[] fileBytes, int characterId,
            out int xMin, out int xMax, out int yMin, out int yMax, out int matrixTx)
        {
            xMin = xMax = yMin = yMax = matrixTx = 0;
            if (!TryPlain(fileBytes, out var swf))
                return false;
            var foundXMin = 0;
            var foundXMax = 0;
            var foundYMin = 0;
            var foundYMax = 0;
            var foundTx = 0;
            var found = false;
            Walk(swf, (code, body) =>
            {
                if (found || code is not (11 or 33) || body == null || body.Length < 4)
                    return;
                var cid = body[0] | (body[1] << 8);
                if (cid != characterId) return;
                if (!TryReadRect(body, 2, out var rx0, out var rx1, out var ry0, out var ry1, out var rectLen))
                    return;
                if (!TryReadMatrixTranslate(body, 2 + rectLen, out var mtx, out _, out _))
                    return;
                foundXMin = rx0;
                foundXMax = rx1;
                foundYMin = ry0;
                foundYMax = ry1;
                foundTx = mtx;
                found = true;
            });
            if (!found) return false;
            xMin = foundXMin;
            xMax = foundXMax;
            yMin = foundYMin;
            yMax = foundYMax;
            matrixTx = foundTx;
            return true;
        }

        private static bool TryRewriteDefineTextBounds(
            byte[] body, int characterId, int xMin, int xMax, int matrixTx, out byte[]? rewritten)
        {
            rewritten = null;
            var cid = body[0] | (body[1] << 8);
            if (cid != characterId) return false;
            if (!TryReadRect(body, 2, out _, out _, out var yMin, out var yMax, out var rectLen))
                return false;
            if (!TryReadMatrixTranslate(body, 2 + rectLen, out _, out var matrixTy, out var matrixLen))
                return false;
            var tailStart = 2 + rectLen + matrixLen;
            if (tailStart > body.Length) return false;
            var newRect = BuildRect(xMin, xMax, yMin, yMax);
            var newMatrix = BuildTranslateMatrix(matrixTx, matrixTy);
            using var ms = new MemoryStream(2 + newRect.Length + newMatrix.Length + (body.Length - tailStart));
            ms.WriteByte(body[0]);
            ms.WriteByte(body[1]);
            ms.Write(newRect, 0, newRect.Length);
            ms.Write(newMatrix, 0, newMatrix.Length);
            ms.Write(body, tailStart, body.Length - tailStart);
            rewritten = ms.ToArray();
            return true;
        }

        private static bool TryReadRect(
            byte[] body, int start,
            out int xMin, out int xMax, out int yMin, out int yMax, out int bytesConsumed)
        {
            xMin = xMax = yMin = yMax = bytesConsumed = 0;
            try
            {
                var br = new BitReader(body, start);
                var nBits = (int)br.ReadUB(5);
                if (nBits < 0 || nBits > 31) return false;
                xMin = br.ReadSB(nBits);
                xMax = br.ReadSB(nBits);
                yMin = br.ReadSB(nBits);
                yMax = br.ReadSB(nBits);
                bytesConsumed = br.BytesConsumed;
                return bytesConsumed > 0;
            }
            catch
            {
                return false;
            }
        }

        private static byte[] BuildRect(int xMin, int xMax, int yMin, int yMax)
        {
            var nBits = Math.Max(1, SignedBitCount(xMin, xMax, yMin, yMax));
            var bw = new BitWriter();
            bw.WriteUB(5, nBits);
            bw.WriteSB(nBits, xMin);
            bw.WriteSB(nBits, xMax);
            bw.WriteSB(nBits, yMin);
            bw.WriteSB(nBits, yMax);
            return bw.ToArray();
        }

        private static bool TryReadMatrixTranslate(
            byte[] body, int start, out int translateX, out int translateY, out int bytesConsumed)
        {
            translateX = translateY = bytesConsumed = 0;
            try
            {
                var br = new BitReader(body, start);
                var hasScale = br.ReadUB(1) != 0;
                if (hasScale)
                {
                    var nScale = (int)br.ReadUB(5);
                    br.ReadUB(nScale);
                    br.ReadUB(nScale);
                }
                var hasRotate = br.ReadUB(1) != 0;
                if (hasRotate)
                {
                    var nRot = (int)br.ReadUB(5);
                    br.ReadUB(nRot);
                    br.ReadUB(nRot);
                }
                var nTrans = (int)br.ReadUB(5);
                translateX = br.ReadSB(nTrans);
                translateY = br.ReadSB(nTrans);
                bytesConsumed = br.BytesConsumed;
                return bytesConsumed > 0;
            }
            catch
            {
                return false;
            }
        }

        private static byte[] BuildTranslateMatrix(int translateX, int translateY)
        {
            var nTrans = Math.Max(1, SignedBitCount(translateX, translateY));
            var bw = new BitWriter();
            bw.WriteUB(1, 0); // hasScale
            bw.WriteUB(1, 0); // hasRotate
            bw.WriteUB(5, nTrans);
            bw.WriteSB(nTrans, translateX);
            bw.WriteSB(nTrans, translateY);
            return bw.ToArray();
        }

        private static int SignedBitCount(params int[] values)
        {
            var max = 1;
            foreach (var v in values)
            {
                // SWF SB: n bits hold values in [-(2^(n-1)), 2^(n-1)-1]
                var bits = 1;
                while (bits < 32)
                {
                    var min = -(1 << (bits - 1));
                    var maxv = (1 << (bits - 1)) - 1;
                    if (v >= min && v <= maxv) break;
                    bits++;
                }
                if (bits > max) max = bits;
            }
            return Math.Min(max, 31);
        }

        /// <summary>
        /// Rewrite PlaceObject2/3 MATRIX for every place of <paramref name="characterId"/>
        /// (including inside DefineSprite). Used to scale expansion chip DefineText without xml2swf.
        /// </summary>
        public static byte[] SetPlaceMatrixForCharacter(
            byte[] fileBytes, int characterId, double scaleX, double scaleY, int translateX, int translateY)
        {
            if (!TryPlain(fileBytes, out var swf))
                return fileBytes ?? Array.Empty<byte>();
            var header = HeaderLength(swf);
            using var output = new MemoryStream();
            output.Write(swf, 0, header);
            var hits = 0;
            Walk(swf, (code, body) =>
            {
                if (code == 39 && body != null && body.Length >= 4)
                {
                    var next = (byte[])body.Clone();
                    hits += RewritePlaceMatricesInSpriteBody(
                        next, 4, next.Length, characterId, scaleX, scaleY, translateX, translateY);
                    WriteTag(output, code, next);
                    return;
                }
                if (code is 26 or 70
                    && TryRewritePlaceMatrix(
                        code, body, characterId, scaleX, scaleY, translateX, translateY, out var rewritten)
                    && rewritten != null)
                {
                    hits++;
                    WriteTag(output, code, rewritten);
                    return;
                }
                WriteTag(output, code, body ?? Array.Empty<byte>());
            });
            _ = hits;
            var bytes = output.ToArray();
            var length = bytes.Length;
            bytes[4] = (byte)length;
            bytes[5] = (byte)(length >> 8);
            bytes[6] = (byte)(length >> 16);
            bytes[7] = (byte)(length >> 24);
            return bytes;
        }

        private static int RewritePlaceMatricesInSpriteBody(
            byte[] body, int start, int end, int characterId,
            double scaleX, double scaleY, int translateX, int translateY)
        {
            var n = 0;
            var pos = start;
            while (pos + 2 <= end)
            {
                var codeLen = body[pos] | (body[pos + 1] << 8);
                var code = codeLen >> 6;
                var len = codeLen & 0x3F;
                var head = 2;
                if (len == 0x3F)
                {
                    if (pos + 6 > end) break;
                    len = body[pos + 2] | (body[pos + 3] << 8) | (body[pos + 4] << 16) | (body[pos + 5] << 24);
                    head = 6;
                }
                if (code == 0) break;
                if (len < 0 || pos + head + len > end) break;
                if (code is 26 or 70)
                {
                    var tagBody = new byte[len];
                    Buffer.BlockCopy(body, pos + head, tagBody, 0, len);
                    if (TryRewritePlaceMatrix(
                            code, tagBody, characterId, scaleX, scaleY, translateX, translateY, out var rewritten)
                        && rewritten != null && rewritten.Length == len)
                    {
                        Buffer.BlockCopy(rewritten, 0, body, pos + head, len);
                        n++;
                    }
                }
                pos += head + len;
            }
            return n;
        }

        private static bool TryRewritePlaceMatrix(
            int code, byte[]? body, int characterId,
            double scaleX, double scaleY, int translateX, int translateY, out byte[]? rewritten)
        {
            rewritten = null;
            if (body == null || body.Length < 3 || code is not (26 or 70))
                return false;
            var flags = body[0];
            if ((flags & 0x02) == 0 || (flags & 0x04) == 0) // need character + matrix
                return false;
            var q = code == 70 ? 2 : 1;
            if (q + 2 > body.Length) return false;
            q += 2; // depth
            if (code == 70)
            {
                var flags2 = body[1];
                var hasClassName = (flags2 & 0x02) != 0
                                   || ((flags2 & 0x01) != 0 && (flags & 0x02) != 0);
                if (hasClassName)
                {
                    while (q < body.Length && body[q] != 0) q++;
                    q++;
                }
            }
            if (q + 2 > body.Length) return false;
            var cid = body[q] | (body[q + 1] << 8);
            if (cid != characterId) return false;
            q += 2;
            // Replace MATRIX through end-of-matrix; keep trailing colorTransform/name/clipActions.
            if (!TryReadMatrixLength(body, q, out var matrixLen) || matrixLen < 1)
                return false;
            var newMatrix = BuildMatrix(scaleX, scaleY, translateX, translateY);
            if (newMatrix.Length != matrixLen)
            {
                // Keep donor MATRIX bit layout so DefineSprite nested tag lengths stay valid.
                return false;
            }
            var next = (byte[])body.Clone();
            Buffer.BlockCopy(newMatrix, 0, next, q, newMatrix.Length);
            rewritten = next;
            return true;
        }

        private static bool TryReadMatrixLength(byte[] body, int start, out int length)
        {
            length = 0;
            try
            {
                var br = new BitReader(body, start);
                var hasScale = br.ReadUB(1) != 0;
                if (hasScale)
                {
                    var nScale = (int)br.ReadUB(5);
                    br.ReadUB(nScale);
                    br.ReadUB(nScale);
                }
                var hasRotate = br.ReadUB(1) != 0;
                if (hasRotate)
                {
                    var nRot = (int)br.ReadUB(5);
                    br.ReadUB(nRot);
                    br.ReadUB(nRot);
                }
                var nTrans = (int)br.ReadUB(5);
                br.ReadSB(nTrans);
                br.ReadSB(nTrans);
                length = br.BytesConsumed;
                return length > 0;
            }
            catch
            {
                return false;
            }
        }

        private static byte[] BuildMatrix(double scaleX, double scaleY, int translateX, int translateY)
        {
            // Match Buu donor PlaceObject MATRIX layout (nScaleBits=17, nTranslateBits=10)
            // so in-sprite rewrites keep the same tag body length.
            var sx = (int)Math.Round(scaleX * 65536.0);
            var sy = (int)Math.Round(scaleY * 65536.0);
            const int nScale = 17;
            const int nTrans = 10;
            var bw = new BitWriter();
            bw.WriteUB(1, 1); // hasScale
            bw.WriteUB(5, nScale);
            bw.WriteFB(nScale, sx);
            bw.WriteFB(nScale, sy);
            bw.WriteUB(1, 0); // hasRotate
            bw.WriteUB(5, nTrans);
            bw.WriteSB(nTrans, translateX);
            bw.WriteSB(nTrans, translateY);
            return bw.ToArray();
        }

        private sealed class BitReader
        {
            private readonly byte[] _data;
            private readonly int _start;
            private int _bitPos;

            public BitReader(byte[] data, int startByte)
            {
                _data = data;
                _start = startByte;
                _bitPos = startByte * 8;
            }

            public int BytesConsumed => (_bitPos + 7) / 8 - _start;

            public uint ReadUB(int n)
            {
                uint v = 0;
                for (var i = 0; i < n; i++)
                {
                    var byteIndex = _bitPos / 8;
                    var bitIndex = 7 - (_bitPos % 8);
                    var bit = (_data[byteIndex] >> bitIndex) & 1;
                    v = (v << 1) | (uint)bit;
                    _bitPos++;
                }
                return v;
            }

            public int ReadSB(int n)
            {
                if (n <= 0) return 0;
                var u = ReadUB(n);
                var sign = 1 << (n - 1);
                if ((u & sign) != 0)
                    return (int)u - (1 << n);
                return (int)u;
            }
        }

        private sealed class BitWriter
        {
            private readonly List<byte> _bytes = new();
            private int _bitPos;

            public void WriteUB(int n, int value)
            {
                for (var i = n - 1; i >= 0; i--)
                {
                    var bit = (value >> i) & 1;
                    var byteIndex = _bitPos / 8;
                    var bitIndex = 7 - (_bitPos % 8);
                    while (_bytes.Count <= byteIndex) _bytes.Add(0);
                    if (bit != 0) _bytes[byteIndex] |= (byte)(1 << bitIndex);
                    _bitPos++;
                }
            }

            public void WriteSB(int n, int value)
            {
                var mask = (1 << n) - 1;
                WriteUB(n, value & mask);
            }

            public void WriteFB(int n, int value16616)
            {
                var mask = (1 << n) - 1;
                WriteUB(n, value16616 & mask);
            }

            public byte[] ToArray()
            {
                // Align to byte
                if (_bitPos % 8 != 0)
                    _bitPos += 8 - (_bitPos % 8);
                while (_bytes.Count < _bitPos / 8) _bytes.Add(0);
                return _bytes.ToArray();
            }
        }

        private static void WriteTag(Stream output, int code, byte[] body)
        {
            var len = body?.Length ?? 0;
            if (len < 63)
            {
                var codeLen = (code << 6) | len;
                output.WriteByte((byte)codeLen);
                output.WriteByte((byte)(codeLen >> 8));
            }
            else
            {
                var codeLen = (code << 6) | 0x3F;
                output.WriteByte((byte)codeLen);
                output.WriteByte((byte)(codeLen >> 8));
                output.WriteByte((byte)len);
                output.WriteByte((byte)(len >> 8));
                output.WriteByte((byte)(len >> 16));
                output.WriteByte((byte)(len >> 24));
            }
            if (len > 0)
                output.Write(body!, 0, len);
        }
    }
}
