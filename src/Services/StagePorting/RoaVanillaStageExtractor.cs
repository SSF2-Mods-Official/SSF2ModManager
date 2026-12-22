using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

namespace SSF2ModManager.Services.StagePorting
{
    /// <summary>
    /// Extracts vanilla Rivals of Aether stages from <c>data.win</c> + external <c>music_*_loop*.ogg</c>
    /// into <see cref="PortedStageSpec"/> so they compile through <see cref="ExternalStageCompiler"/>.
    /// </summary>
    public static class RoaVanillaStageExtractor
    {
        public sealed record LayerHint(
            string SpriteName,
            double OffsetX = 0,
            double OffsetY = 0,
            double ParallaxX = 0,
            double ParallaxY = 0,
            bool Foreground = false,
            double Depth = 20,
            int AnimTicks = 6,
            bool TileX = false,
            bool Animate = false);

        public sealed record VanillaStageDef(
            string Key,
            string DisplayName,
            string BasicRoom,
            string? AetherRoom,
            string MusicPrefix,
            string Description,
            LayerHint[] Layers);

        public static readonly VanillaStageDef[] Catalog =
        {
            new("stage_tree", "Treetop Lodge", "stage_tree_clean", "stage_tree_level", "music_tree",
                "Aetherian Forest treetop stage from Rivals of Aether.",
                new[]
                {
                    new LayerHint("forest_bg3", 0, 0, 0.30, 0.10, false, 38, 6, true),
                    new LayerHint("forest_bg2", 0, 0, 0.22, 0.08, false, 34, 6, true),
                    new LayerHint("forest_bg1", 0, 0, 0.14, 0.05, false, 30, 6, true),
                    new LayerHint("forest_fg", 0, 0, 0.05, 0.02, false, 22, 6),
                    new LayerHint("forest_fg_ground", 0, 0, 0, 0, false, 10, 6)
                }),
            new("stage_fire", "Fire Capitol", "stage_fire_clean", "stage_fire_level", "music_fire",
                "Fire Capitol arena from Rivals of Aether.",
                new[]
                {
                    new LayerHint("fire_bg_base_spr", 0, -20, 0.25, 0.1, false, 35, 8, true),
                    new LayerHint("fire_bg_spr", 0, 0, 0.2, 0.08, false, 30, 5, true, Animate: true),
                    new LayerHint("fire_clean_ground_base_spr", 0, 0, 0, 0, false, 10, 8),
                    new LayerHint("fire_clean_ground_spr", 0, 0, 0, 0, false, 8, 5, false, Animate: true)
                }),
            new("stage_air", "Air Armada", "stage_air_clean", "stage_air_level", "music_air",
                "Sky battleship deck from Rivals of Aether.",
                new[]
                {
                    new LayerHint("air_bg_clouds3", 0, -40, 0.32, 0.10, false, 38, 6, true),
                    new LayerHint("air_bg_clouds2", 0, -20, 0.24, 0.08, false, 36, 6, true),
                    new LayerHint("air_speed_lines_spr", 0, 0, 0.15, 0.05, false, 35, 4, true, Animate: true),
                    new LayerHint("air_smallship_spr", -180, -90, 0.25, 0.1, false, 30, 5, false, Animate: true),
                    new LayerHint("air_bg_clouds1", 0, 0, 0.14, 0.04, false, 26, 6, true),
                    new LayerHint("air_ground_clean_spr", -36, 92, 0, 0, false, 10, 6),
                    new LayerHint("air_flag_spr", 268, -22, 0, 0, false, 12, 5, false, Animate: true),
                    new LayerHint("air_fg_clouds", 0, 40, -0.05, 0, true, -20, 6, true)
                }),
            new("stage_earth", "Rock Wall", "stage_earth_clean", "stage_earth_level", "music_earth",
                "Rock Wall canyon stage from Rivals of Aether.",
                new[]
                {
                    new LayerHint("earthbg_sky", 0, 0, 0.32, 0.10, false, 38, 6, true),
                    new LayerHint("earthbg_treeline", 0, 0, 0.22, 0.07, false, 32, 6, true),
                    new LayerHint("rockwall_trees_base_spr", 0, 0, 0.2, 0.08, false, 30, 6),
                    new LayerHint("rockwall_trees_spr", 0, 0, 0.2, 0.08, false, 28, 6, false, Animate: true),
                    new LayerHint("earthbg_cliffs", 0, 0, 0.12, 0.04, false, 22, 6),
                    new LayerHint("earthbg_clean", 0, 0, 0, 0, false, 10, 6)
                }),
            new("stage_water", "Merchant Port", "stage_water_clean", "stage_water_level", "music_water",
                "Harbor stage from Rivals of Aether.",
                new[]
                {
                    new LayerHint("water_bg_land_spr", 0, 0, 0.25, 0.08, false, 34, 6, true),
                    new LayerHint("water_wave4_spr", 0, 0, 0.2, 0.06, false, 30, 5, true, Animate: true),
                    new LayerHint("water_wave3_spr", 0, 0, 0.15, 0.05, false, 28, 5, true, Animate: true),
                    new LayerHint("water_stage_clean_spr", 0, 0, 0, 0, false, 10, 6),
                    new LayerHint("water_fg_wave_spr", 0, 0, -0.1, 0, true, -20, 5, true, Animate: true)
                }),
            new("stage_smoke", "Blazing Hideout", "stage_smoke_clean", "stage_smoke_level", "music_smoke",
                "Forsburn's Blazing Hideout from Rivals of Aether.",
                new[]
                {
                    new LayerHint("smoke_moon_bg", 0, -30, 0.32, 0.10, false, 38, 6),
                    new LayerHint("smoke_mountains_bg", 0, 0, 0.26, 0.08, false, 34, 6, true),
                    new LayerHint("smoke_village_far_bg", 0, 10, 0.20, 0.06, false, 30, 6, true),
                    new LayerHint("smoke_village_mid_bg", 0, 0, 0.14, 0.04, false, 24, 6),
                    new LayerHint("smoke_smoke_simple_spr", 0, 10, 0.10, 0.03, false, 20, 6, true),
                    new LayerHint("smoke_village_close_bg", 0, 0, 0, 0, false, 10, 6)
                }),
            new("stage_holy", "Tower of Heaven", "stage_holy_clean", "stage_holy_level", "music_holy",
                "Tower of Heaven stage from Rivals of Aether.",
                new[]
                {
                    new LayerHint("holy_sky_bg", 0, 0, 0.3, 0.1, false, 36, 8, true),
                    new LayerHint("holy_clouds_bg2", 0, -20, 0.22, 0.08, false, 32, 8, true),
                    new LayerHint("holy_clouds_bg1", 0, 10, 0.15, 0.05, false, 28, 8, true),
                    new LayerHint("holy_tower_ground_bg1", 0, 0, 0, 0, false, 12, 6)
                }),
            new("stage_mount", "Tempest Peak", "stage_mount_clean", "stage_mount_level", "music_mount",
                "Absa's Tempest Peak from Rivals of Aether.",
                new[]
                {
                    new LayerHint("mount_sky_bg", 0, 0, 0.32, 0.10, false, 38, 6, true),
                    new LayerHint("mount_cloud_4", 0, 0, 0.26, 0.08, false, 34, 6, true),
                    new LayerHint("mount_cloud_3", 0, 0, 0.22, 0.07, false, 32, 6, true),
                    new LayerHint("mount_cloud_2b", 0, 0, 0.2, 0.08, false, 30, 6, true),
                    new LayerHint("mount_cloud_2a", 0, 0, 0.15, 0.06, false, 28, 5, true, Animate: true),
                    new LayerHint("mount_bg_mountains", 0, 0, 0.12, 0.04, false, 22, 6),
                    new LayerHint("mount_stage_bg", 0, 0, 0, 0, false, 12, 6),
                    new LayerHint("mount_stage_fg", 0, 0, 0, 0, false, 10, 6)
                }),
            new("stage_ice", "Frozen Fortress", "stage_ice_clean", "stage_ice_level", "music_ice",
                "Etalus's Frozen Fortress from Rivals of Aether.",
                new[]
                {
                    new LayerHint("ice_sky_bg", 0, 0, 0.3, 0.1, false, 36, 8, true),
                    new LayerHint("ice_clouds", 0, 0, 0.25, 0.08, false, 33, 8, true),
                    new LayerHint("ice_mountains", 0, 0, 0.18, 0.05, false, 30, 8, true),
                    new LayerHint("ice_gate_bg", 0, 0, 0.08, 0.03, false, 24, 6),
                    new LayerHint("ice_water_bg", 0, 0, 0, 0, false, 14, 5),
                    new LayerHint("ice_main_stage", 0, 0, 0, 0, false, 10, 6),
                    new LayerHint("ice_water_fg", 0, 0, -0.05, 0, true, -20, 5)
                }),
            new("stage_sfront", "Aetherial Gates", "stage_sfront_clean", null, "music_sfront",
                "Aetherial Gates stage from Rivals of Aether.",
                new[]
                {
                    new LayerHint("sfront_sky1", 0, -80, 0.3, 0.1, false, 36, 8, true),
                    new LayerHint("sfront_sky2", 0, 0, 0.25, 0.08, false, 34, 8, true),
                    new LayerHint("sfront_sun", 0, -40, 0.28, 0.1, false, 32, 8),
                    new LayerHint("sfront_build", 0, 20, 0.12, 0.04, false, 24, 6),
                    new LayerHint("sfront_g1", 0, 100, 0, 0, false, 10, 6)
                }),
            new("stage_abyss", "Endless Abyss", "stage_abyss_clean", "stage_abyss_level", "music_abyss",
                "The Endless Abyss from Rivals of Aether.",
                new[]
                {
                    new LayerHint("abyss_bg_1a", 0, 0, 0.30, 0.10, false, 38, 6, true),
                    new LayerHint("abyss_bg_1b", 0, 0, 0.24, 0.08, false, 34, 6, true),
                    new LayerHint("abyss_bg_1c", 0, 0, 0.18, 0.06, false, 30, 6, true),
                    new LayerHint("abyss_floor_lava_spr", 0, 0, 0, 0, false, 10, 6, false, Animate: true)
                }),
            new("stage_ori", "Spirit Tree", "stage_ori_clean", "stage_ori_level", "music_guest1",
                "Ori's Spirit Tree stage from Rivals of Aether.",
                new[]
                {
                    new LayerHint("ori_tree_base_spr", 0, 0, 0.2, 0.08, false, 30, 6),
                    new LayerHint("ori_tree_spr", 0, 0, 0.2, 0.08, false, 28, 5, false, Animate: true),
                    new LayerHint("ori_platform_base_spr", 0, 0, 0, 0, false, 12, 6),
                    new LayerHint("ori_platform_spr", 0, 0, 0, 0, false, 10, 5, false, Animate: true)
                }),
            new("stage_gus", "Troupple Pond", "stage_gus_clean", "stage_gus_level", "music_guest2",
                "Shovel Knight's Troupple Pond from Rivals of Aether.",
                new[]
                {
                    new LayerHint("gusto_sky", 0, -40, 0.25, 0.08, false, 34, 8, true),
                    new LayerHint("gusto_wall", 0, 0, 0.12, 0.04, false, 26, 6),
                    new LayerHint("gusto_platforms", 0, 0, 0, 0, false, 10, 6)
                }),
            new("stage_grass", "Forest Floor", "stage_grass_clean", "stage_grass_level", "music_grass",
                "Sylvanos's Forest Floor from Rivals of Aether.",
                new[]
                {
                    new LayerHint("grass_bg3", 0, 0, 0.28, 0.1, false, 34, 6),
                    new LayerHint("grass_bg2", 0, 0, 0.2, 0.06, false, 28, 6),
                    new LayerHint("grass_bg1", 0, 20, 0.1, 0.03, false, 20, 6),
                    new LayerHint("grass_ground", 0, 0, 0, 0, false, 10, 6)
                }),
            new("stage_poison", "Julesvale", "stage_poison_clean", null, "music_poison",
                "Ranno's Julesvale stage from Rivals of Aether.",
                new[]
                {
                    new LayerHint("poison_bg3_spr", 0, 0, 0.25, 0.08, false, 34, 6),
                    new LayerHint("poison_bg2_spr", 0, 0, 0.18, 0.05, false, 28, 6),
                    new LayerHint("poison_bg1_spr", 0, 0, 0.1, 0.03, false, 22, 6),
                    new LayerHint("poison_bg_water_spr", 0, 0, 0, 0, false, 14, 5, false, Animate: true),
                    new LayerHint("poison_bg_plat_spr", 0, 0, 0, 0, false, 10, 6)
                }),
            new("stage_plasma", "Neo Fire Capital", "stage_plasma_clean", null, "music_plasma",
                "Clairen's Neo Fire Capital from Rivals of Aether.",
                new[]
                {
                    new LayerHint("plasma_cloud1_spr", 0, 0, 0.28, 0.08, false, 36, 8, true),
                    new LayerHint("plasma_city_spr", 0, 0, 0.2, 0.06, false, 30, 6),
                    new LayerHint("plasma_tower_spr", 0, 0, 0.12, 0.04, false, 24, 6),
                    new LayerHint("plasma_clean_ground_spr", 0, 0, 0, 0, false, 10, 6)
                }),
            new("stage_steam", "The Swampy Estuary", "stage_steam_clean", "stage_steam_level", "music_steam",
                "Elliana's stage from Rivals of Aether.",
                new[]
                {
                    new LayerHint("steam_bg6", 0, 0, 0.30, 0.10, false, 38, 6, true),
                    new LayerHint("steam_bg5", 0, 0, 0.24, 0.08, false, 34, 6, true),
                    new LayerHint("steam_bg4", 0, 0, 0.18, 0.06, false, 30, 6, true),
                    new LayerHint("steam_bg3", 0, 0, 0.14, 0.04, false, 26, 6, true),
                    new LayerHint("steam_bg2", 0, 0, 0.10, 0.03, false, 22, 6, true),
                    new LayerHint("steam_ground", 0, 0, 0, 0, false, 10, 6),
                    new LayerHint("steam_ground_front", 0, 0, 0, 0, true, -10, 6)
                }),
            new("stage_cavern", "Diamond Grove", "stage_cavern_clean", null, "music_cavern",
                "Diamond Grove stage from Rivals of Aether.",
                new[]
                {
                    new LayerHint("cavern_mist", 0, 0, 0.22, 0.08, false, 32, 6, true),
                    new LayerHint("cavern_top", 0, -40, 0.12, 0.04, false, 24, 6),
                    new LayerHint("cavern_ground", 0, 0, 0, 0, false, 10, 6)
                }),
            new("stage_wsfire", "Neo Blazing Rail", "stage_wsfire_clean", null, "music_wsfire",
                "Mollo's Neo Blazing Rail from Rivals of Aether.",
                new[]
                {
                    new LayerHint("wsfire_sky", 0, 0, 0.28, 0.08, false, 36, 8, true),
                    new LayerHint("wsfire_backcity", 0, 0, 0.2, 0.06, false, 30, 6),
                    new LayerHint("wsfire_backbuildings", 0, 0, 0.15, 0.04, false, 24, 6),
                    new LayerHint("wsfire_wall", 0, 0, 0.08, 0.02, false, 18, 6),
                    new LayerHint("wsfire_ground", -272, 160, 0, 0, false, 10, 6)
                }),
            new("stage_wswater", "Highdive Hideaway", "stage_wswater_clean", null, "music_wswater",
                "Hodan's Highdive Hideaway from Rivals of Aether.",
                new[]
                {
                    new LayerHint("wswater_layer8", 0, 0, 0.28, 0.08, false, 36, 8, true),
                    new LayerHint("wswater_layer5", 0, 0, 0.2, 0.06, false, 30, 6),
                    new LayerHint("wswater_layer2", 0, 0, 0.12, 0.04, false, 22, 6),
                    new LayerHint("wswater_ground", 0, 0, 0, 0, false, 10, 6)
                })
        };

