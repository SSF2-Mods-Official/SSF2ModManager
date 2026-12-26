using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading.Tasks;
using FluentAssertions;
using SSF2ModManager.Services;
using SSF2ModManager.Services.StagePorting;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class RoaStagePortTests
    {
        [Fact]
        public void RoaWorkshopScanner_EmptyFolder_ReturnsEmptyList()
        {
            var empty = Path.Combine(Path.GetTempPath(), "roa-empty-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(empty);
            try
            {
                var found = RoaWorkshopScanner.ScanStages(null, new[] { empty });
                found.Should().BeEmpty();
            }
            finally
            {
                try { Directory.Delete(empty, true); } catch { }
            }
        }

        [Fact]
        public void RoaWorkshopScanner_FiltersCharactersAndFindsStages()
        {
            var root = Path.Combine(Path.GetTempPath(), "roa-scan-" + Guid.NewGuid().ToString("N"));
            var charDir = Path.Combine(root, "1001");
            var stageDir = Path.Combine(root, "1002");
            Directory.CreateDirectory(charDir);
            Directory.CreateDirectory(stageDir);
            try
            {
                File.WriteAllText(Path.Combine(charDir, "config.ini"), "[general]\nname=\"Fighter\"\ntype=\"0\"\n");
                File.WriteAllText(Path.Combine(stageDir, "config.ini"), "[general]\nname=\"Test Bank\"\nauthor=\"Tester\"\ntype=\"2\"\n");

                var found = RoaWorkshopScanner.ScanStages(null, new[] { root });
                found.Should().ContainSingle();
                found[0].Name.Should().Be("Test Bank");
                found[0].Author.Should().Be("Tester");
                found[0].WorkshopId.Should().Be("1002");
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }

        [Fact]
        public void RoaWorkshopScanner_ParsesLibraryFoldersVdf()
        {
            var vdf = @"
""libraryfolders""
{
	""0""
	{
		""path""		""C:\\Program Files (x86)\\Steam""
	}
	""1""
	{
		""path""		""D:\\SteamLibrary""
	}
}";
            var libs = RoaWorkshopScanner.ParseLibraryFoldersVdf(vdf);
            libs.Should().Equal(@"C:\Program Files (x86)\Steam", @"D:\SteamLibrary");
        }

        [Fact]
        public void RoaStageParser_ParsesTilesLedgesLayersAndMusic()
        {
            var dir = Path.Combine(Path.GetTempPath(), "roa-parse-" + Guid.NewGuid().ToString("N"));
            var sprites = Path.Combine(dir, "sprites");
            var sounds = Path.Combine(dir, "sounds");
            var work = Path.Combine(dir, "work");
            Directory.CreateDirectory(sprites);
            Directory.CreateDirectory(sounds);
            try
            {
                // 10x6 grid -> 20x12 subtiles
                int cols = 20, rows = 12;
                var grid = new char[rows][];
                for (var r = 0; r < rows; r++)
                    grid[r] = new string('0', cols).ToCharArray();

                // Solid floor at rows 8..11, cols 4..15
                for (var r = 8; r < 12; r++)
                    for (var c = 4; c <= 15; c++)
                        grid[r][c] = '1';

                // Two separate soft platforms at row 5: cols 3..6 and 13..16
                for (var c = 3; c <= 6; c++) grid[5][c] = '2';
                for (var c = 13; c <= 16; c++) grid[5][c] = '2';

                var tilesStr = string.Concat(Array.ConvertAll(grid, row => new string(row)));
                File.WriteAllText(Path.Combine(dir, "config.ini"), $@"
[general]
name=""Stooge Bank""
author=""TestAuthor""
type=""2""
[param]
grid_width=""10""
grid_height=""6""
blastzone_side=""50""
blastzone_top=""50""
blastzone_bottom=""80""
respawn_height=""43""
p1_x=""70""
p1_y=""53""
p2_x=""98""
p2_y=""53""
[data]
tiles=""{tilesStr}""
[layer_ground]
x=""0""
y=""10""
animspd=""4""
[layer1]
x=""0""
y=""0""
parallax_x=""0.2""
parallax_y=""0.1""
repeat=""1""
animspd=""4""
");
                // Wide >8191px strip test (10 frames x 900px = 9000px wide) + ground_strip1
                WriteBlankPng(Path.Combine(sprites, "bg1_strip10.png"), 9000, 100);
                WriteBlankPng(Path.Combine(sprites, "ground_strip1.png"), 300, 200);
                WriteBlankPng(Path.Combine(dir, "preview.png"), 320, 180);
                File.WriteAllBytes(Path.Combine(sounds, "music_loop.ogg"), new byte[] { 1, 2, 3 });
                File.WriteAllBytes(Path.Combine(sounds, "music_loop_intro.ogg"), new byte[] { 4, 5, 6 });

                var spec = RoaStageParser.Parse(dir, work);
                spec.DisplayName.Should().Be("Stooge Bank");
                spec.SolidTerrainMask.Should().NotBeNull();
                spec.SoftPlatformMasks.Should().HaveCount(2);
                spec.Ledges.Should().HaveCount(2);
                spec.Spawns.Should().HaveCount(4);
                var s = RoaStageParser.RoaToSsf2Scale;
                spec.LockCameraZoom.Should().BeTrue();
                spec.FixedCameraWidth.Should().BeApproximately(320 * s, 0.1);
                spec.FixedCameraHeight.Should().BeApproximately(320 * s * 9.0 / 16.0, 0.1);
                spec.CameraBounds.X.Should().BeApproximately(-160 * s, 0.1);
                spec.CameraBounds.Width.Should().BeApproximately(320 * s, 0.1);
                (spec.CameraBounds.Y + spec.CameraBounds.Height).Should().BeLessThanOrEqualTo(96 * s);
                spec.CameraLayers.Should().BeEmpty();
                spec.WorldSprites.Should().HaveCount(2);
                spec.WorldSprites[0].FrameCount.Should().Be(10);
                spec.WorldSprites[0].ExtraStripPngPaths.Should().NotBeEmpty();
                spec.WorldSprites[0].TileX.Should().BeTrue();
                spec.WorldSprites[0].TileY.Should().BeTrue();
                spec.WorldSprites[0].ParallaxX.Should().BeApproximately(0.2, 0.001);
                // ground topLeftY = centerY - 192 + ly -> (96 - 192 + 10 - 96) * 1.75 = (10 - 192) * 1.75
                spec.WorldSprites[1].Y.Should().BeApproximately((10 - 192) * s, 0.1);
                spec.MusicTracks.Should().ContainSingle();
                spec.MusicTracks[0].IntroFilePath.Should().EndWith("music_loop_intro.ogg");
                spec.PreviewImagePath.Should().EndWith("preview.png");
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public void RoaStageParser_ParsesMusicTrackTemplate_LoadGmlSetBgData_AndRepeatModes()
        {
            var dir = Path.Combine(Path.GetTempPath(), "roa-tpl-" + Guid.NewGuid().ToString("N"));
            var sprites = Path.Combine(dir, "sprites");
            var sounds = Path.Combine(dir, "sounds");
            var scripts = Path.Combine(dir, "scripts");
            var work = Path.Combine(dir, "work");
            Directory.CreateDirectory(sprites);
            Directory.CreateDirectory(sounds);
            Directory.CreateDirectory(scripts);
            try
            {
                File.WriteAllText(Path.Combine(dir, "config.ini"), @"
[general]
name=""Template Stage""
type=""2""
[param]
grid_width=""20""
grid_height=""11""
[data]
tiles=""""
[layer_ground]
x=""0""
y=""40""
[layer3]
x=""0""
y=""0""
repeat=""2""
");
                WriteBlankPng(Path.Combine(sprites, "ground_strip1.png"), 400, 300);
                WriteBlankPng(Path.Combine(sprites, "bg3_strip1.png"), 400, 200);
                File.WriteAllBytes(Path.Combine(sounds, "music_track1.ogg"), new byte[] { 1 });
                File.WriteAllBytes(Path.Combine(sounds, "music_track1_intro.ogg"), new byte[] { 2 });
                File.WriteAllBytes(Path.Combine(sounds, "music_track2.ogg"), new byte[] { 3 });
                File.WriteAllBytes(Path.Combine(sounds, "music_track_laststock2.ogg"), new byte[] { 4 });

                File.WriteAllText(Path.Combine(scripts, "article1_init.gml"), @"
song_name_array[1] = ""First Song""
song_name_array[2] = ""Second Song""
");
                File.WriteAllText(Path.Combine(scripts, "load.gml"), @"
set_bg_data(7, BG_LAYER_Y, -300);
set_bg_data(3, BG_LAYER_Y, -10000);
");

                RoaStageParser.CountMusicTracks(dir).Should().Be(2);
                var spec = RoaStageParser.Parse(dir, work);
                spec.MusicTracks.Should().HaveCount(2);
                spec.MusicTracks[0].Title.Should().Be("First Song");
                spec.MusicTracks[0].IntroFilePath.Should().EndWith("music_track1_intro.ogg");
                spec.MusicTracks[1].Title.Should().Be("Second Song");

                // bg3 is retained off-screen (-10000) when GML scripts exist so runtime set_bg_data can reveal it; ground Y = (-192 + (-300*0.5)) * scale
                spec.WorldSprites.Should().HaveCount(2);
                spec.WorldSprites.Single(w => w.RoaLayerIndex == 3).RoaOffsetY.Should().BeApproximately(-10000.0, 0.1);
                spec.WorldSprites.Single(w => w.RoaLayerIndex == 7).Y.Should().BeApproximately((-192 - 150) * RoaStageParser.RoaToSsf2Scale, 0.1);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public async Task RoaStageParser_And_Compiler_CompileValidSwf_WhenToolchainPresent()
        {
            var n2f = AppPaths.Next2FlashRoot;
            var shellRoot = ResolveLocalShell();
            if (string.IsNullOrWhiteSpace(n2f) || !Directory.Exists(n2f) || string.IsNullOrWhiteSpace(shellRoot))
                return;

            var tempRoot = Path.Combine(Path.GetTempPath(), "roa-compile-" + Guid.NewGuid().ToString("N"));
            var workDir = Path.Combine(tempRoot, "work");
            Directory.CreateDirectory(workDir);
            try
            {
                const string stoogeDir = @"C:\Program Files (x86)\Steam\steamapps\workshop\content\383980\3850429950";
                string stageDir;
                if (Directory.Exists(stoogeDir) && File.Exists(Path.Combine(stoogeDir, "config.ini")))
                {
                    stageDir = stoogeDir;
                }
                else
                {
                    stageDir = Path.Combine(tempRoot, "fixture_stage");
                    var sprites = Path.Combine(stageDir, "sprites");
                    Directory.CreateDirectory(sprites);
                    int cols = 20, rows = 12;
                    var grid = new char[rows][];
                    for (var r = 0; r < rows; r++)
                        grid[r] = new string('0', cols).ToCharArray();
                    for (var r = 8; r < 12; r++)
                        for (var c = 4; c <= 15; c++)
                            grid[r][c] = '1';
                    var tilesStr = string.Concat(Array.ConvertAll(grid, row => new string(row)));
                    File.WriteAllText(Path.Combine(stageDir, "config.ini"), $@"
[general]
name=""Stooge Mac Bank""
author=""Tester""
type=""2""
[param]
grid_width=""10""
grid_height=""6""
[data]
tiles=""{tilesStr}""
[layer_ground]
x=""0""
y=""0""
[layer1]
x=""0""
y=""0""
parallax_x=""0.1""
parallax_y=""0.1""
");
                    WriteBlankPng(Path.Combine(sprites, "bg1_strip1.png"), 640, 360);
                    WriteBlankPng(Path.Combine(sprites, "ground_strip1.png"), 320, 120);
                }

                var spec = RoaStageParser.Parse(stageDir, workDir);
                var outSwf = Path.Combine(tempRoot, "stooge_mac_bank.swf");
                await ExternalStageCompiler.CompileAsync(shellRoot!, spec, "stooge_mac_bank", Array.Empty<string>(), outSwf);

                File.Exists(outSwf).Should().BeTrue();
                var swfBytes = SwfPackage.ToSwf(File.ReadAllBytes(outSwf));
                SwfPackage.IsStage(swfBytes).Should().BeTrue();
                var (linkage, _) = ShellStageCloneService.ReadStageImportIdentity(swfBytes);
                linkage.Should().Be("stooge_mac_bank");

                // Long linkage ID >= 32 chars (like Cherry_Grove___Birch_Forest___LEGO_Minecraft)
                var longId = "Cherry_Grove___Birch_Forest___LEGO_Minecraft";
                var longSwf = Path.Combine(tempRoot, longId + ".swf");
                await ExternalStageCompiler.CompileAsync(shellRoot!, spec, longId, Array.Empty<string>(), longSwf);
                var longBytes = SwfPackage.ToSwf(File.ReadAllBytes(longSwf));
                SwfPackage.IsStage(longBytes).Should().BeTrue();
                ShellStageCloneService.ReadStageImportIdentity(longBytes).Linkage.Should().Be(longId);
                System.Text.Encoding.ASCII.GetString(longBytes).Should().Contain(longId + "_PackRuntime");
                System.Text.Encoding.ASCII.GetString(longBytes).Should().Contain(longId + "_CamBgBase");
                System.Text.Encoding.ASCII.GetString(longBytes).Should().Contain(longId + "_RoaGmlVm");

                // Also verify Windy Valley (Vcam #1069 fix), Cherry Grove (music_track + load.gml), and Harbourtown (music_files) when present locally
                const string windyDir = @"C:\Program Files (x86)\Steam\steamapps\workshop\content\383980\3039835227";
                if (Directory.Exists(windyDir))
                {
                    var wvSpec = RoaStageParser.Parse(windyDir, Path.Combine(workDir, "wv"));
                    wvSpec.CameraLayers.Should().BeEmpty();
                    wvSpec.MusicTracks.Should().ContainSingle();
                    var wvSwf = Path.Combine(tempRoot, "windy_valley.swf");
                    await ExternalStageCompiler.CompileAsync(shellRoot!, wvSpec, "windy_valley", new[] { "bgm_windy_valley_1" }, wvSwf);
                    var wvBytes = SwfPackage.ToSwf(File.ReadAllBytes(wvSwf));
                    SwfPackage.IsStage(wvBytes).Should().BeTrue();
                }

                const string cgDir = @"C:\Program Files (x86)\Steam\steamapps\workshop\content\383980\3005421591";
                if (Directory.Exists(cgDir))
                {
                    var cgSpec = RoaStageParser.Parse(cgDir, Path.Combine(workDir, "cg"));
                    cgSpec.MusicTracks.Should().HaveCount(8);
                    cgSpec.MusicTracks[0].Title.Should().Be("Halland / Dalarna [Remix]");
                }

                const string hbDir = @"C:\Program Files (x86)\Steam\steamapps\workshop\content\383980\3101017351";
                if (Directory.Exists(hbDir))
                {
                    var hbSpec = RoaStageParser.Parse(hbDir, Path.Combine(workDir, "hb"));
                    hbSpec.MusicTracks.Should().HaveCount(5);
                    hbSpec.MusicTracks[0].Title.Should().Contain("Cassette Beasts");
                }
            }
            finally
            {
                try { Directory.Delete(tempRoot, true); } catch { }
            }
        }

        [Fact]
        public void RoaStageParser_OffsetsMidTilePlatforms_8_B_C_ByHalfTile()
        {
            var dir = Path.Combine(Path.GetTempPath(), "roa-midplat-" + Guid.NewGuid().ToString("N"));
            var work = Path.Combine(dir, "work");
            Directory.CreateDirectory(Path.Combine(dir, "sprites"));
            try
            {
                int cols = 20, rows = 12;
                var grid = new char[rows][];
                for (var r = 0; r < rows; r++)
                    grid[r] = new string('0', cols).ToCharArray();

                for (var c = 2; c <= 5; c++) grid[5][c] = '2';
                grid[5][10] = 'B';
                grid[5][11] = '8';
                grid[5][12] = 'C';
                for (var c = 4; c <= 15; c++) grid[9][c] = '1';

                var tilesStr = string.Concat(Array.ConvertAll(grid, row => new string(row)));
                File.WriteAllText(Path.Combine(dir, "config.ini"), $@"
[general]
name=""MidPlat Test""
type=""2""
[param]
grid_width=""10""
grid_height=""6""
[data]
tiles=""{tilesStr}""
");
                var spec = RoaStageParser.Parse(dir, work);
                spec.SoftPlatformMasks.Should().HaveCount(2);
                var topY = spec.SoftPlatformMasks[0].Y;
                var midY = spec.SoftPlatformMasks[1].Y;
                (midY - topY).Should().BeApproximately(8.0 * RoaStageParser.RoaToSsf2Scale, 0.01);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public void RoaStageParser_ParsesStageArticles_FiltersHud_AndRendersCleanPreview()
        {
            var dir = Path.Combine(Path.GetTempPath(), "roa-art-" + Guid.NewGuid().ToString("N"));
            var sprites = Path.Combine(dir, "sprites");
            var articles = Path.Combine(sprites, "articles");
            var scripts = Path.Combine(dir, "scripts");
            var work = Path.Combine(dir, "work");
            Directory.CreateDirectory(articles);
            Directory.CreateDirectory(scripts);
            try
            {
                File.WriteAllText(Path.Combine(dir, "config.ini"), @"
[general]
name=""Article Preview Test""
type=""2""
[param]
grid_width=""20""
grid_height=""11""
[data]
tiles=""""
[obj1]
article=""1""
x=""55""
y=""34""
layouts=""0""
[obj2]
article=""2""
x=""84""
y=""45""
depth=""1""
layouts=""0""
");
                WriteBlankPng(Path.Combine(sprites, "bg1_strip1.png"), 400, 240);
                WriteBlankPng(Path.Combine(sprites, "ground_strip1.png"), 400, 240);
                WriteBlankPng(Path.Combine(articles, "cover_strip2.png"), 100, 50);
                WriteBlankPng(Path.Combine(articles, "platforms_strip8.png"), 800, 40);

                File.WriteAllText(Path.Combine(scripts, "load.gml"), @"
sprite_change_offset((""platforms""), 50, 20);
");
                File.WriteAllText(Path.Combine(scripts, "article1_init.gml"), @"
sprite_index = sprite_get(""cover"");
");
                File.WriteAllText(Path.Combine(scripts, "article1_update.gml"), @"
x = view_get_xview() + 16;
");
                File.WriteAllText(Path.Combine(scripts, "article2_init.gml"), @"
sprite_index = sprite_get(""platforms"");
plat_id = depth;
plat_amount = 4;
depth = 10;
");
                File.WriteAllText(Path.Combine(scripts, "article2_update.gml"), @"
image_index = plat_id * image_number / plat_amount;
");

                var spec = RoaStageParser.Parse(dir, work);
                // bg1 + ground + platforms article (cover HUD filtered out)
                spec.WorldSprites.Should().HaveCount(3);
                var platArt = spec.WorldSprites.Should().ContainSingle(w => w.DepthOrder == 10).Subject;
                platArt.FrameCount.Should().Be(1);
                platArt.X.Should().BeApproximately(-50.0 * (RoaStageParser.RoaToSsf2Scale / 2.0), 0.1);
                platArt.Y.Should().BeApproximately(-20.0 * (RoaStageParser.RoaToSsf2Scale / 2.0), 0.1);

                var previewOut = Path.Combine(dir, "stagepreview.png");
                StageImageProcessor.RenderStagePreviewPng(spec, previewOut);
                File.Exists(previewOut).Should().BeTrue();
                using var bmp = new Bitmap(previewOut);
                bmp.Width.Should().Be(440);
                bmp.Height.Should().Be(280);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public void RoaStageParser_AetherVariant_UsesAetherSpritesTilesAndOverrides()
        {
            var dir = Path.Combine(Path.GetTempPath(), "roa-aether-" + Guid.NewGuid().ToString("N"));
            var sprites = Path.Combine(dir, "sprites");
            var scripts = Path.Combine(dir, "scripts");
            var work = Path.Combine(dir, "work");
            Directory.CreateDirectory(sprites);
            Directory.CreateDirectory(scripts);
            try
            {
                int cols = 20, rows = 12;
                var basicGrid = new string('0', cols * rows);
                var aetherRow = new string('1', cols);
                var aetherGrid = new string('0', cols * 9) + aetherRow + new string('0', cols * 2);

                File.WriteAllText(Path.Combine(dir, "config.ini"), $@"
[general]
name=""Mushroom Kingdom""
type=""2""
[param]
grid_width=""10""
grid_height=""6""
[a_param]
p1_x=""75""
p1_y=""53""
[data]
tiles=""{basicGrid}""
[a_data]
tiles=""{aetherGrid}""
[layer2]
x=""0""
y=""0""
autoscroll_x=""-0.25""
autoscroll_y=""0""
");
                WriteBlankPng(Path.Combine(sprites, "bg2_strip1.png"), 200, 100);
                WriteBlankPng(Path.Combine(sprites, "a_bg2_strip1.png"), 200, 100);
                WriteBlankPng(Path.Combine(sprites, "a_ground_strip1.png"), 200, 100);
                File.WriteAllText(Path.Combine(scripts, "load.gml"), @"
if is_aether_stage() {
    set_bg_data(2, BG_LAYER_AUTOSCROLL_X, -2)
    set_bg_data(2, BG_LAYER_AUTOSCROLL_Y, 2)
}
");

                RoaStageParser.HasVisualAetherVariant(dir).Should().BeTrue();
                var spec = RoaStageParser.Parse(dir, work, "Mushroom Kingdom (Night)", useAetherVariant: true);
                spec.SolidTerrainMask.Should().NotBeNull();
                spec.WorldSprites.Should().Contain(w => Math.Abs(w.AutoScrollX - (-2.0 * RoaStageParser.RoaToSsf2Scale)) < 0.01
                                                   && Math.Abs(w.AutoScrollY - (2.0 * RoaStageParser.RoaToSsf2Scale)) < 0.01);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public void RoaGmlParser_ParsesAssignmentsAndForLoops_Correctly()
        {
            var dir = Path.Combine(Path.GetTempPath(), "roa-gml-ast-" + Guid.NewGuid().ToString("N"));
            var scripts = Path.Combine(dir, "scripts");
            Directory.CreateDirectory(scripts);
            try
            {
                File.WriteAllText(Path.Combine(scripts, "article2_init.gml"), @"
sprite_index = sprite_get(""platforms"");
depth = 10;
for (var i = 0; i < 3; i++) {
    arr[i] = i;
}
");
                var prog = RoaGmlParser.CompileStageScripts(dir, new Dictionary<string, (double, double)>(), out _, out _);
                prog.Should().NotBeNull();
                var stmts = prog!["scripts"]!["article_2_init"] as Newtonsoft.Json.Linq.JArray;
                stmts.Should().NotBeNull();
                stmts!.Count.Should().Be(3);
                stmts[0]![0]!.ToString().Should().Be("set");
                stmts[0]![1]!.ToString().Should().Be("=");
                stmts[1]![0]!.ToString().Should().Be("set");
                stmts[2]![0]!.ToString().Should().Be("for");
                stmts[2]![1]![0]!.ToString().Should().Be("var");
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public void RoaStageParser_LocalWorkshopCorpus_ParsesAllStagesAndGmlWithoutErrors()
        {
            const string workshopRoot = @"C:\Program Files (x86)\Steam\steamapps\workshop\content\383980";
            if (!Directory.Exists(workshopRoot))
                return;

            var stageDirs = Directory.GetDirectories(workshopRoot)
                .Where(d =>
                {
                    var cfg = Path.Combine(d, "config.ini");
                    return File.Exists(cfg) && File.ReadAllText(cfg).Contains("type=\"2\"", StringComparison.OrdinalIgnoreCase);
                })
                .ToArray();
            if (stageDirs.Length == 0)
                return;

            string work = Path.Combine(Path.GetTempPath(), "roa_corpus_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            try
            {
                bool sawFantasy = false;
                bool sawStooge = false;
                bool sawGreenHill = false;
                bool sawMushroom = false;
                bool sawWindy = false;
                bool sawFalcon = false;

                foreach (var stageDir in stageDirs)
                {
                    var stageWork = Path.Combine(work, Path.GetFileName(stageDir));
                    Directory.CreateDirectory(stageWork);

                    var spec = RoaStageParser.Parse(stageDir, stageWork);
                    spec.LockCameraZoom.Should().BeTrue();
                    spec.FixedCameraWidth.Should().BeInRange(600.0, 840.1);
                    spec.FixedCameraHeight.Should().BeInRange(337.5, 472.6);

                    var scriptsDir = Path.Combine(stageDir, "scripts");
                    if (Directory.Exists(scriptsDir)
                        && Directory.GetFiles(scriptsDir, "*.gml")
                            .Any(f => !Path.GetFileName(f).StartsWith("READ ME", StringComparison.OrdinalIgnoreCase)
                                   && !Path.GetFileName(f).Equals("draw_hud.gml", StringComparison.OrdinalIgnoreCase)
                                   && !Path.GetFileName(f).Equals("_README.gml", StringComparison.OrdinalIgnoreCase)))
                    {
                        spec.RoaGmlProgram.Should().NotBeNull($"stage {spec.DisplayName} has GML scripts");
                        spec.RoaGmlProgram!["scripts"].Should().NotBeNull();
                    }

                    var nameLower = spec.DisplayName.ToLowerInvariant();
                    if (nameLower.Contains("fantasy night"))
                    {
                        sawFantasy = true;
                        var ground = spec.WorldSprites.FirstOrDefault(w => w.RoaLayerIndex == 7);
                        ground.Should().NotBeNull();
                        (spec.CameraBounds.Y + spec.CameraBounds.Height).Should().BeLessThanOrEqualTo(ground!.Y + ground.FrameHeight * ground.ScaleY + 65.0);
                        spec.StageSfx.Should().NotBeEmpty();
                    }
                    if (nameLower.Contains("stooge")) sawStooge = true;
                    if (nameLower.Contains("green hill")) sawGreenHill = true;
                    if (nameLower.Contains("mushroom kingdom"))
                    {
                        sawMushroom = true;
                        spec.AetherLayout.Should().NotBeNull();
                    }
                    if (nameLower.Contains("windy valley"))
                    {
                        sawWindy = true;
                        spec.AetherLayout.Should().NotBeNull();
                        spec.AetherLayout!.SolidTerrainMask.Should().BeNull();
                        spec.WorldSprites.First(w => w.RoaLayerIndex == 7).DepthOrder.Should().Be(20.0);
                        spec.WorldSprites.First(w => w.RoaLayerIndex == 5).DepthOrder.Should().Be(31.5);
                        spec.WorldSprites.First(w => w.RoaLayerIndex == 6).DepthOrder.Should().Be(30.5);
                        spec.RoaDynamicPlatforms.Select(p => p.Key).Should().Contain(k => k.StartsWith("solid1#"));
                        spec.RoaDynamicPlatforms.Select(p => p.Key).Should().Contain(k => k.StartsWith("solid2#"));
                        spec.RoaDynamicPlatforms.Select(p => p.Key).Should().Contain(k => k.StartsWith("plat1#"));
                        spec.RoaDynamicPlatforms.Select(p => p.Key).Should().Contain(k => k.StartsWith("plat2#"));
                        spec.RoaDynamicPlatforms.Select(p => p.Key).Should().Contain(k => k.StartsWith("plat3#"));
                    }
                    if (nameLower.Contains("falcon"))
                    {
                        sawFalcon = true;
                        spec.AetherLayout.Should().BeNull();
                    }
                    if (nameLower.Contains("lego wii"))
                    {
                        spec.WorldSprites.Select(w => w.RoaLayerIndex).Should().Contain(new[] { 3, 4, 5 });
                    }
                    if (nameLower.Contains("shenlin park"))
                    {
                        spec.RoaGmlProgram.Should().NotBeNull();
                        var ha = spec.RoaGmlProgram!["hspArticles"]!.Select(t => (int)t).ToList();
                        ha.Should().Contain(8);
                    }
                }

                if (stageDirs.Length >= 20)
                {
                    sawFantasy.Should().BeTrue();
                    sawStooge.Should().BeTrue();
                    sawGreenHill.Should().BeTrue();
                    sawMushroom.Should().BeTrue();
                    sawWindy.Should().BeTrue();
                    sawFalcon.Should().BeTrue();
                }
            }
            finally
            {
                try { Directory.Delete(work, true); } catch { }
            }
        }

        [Fact]
        public void RoaGmlParser_ParsesCompoundParenthesizedIfCondition()
        {
            var dir = Path.Combine(Path.GetTempPath(), "roa-cond-" + Guid.NewGuid().ToString("N")[..8]);
            try
            {
                var scripts = Path.Combine(dir, "scripts");
                Directory.CreateDirectory(scripts);
                File.WriteAllText(Path.Combine(scripts, "update.gml"), @"
if (is_laststock() || (get_game_timer() < (60 * 60)) && (get_game_timer() != 0)) {
    final_stock = 1;
}
");
                var prog = RoaGmlParser.CompileStageScripts(
                    dir,
                    new Dictionary<string, (double, double)>(),
                    out _,
                    out _);
                prog.Should().NotBeNull();
                var upd = prog!["scripts"]!["update"]!.ToString();
                upd.Should().Contain("\"!=\"");
                upd.Should().Contain("\"get_game_timer\"");
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public void StageImageProcessor_NormalizeSprite_2xNearestUpscalePreservesExactPixels()
        {
            var dir = Path.Combine(Path.GetTempPath(), "roa-2x-" + Guid.NewGuid().ToString("N")[..8]);
            try
            {
                Directory.CreateDirectory(dir);
                var src = Path.Combine(dir, "src.png");
                using (var b = new Bitmap(2, 2, PixelFormat.Format32bppArgb))
                {
                    b.SetPixel(0, 0, Color.FromArgb(255, 10, 20, 30));
                    b.SetPixel(1, 0, Color.FromArgb(255, 40, 50, 60));
                    b.SetPixel(0, 1, Color.FromArgb(255, 70, 80, 90));
                    b.SetPixel(1, 1, Color.FromArgb(0, 0, 0, 0));
                    b.Save(src, ImageFormat.Png);
                }

                var norm = StageImageProcessor.NormalizeSprite(src, Path.Combine(dir, "out"), "spr", 1, pixelUpscale: 2);
                norm.PixelScale.Should().Be(2);
                norm.FrameWidth.Should().Be(4);
                norm.FrameHeight.Should().Be(4);

                using var outBmp = new Bitmap(norm.PngPath);
                outBmp.Width.Should().Be(4);
                outBmp.Height.Should().Be(4);
                outBmp.GetPixel(0, 0).ToArgb().Should().Be(Color.FromArgb(255, 10, 20, 30).ToArgb());
                outBmp.GetPixel(1, 1).ToArgb().Should().Be(Color.FromArgb(255, 10, 20, 30).ToArgb());
                outBmp.GetPixel(2, 0).ToArgb().Should().Be(Color.FromArgb(255, 40, 50, 60).ToArgb());
                outBmp.GetPixel(3, 3).A.Should().Be(0);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public void RoaStageParser_BottomHalfSolidSubTiles_PlaceFloorAndLedges14PixelsLower()
        {
            var dir = Path.Combine(Path.GetTempPath(), "roa-halfsolid-" + Guid.NewGuid().ToString("N"));
            var work = Path.Combine(dir, "work");
            Directory.CreateDirectory(dir);
            try
            {
                int cols = 20, rows = 12;
                var grid = new char[rows][];
                for (var r = 0; r < rows; r++)
                    grid[r] = new string('0', cols).ToCharArray();

                // Row 8: '7' bottom-half solid cap (gridY=128..144, solid top at 136 = +8px)
                // Row 9: '1' full solid below (gridY=144..160)
                for (var c = 5; c <= 14; c++)
                {
                    grid[8][c] = '7';
                    grid[9][c] = '1';
                }

                var tilesStr = string.Concat(grid.Select(r => new string(r)));
                var ini = "[general]\nname=\"Half Solid Test\"\ntype=\"2\"\n" +
                          "[param]\ngrid_width=\"10\"\ngrid_height=\"6\"\n" +
                          "[data]\ntiles=\"" + tilesStr + "\"\n";
                File.WriteAllText(Path.Combine(dir, "config.ini"), ini);

                var spec = RoaStageParser.Parse(dir, work);
                spec.SolidTerrainMask.Should().NotBeNull();
                var expectedTopY = ((8 * 16 + 8.0) - (rows * 16 * 0.5)) * RoaStageParser.RoaToSsf2Scale;
                spec.SolidTerrainMask!.Y.Should().BeApproximately(expectedTopY, 0.01);
                spec.Ledges.Should().HaveCountGreaterOrEqualTo(2);
                spec.Ledges.Should().OnlyContain(l => Math.Abs(l.Y - expectedTopY) < 0.01);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public async Task RoaVanillaStageExtractor_ExtractsAndCompilesVanillaStage_WhenRoaInstalled()
        {
            var roaDir = RoaDataWinReader.FindRoaInstallDirectory();
            var shell = ResolveLocalShell();
            if (roaDir == null || shell == null)
                return;

            var stages = RoaVanillaStageExtractor.ScanVanillaStages(shell);
            stages.Count.Should().BeGreaterOrEqualTo(15);

            var work = Path.Combine(Path.GetTempPath(), "roa-van-stage-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            try
            {
                var spec = RoaVanillaStageExtractor.ExtractStage("vanilla:stage_tree", work);
                spec.SolidTerrainMask.Should().NotBeNull();
                spec.Ledges.Should().NotBeEmpty();
                spec.MusicTracks.Should().NotBeEmpty();

                var outSwf = Path.Combine(work, "TreetopLodge.swf");
                await ExternalStageCompiler.CompileAsync(shell, spec, "van_tree_test", new[] { "bgm_menu" }, outSwf);
                File.Exists(outSwf).Should().BeTrue();
                new FileInfo(outSwf).Length.Should().BeGreaterThan(10000);
            }
            finally
            {
                try { Directory.Delete(work, true); } catch { }
            }
        }

        [Fact]
        public async Task RoaStageParser_HarbourtownDualLayout_PreservesLedgesAndCompilesV11()
        {
            var shell = ResolveLocalShell();
            if (string.IsNullOrWhiteSpace(shell))
                return;

            var root = Path.Combine(Path.GetTempPath(), "roa-hb-ledge-" + Guid.NewGuid().ToString("N"));
            var stageDir = Path.Combine(root, "stage");
            var sprites = Path.Combine(stageDir, "sprites");
            var work = Path.Combine(root, "work");
            Directory.CreateDirectory(sprites);
            Directory.CreateDirectory(work);
            try
            {
                const int cols = 40;
                const int rows = 22;
                var baseGrid = new char[rows][];
                var aetherGrid = new char[rows][];
                for (var r = 0; r < rows; r++)
                {
                    baseGrid[r] = new string('0', cols).ToCharArray();
                    aetherGrid[r] = new string('0', cols).ToCharArray();
                }
                for (var r = 15; r < rows; r++)
                {
                    var rowStr = "0000000000311111111111111111140000000000".ToCharArray();
                    baseGrid[r] = rowStr;
                    aetherGrid[r] = (char[])rowStr.Clone();
                }
                for (var c = 12; c <= 14; c++) aetherGrid[12][c] = '8';
                for (var c = 25; c <= 27; c++) aetherGrid[12][c] = '8';

                var baseTiles = string.Concat(Array.ConvertAll(baseGrid, r => new string(r)));
                var aetherTiles = string.Concat(Array.ConvertAll(aetherGrid, r => new string(r)));
                File.WriteAllText(Path.Combine(stageDir, "config.ini"), $@"
[general]
name=""Harbourtown""
type=""2""
[param]
grid_width=""20""
grid_height=""11""
[data]
tiles=""{baseTiles}""
[a_data]
tiles=""{aetherTiles}""
[layer_ground]
x=""-4""
y=""40""
");
                WriteBlankPng(Path.Combine(sprites, "ground_strip1.png"), 360, 320);
                WriteBlankPng(Path.Combine(sprites, "a_ground_strip1.png"), 360, 320);

                var spec = RoaStageParser.Parse(stageDir, work);
                spec.Ledges.Should().HaveCount(2);
                spec.Ledges.Should().Contain(l => !l.IsRight && Math.Abs(l.X - (-266.0)) < 0.01);
                spec.Ledges.Should().Contain(l => l.IsRight && Math.Abs(l.X - 266.0) < 0.01);
                spec.AetherLayout.Should().NotBeNull();
                spec.AetherLayout!.Ledges.Should().HaveCount(2);

                var outSwf = Path.Combine(root, "Harbourtown.swf");
                await ExternalStageCompiler.CompileAsync(shell, spec, "hb_ledge_test", new[] { "bgm_menu" }, outSwf);
                var fws = SwfPackage.ToSwf(File.ReadAllBytes(outSwf));
                System.Text.Encoding.ASCII.GetString(fws).Should().Contain("SSF2STAGEPACK11");
                System.Text.Encoding.ASCII.GetString(fws).Should().Contain("layoutLedges");
                System.Text.Encoding.ASCII.GetString(fws).Should().Contain("\"sameSolid\":true");
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }

        [Fact]
        public async Task RoaStageParser_StoogeMacBank_ResolvesVariableSpriteOffsetsAndHazardGml()
        {
            var root = Path.Combine(Path.GetTempPath(), "roa-smb-var-" + Guid.NewGuid().ToString("N"));
            var stageDir = Path.Combine(root, "stage");
            var sprites = Path.Combine(stageDir, "sprites");
            var articles = Path.Combine(sprites, "articles");
            var scripts = Path.Combine(stageDir, "scripts");
            var attacks = Path.Combine(scripts, "attacks");
            var work = Path.Combine(root, "work");
            Directory.CreateDirectory(articles);
            Directory.CreateDirectory(attacks);
            Directory.CreateDirectory(work);
            try
            {
                const int cols = 50;
                const int rows = 24;
                var grid = new char[rows][];
                for (var r = 0; r < rows; r++)
                    grid[r] = new string('0', cols).ToCharArray();
                for (var r = 16; r < rows; r++)
                    for (var c = 11; c <= 38; c++)
                        grid[r][c] = '1';
                var tiles = string.Concat(Array.ConvertAll(grid, r => new string(r)));
                File.WriteAllText(Path.Combine(stageDir, "config.ini"), $@"
[general]
name=""Stooge Mac Bank""
type=""2""
[param]
grid_width=""25""
grid_height=""12""
[data]
tiles=""{tiles}""
[obj1]
article=""1""
type=""0""
layouts=""0""
x=""134""
y=""33""
");
                WriteBlankPng(Path.Combine(sprites, "ground_strip1.png"), 900, 300);
                WriteBlankPng(Path.Combine(articles, "helicopter_strip2.png"), 390, 93);
                WriteBlankPng(Path.Combine(articles, "firing_shot.png"), 8, 8);
                File.WriteAllText(Path.Combine(scripts, "load.gml"), @"
var xx = 70; var yy = 80;
sprite_change_offset(""helicopter"", xx, yy);
var xx = 4; var yy = 4;
sprite_change_offset(""firing_shot"", xx, yy);
");
                File.WriteAllText(Path.Combine(scripts, "article1_init.gml"), @"
sprite_index = sprite_get(""helicopter"");
attack_cooldown = 60*60;
");
                File.WriteAllText(Path.Combine(scripts, "article1_update.gml"), @"
if (is_aether_stage()) {
    hitbox_id = create_hitbox(AT_JAB, 1, round(x), round(y));
    with (pHitBox) {
        if (id == other.hitbox_id) { hsp = -5; }
    }
}
");
                File.WriteAllText(Path.Combine(attacks, "hitbox.gml"), @"
set_num_hitboxes(AT_JAB, 1);
set_hitbox_value(AT_JAB, 1, HG_HITBOX_TYPE, 2);
set_hitbox_value(AT_JAB, 1, HG_PROJECTILE_SPRITE, sprite_get(""firing_shot""));
set_hitbox_value(AT_JAB, 1, HG_DAMAGE, 1);
");

                var spec = RoaStageParser.Parse(stageDir, work);
                var heli = spec.RoaNamedSprites.FirstOrDefault(s => s.Name == "helicopter");
                heli.Should().NotBeNull();
                heli!.OffsetX.Should().Be(70);
                heli.OffsetY.Should().Be(80);
                var shot = spec.RoaNamedSprites.FirstOrDefault(s => s.Name == "firing_shot");
                shot.Should().NotBeNull();
                shot!.OffsetX.Should().Be(4);
                shot.OffsetY.Should().Be(4);

                var shell = ResolveLocalShell();
                if (!string.IsNullOrWhiteSpace(shell))
                {
                    var outSwf = Path.Combine(root, "StoogeMacBank.swf");
                    await ExternalStageCompiler.CompileAsync(shell, spec, "smb_test", new[] { "bgm_menu" }, outSwf);
                    var fws = SwfPackage.ToSwf(File.ReadAllBytes(outSwf));
                    System.Text.Encoding.ASCII.GetString(fws).Should().Contain("SSF2STAGEPACK11");
                }
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }

        [Fact]
        public void RoaGmlParser_MacroExpansion_DoesNotTruncateSwitchCases()
        {
            var root = Path.Combine(Path.GetTempPath(), "roa-macro-test-" + Guid.NewGuid().ToString("N"));
            var scripts = Path.Combine(root, "scripts");
            Directory.CreateDirectory(scripts);
            try
            {
                File.WriteAllText(Path.Combine(scripts, "article1_init.gml"), @"
#macro SS_COOLDOWN 0
#macro SS_ACTIVE 1
state = SS_COOLDOWN;
");
                File.WriteAllText(Path.Combine(scripts, "article1_update.gml"), @"
switch (state) {
    case SS_COOLDOWN:
        state = SS_ACTIVE;
        break;
    case SS_ACTIVE:
        x += 2;
        break;
}
");
                var prog = RoaGmlParser.CompileStageScripts(root, new Dictionary<string, (double Ox, double Oy)>(), out _, out _);
                prog.Should().NotBeNull();
                var cases = prog!["scripts"]!["article_1_update"]![0]![2] as Newtonsoft.Json.Linq.JArray;
                cases.Should().NotBeNull();
                cases!.Count.Should().Be(2);
                (cases[0]![1] as Newtonsoft.Json.Linq.JArray)!.Count.Should().BeGreaterThan(0);
                (cases[1]![1] as Newtonsoft.Json.Linq.JArray)!.Count.Should().BeGreaterThan(0);
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }

        [Fact]
        public void RoaStageParser_HalfWidthTiles_3_And_4_PlaceExactLedges()
        {
            var root = Path.Combine(Path.GetTempPath(), "roa-halftile-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(root, "sprites"));
            try
            {
                int cols = 20, rows = 12;
                var grid = new char[rows][];
                for (var r = 0; r < rows; r++)
                    grid[r] = new string('0', cols).ToCharArray();
                grid[8][4] = '3';
                for (var c = 5; c <= 14; c++) grid[8][c] = '1';
                grid[8][15] = '4';
                var tiles = string.Concat(Array.ConvertAll(grid, r => new string(r)));
                File.WriteAllText(Path.Combine(root, "config.ini"), $@"
[general]
name=""HalfTile""
type=""2""
[param]
grid_width=""10""
grid_height=""6""
[data]
tiles=""{tiles}""
");
                var spec = RoaStageParser.Parse(root, Path.Combine(root, "work"));
                // cols=20 -> centerX=160px; '3' at col 4 starts at 4*16+8=72 -> (72-160)*1.75 = -154; '4' at col 15 ends at 15*16+8=248 -> (248-160)*1.75 = +154
                spec.Ledges.Should().Contain(l => !l.IsRight && Math.Abs(l.X - (-154.0)) < 0.01);
                spec.Ledges.Should().Contain(l => l.IsRight && Math.Abs(l.X - 154.0) < 0.01);
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }

        [Fact]
        public void RoaCharacterParser_BakesInitShaderAlt0Colors_IntoSpritesAndSelectChip()
        {
            var root = Path.Combine(Path.GetTempPath(), "roa-char-recolor-" + Guid.NewGuid().ToString("N"));
            var sprites = Path.Combine(root, "sprites");
            var scripts = Path.Combine(root, "scripts");
            Directory.CreateDirectory(sprites);
            Directory.CreateDirectory(scripts);
            try
            {
                File.WriteAllText(Path.Combine(root, "config.ini"), @"
[general]
name=""ColorHero""
type=""0""
");
                using (var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
                {
                    using (var g = Graphics.FromImage(bmp))
                    {
                        g.Clear(Color.Transparent);
                        using var lime = new SolidBrush(Color.FromArgb(170, 255, 0));
                        g.FillRectangle(lime, 4, 4, 24, 24);
                    }
                    bmp.Save(Path.Combine(sprites, "idle_strip1.png"), ImageFormat.Png);
                    bmp.Save(Path.Combine(sprites, "charselect.png"), ImageFormat.Png);
                }
                File.WriteAllText(Path.Combine(scripts, "colors.gml"), @"
set_color_profile_slot(0, 5, 170, 255, 0);
set_color_profile_slot_range(5, 1, 1, 49);
var pal_num = 0;
pal_num++;
set_color_profile_slot(pal_num, 5, 240, 40, 0);
");
                File.WriteAllText(Path.Combine(scripts, "init_shader.gml"), @"
switch (alt_cur) {
    case 0:
        cur_colors[5] = [255, 255, 255];
        break;
}
");
                var spec = SSF2ModManager.Services.CharacterPorting.RoaCharacterParser.Parse(root, Path.Combine(root, "work"));
                spec.Costumes.Should().HaveCount(2);
                spec.Costumes[1].SrcColors.Should().Contain(0xFFFFFF);
                spec.Costumes[1].DstColors.Should().Contain((240 << 16) | (40 << 8) | 0);
                using var recolored = new Bitmap(spec.CharSelectPngPath!);
                var centerPx = recolored.GetPixel(96, 96);
                centerPx.R.Should().BeGreaterThan(240);
                centerPx.G.Should().BeGreaterThan(240);
                centerPx.B.Should().BeGreaterThan(240);
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }

        [Fact]
        public void RoaStageParser_EmitsBoundaryLedges_WhenOffstageSpaceExists()
        {
            var dir = Path.Combine(Path.GetTempPath(), "roa-edge-ledge-" + Guid.NewGuid().ToString("N"));
            var work = Path.Combine(dir, "work");
            Directory.CreateDirectory(dir);
            try
            {
                int cols = 40, rows = 22;
                var grid = new char[rows][];
                for (var r = 0; r < rows; r++)
                    grid[r] = new string('0', cols).ToCharArray();

                // Solid floor spanning the entire grid width (col 0 .. cols-1)
                for (var r = 14; r < rows; r++)
                    for (var c = 0; c < cols; c++)
                        grid[r][c] = '1';

                var tilesStr = string.Concat(Array.ConvertAll(grid, row => new string(row)));
                File.WriteAllText(Path.Combine(dir, "config.ini"), $@"
[general]
name=""EdgeFloor""
type=""2""
[param]
grid_width=""20""
grid_height=""11""
blastzone_side=""50""
[data]
tiles=""{tilesStr}""
");
                var spec = RoaStageParser.Parse(dir, work);
                spec.Ledges.Should().Contain(l => !l.IsRight);
                spec.Ledges.Should().Contain(l => l.IsRight);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public void RoaStageParser_ClampsCameraBottomToVisualRoomBottom()
        {
            var dir = Path.Combine(Path.GetTempPath(), "roa-cambot-" + Guid.NewGuid().ToString("N"));
            var sprites = Path.Combine(dir, "sprites");
            var work = Path.Combine(dir, "work");
            Directory.CreateDirectory(sprites);
            try
            {
                int cols = 40, rows = 22;
                var grid = new char[rows][];
                for (var r = 0; r < rows; r++)
                    grid[r] = new string('0', cols).ToCharArray();
                for (var r = 14; r < rows; r++)
                    for (var c = 10; c <= 29; c++)
                        grid[r][c] = '1';

                var tilesStr = string.Concat(Array.ConvertAll(grid, row => new string(row)));
                File.WriteAllText(Path.Combine(dir, "config.ini"), $@"
[general]
name=""ColdClamp""
type=""2""
[param]
grid_width=""20""
grid_height=""11""
[layer_ground]
x=""0""
y=""8""
[data]
tiles=""{tilesStr}""
");
                WriteBlankPng(Path.Combine(sprites, "bg1_strip1.png"), 640, 352);
                WriteBlankPng(Path.Combine(sprites, "ground_strip1.png"), 640, 352);

                var spec = RoaStageParser.Parse(dir, work);
                var camBot = spec.CameraBounds.Y + spec.CameraBounds.Height;
                camBot.Should().BeLessThanOrEqualTo(294.0);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public void RoaStageParser_SerializesObjArgs_AsSpawnVariables()
        {
            const string dessertDir = @"C:\Program Files (x86)\Steam\steamapps\workshop\content\383980\2997847520";
            var work = Path.Combine(Path.GetTempPath(), "roa-args-" + Guid.NewGuid().ToString("N"));
            var dir = Path.Combine(work, "stage");
            Directory.CreateDirectory(work);
            try
            {
                if (Directory.Exists(dessertDir) && File.Exists(Path.Combine(dessertDir, "config.ini")))
                {
                    var spec = RoaStageParser.Parse(dessertDir, work);
                    spec.RoaGmlProgram.Should().NotBeNull();
                    var objs = spec.RoaGmlProgram!["objects"] as Newtonsoft.Json.Linq.JArray;
                    objs.Should().NotBeNull();
                    var arg0s = objs!
                        .Where(o => (int?)o["article"] == 1)
                        .Select(o => (int?)(o["args"]?[0]) ?? -1)
                        .ToList();
                    arg0s.Should().Contain(new[] { 35, 32, 3, 30 });
                    var sprNames = spec.RoaNamedSprites.Select(s => s.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
                    sprNames.Should().Contain(new[] { "abg1", "abg4", "abg_g", "abg_charloop" });
                    ((double)spec.RoaGmlProgram!["gmlRoomH"]!).Should().Be(672.0);
                }
                else
                {
                    var sprites = Path.Combine(dir, "sprites", "articles");
                    var scripts = Path.Combine(dir, "scripts");
                    Directory.CreateDirectory(sprites);
                    Directory.CreateDirectory(scripts);
                    File.WriteAllText(Path.Combine(dir, "config.ini"), @"
[general]
name=""Args Test""
type=""2""
[param]
grid_width=""10""
grid_height=""6""
scripting=""1""
[data]
tiles=""" + new string('0', 20 * 12) + @"""
[obj1]
article=""1""
x=""84""
y=""45""
arg0=""35""
arg1=""7""
");
                    WriteBlankPng(Path.Combine(sprites, "abg1_strip1.png"), 64, 64);
                    File.WriteAllText(Path.Combine(scripts, "article1_init.gml"), "sprite_index = sprite_get(\"abg1\");");
                    var spec = RoaStageParser.Parse(dir, work);
                    var objs = spec.RoaGmlProgram?["objects"] as Newtonsoft.Json.Linq.JArray;
                    objs.Should().NotBeNull();
                    ((int)objs![0]!["args"]![0]!).Should().Be(35);
                    ((int)objs![0]!["args"]![1]!).Should().Be(7);
                }
            }
            finally
            {
                try { Directory.Delete(work, true); } catch { }
            }
        }

        [Fact]
        public void AppPaths_FfmpegExe_ResolvesInTestRun()
        {
            var ffmpeg = AppPaths.FfmpegExe;
            if (string.IsNullOrWhiteSpace(ffmpeg))
                return; // CI runners without bundled/installed ffmpeg skip this local environment probe.
            File.Exists(ffmpeg!).Should().BeTrue();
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

        private static void WriteBlankPng(string path, int w, int h)
        {
            using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            bmp.Save(path, ImageFormat.Png);
        }
    }
}
