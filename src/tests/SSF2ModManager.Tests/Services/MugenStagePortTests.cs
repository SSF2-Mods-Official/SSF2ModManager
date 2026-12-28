using System;
using System.Buffers.Binary;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using FluentAssertions;
using SSF2ModManager.Services;
using SSF2ModManager.Services.StagePorting;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public sealed class MugenStagePortTests
    {
        [Fact]
        public void MugenSffV1_DecodesPcxSpritesAndLinkedEntries()
        {
            var sffBytes = BuildMinimalSffV1(width: 8, height: 4, fillIndex: 2);
            var archive = MugenSffArchive.Load(sffBytes);

            archive.VersionMajor.Should().Be(1);
            archive.SpriteCount.Should().Be(2);

            var sp0 = archive.GetSprite(0, 0);
            sp0.Should().NotBeNull();
            sp0!.Width.Should().Be(8);
            sp0.Height.Should().Be(4);
            sp0.AxisX.Should().Be(4);
            sp0.AxisY.Should().Be(2);

            using var masked = sp0.ToBitmap(mask: true);
            masked.Should().NotBeNull();
            // Pixel (0,0) is index 0 -> transparent when masked
            masked!.GetPixel(0, 0).A.Should().Be(0);
            // Pixel (1,0) is index 2 -> opaque green (0, 200, 0)
            var p1 = masked.GetPixel(1, 0);
            p1.A.Should().Be(255);
            p1.G.Should().Be(200);

            using var unmasked = sp0.ToBitmap(mask: false);
            unmasked!.GetPixel(0, 0).A.Should().Be(255);

            // Linked sprite (0,1) shares pixels with (0,0)
            var sp1 = archive.GetSprite(0, 1);
            sp1.Should().NotBeNull();
            sp1!.Width.Should().Be(8);
            sp1.Height.Should().Be(4);
        }

        [Fact]
        public void MugenSffV2_DecodesRle8AndPng32Sprites()
        {
            var sffBytes = BuildMinimalSffV2WithRle8AndPng32();
            var archive = MugenSffArchive.Load(sffBytes);

            archive.VersionMajor.Should().Be(2);
            archive.SpriteCount.Should().Be(2);

            var rle8 = archive.GetSprite(0, 0);
            rle8.Should().NotBeNull();
            rle8!.Width.Should().Be(4);
            rle8.Height.Should().Be(2);
            using var rleBmp = rle8.ToBitmap(mask: true);
            rleBmp!.GetPixel(0, 0).A.Should().Be(0);
            rleBmp.GetPixel(1, 0).R.Should().Be(255);

            var png32 = archive.GetSprite(1, 0);
            png32.Should().NotBeNull();
            png32!.Width.Should().Be(6);
            png32.Height.Should().Be(4);
            using var pngBmp = png32.ToBitmap(mask: true);
            pngBmp!.GetPixel(2, 2).B.Should().Be(240);
            pngBmp.GetPixel(2, 2).A.Should().Be(255);
        }

        [Fact]
        public void MugenStageParser_DetectsAndParsesStageWithParallaxAnimationAndWalkoffFloor()
        {
            var tempRoot = Path.Combine(Path.GetTempPath(), "ssf2mm-mugen-test-" + Guid.NewGuid().ToString("N")[..8]);
            var workDir = Path.Combine(tempRoot, "work");
            Directory.CreateDirectory(tempRoot);
            try
            {
                var sffPath = Path.Combine(tempRoot, "training.sff");
                File.WriteAllBytes(sffPath, BuildMinimalSffV1(width: 16, height: 8, fillIndex: 2));

                var defPath = Path.Combine(tempRoot, "training.def");
                File.WriteAllText(defPath, @"
[Info]
name = ""Training Room""
displayname = ""MUGEN Training Room""
author = ""TestAuthor""

[Camera]
startx = 0
starty = 0
boundleft = -160
boundright = 160
boundhigh = -40
boundlow = 0

[StageInfo]
zoffset = 200
localcoord = 320, 240

[BGdef]
spr = training.sff
bgclearcolor = 16, 32, 64

[BG Sky]
type = normal
spriteno = 0, 0
start = 0, 0
delta = 0.25, 0.5
tile = 1, 0
velocity = 0.5, 0
mask = 0

[BG AnimatedBanner]
type = anim
actionno = 10
start = 10, 120
delta = 1, 1
layerno = 1
trans = add

[Begin Action 10]
0,0, 0,0, 6
0,1, 2,0, 6, H
");

                var detected = MugenStageParser.DetectStages(tempRoot);
                detected.Should().ContainSingle();
                detected[0].Kind.Should().Be(ExternalStageSourceKind.Mugen);
                detected[0].DisplayName.Should().Be("MUGEN Training Room");
                detected[0].Author.Should().Be("TestAuthor");

                var spec = MugenStageParser.Parse(defPath, workDir);
                spec.SourceKind.Should().Be(ExternalStageSourceKind.Mugen);
                spec.DisplayName.Should().Be("MUGEN Training Room");
                spec.Author.Should().Be("TestAuthor");
                spec.BackdropColorRgb.Should().Be(0x102040u);
                spec.SolidTerrainMask.Should().NotBeNull();
                File.Exists(spec.SolidTerrainMask!.PngPath).Should().BeTrue();
                spec.Spawns.Should().HaveCount(4);
                spec.Respawns.Should().HaveCount(4);
                spec.PreviewImagePath.Should().NotBeNull();
                File.Exists(spec.PreviewImagePath!).Should().BeTrue();

                spec.WorldSprites.Should().HaveCount(2);

                // Sky layer: delta=(0.25, 0.5) => Parallax=(0.75, 0.5), tiled X, autoScroll > 0, BG
                var sky = spec.WorldSprites[0];
                sky.ParallaxX.Should().BeApproximately(0.75, 0.001);
                sky.ParallaxY.Should().BeApproximately(0.5, 0.001);
                sky.TileX.Should().BeTrue();
                sky.AutoScrollX.Should().BeGreaterThan(0);
                sky.Foreground.Should().BeFalse();

                // Animated banner: 2 frames, FG, delta=(1,1) => Parallax=(0,0), additive blend
                var banner = spec.WorldSprites[1];
                banner.FrameCount.Should().Be(2);
                banner.Foreground.Should().BeTrue();
                banner.ParallaxX.Should().BeApproximately(0.0, 0.001);
                banner.BlendMode.Should().Be("add");
                banner.Alpha.Should().BeApproximately(1.0, 0.001);

                spec.MugenCamera.Should().NotBeNull();
                spec.MugenCamera!.BoundLeft.Should().BeLessThan(0);
                spec.MugenCamera.BoundRight.Should().BeGreaterThan(0);

                // Hazards OFF = corner walls (no ledges); Hazards ON (AetherLayout) = open drop-off with 2 ledges
                spec.Ledges.Should().BeEmpty();
                spec.AetherLayout.Should().NotBeNull();
                spec.AetherLayout!.SolidTerrainMask.Should().NotBeNull();
                spec.AetherLayout.Ledges.Should().HaveCount(2);
            }
            finally
            {
                try { Directory.Delete(tempRoot, true); } catch { }
            }
        }

        [Fact]
        public void MugenStageParser_DeduplicatesMultipleDefVariantsSharingSameSff()
        {
            var tempRoot = Path.Combine(Path.GetTempPath(), "ssf2mm-mugen-dedupe-" + Guid.NewGuid().ToString("N")[..8]);
            Directory.CreateDirectory(tempRoot);
            try
            {
                File.WriteAllBytes(Path.Combine(tempRoot, "LegacyBalcony.sff"), BuildMinimalSffV1(8, 8, 2));
                var defBody = "[Info]\ndisplayname = \"Legacy Balcony\"\n[BGdef]\nspr = LegacyBalcony.sff\n[BG Sky]\ntype = normal\nspriteno = 0,0\ndelta = 0.836\n";
                File.WriteAllText(Path.Combine(tempRoot, "LegacyBalcony_1.0.def"), defBody);
                File.WriteAllText(Path.Combine(tempRoot, "LegacyBalcony_1.1NoZoom.def"), defBody);
                File.WriteAllText(Path.Combine(tempRoot, "LegacyBalcony_1.1Zoom.def"), defBody);

                var detected = MugenStageParser.DetectStages(tempRoot);
                detected.Should().ContainSingle();
                Path.GetFileName(detected[0].RootPath).Should().Be("LegacyBalcony_1.1Zoom.def");

                var work = Path.Combine(tempRoot, "work");
                var spec = MugenStageParser.Parse(detected[0].RootPath, work);
                spec.WorldSprites.Should().ContainSingle();
                // Single-value delta = 0.836 -> DeltaX=0.836, DeltaY=1.0 -> Parallax=(0.164, 0.0)
                spec.WorldSprites[0].ParallaxX.Should().BeApproximately(0.164, 0.001);
                spec.WorldSprites[0].ParallaxY.Should().BeApproximately(0.0, 0.001);
            }
            finally
            {
                try { Directory.Delete(tempRoot, true); } catch { }
            }
        }

        [Fact]
        public void ManageModsFilter_FiltersMugenStages()
        {
            var opts = ManageModsFilter.TypeOptionsFor("Stages");
            opts.Should().Contain("MUGEN");

            var rows = new[]
            {
                new ExpansionModEntry { Name = "SSF2 Stage", PortedFrom = "", Enabled = true },
                new ExpansionModEntry { Name = "Crusade Stage", PortedFrom = "Crusade", Enabled = true },
                new ExpansionModEntry { Name = "MUGEN Stage", PortedFrom = "Mugen", Enabled = true }
            };

            var filtered = ManageModsFilter.FilterAndSort(rows, "Stages", "", "MUGEN", "A-Z");
            filtered.Should().ContainSingle(r => r.Name == "MUGEN Stage");
        }

        [Fact]
        public void MugenStageParser_RealStage_WhenEnvVarSet()
        {
            var dir = Environment.GetEnvironmentVariable("SSF2MM_MUGEN_TEST_DIR");
            if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
                return;

            var detected = MugenStageParser.DetectStages(dir);
            detected.Should().NotBeEmpty();

            var outRoot = Path.Combine(dir, "_parsed_out");
            if (Directory.Exists(outRoot))
                Directory.Delete(outRoot, true);

            foreach (var d in detected)
            {
                var work = Path.Combine(outRoot, d.SourceId);
                var spec = MugenStageParser.Parse(d.RootPath, work);
                spec.WorldSprites.Should().NotBeEmpty();
                spec.SolidTerrainMask.Should().NotBeNull();
                spec.PreviewImagePath.Should().NotBeNull();
                File.Exists(spec.PreviewImagePath!).Should().BeTrue();
            }
        }

        // =========================================================================
        // Binary SFF builders for unit tests
        // =========================================================================

        private static byte[] BuildMinimalSffV1(int width, int height, byte fillIndex)
        {
            // Build an 8-bit PCX where pixel (0,0) = 0 and all other pixels = fillIndex
            using var pcxMs = new MemoryStream();
            var pcxHdr = new byte[128];
            pcxHdr[0] = 0x0A;
            pcxHdr[1] = 5;
            pcxHdr[2] = 1; // RLE
            pcxHdr[3] = 8; // 8 bpp
            BinaryPrimitives.WriteUInt16LittleEndian(pcxHdr.AsSpan(8, 2), (ushort)(width - 1));
            BinaryPrimitives.WriteUInt16LittleEndian(pcxHdr.AsSpan(10, 2), (ushort)(height - 1));
            pcxHdr[65] = 1; // 1 plane
            BinaryPrimitives.WriteUInt16LittleEndian(pcxHdr.AsSpan(66, 2), (ushort)width);
            pcxMs.Write(pcxHdr);

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var val = (x == 0 && y == 0) ? (byte)0 : fillIndex;
                    pcxMs.WriteByte(val);
                }
            }

            // Palette marker + 768 RGB bytes
            pcxMs.WriteByte(0x0C);
            var pal = new byte[768];
            // Index 0: magenta, Index 2: green (0,200,0)
            pal[0] = 255; pal[1] = 0; pal[2] = 255;
            pal[2 * 3 + 0] = 0; pal[2 * 3 + 1] = 200; pal[2 * 3 + 2] = 0;
            pcxMs.Write(pal);
            var pcxBytes = pcxMs.ToArray();

            using var sffMs = new MemoryStream();
            var hdr = new byte[512];
            Encoding.ASCII.GetBytes("ElecbyteSpr\0").CopyTo(hdr, 0);
            hdr[15] = 1; // v1
            BinaryPrimitives.WriteUInt32LittleEndian(hdr.AsSpan(16, 4), 1); // groups
            BinaryPrimitives.WriteUInt32LittleEndian(hdr.AsSpan(20, 4), 2); // images
            BinaryPrimitives.WriteUInt32LittleEndian(hdr.AsSpan(24, 4), 512); // first subfile offset
            BinaryPrimitives.WriteUInt32LittleEndian(hdr.AsSpan(28, 4), 32); // subheader size
            sffMs.Write(hdr);

            // Subfile 0: group 0, item 0
            var nextOff = (uint)(512 + 32 + pcxBytes.Length);
            var sub0 = new byte[32];
            BinaryPrimitives.WriteUInt32LittleEndian(sub0.AsSpan(0, 4), nextOff);
            BinaryPrimitives.WriteUInt32LittleEndian(sub0.AsSpan(4, 4), (uint)pcxBytes.Length);
            BinaryPrimitives.WriteInt16LittleEndian(sub0.AsSpan(8, 2), 4);
            BinaryPrimitives.WriteInt16LittleEndian(sub0.AsSpan(10, 2), 2);
            BinaryPrimitives.WriteUInt16LittleEndian(sub0.AsSpan(12, 2), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(sub0.AsSpan(14, 2), 0);
            sffMs.Write(sub0);
            sffMs.Write(pcxBytes);

            // Subfile 1: linked to 0
            var sub1 = new byte[32];
            BinaryPrimitives.WriteUInt32LittleEndian(sub1.AsSpan(0, 4), 0);
            BinaryPrimitives.WriteUInt32LittleEndian(sub1.AsSpan(4, 4), 0);
            BinaryPrimitives.WriteInt16LittleEndian(sub1.AsSpan(8, 2), 4);
            BinaryPrimitives.WriteInt16LittleEndian(sub1.AsSpan(10, 2), 2);
            BinaryPrimitives.WriteUInt16LittleEndian(sub1.AsSpan(12, 2), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(sub1.AsSpan(14, 2), 1);
            BinaryPrimitives.WriteUInt16LittleEndian(sub1.AsSpan(16, 2), 0); // linkedIndex = 0
            sub1[18] = 1;
            sffMs.Write(sub1);

            return sffMs.ToArray();
        }

        private static byte[] BuildMinimalSffV2WithRle8AndPng32()
        {
            // Palette 0: index 0 = transparent/black, index 1 = red (255,0,0)
            var palBytes = new byte[256 * 4];
            palBytes[4] = 255; palBytes[5] = 0; palBytes[6] = 0; palBytes[7] = 255;

            // Sprite 0: 4x2 RLE8 -> pixel 0 is index 0, remaining 7 pixels are index 1
            var rle8Payload = new byte[4 + 3];
            BinaryPrimitives.WriteUInt32LittleEndian(rle8Payload.AsSpan(0, 4), 8);
            rle8Payload[4] = 0x00;         // 1x index 0
            rle8Payload[5] = 0x40 | 7;     // run of 7
            rle8Payload[6] = 0x01;         // index 1

            // Sprite 1: 6x4 PNG32 filled with blue (0,0,240,255)
            byte[] pngRaw;
            using (var bmp = new Bitmap(6, 4, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(bmp))
                    g.Clear(Color.FromArgb(255, 0, 0, 240));
                using var pms = new MemoryStream();
                bmp.Save(pms, ImageFormat.Png);
                pngRaw = pms.ToArray();
            }
            var pngPayload = new byte[4 + pngRaw.Length];
            BinaryPrimitives.WriteUInt32LittleEndian(pngPayload.AsSpan(0, 4), (uint)(6 * 4 * 4));
            Buffer.BlockCopy(pngRaw, 0, pngPayload, 4, pngRaw.Length);

            const uint spriteTableOff = 68;
            const uint numSprites = 2;
            const uint palTableOff = spriteTableOff + numSprites * 28;
            const uint numPalettes = 1;
            const uint ldataOff = palTableOff + numPalettes * 16;

            var palDataOff = 0u;
            var spr0DataOff = (uint)palBytes.Length;
            var spr1DataOff = spr0DataOff + (uint)rle8Payload.Length;
            var ldataLen = spr1DataOff + (uint)pngPayload.Length;

            using var ms = new MemoryStream();
            var hdr = new byte[68];
            Encoding.ASCII.GetBytes("ElecbyteSpr\0").CopyTo(hdr, 0);
            hdr[15] = 2; // SFF v2
            BinaryPrimitives.WriteUInt32LittleEndian(hdr.AsSpan(36, 4), spriteTableOff);
            BinaryPrimitives.WriteUInt32LittleEndian(hdr.AsSpan(40, 4), numSprites);
            BinaryPrimitives.WriteUInt32LittleEndian(hdr.AsSpan(44, 4), palTableOff);
            BinaryPrimitives.WriteUInt32LittleEndian(hdr.AsSpan(48, 4), numPalettes);
            BinaryPrimitives.WriteUInt32LittleEndian(hdr.AsSpan(52, 4), ldataOff);
            BinaryPrimitives.WriteUInt32LittleEndian(hdr.AsSpan(56, 4), ldataLen);
            ms.Write(hdr);

            // Sprite 0 node (28 bytes)
            var s0 = new byte[28];
            BinaryPrimitives.WriteUInt16LittleEndian(s0.AsSpan(0, 2), 0); // group
            BinaryPrimitives.WriteUInt16LittleEndian(s0.AsSpan(2, 2), 0); // item
            BinaryPrimitives.WriteUInt16LittleEndian(s0.AsSpan(4, 2), 4); // w
            BinaryPrimitives.WriteUInt16LittleEndian(s0.AsSpan(6, 2), 2); // h
            s0[14] = 2; // RLE8
            s0[15] = 8; // coldepth
            BinaryPrimitives.WriteUInt32LittleEndian(s0.AsSpan(16, 4), spr0DataOff);
            BinaryPrimitives.WriteUInt32LittleEndian(s0.AsSpan(20, 4), (uint)rle8Payload.Length);
            BinaryPrimitives.WriteUInt16LittleEndian(s0.AsSpan(24, 2), 0); // palIdx
            ms.Write(s0);

            // Sprite 1 node (28 bytes)
            var s1 = new byte[28];
            BinaryPrimitives.WriteUInt16LittleEndian(s1.AsSpan(0, 2), 1); // group
            BinaryPrimitives.WriteUInt16LittleEndian(s1.AsSpan(2, 2), 0); // item
            BinaryPrimitives.WriteUInt16LittleEndian(s1.AsSpan(4, 2), 6); // w
            BinaryPrimitives.WriteUInt16LittleEndian(s1.AsSpan(6, 2), 4); // h
            s1[14] = 12; // PNG32
            s1[15] = 32; // coldepth
            BinaryPrimitives.WriteUInt32LittleEndian(s1.AsSpan(16, 4), spr1DataOff);
            BinaryPrimitives.WriteUInt32LittleEndian(s1.AsSpan(20, 4), (uint)pngPayload.Length);
            ms.Write(s1);

            // Palette 0 node (16 bytes)
            var p0 = new byte[16];
            BinaryPrimitives.WriteUInt16LittleEndian(p0.AsSpan(4, 2), 256);
            BinaryPrimitives.WriteUInt32LittleEndian(p0.AsSpan(8, 4), palDataOff);
            BinaryPrimitives.WriteUInt32LittleEndian(p0.AsSpan(12, 4), (uint)palBytes.Length);
            ms.Write(p0);

            // ldata
            ms.Write(palBytes);
            ms.Write(rle8Payload);
            ms.Write(pngPayload);

            return ms.ToArray();
        }
    }
}