        public static List<RoaWorkshopStageInfo> ScanVanillaStages(
            string? shellRoot = null,
            string? customWorkshopRoot = null)
        {
            var list = new List<RoaWorkshopStageInfo>();
            var roaDir = RoaDataWinReader.FindRoaInstallDirectory(customWorkshopRoot);
            if (string.IsNullOrWhiteSpace(roaDir))
                return list;

            var dataWin = Path.Combine(roaDir, "data.win");
            if (!File.Exists(dataWin))
                return list;

            var installedIds = RoaWorkshopScanner.LoadInstalledRoaIds(shellRoot);
            var previewDir = Path.Combine(ManagerTemp.Root, "roa-vanilla-stage-previews");
            Directory.CreateDirectory(previewDir);

            using var reader = new RoaDataWinReader(dataWin);
            foreach (var def in Catalog)
            {
                if (reader.GetRoom(def.BasicRoom) == null)
                    continue;

                var previewPath = Path.Combine(previewDir, def.Key + ".png");
                if (!File.Exists(previewPath))
                {
                    foreach (var l in def.Layers.Reverse())
                    {
                        if (reader.HasSprite(l.SpriteName) && reader.ExportSpriteFramePng(l.SpriteName, 0, previewPath))
                            break;
                    }
                }

                var musicCount = FindMusicFiles(roaDir, def.MusicPrefix).Count;
                list.Add(new RoaWorkshopStageInfo
                {
                    WorkshopId = "vanilla:" + def.Key,
                    FolderPath = "vanilla:" + def.Key,
                    Name = def.DisplayName,
                    Author = "Dan Fornace (Vanilla RoA)",
                    Description = def.Description,
                    PreviewPath = File.Exists(previewPath) ? previewPath : null,
                    MusicCount = musicCount,
                    HasAetherVariant = !string.IsNullOrWhiteSpace(def.AetherRoom) && reader.GetRoom(def.AetherRoom!) != null,
                    IsVanilla = true,
                    IsAlreadyInstalled = installedIds.Contains("vanilla:" + def.Key)
                });
            }
            return list;
        }

