using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services;
using SSF2ModManager.Services.StagePorting;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class CrusadeStagePortTests
    {
        [Fact]
        public void CrusadeBinUnpacker_UnpacksModernAndLegacyXorPack()
        {
            var payload = Encoding.UTF8.GetBytes("stg_msk_x = 100;\n");
            var pack = BuildMinimalPack("scr_init.txt", payload);

            var modernXor = XorBytes(pack, CrusadeBinUnpacker.ModernXorKey);
            var unpackedModern = CrusadeBinUnpacker.Unpack(modernXor);
            unpackedModern.Should().ContainKey("scr_init.txt");
            unpackedModern["scr_init.txt"].Should().Equal(payload);

            var legacyXor = XorBytes(pack, CrusadeBinUnpacker.LegacyXorKey);
            var unpackedLegacy = CrusadeBinUnpacker.Unpack(legacyXor);
            unpackedLegacy.Should().ContainKey("scr_init.txt");
            unpackedLegacy["scr_init.txt"].Should().Equal(payload);
        }

        [Fact]
        public void ProtocolService_ParsesCmcmmLinks()
        {
            var ok = ProtocolService.TryParse("cmcmm:https://gamebanana.com/mmdl/1802454,Mod,711862", out var req);
            ok.Should().BeTrue();
            req.ArchiveUrl.Should().Be("https://gamebanana.com/mmdl/1802454");
            req.ModType.Should().Be("Mod");
            req.ModId.Should().Be(711862);
        }

        [Fact]
        public void CrusadeStageParser_ParsesGmlMasksSpawnsAndHazardsOff()
        {
            var root = Path.Combine(Path.GetTempPath(), "crusade-port-test-" + Guid.NewGuid().ToString("N"));
            var stageDir = Path.Combine(root, "stage");
            var prevDir = Path.Combine(root, "gfx", "stgprevs");
            var musicDir = Path.Combine(root, "music", "stage", "teststage");
            Directory.CreateDirectory(stageDir);
            Directory.CreateDirectory(prevDir);
            Directory.CreateDirectory(musicDir);

            try
            {
                // Create synthetic masks and art
                var unbinned = Path.Combine(root, "unbinned");
                Directory.CreateDirectory(unbinned);
                WriteSolidPng(Path.Combine(unbinned, "mask_floor.png"), 200, 100, new Rectangle(20, 70, 160, 20));
                WriteSolidPng(Path.Combine(unbinned, "mask_platform.png"), 200, 100, new Rectangle(30, 40, 40, 6), new Rectangle(130, 40, 40, 6));
                WriteSolidPng(Path.Combine(unbinned, "mg.png"), 200, 100, new Rectangle(20, 40, 160, 50));
                WriteSolidPng(Path.Combine(unbinned, "bg.png"), 320, 180, new Rectangle(0, 0, 320, 180));
                WriteSolidPng(Path.Combine(prevDir, "teststage.png"), 160, 90, new Rectangle(0, 0, 160, 90));
                File.WriteAllBytes(Path.Combine(musicDir, "Castle Theme__44100_88200.ogg"), new byte[] { 1, 2, 3 });

                var scrInit = @"
stg_msk_x = 100;
stg_msk_y = 100;
scale = 1.0;
camera_boundary_l = 0;
camera_boundary_r = 640;
camera_boundary_u = 0;
camera_boundary_d = 360;
stg_x = camera_boundary_r * 0.5;
stg_y = camera_boundary_d;
death_l = -100;
death_r = 740;
death_u = -120;
death_d = 500;
player_spawn_x[0] = stg_x + (60 - stg_msk_x) * scale;
player_spawn_y[0] = stg_y + (50 - stg_msk_y) * scale;
player_spawn_x[1] = stg_x + (140 - stg_msk_x) * scale;
player_spawn_y[1] = stg_y + (50 - stg_msk_y) * scale;
respawn_x = stg_x;
respawn_y = stg_y - 80;
global.msk_stg[0] = stage_msk_add2(""stage/teststage/mask_floor.png"", 1, 1, 0, stg_msk_x, stg_msk_y);
global.msk_stg[3] = stage_msk_add2(""stage/teststage/mask_platform.png"", 1, 1, 0, stg_msk_x, stg_msk_y);
global.msk_stg[4] = stage_spr_add(""stage/teststage/mg.png"", 1, stg_msk_x, stg_msk_y);
background_index[0] = stage_bg_add(""stage/teststage/bg.png"");
o = instance_create(stg_x, stg_y, obj_floor); o.sprite_index = global.msk_stg[0]; o.image_xscale = scale; o.image_yscale = scale;
o = instance_create(stg_x, stg_y, obj_platform); o.sprite_index = global.msk_stg[3]; o.image_xscale = scale; o.image_yscale = scale;
instance_create(stg_x + (20 - stg_msk_x) * scale, stg_y + (70 - stg_msk_y) * scale, obj_edge_left);
instance_create(stg_x + (180 - stg_msk_x) * scale, stg_y + (70 - stg_msk_y) * scale, obj_edge_right);
o = instance_create(stg_x, stg_y, obj_stage_extra); o.sprite_index = global.msk_stg[4]; o.depth = 6; o.image_xscale = scale; o.image_yscale = scale;
if (global.gs_hazard) {
   o = instance_create(stg_x, stg_y, obj_stage_extra); o.sprite_index = global.msk_stg[4]; o.depth = -20;
}
";
                File.WriteAllText(Path.Combine(unbinned, "scr_init.txt"), scrInit);
                File.WriteAllText(Path.Combine(unbinned, "scr_draw.txt"), "stage_bg_projection(0.1, 1280, 720); draw_background(background_index[0], 0, 0);");

                // Pack into .bin and verify OneClickReceive.ClassifyDirectory + CrusadeStageParser.Parse
                var packEntries = new Dictionary<string, byte[]>();
                foreach (var f in Directory.GetFiles(unbinned))
                    packEntries[Path.GetFileName(f)] = File.ReadAllBytes(f);
                var binBytes = XorBytes(BuildMultiPack(packEntries), CrusadeBinUnpacker.ModernXorKey);
                var binPath = Path.Combine(stageDir, "teststage.bin");
                File.WriteAllBytes(binPath, binBytes);

                var receipt = OneClickReceive.ClassifyDirectory(root);
                receipt.Items.Should().ContainSingle(i => i.Kind == OneClickKind.Stage && i.ExternalStageKind == ExternalStageSourceKind.Crusade);

                var work = Path.Combine(root, "work");
                var spec = CrusadeStageParser.Parse(binPath, work, "Test Castle");
                spec.DisplayName.Should().Be("Test Castle");
                spec.SolidTerrainMask.Should().NotBeNull();
                spec.SoftPlatformMasks.Should().HaveCount(2);
                spec.Ledges.Should().HaveCount(2);
                spec.Spawns.Should().HaveCount(2);
                spec.CameraLayers.Should().ContainSingle();
                spec.CameraLayers[0].XPanMultiplier.Should().BeApproximately(0.1, 0.001);
                // Only 1 world sprite because the Hazards ON branch was skipped!
                spec.WorldSprites.Should().ContainSingle();
                spec.MusicTracks.Should().ContainSingle();
                spec.MusicTracks[0].Title.Should().Be("Castle Theme");
                spec.MusicTracks[0].LoopStartMs.Should().Be(1000);
                spec.PreviewImagePath.Should().EndWith("teststage.png");
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }

        [Fact]
        public async Task ExternalStageCompiler_CompilesValidSsf2StageSwf_WhenToolchainPresent()
        {
            var n2f = AppPaths.Next2FlashRoot;
            var shellRoot = ResolveLocalShell();
            if (string.IsNullOrWhiteSpace(n2f) || !Directory.Exists(n2f) || string.IsNullOrWhiteSpace(shellRoot))
                return;

            var root = Path.Combine(Path.GetTempPath(), "crusade-compile-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                var floorPng = Path.Combine(root, "floor.png");
                var bgPng = Path.Combine(root, "bg.png");
                WriteSolidPng(floorPng, 240, 24, new Rectangle(0, 0, 240, 24));
                WriteSolidPng(bgPng, 640, 360, new Rectangle(0, 0, 640, 360));

                var spec = new PortedStageSpec
                {
                    SourceId = "test_crusade_stage",
                    DisplayName = "Test Crusade Stage",
                    SourceKind = ExternalStageSourceKind.Crusade,
                    CameraBounds = new RectD(-320, -180, 640, 360),
                    DeathBounds = new RectD(-540, -400, 1080, 800),
                    SolidTerrainMask = new PortedMaskImage { PngPath = floorPng, X = -180, Y = 40, ScaleX = 1.5, ScaleY = 1.5 }
                };
                spec.Spawns.Add(new PortedSpawnPoint(-80, 20, false));
                spec.Spawns.Add(new PortedSpawnPoint(80, 20, true));
                spec.Respawns.Add(new PortedSpawnPoint(0, -80));
                spec.Ledges.Add(new PortedLedge(-180, 40, false));
                spec.Ledges.Add(new PortedLedge(180, 40, true));
                spec.CameraLayers.Add(new PortedCameraLayer
                {
                    PngPath = bgPng,
                    FrameCount = 1,
                    FrameWidth = 640,
                    FrameHeight = 360,
                    Width = 640,
                    Height = 360,
                    XPanMultiplier = 0.05,
                    YPanMultiplier = 0.02
                });

                var outSwf = Path.Combine(root, "test_crusade_stage.swf");
                await ExternalStageCompiler.CompileAsync(shellRoot!, spec, "test_crusade_stage", Array.Empty<string>(), outSwf);

                File.Exists(outSwf).Should().BeTrue();
                var swfBytes = SwfPackage.ToSwf(File.ReadAllBytes(outSwf));
                SwfPackage.IsStage(swfBytes).Should().BeTrue();
                var (linkage, _) = ShellStageCloneService.ReadStageImportIdentity(swfBytes);
                linkage.Should().Be("test_crusade_stage");
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }

        [Fact]
        public async Task OneClickReceive_InstallsCrusadeBinArchive_EndToEnd_WhenToolchainPresent()
        {
            var n2f = AppPaths.Next2FlashRoot;
            var realShell = ResolveLocalShell();
            if (string.IsNullOrWhiteSpace(n2f) || !Directory.Exists(n2f) || string.IsNullOrWhiteSpace(realShell))
                return;

            var root = Path.Combine(Path.GetTempPath(), "crusade-e2e-" + Guid.NewGuid().ToString("N"));
            var fakeShell = Path.Combine(root, "shell");
            var fakeDataStage = Path.Combine(fakeShell, "data", "stage");
            var fakeExpStages = Path.Combine(fakeShell, "expansions", "stages");
            Directory.CreateDirectory(fakeDataStage);
            Directory.CreateDirectory(fakeExpStages);
            OneClickReceipt? receipt = null;
            try
            {
                var donorSwf = Directory.GetFiles(Path.Combine(realShell, "data", "stage"), "*.swf").FirstOrDefault();
                if (donorSwf != null)
                    File.Copy(donorSwf, Path.Combine(fakeDataStage, Path.GetFileName(donorSwf)));

                var scratch = Path.Combine(root, "packsrc");
                Directory.CreateDirectory(scratch);
                var bgPng = Path.Combine(scratch, "bg.png");
                var floorPng = Path.Combine(scratch, "floor.png");
                var platPng = Path.Combine(scratch, "plat.png");
                var prevPng = Path.Combine(scratch, "prev_gate_a.png");
                WriteSolidPng(bgPng, 640, 360, new Rectangle(0, 0, 640, 360));
                WriteSolidPng(floorPng, 240, 24, new Rectangle(0, 0, 240, 24));
                WriteSolidPng(platPng, 100, 10, new Rectangle(0, 0, 100, 10));
                WriteSolidPng(prevPng, 128, 72, new Rectangle(0, 0, 128, 72));

                var scrInit = @"
stg_msk_x = 0;
stg_msk_y = 40;
stg_msk_w = 240;
stg_msk_h = 24;
stg_msk_spr = 'floor.png';
stg_plat_n = 1;
stg_plat_x[0] = -50;
stg_plat_y[0] = -30;
stg_plat_spr[0] = 'plat.png';
stg_bg_n = 1;
stg_bg_spr[0] = 'bg.png';
stg_bg_x[0] = -320;
stg_bg_y[0] = -180;
stg_bg_parx[0] = 0.05;
stg_bg_pary[0] = 0.02;
";
                var binBytes = XorBytes(BuildMultiPack(new Dictionary<string, byte[]>
                {
                    ["scr_init.txt"] = Encoding.UTF8.GetBytes(scrInit),
                    ["bg.png"] = File.ReadAllBytes(bgPng),
                    ["floor.png"] = File.ReadAllBytes(floorPng),
                    ["plat.png"] = File.ReadAllBytes(platPng)
                }), CrusadeBinUnpacker.ModernXorKey);

                var zipPath = Path.Combine(root, "gate_a_crusade.zip");
                using (var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create))
                {
                    var binEntry = zip.CreateEntry("stage/gate_a.bin");
                    using (var es = binEntry.Open())
                        es.Write(binBytes, 0, binBytes.Length);

                    var prevEntry = zip.CreateEntry("gfx/stgprevs/prev_gate_a.png");
                    using (var es = prevEntry.Open())
                    {
                        var pb = File.ReadAllBytes(prevPng);
                        es.Write(pb, 0, pb.Length);
                    }
                }

                receipt = OneClickReceive.ClassifyArchive(zipPath);
                receipt.Items.Should().ContainSingle();
                receipt.Items[0].Kind.Should().Be(OneClickKind.Stage);
                receipt.Items[0].ExternalStageKind.Should().Be(ExternalStageSourceKind.Crusade);

                var res = await OneClickReceive.InstallAsync(fakeShell, receipt, receipt.Items);
                res.Should().ContainSingle(x => x.Kind == OneClickKind.Stage);

                var installedFolders = Directory.GetDirectories(fakeExpStages);
                installedFolders.Should().ContainSingle();
                var stageDir = installedFolders[0];
                var folderName = Path.GetFileName(stageDir);
                var installedSwf = Path.Combine(stageDir, folderName + ".swf");
                File.Exists(installedSwf).Should().BeTrue();
                File.Exists(Path.Combine(stageDir, "stagepreview.png")).Should().BeTrue();
                var infoPath = Path.Combine(stageDir, "info.json");
                File.Exists(infoPath).Should().BeTrue();

                var info = JObject.Parse(File.ReadAllText(infoPath));
                info["portedFrom"]?.ToString().Should().Be("Crusade");
                info["enabled"]?.Value<bool>().Should().BeTrue();
                SwfPackage.IsStage(SwfPackage.ToSwf(File.ReadAllBytes(installedSwf))).Should().BeTrue();
            }
            finally
            {
                receipt?.Cleanup();
                try { Directory.Delete(root, true); } catch { }
            }
        }

        [Fact]
        public void CrusadeStageParser_HandlesRemoveBack_MultiDotFloat_StringConcat_SpacedDots_ItemFile_AndWithCreate()
        {
            var root = Path.Combine(Path.GetTempPath(), "crusade-fixes-" + Guid.NewGuid().ToString("N"));
            try
            {
                var stageDir = Path.Combine(root, "stage", "mixed_stage");
                Directory.CreateDirectory(stageDir);

                // Opaque-black background mask with a white floor strip at y=200..220 (removeback=1 must key out black!)
                using (var bmp = new Bitmap(400, 300))
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.FromArgb(255, 0, 0, 0));
                    using var brush = new SolidBrush(Color.White);
                    g.FillRectangle(brush, 80, 200, 240, 20);
                    bmp.Save(Path.Combine(stageDir, "mask_floor.png"));
                }

                WriteSolidPng(Path.Combine(stageDir, "mg0.png"), 400, 300, new Rectangle(0, 0, 400, 300));
                WriteSolidPng(Path.Combine(stageDir, "ITEMFILE_sprites_throne.png"), 40, 40, new Rectangle(0, 0, 40, 40));
                WriteSolidPng(Path.Combine(stageDir, "prop.png"), 32, 32, new Rectangle(0, 0, 32, 32));

                File.WriteAllText(Path.Combine(stageDir, "scr_init.txt"), @"
stg_msk_x = 200;
stg_msk_y = 300;
scale = 0.8.5;
camera_boundary_l = 0;
camera_boundary_r = 640 * scale;
camera_boundary_u = 0;
camera_boundary_d = 360 * scale;
stg_x = camera_boundary_r * 0.5;
stg_y = camera_boundary_d;

var night;
var ToD;
ToD = date_current_time();
night = 0;
if ( ToD >= 0.85 || ToD < 0.25 )
  night = 1;

global.msk_stg[0] = stage_msk_add2('stage/mixed_stage/mask_floor.png', 1, 1, 0, stg_msk_x, stg_msk_y);
global.msk_stg[4] = stage_spr_add('stage/mixed_stage/mg' + string(night) + '.png', 1, stg_msk_x, stg_msk_y);

with (instance_create(stg_x, stg_y, obj_floor)) {
    sprite_index = global.msk_stg[0];
    image_xscale = scale;
    image_yscale = scale;
}

instance_create(stg_x + (80 - stg_msk_x) * scale, stg_y + (200 - stg_msk_y) * scale, obj_edge_left);
instance_create(stg_x + (320 - stg_msk_x) * scale, stg_y + (200 - stg_msk_y) * scale, obj_edge_right);

var o;
o = instance_create(stg_x, stg_y, obj_stage_extra);
o.sprite_index = global.msk_stg[4];
o.image_xscale = scale;
o.image_yscale = scale;

o = instance_create(stg_x, stg_y - 50, obj_stage_extra);
o . sprite_index = spr_add('stage/mixed_stage/sprites/throne.png', 1, 0, 0, 0);
o . image_xscale = 1.0.1;
o . image_yscale = 1.0.1;

repeat (2) {
    o = instance_create(stg_x, stg_y - 80, obj_stage_extra);
    o . sprite_index = spr_add_alpha('stage/mixed_stage/prop.png', 1, 0, 0);
}
");

                var spec = CrusadeStageParser.Parse(stageDir, Path.Combine(root, "work"));

                // Multi-dot 0.8.5 -> 0.8: camera_boundary_r = 512 -> 768 SSF2 width
                spec.CameraBounds.Width.Should().BeApproximately(768.0, 0.5);
                // Opaque-black background keyed out: floor top at y=200 (not y=0!), so solidMask.Y matches ledges.Y
                spec.SolidTerrainMask.Should().NotBeNull();
                spec.Ledges.Should().HaveCount(2);
                Math.Abs(spec.SolidTerrainMask!.Y - spec.Ledges[0].Y).Should().BeLessThan(3.0);
                // 1 mg0 + 1 ITEMFILE_sprites_throne + 2 repeat props = 4 world sprites
                spec.WorldSprites.Should().HaveCount(4);
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }

        private static string? ResolveLocalShell()
        {
            var candidates = new[]
            {
                @"C:\Users\<you>\Documents\GitHub\SSF2 Shell Base\Build",
                Path.Combine(AppPaths.ExeDirectory, "SSF2 Shell")
            };
            foreach (var c in candidates)
            {
                if (Directory.Exists(Path.Combine(c, "data", "stage")))
                    return c;
            }
            return null;
        }

        private static byte[] XorBytes(byte[] data, byte[] key)
        {
            var res = new byte[data.Length];
            for (var i = 0; i < data.Length; i++)
                res[i] = (byte)(data[i] ^ key[i % key.Length]);
            return res;
        }

        private static byte[] BuildMinimalPack(string fileName, byte[] data) =>
            BuildMultiPack(new Dictionary<string, byte[]> { [fileName] = data });

        [Fact]
        public void CrusadeStageParser_ArrayIndexedFloor_ForLoop_And_StrayBrace_DoNotHang()
        {
            var dir = Path.Combine(Path.GetTempPath(), "crusade-arr-" + Guid.NewGuid().ToString("N"));
            var work = Path.Combine(Path.GetTempPath(), "crusade-arr-w-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(dir);
                WriteSolidPng(Path.Combine(dir, "floor.png"), 200, 40, new Rectangle(0, 0, 200, 40));
                File.WriteAllText(Path.Combine(dir, "scr_init.txt"), @"
                    camera_boundary_l = 0;
                    camera_boundary_r = 640;
                    camera_boundary_u = 0;
                    camera_boundary_d = 360;
                    spr_floor = stage_spr_add(""floor.png"", 1, 100, 20);
                    for (var i = 0; i < 1; i += 1) {
                        floor_arr[i] = instance_create(320, 260, obj_floor);
                        with (floor_arr[i]) {
                            sprite_index = spr_floor;
                        }
                    }
                    // Stray brace & infinite loop guard check
                    }
                    while (1) { x = 1; }
                ");
                File.WriteAllText(Path.Combine(dir, "scr_step.txt"), "if (1) { x = 1; } }");
                File.WriteAllText(Path.Combine(dir, "scr_user7.txt"), "form = 7;");

                var spec = CrusadeStageParser.Parse(dir, work, "Broly Test");
                spec.SolidTerrainMask.Should().NotBeNull();
                spec.RoaGmlProgram.Should().NotBeNull();
                var scripts = spec.RoaGmlProgram!["scripts"] as Newtonsoft.Json.Linq.JObject;
                scripts.Should().NotBeNull();
                scripts!.ContainsKey("crusade_user7").Should().BeTrue();
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
                try { Directory.Delete(work, true); } catch { }
            }
        }

        [Fact]
        public void SwfPackage_IsStage_AcceptsStageSymbolClass_WithoutBackgrounds()
        {
            // Minimal valid FWS with SymbolClass tag (76) exporting stage_custom_arena
            using var ms = new MemoryStream();
            ms.Write(Encoding.ASCII.GetBytes("FWS"));
            ms.WriteByte(10);
            ms.Write(BitConverter.GetBytes(0u)); // len placeholder
            ms.WriteByte(0); // 1-byte RECT (nbits=0 -> 5 bits -> 1 byte)
            ms.Write(BitConverter.GetBytes((ushort)0x1800)); // fps
            ms.Write(BitConverter.GetBytes((ushort)1)); // frames

            using var sym = new MemoryStream();
            sym.Write(BitConverter.GetBytes((ushort)1)); // count
            sym.Write(BitConverter.GetBytes((ushort)1)); // id
            sym.Write(Encoding.UTF8.GetBytes("stage_custom_arena\0"));
            var symBytes = sym.ToArray();
            var code = (ushort)((76 << 6) | 0x3F);
            ms.Write(BitConverter.GetBytes(code));
            ms.Write(BitConverter.GetBytes((uint)symBytes.Length));
            ms.Write(symBytes);
            ms.Write(BitConverter.GetBytes((ushort)0)); // End tag

            var swf = ms.ToArray();
            Buffer.BlockCopy(BitConverter.GetBytes((uint)swf.Length), 0, swf, 4, 4);

            SwfPackage.IsStage(swf).Should().BeTrue();

            // Character SWF without stage_ or backgrounds is not a stage
            var charBytes = Encoding.ASCII.GetBytes("FWS\x0a\x20\x00\x00\x00jumpSpeed");
            SwfPackage.IsStage(charBytes).Should().BeFalse();
        }

        private static byte[] BuildMultiPack(Dictionary<string, byte[]> files)
        {
            using var ms = new MemoryStream();
            ms.Write(Encoding.ASCII.GetBytes("PACK"));
            ms.Write(BitConverter.GetBytes(0u)); // tableOffset placeholder
            ms.Write(BitConverter.GetBytes((uint)(files.Count * 0x40)));

            var entries = new List<(string Name, uint Off, uint Size)>();
            foreach (var (name, bytes) in files)
            {
                var off = (uint)ms.Position;
                ms.Write(bytes);
                entries.Add((name, off, (uint)bytes.Length));
            }
            var tableOff = (uint)ms.Position;
            foreach (var (name, off, size) in entries)
            {
                var nameBuf = new byte[0x38];
                var nb = Encoding.Latin1.GetBytes(name);
                Buffer.BlockCopy(nb, 0, nameBuf, 0, Math.Min(nb.Length, 0x37));
                ms.Write(nameBuf);
                ms.Write(BitConverter.GetBytes(off));
                ms.Write(BitConverter.GetBytes(size));
            }
            var arr = ms.ToArray();
            Buffer.BlockCopy(BitConverter.GetBytes(tableOff), 0, arr, 4, 4);
            return arr;
        }

        private static void WriteSolidPng(string path, int w, int h, params Rectangle[] rects)
        {
            using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                using var b = new SolidBrush(Color.White);
                foreach (var r in rects)
                    g.FillRectangle(b, r);
            }
            bmp.Save(path, ImageFormat.Png);
        }
    }
}
