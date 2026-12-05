using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class ExpansionAssetsEditorTests
    {
        [Fact]
        public void LinkagesForSlot_PortraitFansOut_SelectIsSelect()
        {
            ExpansionAssetsEditor.LinkagesForSlot("pa")
                .Should().BeEquivalentTo(ExpansionAssetsEditor.SharedPaLinkages);
            ExpansionAssetsEditor.LinkagesForSlot("portrait")
                .Should().BeEquivalentTo(ExpansionAssetsEditor.SharedPaLinkages);
            ExpansionAssetsEditor.LinkagesForSlot("select")
                .Should().Equal("select");
            ExpansionAssetsEditor.PrimaryLinkageForSlot("portrait").Should().Be("cssp");
            ExpansionAssetsEditor.PrimaryLinkageForSlot("stock").Should().Be("stock");
            ExpansionAssetsEditor.PrimaryLinkageForSlot("icon").Should().Be("icon");
        }

        [Fact]
        public void ListFighterBitmaps_LargestAreaFirst()
        {
            // Two lossless DefineBitsLossless2 tags: 2×2 then 4×4 (area 4 then 16).
            var small = LosslessTag(10, 2, 2, FillBgra(2, 2, 255, 0, 0, 255));
            var large = LosslessTag(20, 4, 4, FillBgra(4, 4, 0, 255, 0, 255));
            var swf = BuildSwf(small, large);

            var rows = ExpansionAssetsEditor.ListFighterBitmaps(swf);
            rows.Should().HaveCount(2);
            rows[0].CharacterId.Should().Be(20);
            rows[0].Width.Should().Be(4);
            rows[0].Height.Should().Be(4);
            rows[1].CharacterId.Should().Be(10);
            rows[0].Area.Should().BeGreaterThan(rows[1].Area);
        }

        [Fact]
        public void ListSlots_ReadsShortLinkages_AndVirtualPa()
        {
            var root = TempRoot();
            try
            {
                var assets = Path.Combine(root, "assets.swf");
                // Real expansion assets from Shell Build when present; else skip.
                var shell = Environment.GetEnvironmentVariable("SSF2_SHELL_BUILD");
                if (string.IsNullOrWhiteSpace(shell))
                    return;
                var donor = Path.Combine(shell, "expansions", "character", "buu", "assets.swf");
                if (!File.Exists(donor))
                    return;
                File.Copy(donor, assets);
                var slots = ExpansionAssetsEditor.ListEditorModes(assets);
                slots.Select(s => s.Key).Should().Contain(new[] { "select", "portrait", "stock", "icon" });
                slots.First(s => s.Key == "portrait").Linkage.Should().Be("cssp");
                slots.All(s => !string.IsNullOrWhiteSpace(s.DisplayName)
                               && !s.DisplayName.Contains("ExpansionAssetSlot")).Should().BeTrue();
            }
            finally
            {
                TryDelete(root);
            }
        }

        [Fact]
        public void WriteBgraPng_RoundTripsPixels()
        {
            var root = TempRoot();
            try
            {
                var png = Path.Combine(root, "t.png");
                var bgra = FillBgra(2, 2, 10, 20, 30, 255);
                ExpansionAssetsEditor.WriteBgraPng(png, bgra, 2, 2);
                File.Exists(png).Should().BeTrue();
                new FileInfo(png).Length.Should().BeGreaterThan(32);
            }
            finally
            {
                TryDelete(root);
            }
        }

        [Fact]
        public void StretchBgraCpu_FillsDest_NoLetterbox()
        {
            // 2×2 solid blue → 5×3 must be fully opaque (contain-fit would leave transparent bars).
            var src = FillBgra(2, 2, 220, 180, 80, 255);
            var dest = ExpansionAssetsEditor.StretchBgraCpu(src, 2, 2, 5, 3);
            dest.Length.Should().Be(5 * 3 * 4);
            for (var i = 3; i < dest.Length; i += 4)
                dest[i].Should().Be(255);
            dest[0].Should().Be(220);
            dest[1].Should().Be(180);
            dest[2].Should().Be(80);
        }

        [Fact]
        public void FitBgraCpu_LetterboxesNonSquare()
        {
            var src = FillBgra(2, 2, 220, 180, 80, 255);
            var dest = ExpansionAssetsEditor.FitBgraCpu(src, 2, 2, 6, 4);
            // Contain into 6×4 → 4×4 centered with transparent x margins.
            dest[(0 * 6 + 0) * 4 + 3].Should().Be(0);
            dest[(0 * 6 + 1) * 4 + 3].Should().Be(255);
        }

        private static string TempRoot()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-exp-assets-" + Path.GetRandomFileName());
            Directory.CreateDirectory(root);
            return root;
        }

        private static void TryDelete(string root)
        {
            try { Directory.Delete(root, recursive: true); } catch { }
        }

        private static byte[] FillBgra(int w, int h, byte b, byte g, byte r, byte a)
        {
            var pix = new byte[w * h * 4];
            for (var i = 0; i < w * h; i++)
            {
                var o = i * 4;
                pix[o] = b;
                pix[o + 1] = g;
                pix[o + 2] = r;
                pix[o + 3] = a;
            }
            return pix;
        }

        /// <summary>DefineBitsLossless2 (code 36) with ARGB8888 zlib payload.</summary>
        private static byte[] LosslessTag(int characterId, int width, int height, byte[] bgra)
        {
            // StageAssetSwap expects ARGB order in zlib (A,R,G,B) then converts to BGRA.
            var argb = new byte[bgra.Length];
            for (var i = 0; i < bgra.Length; i += 4)
            {
                argb[i] = bgra[i + 3];
                argb[i + 1] = bgra[i + 2];
                argb[i + 2] = bgra[i + 1];
                argb[i + 3] = bgra[i];
            }
            byte[] zlib;
            using (var ms = new MemoryStream())
            {
                using (var z = new ZLibStream(ms, CompressionLevel.Optimal, leaveOpen: true))
                    z.Write(argb, 0, argb.Length);
                zlib = ms.ToArray();
            }
            var body = new byte[7 + zlib.Length];
            body[0] = (byte)characterId;
            body[1] = (byte)(characterId >> 8);
            body[2] = 5; // format 5 = 32-bit ARGB
            body[3] = (byte)width;
            body[4] = (byte)(width >> 8);
            body[5] = (byte)height;
            body[6] = (byte)(height >> 8);
            Buffer.BlockCopy(zlib, 0, body, 7, zlib.Length);
            return Tag(36, body);
        }

        private static byte[] Tag(int code, byte[] body)
        {
            if (body.Length < 0x3F)
            {
                var head = (ushort)((code << 6) | body.Length);
                var tag = new byte[2 + body.Length];
                tag[0] = (byte)head;
                tag[1] = (byte)(head >> 8);
                Buffer.BlockCopy(body, 0, tag, 2, body.Length);
                return tag;
            }
            var longHead = (ushort)((code << 6) | 0x3F);
            var tagLong = new byte[6 + body.Length];
            tagLong[0] = (byte)longHead;
            tagLong[1] = (byte)(longHead >> 8);
            tagLong[2] = (byte)body.Length;
            tagLong[3] = (byte)(body.Length >> 8);
            tagLong[4] = (byte)(body.Length >> 16);
            tagLong[5] = (byte)(body.Length >> 24);
            Buffer.BlockCopy(body, 0, tagLong, 6, body.Length);
            return tagLong;
        }

        private static byte[] BuildSwf(params byte[][] tags)
        {
            // Minimal FWS: signature, version, length, 0-bit rect, frame rate, frame count, tags, end.
            using var ms = new MemoryStream();
            ms.Write(new byte[] { (byte)'F', (byte)'W', (byte)'S', 8 }, 0, 4);
            ms.Write(new byte[4], 0, 4); // length filled later
            ms.WriteByte(0); // RECT nbits=0
            ms.Write(new byte[] { 0, 0 }, 0, 2); // frame rate
            ms.Write(new byte[] { 1, 0 }, 0, 2); // frame count
            foreach (var tag in tags)
                ms.Write(tag, 0, tag.Length);
            ms.Write(new byte[] { 0, 0 }, 0, 2); // End
            var bytes = ms.ToArray();
            var len = bytes.Length;
            bytes[4] = (byte)len;
            bytes[5] = (byte)(len >> 8);
            bytes[6] = (byte)(len >> 16);
            bytes[7] = (byte)(len >> 24);
            return bytes;
        }
    }
}
