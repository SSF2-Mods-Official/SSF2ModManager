using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using FluentAssertions;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class StageAssetSwapTests
    {
        [Fact]
        public void Create_WritesBothPngsAndNoSwf()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-asset-swap-" + Path.GetRandomFileName());
            Directory.CreateDirectory(root);
            try
            {
                var swf = Swf(Red(), Green());
                var folder = StageAssetSwapStore.Create(root, "Battlefield Clone", "battlefield", swf);
                var info = JObject.Parse(File.ReadAllText(Path.Combine(folder, "info.json")));
                info["type"]!.ToString().Should().Be("StageAssetSwap");
                info["sourceStage"]!.ToString().Should().Be("battlefield");
                var assets = JObject.Parse(File.ReadAllText(Path.Combine(folder, "assets.json")));
                var images = (JArray)assets["images"]!;
                images.Should().HaveCount(2);
                images[0]!["characterId"]!.Value<int>().Should().Be(1);
                images[1]!["characterId"]!.Value<int>().Should().Be(2);
                File.Exists(Path.Combine(folder, "assets", "1_bitmap.png")).Should().BeTrue();
                File.Exists(Path.Combine(folder, "assets", "2_bitmap.png")).Should().BeTrue();
                File.Exists(Path.Combine(folder, "stagepreview.png")).Should().BeTrue();
                Directory.GetFiles(folder, "*.swf", SearchOption.AllDirectories).Should().BeEmpty();
            }
            finally
            {
                try { Directory.Delete(root, recursive: true); } catch { }
            }
        }

        [Fact]
        public void Swap_ReplacesTheMatchingPixel()
        {
            var swf = Swf(Red(), Green());
            var blue = new StageImageTag(1, 1, 1, new byte[] { 255, 0, 0, 255 });
            var patched = StageAssetSwap.Swap(swf, new Dictionary<int, StageImageTag> { [1] = blue });
            var first = StageAssetSwap.Find(patched, 1);
            var second = StageAssetSwap.Find(patched, 2);
            first.Should().NotBeNull();
            first!.Bgra.Should().NotBeNull();
            first.Bgra![0].Should().Be(255);
            first.Bgra[1].Should().Be(0);
            first.Bgra[2].Should().Be(0);
            second!.Bgra![1].Should().Be(255);
        }

        [Fact]
        public void RecenterDefineText_ExpandsNarrowDonorBounds()
        {
            // Narrow textBounds like Buu "BUU" (~xmax 50). LITTLE MAC needs ~advance+220 span.
            var swf = SwfWithDefineText(characterId: 9, xMin: 0, xMax: 50, yMin: 0, yMax: 100, matrixTx: 0, matrixTy: 0);
            StageAssetSwap.TryReadDefineTextBounds(swf, 9, out var beforeMin, out var beforeMax, out _, out _, out _)
                .Should().BeTrue();
            (beforeMax - beforeMin).Should().BeLessThan(200);

            const int advance = 1490; // ~10 glyphs * 149
            var next = StageAssetSwap.RecenterDefineText(swf, 9, advance, localCenter: 407);
            StageAssetSwap.TryReadDefineTextBounds(next, 9, out var xMin, out var xMax, out _, out _, out var mtx)
                .Should().BeTrue();
            var tx = (int)System.Math.Round(407 - advance / 2.0);
            xMin.Should().Be(tx - 10);
            xMax.Should().Be(tx + advance + 220);
            (xMax - xMin).Should().BeGreaterThan(advance);
            mtx.Should().Be(tx);
        }

        private static byte[] Red() => new byte[] { 0, 0, 255, 255 };

        private static byte[] Green() => new byte[] { 0, 255, 0, 255 };

        private static byte[] SwfWithDefineText(
            int characterId, int xMin, int xMax, int yMin, int yMax, int matrixTx, int matrixTy)
        {
            using var output = new MemoryStream();
            output.Write(new byte[]
            {
                (byte)'F', (byte)'W', (byte)'S', 10,
                0, 0, 0, 0,
                0,
                0, 0x18,
                1, 0
            });
            using var body = new MemoryStream();
            body.WriteByte((byte)characterId);
            body.WriteByte((byte)(characterId >> 8));
            var rect = BuildRect(xMin, xMax, yMin, yMax);
            body.Write(rect, 0, rect.Length);
            var matrix = BuildTranslateMatrix(matrixTx, matrixTy);
            body.Write(matrix, 0, matrix.Length);
            body.WriteByte(1); // glyphBits
            body.WriteByte(1); // advanceBits
            body.WriteByte(0); // end of records
            WriteTag(output, 11, body.ToArray());
            output.Write(new byte[] { 0, 0 });
            var bytes = output.ToArray();
            var length = bytes.Length;
            bytes[4] = (byte)length;
            bytes[5] = (byte)(length >> 8);
            bytes[6] = (byte)(length >> 16);
            bytes[7] = (byte)(length >> 24);
            return bytes;
        }

        private static byte[] BuildRect(int xMin, int xMax, int yMin, int yMax)
        {
            var nBits = SignedBits(xMin, xMax, yMin, yMax);
            var bw = new TestBitWriter();
            bw.WriteUB(5, nBits);
            bw.WriteSB(nBits, xMin);
            bw.WriteSB(nBits, xMax);
            bw.WriteSB(nBits, yMin);
            bw.WriteSB(nBits, yMax);
            return bw.ToArray();
        }

        private static byte[] BuildTranslateMatrix(int tx, int ty)
        {
            var nTrans = SignedBits(tx, ty);
            var bw = new TestBitWriter();
            bw.WriteUB(1, 0);
            bw.WriteUB(1, 0);
            bw.WriteUB(5, nTrans);
            bw.WriteSB(nTrans, tx);
            bw.WriteSB(nTrans, ty);
            return bw.ToArray();
        }

        private static int SignedBits(params int[] values)
        {
            var max = 1;
            foreach (var v in values)
            {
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
            return System.Math.Min(max, 31);
        }

        private static void WriteTag(Stream output, int code, byte[] body)
        {
            var len = body.Length;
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
            output.Write(body, 0, body.Length);
        }

        private sealed class TestBitWriter
        {
            private readonly System.Collections.Generic.List<byte> _bytes = new();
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
                WriteUB(n, value & ((1 << n) - 1));
            }

            public byte[] ToArray()
            {
                if (_bitPos % 8 != 0)
                    _bitPos += 8 - (_bitPos % 8);
                while (_bytes.Count < _bitPos / 8) _bytes.Add(0);
                return _bytes.ToArray();
            }
        }

        private static byte[] Swf(byte[] first, byte[] second)
        {
            using var output = new MemoryStream();
            output.Write(new byte[]
            {
                (byte)'F', (byte)'W', (byte)'S', 10,
                0, 0, 0, 0,
                0,
                0, 0x18,
                1, 0
            });
            WriteLossless(output, 1, first);
            WriteLossless(output, 2, second);
            output.Write(new byte[] { 0, 0 });
            var bytes = output.ToArray();
            var length = bytes.Length;
            bytes[4] = (byte)length;
            bytes[5] = (byte)(length >> 8);
            bytes[6] = (byte)(length >> 16);
            bytes[7] = (byte)(length >> 24);
            return bytes;
        }

        private static void WriteLossless(Stream output, int id, byte[] bgra)
        {
            var argb = new byte[] { bgra[3], bgra[2], bgra[1], bgra[0] };
            using var raw = new MemoryStream();
            using (var zlib = new ZLibStream(raw, CompressionLevel.Optimal, leaveOpen: true))
                zlib.Write(argb, 0, argb.Length);
            var compressed = raw.ToArray();
            var body = new byte[7 + compressed.Length];
            body[0] = (byte)id;
            body[1] = 0;
            body[2] = 5;
            body[3] = 1;
            body[4] = 0;
            body[5] = 1;
            body[6] = 0;
            compressed.CopyTo(body, 7);
            var len = body.Length;
            if (len < 63)
            {
                var codeLen = (36 << 6) | len;
                output.WriteByte((byte)codeLen);
                output.WriteByte((byte)(codeLen >> 8));
            }
            else
            {
                var codeLen = (36 << 6) | 0x3F;
                output.WriteByte((byte)codeLen);
                output.WriteByte((byte)(codeLen >> 8));
                output.WriteByte((byte)len);
                output.WriteByte((byte)(len >> 8));
                output.WriteByte((byte)(len >> 16));
                output.WriteByte((byte)(len >> 24));
            }
            output.Write(body, 0, body.Length);
        }
    }
}
