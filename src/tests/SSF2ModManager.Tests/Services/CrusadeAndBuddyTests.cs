using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services.BuddyPorting;
using SSF2ModManager.Services.StagePorting;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class CrusadeAndBuddyTests
    {
        [Fact]
        public void CrusadeStageParser_GeneratesFallbackLedges_BalancedBlastzones_AndCleanSongTitle()
        {
            var root = Path.Combine(Path.GetTempPath(), "crusade-learnings-" + Guid.NewGuid().ToString("N"));
            try
            {
                var stageDir = Path.Combine(root, "stage", "test_stage");
                var musicDir = Path.Combine(root, "music", "stage", "test_stage");
                Directory.CreateDirectory(stageDir);
                Directory.CreateDirectory(musicDir);

                using (var bmp = new Bitmap(200, 40))
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.FromArgb(255, 80, 120, 160));
                    bmp.Save(Path.Combine(stageDir, "floor.png"));
                }

                File.WriteAllText(Path.Combine(stageDir, "scr_init.txt"), @"
camera_boundary_l = 0;
camera_boundary_r = 640;
camera_boundary_u = 0;
camera_boundary_d = 360;
death_l = -1000;
death_r = 2000;
death_u = -1000;
death_d = 1200;
background_color = 16711680;
spr_floor = stage_msk_add('floor.png', 0, 0);
o = instance_create(220, 200, obj_floor);
o.sprite_index = spr_floor;
");
                File.WriteAllBytes(Path.Combine(musicDir, "cool_stage_theme__44100_88200.mp3"), new byte[] { 1, 2, 3 });

                var workDir = Path.Combine(root, "work");
                var spec = CrusadeStageParser.Parse(stageDir, workDir);

                Assert.Equal(2, spec.Ledges.Count);
                Assert.True(spec.Ledges[0].X < spec.Ledges[1].X);
                Assert.True(spec.DeathBounds.X >= spec.CameraBounds.X - 320.5);
                Assert.True(spec.DeathBounds.X + spec.DeathBounds.Width <= spec.CameraBounds.X + spec.CameraBounds.Width + 320.5);
                Assert.NotNull(spec.SmashBallBounds);
                Assert.Equal((uint)0x0000FF, spec.BackdropColorRgb);
                Assert.Single(spec.MusicTracks);
                Assert.Equal("cool stage theme", spec.MusicTracks[0].Title);
                Assert.Equal(1000, spec.MusicTracks[0].LoopStartMs);
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }

        [Fact]
        public async Task RoaBuddyImporter_ImportsCombinedStripAndSetsActive()
        {
            var root = Path.Combine(Path.GetTempPath(), "roa-buddy-test-" + Guid.NewGuid().ToString("N"));
            try
            {
                var modDir = Path.Combine(root, "workshop");
                var spritesDir = Path.Combine(modDir, "sprites");
                var shellDir = Path.Combine(root, "shell");
                Directory.CreateDirectory(spritesDir);
                Directory.CreateDirectory(shellDir);

                using (var bmp = new Bitmap(20 * 32, 32))
                {
                    for (var f = 0; f < 20; f++)
                        bmp.SetPixel(f * 32 + 16, 16, Color.White);
                    bmp.Save(Path.Combine(spritesDir, "neutral_strip20.png"));
                }

                var info = new RoaWorkshopBuddyInfo
                {
                    WorkshopId = "12345",
                    FolderPath = modDir,
                    Name = "Test Chao",
                    Author = "Tester"
                };

                var id = await RoaBuddyImporter.ImportAsync(shellDir, info);
                Assert.Equal("test_chao", id);

                var buddyJsonPath = Path.Combine(shellDir, "expansions", "buddies", id, "buddy.json");
                Assert.True(File.Exists(buddyJsonPath));
                var json = JObject.Parse(File.ReadAllText(buddyJsonPath));
                Assert.Equal(0, (int)json["animations"]!["idle"]!["start"]!);
                Assert.Equal(6, (int)json["animations"]!["idle"]!["end"]!);
                Assert.Equal(14, (int)json["animations"]!["happy"]!["start"]!);
                Assert.Equal(20, (int)json["animations"]!["happy"]!["end"]!);

                var activeJson = JObject.Parse(File.ReadAllText(Path.Combine(shellDir, "expansions", "user", "buddies.json")));
                Assert.Equal("test_chao", (string?)activeJson["active"]);
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }

        [Fact]
        public void CrusadeStageParser_PopulatesAetherLayout_WhenInitBranchesOnGsHazard()
        {
            var root = Path.Combine(Path.GetTempPath(), "crusade-gshaz-" + Guid.NewGuid().ToString("N"));
            try
            {
                var gfxDir = Path.Combine(root, "gfx", "stage", "test_haz");
                Directory.CreateDirectory(gfxDir);
                File.WriteAllText(Path.Combine(root, "stages.txt"), "test_haz\nTest Hazard Stage\nThe Legend of Zelda#BotW\n1\n");

                using (var floorBmp = new Bitmap(200, 120))
                using (var g = Graphics.FromImage(floorBmp))
                {
                    g.Clear(Color.Transparent);
                    g.FillRectangle(Brushes.White, 20, 80, 160, 4);
                    floorBmp.Save(Path.Combine(gfxDir, "floor.png"));
                }
                using (var ceilBmp = new Bitmap(200, 120))
                using (var g = Graphics.FromImage(ceilBmp))
                {
                    g.Clear(Color.Transparent);
                    g.FillRectangle(Brushes.White, 20, 10, 160, 4);
                    ceilBmp.Save(Path.Combine(gfxDir, "ceil.png"));
                }
                using (var artOff = new Bitmap(200, 120))
                using (var g = Graphics.FromImage(artOff))
                {
                    g.Clear(Color.Blue);
                    artOff.Save(Path.Combine(gfxDir, "mg_hoff.png"));
                }
                using (var artOn = new Bitmap(200, 120))
                using (var g = Graphics.FromImage(artOn))
                {
                    g.Clear(Color.Red);
                    artOn.Save(Path.Combine(gfxDir, "mg_hon.png"));
                }

                File.WriteAllText(Path.Combine(gfxDir, "scr_init.txt"), @"
stg_msk_x = 100;
stg_msk_y = 120;
camera_boundary_l = 0;
camera_boundary_r = 400;
camera_boundary_u = 0;
camera_boundary_d = 240;
stg_x = 200;
stg_y = 240;
player_spawn_x[0] = 160;
player_spawn_y[0] = 190;
respawn_x = 200;
respawn_y = 160;
spr_floor = stage_msk_add2('stage/test_haz/floor.png', 1, 1, 0, stg_msk_x, stg_msk_y);
o = instance_create(stg_x, stg_y, obj_floor);
o.sprite_index = spr_floor;
if global.gs_hazard {
  spr_ceil = stage_msk_add2('stage/test_haz/ceil.png', 1, 1, 0, stg_msk_x, stg_msk_y);
  c = instance_create(stg_x, stg_y, obj_ceiling);
  c.sprite_index = spr_ceil;
  spr_mg = stage_spr_add('stage/test_haz/mg_hon.png', 1, stg_msk_x, stg_msk_y);
}
if !global.gs_hazard {
  spr_mg = stage_spr_add('stage/test_haz/mg_hoff.png', 1, stg_msk_x, stg_msk_y);
}
m = instance_create(stg_x, stg_y, obj_stage_extra);
m.sprite_index = spr_mg;
");

                var spec = CrusadeStageParser.Parse(gfxDir, Path.Combine(root, "work"));
                Assert.Null(spec.Author); // 4-line Series#Game must not be misread as Author
                Assert.NotNull(spec.SolidTerrainMask);
                Assert.NotNull(spec.AetherLayout);
                Assert.NotNull(spec.AetherLayout!.SolidTerrainMask);
                Assert.Single(spec.WorldSprites);
                Assert.Single(spec.AetherLayout.WorldSprites);

                using var offMask = new Bitmap(spec.SolidTerrainMask!.PngPath);
                using var onMask = new Bitmap(spec.AetherLayout.SolidTerrainMask!.PngPath);
                Assert.True(onMask.Height > offMask.Height, $"Expected Hazards-ON mask height ({onMask.Height}) > Hazards-OFF ({offMask.Height})");
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }

        [Fact]
        public void CrusadeStageParser_FillsHollowTowerInterior_AndPreservesEnclosedArenaAir()
        {
            var root = Path.Combine(Path.GetTempPath(), "crusade-hollow-" + Guid.NewGuid().ToString("N"));
            try
            {
                // 1) Hollow tower (floor + left wall + right wall, open bottom)
                var towerDir = Path.Combine(root, "tower");
                Directory.CreateDirectory(towerDir);
                using (var bmp = new Bitmap(200, 160))
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.FillRectangle(Brushes.White, 20, 40, 160, 4);
                    bmp.Save(Path.Combine(towerDir, "mask_floor.png"));

                    g.Clear(Color.Transparent);
                    g.FillRectangle(Brushes.White, 20, 40, 4, 120);
                    bmp.Save(Path.Combine(towerDir, "mask_leftwall.png"));

                    g.Clear(Color.Transparent);
                    g.FillRectangle(Brushes.White, 176, 40, 4, 120);
                    bmp.Save(Path.Combine(towerDir, "mask_rightwall.png"));
                }
                File.WriteAllText(Path.Combine(towerDir, "scr_init.txt"), @"
stg_msk_x = 100;
stg_msk_y = 160;
camera_boundary_l = 0; camera_boundary_r = 400;
camera_boundary_u = 0; camera_boundary_d = 300;
stg_x = 200; stg_y = 300;
player_spawn_x[0] = 200; player_spawn_y[0] = 170;
respawn_x = 200; respawn_y = 120;
f = stage_msk_add2('mask_floor.png', 1, 1, 0, stg_msk_x, stg_msk_y);
lw = stage_msk_add2('mask_leftwall.png', 1, 1, 0, stg_msk_x, stg_msk_y);
rw = stage_msk_add2('mask_rightwall.png', 1, 1, 0, stg_msk_x, stg_msk_y);
o = instance_create(stg_x, stg_y, obj_floor); o.sprite_index = f;
o = instance_create(stg_x, stg_y, obj_leftwall); o.sprite_index = lw;
o = instance_create(stg_x, stg_y, obj_rightwall); o.sprite_index = rw;
");
                var towerSpec = CrusadeStageParser.Parse(towerDir, Path.Combine(root, "work_tower"));
                Assert.NotNull(towerSpec.SolidTerrainMask);
                using (var tbmp = new Bitmap(towerSpec.SolidTerrainMask!.PngPath))
                {
                    // Center of the tower interior (well below the floor line) must be solid opaque!
                    Assert.True(tbmp.GetPixel(tbmp.Width / 2, tbmp.Height / 2).A > 200);
                }

                // 2) Enclosed arena (ceiling + walls + floor, with spawn inside)
                var arenaDir = Path.Combine(root, "arena");
                Directory.CreateDirectory(arenaDir);
                using (var bmp = new Bitmap(200, 160))
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.FillRectangle(Brushes.White, 10, 10, 180, 4);
                    bmp.Save(Path.Combine(arenaDir, "mask_ceil.png"));

                    g.Clear(Color.Transparent);
                    g.FillRectangle(Brushes.White, 10, 120, 180, 4);
                    bmp.Save(Path.Combine(arenaDir, "mask_floor.png"));

                    g.Clear(Color.Transparent);
                    g.FillRectangle(Brushes.White, 10, 10, 4, 114);
                    bmp.Save(Path.Combine(arenaDir, "mask_leftwall.png"));

                    g.Clear(Color.Transparent);
                    g.FillRectangle(Brushes.White, 186, 10, 4, 114);
                    bmp.Save(Path.Combine(arenaDir, "mask_rightwall.png"));
                }
                File.WriteAllText(Path.Combine(arenaDir, "scr_init.txt"), @"
stg_msk_x = 100;
stg_msk_y = 160;
camera_boundary_l = 0; camera_boundary_r = 400;
camera_boundary_u = 0; camera_boundary_d = 300;
stg_x = 200; stg_y = 300;
player_spawn_x[0] = 200; player_spawn_y[0] = 250;
respawn_x = 200; respawn_y = 200;
c = stage_msk_add2('mask_ceil.png', 1, 1, 0, stg_msk_x, stg_msk_y);
f = stage_msk_add2('mask_floor.png', 1, 1, 0, stg_msk_x, stg_msk_y);
lw = stage_msk_add2('mask_leftwall.png', 1, 1, 0, stg_msk_x, stg_msk_y);
rw = stage_msk_add2('mask_rightwall.png', 1, 1, 0, stg_msk_x, stg_msk_y);
o = instance_create(stg_x, stg_y, obj_ceiling); o.sprite_index = c;
o = instance_create(stg_x, stg_y, obj_floor); o.sprite_index = f;
o = instance_create(stg_x, stg_y, obj_leftwall); o.sprite_index = lw;
o = instance_create(stg_x, stg_y, obj_rightwall); o.sprite_index = rw;
");
                var arenaSpec = CrusadeStageParser.Parse(arenaDir, Path.Combine(root, "work_arena"));
                Assert.NotNull(arenaSpec.SolidTerrainMask);
                using (var abmp = new Bitmap(arenaSpec.SolidTerrainMask!.PngPath))
                {
                    // Center of enclosed arena must remain air (transparent)!
                    Assert.True(abmp.GetPixel(abmp.Width / 2, abmp.Height / 2).A < 20);
                }
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }

        [Fact]
        public void StageImageProcessor_ThickensThinSoftPlatforms_WithoutShiftingTopEdge()
        {
            var root = Path.Combine(Path.GetTempPath(), "plat-thick-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(root);
                var platPath = Path.Combine(root, "plat.png");
                using (var bmp = new Bitmap(40, 20))
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    // 2px tall platform at y=5..6 with a 1px horizontal gap at x=20
                    g.FillRectangle(Brushes.White, 5, 5, 15, 2);
                    g.FillRectangle(Brushes.White, 21, 5, 14, 2);
                    bmp.Save(platPath);
                }

                var comps = StageImageProcessor.BuildSplitComponentMasks(
                    new[] { new StageImageProcessor.MaskSource(platPath, 100, 200, 0, 0, 1, 1) },
                    root,
                    "plat_mask");

                var comp = Assert.Single(comps);
                Assert.True(comp.Height >= 10);
                Assert.Equal(205, comp.WorldY); // Top landing surface unchanged
                using var outBmp = new Bitmap(comp.PngPath);
                // The 1px gap column (local x=15) should be healed and solid from y=0..9
                for (var y = 0; y < 10; y++)
                    Assert.True(outBmp.GetPixel(15, y).A > 200, $"Expected healed pixel at (15,{y}) to be solid");
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }

        [Fact]
        public void ManageModsFilter_FiltersAndSortsStagesAndCharacters()
        {
            var t1 = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var t2 = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc);
            var t3 = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc);

            var stages = new[]
            {
                new SSF2ModManager.Services.ExpansionModEntry { Section = "stages", Name = "Windy Valley", Creator = "B", PortedFrom = "RivalsOfAether", Enabled = true, InstalledUtc = t2 },
                new SSF2ModManager.Services.ExpansionModEntry { Section = "stages", Name = "Subspace", Creator = "A", PortedFrom = "Crusade", Enabled = true, InstalledUtc = t3 },
                new SSF2ModManager.Services.ExpansionModEntry { Section = "stages", Name = "Alpha Base", Creator = "C", PortedFrom = "", Enabled = false, InstalledUtc = t1 }
            };

            Assert.Single(SSF2ModManager.Services.ManageModsFilter.FilterAndSort(stages, "Stages", "", "Crusade", "A-Z"));
            Assert.Single(SSF2ModManager.Services.ManageModsFilter.FilterAndSort(stages, "Stages", "", "Rivals of Aether", "A-Z"));
            Assert.Single(SSF2ModManager.Services.ManageModsFilter.FilterAndSort(stages, "Stages", "", "SSF2", "A-Z"));
            Assert.Single(SSF2ModManager.Services.ManageModsFilter.FilterAndSort(stages, "Stages", "", "Disabled", "A-Z"));
            Assert.Equal("Windy Valley", SSF2ModManager.Services.ManageModsFilter.FilterAndSort(stages, "Stages", "windy", "All types", "A-Z")[0].Name);

            var newest = SSF2ModManager.Services.ManageModsFilter.FilterAndSort(stages, "Stages", "", "All types", "Newest");
            Assert.Equal(new[] { "Subspace", "Windy Valley", "Alpha Base" }, new[] { newest[0].Name, newest[1].Name, newest[2].Name });

            var oldest = SSF2ModManager.Services.ManageModsFilter.FilterAndSort(stages, "Stages", "", "All types", "Oldest");
            Assert.Equal(new[] { "Alpha Base", "Windy Valley", "Subspace" }, new[] { oldest[0].Name, oldest[1].Name, oldest[2].Name });

            var za = SSF2ModManager.Services.ManageModsFilter.FilterAndSort(stages, "Stages", "", "All types", "Z-A");
            Assert.Equal(new[] { "Windy Valley", "Subspace", "Alpha Base" }, new[] { za[0].Name, za[1].Name, za[2].Name });

            var chars = new[]
            {
                new SSF2ModManager.Services.ExpansionModEntry { Section = "character", Name = "Goku", AltOf = null, Enabled = true },
                new SSF2ModManager.Services.ExpansionModEntry { Section = "character", Name = "SSJ4 Goku", AltOf = "goku", Enabled = true }
            };
            Assert.Single(SSF2ModManager.Services.ManageModsFilter.FilterAndSort(chars, "Characters", "", "Echoes", "A-Z"));
            Assert.Single(SSF2ModManager.Services.ManageModsFilter.FilterAndSort(chars, "Characters", "", "Characters", "A-Z"));
        }

        [Fact]
        public void CrusadeStageParser_ExtractsAuthorFromReadmeOrFolderName()
        {
            var root = Path.Combine(Path.GetTempPath(), "crusade-author-" + Guid.NewGuid().ToString("N"));
            try
            {
                var modDir = Path.Combine(root, "Infinite Glacier by WaluigiDX");
                var stageDir = Path.Combine(modDir, "gfx", "stage", "ice");
                Directory.CreateDirectory(stageDir);
                File.WriteAllText(Path.Combine(modDir, "readme.txt"), "Author: WaluigiDX\n");
                File.WriteAllText(Path.Combine(stageDir, "scr_init.txt"), "camera_boundary_l = 0; camera_boundary_r = 640; camera_boundary_u = 0; camera_boundary_d = 360;");

                var detected = CrusadeStageParser.DetectStages(root);
                var stage = Assert.Single(detected);
                Assert.Equal("WaluigiDX", stage.Author);
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }

        [Fact]
        public void Echo_CannotTargetAnotherEcho_AndSectionsIncludeBuddiesAndVoiceAlts()
        {
            var root = Path.Combine(Path.GetTempPath(), "echo-buddies-" + Guid.NewGuid().ToString("N"));
            try
            {
                var charDir = Path.Combine(root, "expansions", "character");
                var soraDir = Path.Combine(charDir, "sora_9b");
                var otherDir = Path.Combine(charDir, "cloud");
                var buddyDir = Path.Combine(root, "expansions", "buddies", "test_bee");
                var altsDir = Path.Combine(root, "expansions", "alts");
                Directory.CreateDirectory(soraDir);
                Directory.CreateDirectory(otherDir);
                Directory.CreateDirectory(buddyDir);
                Directory.CreateDirectory(altsDir);

                File.WriteAllBytes(Path.Combine(soraDir, "assets.swf"), new byte[] { 1, 2, 3 });
                File.WriteAllText(Path.Combine(soraDir, "info.json"), "{\"id\":\"sora_9b\",\"name\":\"9b Sora\",\"alts\":\"sora\"}");
                File.WriteAllBytes(Path.Combine(otherDir, "assets.swf"), new byte[] { 1, 2, 3 });
                File.WriteAllText(Path.Combine(otherDir, "info.json"), "{\"id\":\"cloud\",\"name\":\"Cloud\"}");
                File.WriteAllText(Path.Combine(buddyDir, "buddy.json"), "{\"name\":\"Bee\",\"author\":\"Mojang\",\"movement\":\"float\"}");
                File.WriteAllText(Path.Combine(altsDir, "alts.json"), "{\"mario\":[{\"name\":\"Voice Pack\",\"folder\":\"mario_v1\",\"altKind\":\"voice\"}]}");

                var sections = SSF2ModManager.Services.ExpansionModsService.Load(root);
                Assert.Contains(sections, s => s.Section == "Buddies" && s.Mods.Count == 1 && s.Mods[0].Name == "Bee");
                Assert.Contains(sections, s => s.Section == "Voice Alts");

                var chars = sections.Find(s => s.Section == "Characters").Mods;
                var choices = SSF2ModManager.Services.ManageCharacterList.ParentChoices(root, chars, otherDir);
                Assert.DoesNotContain(choices, c => c.Id == "sora_9b");

                Assert.Throws<InvalidOperationException>(() =>
                    SSF2ModManager.Services.CharacterAltsService.MarkAsAlt(root, otherDir, "sora_9b"));
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }

        [Fact]
        public void ExternalCatalogStore_LoadsPrebuiltGzippedCatalogs()
        {
            var roaStages = SSF2ModManager.Services.ExternalCatalogStore.LoadRoaCatalog(buddies: false);
            var roaBuddies = SSF2ModManager.Services.ExternalCatalogStore.LoadRoaCatalog(buddies: true);
            var crusadeStages = SSF2ModManager.Services.ExternalCatalogStore.LoadCrusadeStagesCatalog();

            Assert.True(roaStages.Count > 1000, $"Expected >1000 RoA stages, got {roaStages.Count}");
            Assert.True(roaBuddies.Count > 500, $"Expected >500 RoA buddies, got {roaBuddies.Count}");
            Assert.True(crusadeStages.Count > 500, $"Expected >500 Crusade stages, got {crusadeStages.Count}");
        }
    }
}
