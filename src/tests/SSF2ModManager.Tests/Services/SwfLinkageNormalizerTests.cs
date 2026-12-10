using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class SwfLinkageNormalizerTests
    {
        [Fact]
        public void NormalizeCharacterSwf_RenamesStockHeadAndMismatchedHud()
        {
            var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-linknorm-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var swfPath = Path.Combine(dir, "Sukapon.swf");
                File.WriteAllBytes(swfPath, BuildSyntheticSwf(
                    new[] { (ushort)1, (ushort)2, (ushort)3 },
                    new[] { "sukapon_ssf2", "kirby_head", "sukapon_hud" }));

                var changed = SwfLinkageNormalizer.NormalizeCharacterSwf(swfPath, "sukapon_ssf2", out var rewrites);
                Assert.True(changed);
                Assert.Contains("kirby_head->sukapon_ssf2_head", rewrites);
                Assert.Contains("sukapon_hud->sukapon_ssf2_hud", rewrites);

                var unpacked = SwfPackage.ToSwf(File.ReadAllBytes(swfPath));
                var text = Encoding.UTF8.GetString(unpacked);
                Assert.Contains("sukapon_ssf2_head", text);
                Assert.Contains("sukapon_ssf2_hud", text);
                Assert.DoesNotContain("kirby_head", text);
                Assert.DoesNotContain("sukapon_hud\0", text);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public void NormalizeCharacterSwf_LeavesCleanSwfUntouched()
        {
            var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-linknorm-clean-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var swfPath = Path.Combine(dir, "Gohan.swf");
                File.WriteAllBytes(swfPath, BuildSyntheticSwf(
                    new[] { (ushort)1, (ushort)2, (ushort)3 },
                    new[] { "gohan", "gohan_head", "gohan_hud" }));

                var changed = SwfLinkageNormalizer.NormalizeCharacterSwf(swfPath, "gohan", out var rewrites);
                Assert.False(changed);
                Assert.Empty(rewrites);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public async System.Threading.Tasks.Task InstallArchive_FromEnv_NormalizesNameAndLinkages()
        {
            var archive = Environment.GetEnvironmentVariable("SSF2MM_TEST_ARCHIVE");
            var shell = Environment.GetEnvironmentVariable("SSF2MM_TEST_SHELL");
            if (string.IsNullOrWhiteSpace(archive) || string.IsNullOrWhiteSpace(shell) || !File.Exists(archive) || !Directory.Exists(shell))
                return;

            var receipt = OneClickReceive.ClassifyArchive(archive);
            OneClickReceive.FillDefaultDisplayNames(receipt, "SSF2 Mods [v0.9b]: Sukapon Port 9B Release!");
            var chosen = new List<OneClickItem>();
            foreach (var it in receipt.Items)
            {
                it.Selected = true;
                chosen.Add(it);
            }
            var installed = await OneClickReceive.InstallAsync(
                shell,
                receipt,
                chosen,
                gameBananaModId: 754358,
                modName: "SSF2 Mods [v0.9b]: Sukapon Port 9B Release!",
                downloadUrl: "https://gamebanana.com/mods/754358");
            Assert.NotEmpty(installed);
        }

        private static byte[] BuildSyntheticSwf(ushort[] ids, string[] names)
        {
            using var sym = new MemoryStream();
            sym.WriteByte((byte)ids.Length);
            sym.WriteByte(0);
            for (var i = 0; i < ids.Length; i++)
            {
                sym.WriteByte((byte)(ids[i] & 0xFF));
                sym.WriteByte((byte)(ids[i] >> 8));
                var nb = Encoding.UTF8.GetBytes(names[i]);
                sym.Write(nb, 0, nb.Length);
                sym.WriteByte(0);
            }
            var symPayload = sym.ToArray();

            using var abc = new MemoryStream();
            abc.Write(new byte[] { 1, 0, 0, 0 }, 0, 4); // DoABC flags
            abc.WriteByte((byte)'f'); abc.WriteByte((byte)'r'); abc.WriteByte(0); // name
            abc.Write(new byte[] { 16, 0, 46, 0 }, 0, 4); // minor=16, major=46
            abc.WriteByte(0); // int_count = 0
            abc.WriteByte(0); // uint_count = 0
            abc.WriteByte(0); // double_count = 0
            abc.WriteByte((byte)(names.Length + 1)); // string_count
            foreach (var n in names)
            {
                var nb = Encoding.UTF8.GetBytes(n);
                abc.WriteByte((byte)nb.Length);
                abc.Write(nb, 0, nb.Length);
            }
            abc.Write(new byte[] { 0, 0, 0 }, 0, 3); // trailing stub bytes
            var abcPayload = abc.ToArray();

            using var swf = new MemoryStream();
            swf.Write(new byte[] { (byte)'F', (byte)'W', (byte)'S', 14, 0, 0, 0, 0 }, 0, 8);
            swf.WriteByte(0); // 1-byte minimal RECT (nbits=0 -> 5 bits -> 1 byte)
            swf.Write(new byte[] { 0, 30, 1, 0 }, 0, 4); // fps=30, count=1
            WriteTag(swf, 76, symPayload);
            WriteTag(swf, 82, abcPayload);
            WriteTag(swf, 0, Array.Empty<byte>());
            var raw = swf.ToArray();
            var len = raw.Length;
            raw[4] = (byte)(len & 0xFF);
            raw[5] = (byte)((len >> 8) & 0xFF);
            raw[6] = (byte)((len >> 16) & 0xFF);
            raw[7] = (byte)((len >> 24) & 0xFF);
            return raw;
        }

        private static void WriteTag(Stream s, int type, byte[] payload)
        {
            if (payload.Length < 0x3F)
            {
                var c = (type << 6) | payload.Length;
                s.WriteByte((byte)(c & 0xFF));
                s.WriteByte((byte)(c >> 8));
            }
            else
            {
                var c = (type << 6) | 0x3F;
                s.WriteByte((byte)(c & 0xFF));
                s.WriteByte((byte)(c >> 8));
                var l = payload.Length;
                s.WriteByte((byte)(l & 0xFF));
                s.WriteByte((byte)((l >> 8) & 0xFF));
                s.WriteByte((byte)((l >> 16) & 0xFF));
                s.WriteByte((byte)((l >> 24) & 0xFF));
            }
            if (payload.Length > 0) s.Write(payload, 0, payload.Length);
        }
    }
}