        public static PortedStageSpec ExtractStage(
            string vanillaSourceId,
            string workDir,
            string? displayNameOverride = null,
            string? customWorkshopRoot = null)
        {
            var key = vanillaSourceId.StartsWith("vanilla:", StringComparison.OrdinalIgnoreCase)
                ? vanillaSourceId["vanilla:".Length..]
                : vanillaSourceId;
            var def = Catalog.FirstOrDefault(d => d.Key.Equals(key, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException($"Unknown vanilla RoA stage '{key}'.");

            var roaDir = RoaDataWinReader.FindRoaInstallDirectory(customWorkshopRoot)
                ?? throw new DirectoryNotFoundException("Rivals of Aether Steam installation (data.win) was not found.");

            using var reader = new RoaDataWinReader(Path.Combine(roaDir, "data.win"));
            var procDir = Path.Combine(workDir, "roa_vanilla_proc");
            Directory.CreateDirectory(procDir);

            var displayName = !string.IsNullOrWhiteSpace(displayNameOverride) ? displayNameOverride!.Trim() : def.DisplayName;
            var spec = ExtractRoomLayout(reader, def, def.BasicRoom, displayName, procDir, "van_basic");

            if (!string.IsNullOrWhiteSpace(def.AetherRoom) && reader.GetRoom(def.AetherRoom!) != null)
            {
                var aetherSpec = ExtractRoomLayout(reader, def, def.AetherRoom!, displayName, procDir, "van_aether");
                spec.AetherLayout = new PortedStageAlternateLayout
                {
                    SolidTerrainMask = aetherSpec.SolidTerrainMask,
                    BackdropColorRgb = aetherSpec.BackdropColorRgb
                };
                spec.AetherLayout.SoftPlatformMasks.AddRange(aetherSpec.SoftPlatformMasks);
                spec.AetherLayout.Ledges.AddRange(aetherSpec.Ledges);
                spec.AetherLayout.WorldSprites.AddRange(aetherSpec.WorldSprites);
            }

            var musicIdx = 0;
            foreach (var soundName in new[] { $"{def.MusicPrefix}_loop", $"{def.MusicPrefix}_loop_2", $"{def.MusicPrefix}_loop_3", $"{def.MusicPrefix}_loop_4", def.MusicPrefix })
            {
                var bytes = reader.ExtractSoundBytes(soundName, out var ext);
                if (bytes != null && bytes.Length > 16384)
                {
                    var outFile = Path.Combine(procDir, $"{soundName}{ext}");
                    File.WriteAllBytes(outFile, bytes);
                    spec.MusicTracks.Add(new PortedAudioTrack
                    {
                        FilePath = outFile,
                        Title = musicIdx == 0 ? displayName : $"{displayName} ({musicIdx + 1})"
                    });
                    musicIdx++;
                }
            }
            if (spec.MusicTracks.Count == 0)
            {
                foreach (var (file, idx) in FindMusicFiles(roaDir, def.MusicPrefix).Select((f, i) => (f, i)))
                {
                    if (new FileInfo(file).Length <= 16384) continue;
                    spec.MusicTracks.Add(new PortedAudioTrack
                    {
                        FilePath = file,
                        Title = idx == 0 ? displayName : $"{displayName} ({idx + 1})"
                    });
                }
            }

            return spec;
        }

        private static PortedStageSpec ExtractRoomLayout(
            RoaDataWinReader reader,
            VanillaStageDef def,
            string roomName,
            string displayName,
            string procDir,
            string tagPrefix)
        {
            var room = reader.GetRoom(roomName)
                ?? throw new InvalidOperationException($"Vanilla RoA room '{roomName}' not found in data.win.");
            var objs = reader.ReadRoomObjects(roomName);
            const double scale = RoaStageParser.RoaToSsf2Scale * 0.5; // Vanilla room coords are 2x RoA Workshop grid coords (1280x720 = 2 * 640x360)
            var cx = room.Width * 0.5;
            var cy = room.Height * 0.5;
            double ToX(double rx) => (rx - cx) * scale;
            double ToY(double ry) => (ry - cy) * scale;

            var solids = new List<Rectangle>();
            var plats = new List<Rectangle>();
            var spawns = new List<PortedSpawnPoint>();
            var extraVisuals = new List<(string SpriteName, double X, double Y, double ScaleX, double ScaleY, double Depth)>();

            foreach (var o in objs)
            {
                if (o.ObjectName.Equals("solid_32_obj", StringComparison.OrdinalIgnoreCase)
                    || o.ObjectName.Equals("tall_block_obj", StringComparison.OrdinalIgnoreCase))
                {
                    var w = (int)Math.Max(16, Math.Round(32.0 * o.ScaleX));
                    var h = (int)Math.Max(16, Math.Round(32.0 * o.ScaleY));
                    solids.Add(new Rectangle(o.X, o.Y, w, h));
                }
                else if (o.ObjectName.Equals("jumpthrough_32_obj", StringComparison.OrdinalIgnoreCase))
                {
                    var w = (int)Math.Max(32, Math.Round(32.0 * o.ScaleX));
                    plats.Add(new Rectangle(o.X, o.Y, w, 12));
                }
                else if (o.ObjectName.Equals("oPlayer", StringComparison.OrdinalIgnoreCase))
                {
                    spawns.Add(new PortedSpawnPoint(ToX(o.X), ToY(o.Y), ToX(o.X) > 0));
                }
                else if (o.SpriteName.EndsWith("_plat_spr", StringComparison.OrdinalIgnoreCase)
                    && !def.Layers.Any(l => l.SpriteName.Equals(o.SpriteName, StringComparison.OrdinalIgnoreCase)))
                {
                    extraVisuals.Add((o.SpriteName, o.X, o.Y, o.ScaleX, o.ScaleY, o.Depth));
                }
            }

            if (solids.Count == 0)
                solids.Add(new Rectangle((int)(cx - 256), (int)(cy + 96), 512, 160));

            var playLeft = solids.Min(r => ToX(r.Left));
            var playRight = solids.Max(r => ToX(r.Right));
            var playTop = plats.Count > 0 ? Math.Min(solids.Min(r => ToY(r.Top)), plats.Min(p => ToY(p.Top))) : solids.Min(r => ToY(r.Top));
            var mainFloorY = solids.Min(r => ToY(r.Top));

            var roomW = room.Width * scale;
            var roomH = room.Height * scale;
            var fixedCamH = Math.Min(540.0 * scale, Math.Min(roomH, roomW * (9.0 / 16.0)));
            var fixedCamW = fixedCamH * (16.0 / 9.0);
            var targetHomeY = mainFloorY - fixedCamH * 0.35;
            if (mainFloorY - playTop > fixedCamH * 0.55)
                targetHomeY = Math.Min(targetHomeY, (playTop + mainFloorY) * 0.5 - 18.0);
            var minHomeY = -roomH * 0.5 + fixedCamH * 0.5;
            var maxHomeY = Math.Max(minHomeY, roomH * 0.5 - fixedCamH * 0.5);
            var homeY = Math.Clamp(targetHomeY, minHomeY, maxHomeY);
            var camBot = Math.Min(roomH * 0.5 + 40.0, Math.Max(homeY + fixedCamH * 0.5 + 95.0, mainFloorY + Math.Max(165.0, fixedCamH * 0.40)));
            var camTop = Math.Max(-roomH * 0.5, Math.Min(homeY - fixedCamH * 0.5 - 150.0, playTop - 280.0));
            if (camBot - camTop < fixedCamH)
            {
                fixedCamH = Math.Max(180.0, camBot - camTop);
                fixedCamW = fixedCamH * (16.0 / 9.0);
                homeY = Math.Clamp(homeY, camTop + fixedCamH * 0.5, camBot - fixedCamH * 0.5);
            }

            var spec = new PortedStageSpec
            {
                SourceId = CrusadeStageParser.SanitizeId(displayName),
                DisplayName = displayName,
                Author = "Dan Fornace (Vanilla RoA)",
                Description = def.Description,
                SourceKind = ExternalStageSourceKind.RivalsOfAether,
                CameraBounds = new RectD(-roomW * 0.5, camTop, roomW, camBot - camTop),
                CameraCenterY = homeY,
                DeathBounds = new RectD(-roomW * 0.5 - 165.0, -roomH * 0.5 - 165.0, roomW + 330.0, roomH + 300.0),
                SmashBallBounds = new RectD(playLeft - 40.0, playTop - 130.0, Math.Max(320.0, playRight - playLeft + 80.0), Math.Max(220.0, mainFloorY - playTop + 180.0)),
                MinZoomHeight = fixedCamH,
                LockCameraZoom = true,
                FixedCameraWidth = fixedCamW,
                FixedCameraHeight = fixedCamH
            };

            if (spawns.Count >= 4)
            {
                spec.Spawns.AddRange(spawns.Take(4));
            }
            else
            {
                double[] xs = { -110, 110, -45, 45 };
                for (var i = 0; i < 4; i++)
                    spec.Spawns.Add(i < spawns.Count ? spawns[i] : new PortedSpawnPoint(xs[i], mainFloorY, xs[i] > 0));
            }
            double[] rxOff = { -45, 45, -15, 15 };
            for (var i = 0; i < 4; i++)
                spec.Respawns.Add(new PortedSpawnPoint(rxOff[i], mainFloorY - 90.0));

            // Solid terrain mask bitmap
            var minX = Math.Max(0, solids.Min(s => s.Left));
            var minY = Math.Max(0, solids.Min(s => s.Top));
            var maxX = Math.Min(room.Width, solids.Max(s => s.Right));
            var maxY = Math.Min(room.Height, solids.Max(s => s.Bottom));
            var sw = Math.Max(16, maxX - minX);
            var sh = Math.Max(16, maxY - minY);
            var solidPath = Path.Combine(procDir, $"{tagPrefix}_solid.png");
            using (var sbmp = new Bitmap(sw, sh, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(sbmp))
                {
                    g.Clear(Color.Transparent);
                    using var brush = new SolidBrush(Color.White);
                    foreach (var r in solids)
                        g.FillRectangle(brush, r.X - minX, r.Y - minY, r.Width, r.Height);
                }
                sbmp.Save(solidPath, ImageFormat.Png);
            }
            spec.SolidTerrainMask = new PortedMaskImage
            {
                PngPath = solidPath,
                X = ToX(minX),
                Y = ToY(minY),
                ScaleX = scale,
                ScaleY = scale
            };

            // Auto-ledges on top outer corners of primary solid surfaces
            foreach (var r in solids.Where(s => s.Width >= 96))
            {
                spec.Ledges.Add(new PortedLedge(ToX(r.Left), ToY(r.Top), false));
                spec.Ledges.Add(new PortedLedge(ToX(r.Right), ToY(r.Top), true));
            }

            // Soft platforms
            for (var i = 0; i < plats.Count; i++)
            {
                var p = plats[i];
                var pPath = Path.Combine(procDir, $"{tagPrefix}_plat_{i}.png");
                using (var pb = new Bitmap(Math.Max(16, p.Width), 12, PixelFormat.Format32bppArgb))
                {
                    using (var g = Graphics.FromImage(pb)) g.Clear(Color.White);
                    pb.Save(pPath, ImageFormat.Png);
                }
                spec.SoftPlatformMasks.Add(new PortedMaskImage
                {
                    PngPath = pPath,
                    X = ToX(p.X),
                    Y = ToY(p.Y),
                    ScaleX = scale,
                    ScaleY = scale
                });
            }

            // Visual layers from curated hints + static platform room sprites
            var sprIdx = 0;
            var playCenterX = (playLeft + playRight) * 0.5;
            void ExportVisual(string spriteName, double roomX, double roomY, double sx, double sy, double parX, double parY, bool fg, double depth, int ticks, bool tileX, bool centerInRoom, bool animate)
            {
                var rawPath = Path.Combine(procDir, $"{tagPrefix}_raw_{sprIdx}.png");
                if (!reader.ExportSpriteStripPng(spriteName, rawPath, out var fc, out var fw, out var fh, out var ox, out var oy, maxFrames: animate ? 16 : 1))
                    return;
                var norm = StageImageProcessor.NormalizeSprite(rawPath, procDir, $"{tagPrefix}_s_{sprIdx++}", fc, pixelUpscale: 2);
                var drawScaleX = RoaStageParser.RoaToSsf2Scale * sx * (fw >= 960 ? 0.5 : 1.0);
                var drawScaleY = RoaStageParser.RoaToSsf2Scale * sy * (fh >= 540 ? 0.5 : 1.0);
                double wx, wy;
                if (centerInRoom && Math.Abs(depth - 10) <= 2 && Math.Abs(roomX) < 0.1 && Math.Abs(roomY) < 0.1)
                {
                    // Anchor ground art directly to the room's solid floor top-edge and horizontal center
                    wx = playCenterX - fw * drawScaleX * 0.5;
                    wy = mainFloorY - (oy > 0 ? oy * drawScaleY : 0);
                }
                else
                {
                    wx = centerInRoom ? (ToX(cx + roomX) - fw * drawScaleX * 0.5) : ToX(roomX - ox * sx * 2.0);
                    wy = centerInRoom ? (ToY(cy + roomY) - fh * drawScaleY * 0.5) : ToY(roomY - oy * sy * 2.0);
                }
                spec.WorldSprites.Add(new PortedWorldSprite
                {
                    PngPath = norm.PngPath,
                    ExtraStripPngPaths = norm.ExtraStripPngPaths,
                    FrameCount = norm.FrameCount,
                    FrameWidth = norm.FrameWidth,
                    FrameHeight = norm.FrameHeight,
                    FramesPerChunk = norm.FramesPerChunk,
                    TicksPerFrame = (!animate || fc <= 1) ? 999999 : ticks,
                    X = wx,
                    Y = wy,
                    ScaleX = drawScaleX / norm.PixelScale,
                    ScaleY = drawScaleY / norm.PixelScale,
                    Alpha = 1.0,
                    ParallaxX = parX,
                    ParallaxY = parY,
                    TileX = tileX,
                    Foreground = fg,
                    DepthOrder = depth
                });
            }

            foreach (var h in def.Layers)
                ExportVisual(h.SpriteName, h.OffsetX, h.OffsetY, 1.0, 1.0, h.ParallaxX, h.ParallaxY, h.Foreground, h.Depth, h.AnimTicks, h.TileX, centerInRoom: true, animate: h.Animate);

            foreach (var ev in extraVisuals)
                ExportVisual(ev.SpriteName, ev.X, ev.Y, ev.ScaleX, ev.ScaleY, 0, 0, ev.Depth < 0, ev.Depth + 5, 6, false, centerInRoom: false, animate: false);

            spec.WorldSprites.Sort((a, b) => b.DepthOrder.CompareTo(a.DepthOrder));
            if (spec.WorldSprites.Count > 0)
            {
                try
                {
                    using var b = new Bitmap(spec.WorldSprites[0].PngPath);
                    var px = b.GetPixel(Math.Min(b.Width - 1, b.Width / 2), Math.Min(b.Height - 1, 2));
                    if (px.A > 200)
                        spec.BackdropColorRgb = (uint)((px.R << 16) | (px.G << 8) | px.B);
                }
                catch { }
            }

            return spec;
        }

        private static readonly Dictionary<int, (string Prefix, string Title)> BgmIdMap = new()
        {
            [1] = ("music_tree", "Treetop Lodge (Rivals of Aether)"),
            [2] = ("music_fire", "Fire Capitol (Rivals of Aether)"),
            [3] = ("music_air", "Air Armada (Rivals of Aether)"),
            [4] = ("music_earth", "Rock Wall (Rivals of Aether)"),
            [5] = ("music_water", "Merchant Port (Rivals of Aether)"),
            [6] = ("music_smoke", "Blazing Hideout (Rivals of Aether)"),
            [7] = ("music_lightning", "Tempest Peak (Rivals of Aether)"),
            [8] = ("music_holy", "Tower of Heaven (Rivals of Aether)"),
            [9] = ("music_ice", "Frozen Fortress (Rivals of Aether)"),
            [10] = ("music_gates", "Aetherial Gates (Rivals of Aether)"),
            [11] = ("music_abyss", "Endless Abyss (Rivals of Aether)"),
            [12] = ("music_guest1", "The Forest Floor (Rivals of Aether)"),
            [13] = ("music_guest2", "Troupple Pond (Rivals of Aether)"),
            [14] = ("music_plasma", "Julesvale (Rivals of Aether)"),
            [15] = ("music_poison", "Swampy Estuary (Rivals of Aether)"),
            [16] = ("music_grass", "Forest Floor (Rivals of Aether)"),
            [17] = ("music_steam", "Neo Fire Capitol (Rivals of Aether)"),
            [18] = ("music_ring", "Frozen Gates (Rivals of Aether)"),
            [19] = ("music_cavern", "Rock Wall Cavern (Rivals of Aether)"),
            [20] = ("music_sfront", "Spirit Tree (Rivals of Aether)"),
            [21] = ("music_grid", "The Grid (Rivals of Aether)"),
            [22] = ("music_tether", "Tetherball (Rivals of Aether)"),
            [23] = ("music_wsfire", "Workshop Fire (Rivals of Aether)"),
            [24] = ("music_wswater", "Workshop Water (Rivals of Aether)"),
            [25] = ("music_wsair", "Workshop Air (Rivals of Aether)"),
            [26] = ("music_wsearth", "Workshop Earth (Rivals of Aether)"),
            [27] = ("music_creatures", "Creatures of Aether (Rivals of Aether)"),
            [28] = ("music_dungeons", "Dungeons of Aether (Rivals of Aether)"),
            [29] = ("music_holy2nd", "Tower of Heaven Alt (Rivals of Aether)"),
            [60] = ("music_grid", "The Grid (Rivals of Aether)")
        };

        /// <summary>
        /// Extracts a vanilla Rivals of Aether BGM track for a Workshop stage's <c>bgm_id</c>
        /// from the local Steam install's <c>data.win</c>/<c>audiogroup2.dat</c>.
        /// </summary>
        public static string? TryExtractVanillaBgmOgg(int bgmId, string outDir, out string title)
        {
            title = "";
            if (bgmId <= 0)
                return null;
            var roaDir = RoaDataWinReader.FindRoaInstallDirectory();
            if (string.IsNullOrWhiteSpace(roaDir))
                return null;
            var dataWin = Path.Combine(roaDir, "data.win");
            if (!File.Exists(dataWin))
                return null;

            if (!BgmIdMap.TryGetValue(bgmId, out var entry))
                entry = ("music_grid", "Rivals of Aether Stage Theme");

            title = entry.Title;
            try
            {
                using var reader = new RoaDataWinReader(dataWin);
                var bytes = reader.ExtractSoundBytes(entry.Prefix + "_loop_i", out var ext);
                if (bytes != null && bytes.Length > 32768)
                {
                    Directory.CreateDirectory(outDir);
                    var dest = Path.Combine(outDir, entry.Prefix + (string.IsNullOrWhiteSpace(ext) ? ".ogg" : ext));
                    File.WriteAllBytes(dest, bytes);
                    return dest;
                }
            }
            catch { }

            var loose = Path.Combine(roaDir, entry.Prefix + "_loop.ogg");
            if (File.Exists(loose) && new FileInfo(loose).Length > 32768)
                return loose;

            return null;
        }

        private static List<string> FindMusicFiles(string roaDir, string musicPrefix)
        {
            var tracks = new List<string>();
            if (string.IsNullOrWhiteSpace(musicPrefix) || !Directory.Exists(roaDir))
                return tracks;

            var primary = Path.Combine(roaDir, musicPrefix + "_loop.ogg");
            if (File.Exists(primary) && new FileInfo(primary).Length > 32768)
                tracks.Add(primary);
            for (var i = 2; i <= 6; i++)
            {
                var extra = Path.Combine(roaDir, $"{musicPrefix}_loop_{i}.ogg");
                if (File.Exists(extra) && new FileInfo(extra).Length > 32768)
                    tracks.Add(extra);
            }
            if (tracks.Count == 0)
            {
                var dataWin = Path.Combine(roaDir, "data.win");
                if (File.Exists(dataWin))
                {
                    try
                    {
                        using var reader = new RoaDataWinReader(dataWin);
                        var bytes = reader.ExtractSoundBytes(musicPrefix + "_loop_i", out var ext);
                        if (bytes != null && bytes.Length > 32768)
                        {
                            var tmpDir = Path.Combine(Path.GetTempPath(), "ssf2mm-roa-bgm");
                            Directory.CreateDirectory(tmpDir);
                            var dest = Path.Combine(tmpDir, musicPrefix + (string.IsNullOrWhiteSpace(ext) ? ".ogg" : ext));
                            File.WriteAllBytes(dest, bytes);
                            tracks.Add(dest);
                        }
                    }
                    catch { }
                }
            }
            return tracks;
        }
    }
}
