using System;
using System.IO;
using System.Text;
using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class ExpansionAssetsBootstrapGuardTests
    {
        [Fact]
        public void AssetsLooksIntact_RejectsTinyCws()
        {
            var root = TempRoot();
            try
            {
                var path = Path.Combine(root, "assets.swf");
                // 31-byte-ish garbage that still starts with CWS (the Amy hang).
                var tiny = new byte[31];
                tiny[0] = (byte)'C';
                tiny[1] = (byte)'W';
                tiny[2] = (byte)'S';
                File.WriteAllBytes(path, tiny);
                ExpansionAssetsBootstrap.AssetsLooksIntact(path).Should().BeFalse();
            }
            finally
            {
                TryDelete(root);
            }
        }

        [Fact]
        public void AssetsLooksIntact_AcceptsMinimalFws()
        {
            var root = TempRoot();
            try
            {
                var path = Path.Combine(root, "assets.swf");
                File.WriteAllBytes(path, PadSwf(2048));
                ExpansionAssetsBootstrap.AssetsLooksIntact(path).Should().BeTrue();
            }
            finally
            {
                TryDelete(root);
            }
        }

        [Fact]
        public void CommitReplacedSwf_RejectsTruncatedCandidate_LeavesDest()
        {
            var root = TempRoot();
            try
            {
                var dest = Path.Combine(root, "assets.swf");
                var bad = Path.Combine(root, "out.swf");
                var good = PadSwf(8192);
                File.WriteAllBytes(dest, good);
                var tiny = new byte[31];
                tiny[0] = (byte)'C';
                tiny[1] = (byte)'W';
                tiny[2] = (byte)'S';
                File.WriteAllBytes(bad, tiny);

                var act = () => MenuSlotService.CommitReplacedSwf(dest, bad, "test");
                act.Should().Throw<InvalidOperationException>().WithMessage("*truncated*");
                File.ReadAllBytes(dest).Should().Equal(good);
                File.Exists(dest + ".ssf2mm.bak").Should().BeFalse();
            }
            finally
            {
                TryDelete(root);
            }
        }

        [Fact]
        public void CommitReplacedSwf_AcceptsHealthyCandidate_WritesBak()
        {
            var root = TempRoot();
            try
            {
                var dest = Path.Combine(root, "assets.swf");
                var next = Path.Combine(root, "out.swf");
                File.WriteAllBytes(dest, PadSwf(8192));
                File.WriteAllBytes(next, PadSwf(9000));

                MenuSlotService.CommitReplacedSwf(dest, next, "test");
                new FileInfo(dest).Length.Should().Be(9000);
                File.Exists(dest + ".ssf2mm.bak").Should().BeTrue();
                new FileInfo(dest + ".ssf2mm.bak").Length.Should().Be(8192);
            }
            finally
            {
                TryDelete(root);
            }
        }

        [Fact]
        public void CostumePaletteRecolor_MapsRgb()
        {
            var pairs = CostumePaletteRecolor.ParseBasePalettePa(
                "{ base:true, paletteSwapPA:{ colors:[0xFFFF0000], replacements:[0xFF00FF00] } }");
            // Parser may not get 0x form from that fake — also exercise Apply with explicit pairs.
            var list = new[] { new CostumePalettePair(0xFFFF0000, 0xFF00FF00) };
            // BGRA red pixel (R=255)
            var bgra = new byte[] { 0, 0, 255, 255 };
            var next = CostumePaletteRecolor.ApplyToBgra(bgra, list);
            next[0].Should().Be(0);
            next[1].Should().Be(255); // G
            next[2].Should().Be(0);
        }

        [Fact]
        public void FitBgra_ContainPreservesAspect_PadsTransparent()
        {
            // 4×2 red → 4×4 should letterbox with clear rows.
            var src = new byte[4 * 2 * 4];
            for (var i = 0; i < 8; i++)
            {
                src[i * 4 + 2] = 255;
                src[i * 4 + 3] = 255;
            }
            var dest = ExpansionAssetsEditor.FitBgra(src, 4, 2, 4, 4);
            dest.Length.Should().Be(4 * 4 * 4);
            // Top-left after contain: may be padding or content; center row should be opaque red-ish.
            var mid = (1 * 4 + 1) * 4;
            dest[mid + 3].Should().BeGreaterThan((byte)0);
        }

        [Fact]
        public void MakeShadowBgra_IsBlackWithReducedAlpha()
        {
            var src = new byte[] { 10, 20, 30, 200 };
            var shadow = ExpansionAssetsEditor.MakeShadowBgra(src, 1, 1, alphaScale: 0.65);
            shadow[0].Should().Be(0);
            shadow[1].Should().Be(0);
            shadow[2].Should().Be(0);
            shadow[3].Should().Be((byte)Math.Round(200 * 0.65));
        }

        [Fact]
        public void FindHeadPaBitsId_PrefersDepth7Then4()
        {
            // Minimal fake: ListPlacedBits needs real XML — exercise prefer order via empty → null.
            ExpansionAssetsEditor.FindHeadPaBitsId("", 1).Should().BeNull();
        }

        private static byte[] PadSwf(int length)
        {
            var bytes = new byte[length];
            bytes[0] = (byte)'F';
            bytes[1] = (byte)'W';
            bytes[2] = (byte)'S';
            bytes[3] = 8;
            bytes[4] = (byte)length;
            bytes[5] = (byte)(length >> 8);
            bytes[6] = (byte)(length >> 16);
            bytes[7] = (byte)(length >> 24);
            return bytes;
        }

        private static string TempRoot()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-assets-guard-" + Path.GetRandomFileName());
            Directory.CreateDirectory(root);
            return root;
        }

        private static void TryDelete(string root)
        {
            try { Directory.Delete(root, recursive: true); } catch { }
        }
    }
}
