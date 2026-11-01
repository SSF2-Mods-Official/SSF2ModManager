using System.IO;
using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class SwfBitmapSmoothingTests
    {
        [Fact]
        public void Disable_TurnsClippedBitmapFillIntoNonSmoothed()
        {
            var matrix = new byte[] { 0x00 }; // identity matrix (no scale/rotate, 0 translate bits)
            // shapeId=1, empty rect (nbits=0 → 1 byte), fillCount=1, type=0x41, bitmapId=2, matrix
            var shape = new byte[2 + 1 + 1 + 1 + 2 + matrix.Length];
            shape[0] = 1;
            shape[2] = 0;
            shape[3] = 1;
            shape[4] = 0x41;
            shape[5] = 2;
            Buffer.BlockCopy(matrix, 0, shape, 7, matrix.Length);
            var swf = Wrap(Tag(2, shape));
            swf[4].Should().Be((byte)swf.Length); // sanity

            var (next, changes) = SwfBitmapSmoothing.Disable(swf);
            changes.Should().Be(1);
            // Find the fill type byte again in the rewritten FWS.
            var bodyStart = FindShapeBody(next);
            next[bodyStart + 4].Should().Be(0x43);
        }

        [Fact]
        public void Disable_IsIdempotent()
        {
            var matrix = new byte[] { 0x00 };
            var shape = new byte[2 + 1 + 1 + 1 + 2 + matrix.Length];
            shape[0] = 1;
            shape[2] = 0;
            shape[3] = 1;
            shape[4] = 0x40;
            shape[5] = 2;
            Buffer.BlockCopy(matrix, 0, shape, 7, matrix.Length);
            var swf = Wrap(Tag(2, shape));
            var (once, first) = SwfBitmapSmoothing.Disable(swf);
            first.Should().Be(1);
            var (_, second) = SwfBitmapSmoothing.Disable(once);
            second.Should().Be(0);
        }

        private static int FindShapeBody(byte[] swf)
        {
            var pos = 8 + RectLen(swf, 8) + 4;
            var codeLen = swf[pos] | (swf[pos + 1] << 8);
            pos += 2;
            var len = codeLen & 0x3F;
            if (len == 0x3F)
                pos += 4;
            return pos; // start of shape body (character id)
        }

        private static int RectLen(byte[] swf, int offset)
        {
            var nbits = swf[offset] >> 3;
            return (5 + nbits * 4 + 7) / 8;
        }

        private static byte[] Tag(int code, byte[] body)
        {
            using var ms = new MemoryStream();
            if (body.Length < 0x3F)
            {
                var codeLen = (code << 6) | body.Length;
                ms.WriteByte((byte)codeLen);
                ms.WriteByte((byte)(codeLen >> 8));
            }
            else
            {
                var codeLen = (code << 6) | 0x3F;
                ms.WriteByte((byte)codeLen);
                ms.WriteByte((byte)(codeLen >> 8));
                ms.Write(BitConverter.GetBytes(body.Length), 0, 4);
            }
            ms.Write(body, 0, body.Length);
            return ms.ToArray();
        }

        private static byte[] Wrap(params byte[][] tags)
        {
            using var ms = new MemoryStream();
            ms.Write(new byte[] { (byte)'F', (byte)'W', (byte)'S', 10, 0, 0, 0, 0 });
            // RECT nbits=1, all zeros. 9 bits → 2 bytes. Then frame rate / count.
            ms.Write(new byte[] { 0x08, 0x00 });
            ms.Write(new byte[] { 0x00, 0x18, 0x01, 0x00 });
            foreach (var tag in tags)
                ms.Write(tag, 0, tag.Length);
            ms.Write(new byte[] { 0, 0 });
            var swf = ms.ToArray();
            var len = swf.Length;
            swf[4] = (byte)len;
            swf[5] = (byte)(len >> 8);
            swf[6] = (byte)(len >> 16);
            swf[7] = (byte)(len >> 24);
            return swf;
        }
    }
}
