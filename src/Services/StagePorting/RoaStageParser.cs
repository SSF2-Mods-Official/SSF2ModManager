using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace SSF2ModManager.Services.StagePorting
{
    /// <summary>
    /// Parses a Rivals of Aether Workshop stage folder (<c>config.ini</c> + <c>sprites/</c> + <c>sounds/</c>)
    /// into <see cref="PortedStageSpec"/> in Basic (No Hazards) mode.
    /// </summary>
    public static class RoaStageParser
    {
        public const double RoaToSsf2Scale = 1.75;
        public const double GmlToSsf2Scale = RoaToSsf2Scale * 0.5;
        public const int SubTilePx = 16;

        private static readonly Regex StripRegex = new(@"_strip(\d+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex MusicNamedRegex = new(@"^(music_loop|music_track)(\d*)\.ogg$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex SongNameArrayRegex = new(@"(?:song_name_array|music_names|track_names|song_titles|music_title_array|song_names)\s*\[\s*(\d+)\s*\]\s*=\s*""([^""]+)""", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex MusicFilesListRegex = new(@"music_files\s*=\s*\[([^\]]+)\]", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);
        private static readonly Regex MusicTitlesListRegex = new(@"(?:music_titles|music_names|track_names|song_titles|song_names)\s*=\s*\[([^\]]+)\]", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);
        private static readonly Regex QuotedStringRegex = new(@"""([^""]*)""", RegexOptions.Compiled);
        private static readonly Regex SetBgDataRegex = new(@"set_bg_data\s*\(\s*(\d+)\s*,\s*([A-Za-z0-9_]+)\s*,\s*([-+]?\d+(?:\.\d+)?)\s*\)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex SpriteOffsetRegex = new(@"sprite_change_offset\s*\(\s*\(?\s*""([^""]+)""\s*\)?\s*,\s*([^,\)]+)\s*,\s*([^\)]+)\s*\)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex LocalNumAssignRegex = new(@"(?:^|;)\s*(?:var\s+)?([A-Za-z_]\w*)\s*=\s*([-+]?\d+(?:\.\d+)?)\s*(?=;|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex SpriteGetRegex = new(@"sprite_index\s*=\s*(?:sprite_get|asset_get)\s*\(\s*""([^""]+)""\s*\)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex IsAetherIfRegex = new(@"^if\s*\(?\s*(!\s*)?is_aether_stage\s*\(\s*\)\s*\)?\s*(.*)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex RandomFuncRegex = new(@"random_func\s*\([^)]*\)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex VarAssignRegex = new(@"^([A-Za-z_]\w*)\s*=\s*(.+)$", RegexOptions.Compiled);
        private static readonly Regex IfEqRegex = new(@"^if\s*\(?\s*([A-Za-z_]\w*)\s*==\s*([-+]?\d+)\s*\)?\s*(.*)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private sealed class LayerOverride
        {
            public double? X { get; set; }
            public double? Y { get; set; }
            public double? ParallaxX { get; set; }
            public double? ParallaxY { get; set; }
            public double? AutoScrollX { get; set; }
            public double? AutoScrollY { get; set; }
        }

        private static int RoaAnimTicks(int animSpd) =>
            animSpd <= 0 ? 999999 : Math.Max(1, (int)Math.Round(50.0 / animSpd));

        public static bool HasVisualAetherVariant(string stageDir)
        {
            var cfgPath = Path.Combine(stageDir, "config.ini");
            if (!File.Exists(cfgPath))
                return false;
            var ini = ParseIni(File.ReadAllText(cfgPath));
            var aTiles = GetStr(GetSec(ini, "a_data"), "tiles", "");
            if (string.IsNullOrWhiteSpace(aTiles) || !aTiles.Any(c => c != '0'))
                return false;
            var spritesDir = Path.Combine(stageDir, "sprites");
            if (!Directory.Exists(spritesDir))
                return false;
            return Directory.GetFiles(spritesDir, "a_*.png", SearchOption.TopDirectoryOnly)
                .Any(f =>
                {
                    var name = Path.GetFileName(f);
                    return name.StartsWith("a_ground", StringComparison.OrdinalIgnoreCase)
                        || name.StartsWith("a_bg", StringComparison.OrdinalIgnoreCase)
                        || name.StartsWith("a_fg", StringComparison.OrdinalIgnoreCase);
                });
        }

        public static List<DetectedExternalStage> DetectStages(string extractedRoot)
        {
            var list = new List<DetectedExternalStage>();
            if (string.IsNullOrWhiteSpace(extractedRoot) || !Directory.Exists(extractedRoot))
                return list;

            foreach (var cfg in Directory.GetFiles(extractedRoot, "config.ini", SearchOption.AllDirectories))
            {
                var dir = Path.GetDirectoryName(cfg)!;
                var ini = ParseIni(File.ReadAllText(cfg));
                if (!ini.TryGetValue("general", out var gen))
                    continue;
                if (!gen.TryGetValue("type", out var t) || t.Trim() != "2")
                    continue;

                var name = gen.TryGetValue("name", out var n) && !string.IsNullOrWhiteSpace(n)
                    ? n.Trim()
                    : Path.GetFileName(dir);
                var author = gen.TryGetValue("author", out var a) ? a.Trim() : null;
                var desc = gen.TryGetValue("description", out var d) ? d.Trim() : null;

                list.Add(new DetectedExternalStage
                {
                    Kind = ExternalStageSourceKind.RivalsOfAether,
                    SourceId = CrusadeStageParser.SanitizeId(name),
                    DisplayName = name,
                    HasExplicitName = true,
                    RootPath = dir,
                    PreviewPath = FindPreviewPath(dir),
                    Author = author,
                    Description = desc
                });
            }
            return list;
        }

        public static PortedStageSpec Parse(
            string stageDir,
            string workDir,
            string? displayNameOverride = null,
            bool useAetherVariant = false)
        {
            var cfgPath = Path.Combine(stageDir, "config.ini");
            if (!File.Exists(cfgPath))
                throw new FileNotFoundException("Rivals of Aether config.ini was not found.", cfgPath);

            var ini = ParseIni(File.ReadAllText(cfgPath));
            var gen = GetSec(ini, "general");
            var param = new Dictionary<string, string>(GetSec(ini, "param"), StringComparer.OrdinalIgnoreCase);
            if (useAetherVariant)
            {
                foreach (var kv in GetSec(ini, "a_param"))
                    param[kv.Key] = kv.Value;
            }
            var data = useAetherVariant && ini.TryGetValue("a_data", out var aDataSec) && !string.IsNullOrWhiteSpace(GetStr(aDataSec, "tiles", ""))
                ? aDataSec
                : GetSec(ini, "data");

            var rawName = GetStr(gen, "name", Path.GetFileName(stageDir));
            var displayName = !string.IsNullOrWhiteSpace(displayNameOverride) ? displayNameOverride!.Trim() : rawName;
            var sourceId = CrusadeStageParser.SanitizeId(displayName);

            var gw = Math.Clamp(GetInt(param, "grid_width", 20), 8, 64);
            var gh = Math.Clamp(GetInt(param, "grid_height", 11), 6, 40);
            var cols = gw * 2;
            var rows = gh * 2;
            var gridW = cols * SubTilePx;
            var gridH = rows * SubTilePx;
            var centerX = gridW * 0.5;
            var centerY = gridH * 0.5;

            double ToSsf2X(double gx) => (gx - centerX) * RoaToSsf2Scale;
            double ToSsf2Y(double gy) => (gy - centerY) * RoaToSsf2Scale;

            var roomW = gridW * RoaToSsf2Scale;
            var roomH = gridH * RoaToSsf2Scale;
            var camBounds = new RectD(-roomW * 0.5, -roomH * 0.5, roomW, roomH);
            var targetViewH = 540.0 * GmlToSsf2Scale;
            var fixedCamH = Math.Min(targetViewH, Math.Min(roomH, roomW * (9.0 / 16.0)));
            var fixedCamW = fixedCamH * (16.0 / 9.0);

            var tiles = GetStr(data, "tiles", "");
            var (playLeft, playRight, playTop, mainFloorY) = ComputePlayableEnvelope(tiles, cols, rows, centerX, centerY);

            var bzSide = Math.Max(30.0, GetDouble(param, "blastzone_side", 50));
            var bzTop = Math.Max(30.0, GetDouble(param, "blastzone_top", 50));
            var bzBot = Math.Max(30.0, GetDouble(param, "blastzone_bottom", 80));

            var deathPadSide = Math.Clamp(145.0 + (bzSide - 50.0) * 1.1, 130.0, 210.0);
            var deathPadTop = Math.Clamp(145.0 + (bzTop - 50.0) * 1.0, 125.0, 195.0);
            var deathPadBot = Math.Clamp(120.0 + (bzBot - 80.0) * 0.8, 105.0, 160.0);

            var deathLeft = Math.Min(camBounds.X - deathPadSide, playLeft - 340.0);
            var deathRight = Math.Max(camBounds.X + camBounds.Width + deathPadSide, playRight + 340.0);
            var deathTop = Math.Min(camBounds.Y - deathPadTop, playTop - 280.0);
            var deathBot = Math.Max(camBounds.Y + camBounds.Height + deathPadBot, mainFloorY + 280.0);

            var deathBounds = new RectD(
                deathLeft,
                deathTop,
                deathRight - deathLeft,
                deathBot - deathTop);

            var smashBallBounds = new RectD(
                playLeft - 40.0,
                playTop - 130.0,
                Math.Max(320.0, (playRight - playLeft) + 80.0),
                Math.Max(220.0, (mainFloorY - playTop) + 180.0));

            var spec = new PortedStageSpec
            {
                SourceId = sourceId,
                DisplayName = displayName,
                Author = GetStr(gen, "author", ""),
                Description = GetStr(gen, "description", ""),
                SourceKind = ExternalStageSourceKind.RivalsOfAether,
                CameraBounds = camBounds,
                DeathBounds = deathBounds,
                SmashBallBounds = smashBallBounds,
                MinZoomHeight = fixedCamH,
                LockCameraZoom = true,
                FixedCameraWidth = fixedCamW,
                FixedCameraHeight = fixedCamH,
                ForceAetherMode = useAetherVariant,
                PreviewImagePath = FindPreviewPath(stageDir)
            };

            // Spawns
            for (var p = 1; p <= 4; p++)
            {
                var px = GetDouble(param, $"p{p}_x", p % 2 == 1 ? 70 : 98);
                var py = GetDouble(param, $"p{p}_y", 53);
                var subCol = cols * 0.5 + (px - 84.0) * 0.5;
                var subRow = rows * 0.5 + (py - 45.0) * 0.5;
                var sx = ToSsf2X(subCol * SubTilePx);
                var sy = ToSsf2Y(subRow * SubTilePx);
                spec.Spawns.Add(new PortedSpawnPoint(sx, sy, FaceLeft: sx > 0));
            }

            // Respawns
            var respH = GetDouble(param, "respawn_height", 43);
            var respSubRow = rows * 0.5 + (respH - 45.0) * 0.5;
            var respY = ToSsf2Y(respSubRow * SubTilePx);
            double[] respOffsets = { -45, 45, -15, 15 };
            for (var p = 0; p < 4; p++)
                spec.Respawns.Add(new PortedSpawnPoint(respOffsets[p], respY));

            var procDir = Path.Combine(workDir, "roa_proc");
            Directory.CreateDirectory(procDir);

            // Tile collision + auto-ledges
            BuildTilesAndLedges(tiles, cols, rows, centerX, centerY, deathLeft, deathRight, procDir, "roa",
                m => spec.SolidTerrainMask = m, spec.Ledges, spec.SoftPlatformMasks);

            // Sprites & Layers
            var hasGmlScripts = Directory.Exists(Path.Combine(stageDir, "scripts"))
                && Directory.GetFiles(Path.Combine(stageDir, "scripts"), "*.gml", SearchOption.TopDirectoryOnly).Length > 0;
            var loadOverrides = ParseLoadGmlOverrides(stageDir, useAetherVariant, out var spriteOffsets);
            var spritesDir = Path.Combine(stageDir, "sprites");
            if (Directory.Exists(spritesDir))
            {
                BuildVisualLayers(ini, spritesDir, loadOverrides, useAetherVariant, hasGmlScripts, centerX, centerY, procDir, "roa",
                    spec.WorldSprites, ToSsf2X, ToSsf2Y);

                // Stage Articles [obj*] (also tagged ManagedByGml when GML program is present)
                ParseStageArticles(stageDir, ini, spriteOffsets, useAetherVariant, cols, rows, centerX, centerY, procDir, spec);

                // Sort back-to-front (higher DepthOrder draws further back)
                spec.WorldSprites.Sort((a, b) => b.DepthOrder.CompareTo(a.DepthOrder));

                // Sample backdrop fill from backmost non-foreground layer
                spec.BackdropColorRgb = SampleBackdropColor(spec.WorldSprites);
            }

            // Basic / Stage Creator mode (advanced_mode="0"): no custom sprites folder —
            // render clean Stage Creator grid backdrop + beveled tile visuals directly from the tile grid
            if (spec.WorldSprites.Count == 0 && !string.IsNullOrWhiteSpace(tiles))
            {
                BuildBasicModeVisuals(tiles, cols, rows, centerX, centerY, procDir, "roa_basic", spec);
            }

            // Universal GML scripts, named article sprites, dynamic platforms & custom stage SFX
            var roaRoomW = cols * 32.0;
            var roaRoomH = rows * 32.0;
            var gmlProg = RoaGmlParser.CompileStageScripts(
                stageDir, spriteOffsets, out var refPlatSprites, out var hudMusicArticles);
            var unsupportedHazardCalls = RoaGmlParser.FindUnsupportedHazardCalls(gmlProg);
            var hazardsAutoDisabled = unsupportedHazardCalls.Count > 0;
            if (hazardsAutoDisabled)
            {
                DebugLogger.Log($"[roa_stage] auto-disabling Aether hazards for '{rawName}' — unsupported GML: {string.Join(", ", unsupportedHazardCalls)}");
                gmlProg = null;
            }
            if (gmlProg != null)
            {
                PackNamedArticleSprites(stageDir, spriteOffsets, procDir, spec);
                AttachGmlRuntimeMetadata(gmlProg, ini, hudMusicArticles, refPlatSprites, cols, rows, roaRoomW, roaRoomH, spec);
                spec.RoaGmlProgram = gmlProg;
            }

            // Dual-layout: when parsing Basic mode, also pack Aether layout if present so Hazards ON swaps seamlessly
            if (!useAetherVariant && !hazardsAutoDisabled && HasAetherContent(stageDir, ini))
            {
                var hasDynamicSolidArticles = refPlatSprites.Any(s => s.StartsWith("solid", StringComparison.OrdinalIgnoreCase));
                spec.AetherLayout = BuildAetherAlternateLayout(
                    stageDir, ini, param, cols, rows, centerX, centerY, roomW, procDir, ToSsf2X, ToSsf2Y, hasDynamicSolidArticles, hasGmlScripts);
            }

            // Music tracks (custom sounds/ first, then vanilla RoA bgm_id fallback from local RoA install)
            foreach (var track in FindMusicTracks(stageDir, rawName))
                spec.MusicTracks.Add(track);
            if (spec.MusicTracks.Count == 0)
            {
                var bgmId = (int)Math.Round(GetDouble(param, "bgm_id", 0));
                if (bgmId > 0)
                {
                    var bgmPath = RoaVanillaStageExtractor.TryExtractVanillaBgmOgg(bgmId, procDir, out var bgmTitle);
                    if (!string.IsNullOrWhiteSpace(bgmPath))
                    {
                        spec.MusicTracks.Add(new PortedAudioTrack
                        {
                            FilePath = bgmPath,
                            Title = string.IsNullOrWhiteSpace(bgmTitle) ? rawName : bgmTitle
                        });
                    }
                }
            }

            // RoA-style camera bounds: floor ~68-70% down viewport so upper art/clouds show and bottom void stays hidden
            var roomTop = -roomH * 0.5;
            var roomBot = roomH * 0.5;
            var roaVisualRoomBot = roomBot - 14.0;

            var hasVerticallyTiledBg = spec.WorldSprites.Any(ws => !ws.Foreground && !ws.ManagedByGml && ws.TileY);
            var visualBot = roaVisualRoomBot;
            if (!hasVerticallyTiledBg)
            {
                var fullLayers = spec.WorldSprites
                    .Where(ws => !ws.Foreground && !ws.ManagedByGml && !ws.TileY
                                 && (ws.RoaLayerIndex == 7
                                     || ws.FrameWidth * Math.Abs(ws.ScaleX) >= fixedCamW * 0.75
                                     || ws.FrameHeight * Math.Abs(ws.ScaleY) >= fixedCamH * 0.65))
                    .ToList();
                if (fullLayers.Count > 0)
                {
                    var maxBackdropBot = fullLayers.Max(ws => ws.Y + ws.FrameHeight * Math.Abs(ws.ScaleY));
                    visualBot = Math.Min(roaVisualRoomBot, maxBackdropBot);
                }
            }

            var targetHomeY = 14.0;
            var camTop = Math.Min(roomTop, Math.Min(targetHomeY - fixedCamH * 0.5 - 95.0, playTop - 260.0));
            var minHomeY = camTop + fixedCamH * 0.5;
            visualBot = Math.Max(visualBot, minHomeY + fixedCamH * 0.5);
            var maxHomeY = Math.Max(minHomeY, visualBot - fixedCamH * 0.5);
            var homeY = Math.Clamp(targetHomeY, minHomeY, maxHomeY);

            var camBot = Math.Max(homeY + fixedCamH * 0.5, visualBot);
            if (camBot - camTop < fixedCamH)
            {
                fixedCamH = Math.Max(180.0, camBot - camTop);
                fixedCamW = fixedCamH * (16.0 / 9.0);
                homeY = Math.Clamp(homeY, camTop + fixedCamH * 0.5, camBot - fixedCamH * 0.5);
            }
            spec.CameraBounds = new RectD(-roomW * 0.5, camTop, roomW, camBot - camTop);
            spec.CameraCenterY = homeY;
            spec.MinZoomHeight = fixedCamH;
            spec.FixedCameraWidth = fixedCamW;
            spec.FixedCameraHeight = fixedCamH;

            LoadCustomStageSfx(stageDir, spec);

            StageSpawnSanitizer.Sanitize(spec);
            return spec;
        }

        private static bool HasAetherContent(string stageDir, Dictionary<string, Dictionary<string, string>> ini)
        {
            if (HasVisualAetherVariant(stageDir))
                return true;

            var spritesDir = Path.Combine(stageDir, "sprites");
            if (Directory.Exists(spritesDir)
                && Directory.GetFiles(spritesDir, "a_*.png", SearchOption.TopDirectoryOnly).Length > 0)
                return true;

            if (ini.Any(kv => kv.Key.StartsWith("obj", StringComparison.OrdinalIgnoreCase)
                              && kv.Key.Length > 3
                              && GetStr(kv.Value, "layouts", "0").Trim() is "1" or "2"))
                return true;

            var scriptsDir = Path.Combine(stageDir, "scripts");
            if (Directory.Exists(scriptsDir))
            {
                foreach (var fp in Directory.GetFiles(scriptsDir, "*.gml", SearchOption.TopDirectoryOnly))
                {
                    try
                    {
                        if (File.ReadAllText(fp).Contains("is_aether_stage", StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                    catch { }
                }
            }

            return false;
        }

        private static PortedStageAlternateLayout BuildAetherAlternateLayout(
            string stageDir,
            Dictionary<string, Dictionary<string, string>> ini,
            Dictionary<string, string> baseParam,
            int cols,
            int rows,
            double centerX,
            double centerY,
            double roomW,
            string procDir,
            Func<double, double> toSsf2X,
            Func<double, double> toSsf2Y,
            bool skipStaticTiles = false,
            bool hasGmlScripts = false)
        {
            var alt = new PortedStageAlternateLayout();
            var aParam = new Dictionary<string, string>(baseParam, StringComparer.OrdinalIgnoreCase);
            foreach (var kv in GetSec(ini, "a_param"))
                aParam[kv.Key] = kv.Value;

            for (var p = 1; p <= 4; p++)
            {
                var px = GetDouble(aParam, $"p{p}_x", p % 2 == 1 ? 70 : 98);
                var py = GetDouble(aParam, $"p{p}_y", 53);
                var subCol = cols * 0.5 + (px - 84.0) * 0.5;
                var subRow = rows * 0.5 + (py - 45.0) * 0.5;
                var sx = toSsf2X(subCol * SubTilePx);
                var sy = toSsf2Y(subRow * SubTilePx);
                alt.Spawns.Add(new PortedSpawnPoint(sx, sy, FaceLeft: sx > 0));
            }

            var respH = GetDouble(aParam, "respawn_height", 43);
            var respSubRow = rows * 0.5 + (respH - 45.0) * 0.5;
            var respY = toSsf2Y(respSubRow * SubTilePx);
            double[] respOffsets = { -45, 45, -15, 15 };
            for (var p = 0; p < 4; p++)
                alt.Respawns.Add(new PortedSpawnPoint(respOffsets[p], respY));

            if (!skipStaticTiles)
            {
                var aTiles = GetStr(GetSec(ini, "a_data"), "tiles", "");
                if (string.IsNullOrWhiteSpace(aTiles))
                    aTiles = GetStr(GetSec(ini, "data"), "tiles", "");
                var (aPlayLeft, aPlayRight, _, _) = ComputePlayableEnvelope(aTiles, cols, rows, centerX, centerY);
                var aBzSide = Math.Max(30.0, GetDouble(aParam, "blastzone_side", 50));
                var aDeathPadSide = Math.Clamp(145.0 + (aBzSide - 50.0) * 1.1, 130.0, 210.0);
                var aDeathLeft = Math.Min(-roomW * 0.5 - aDeathPadSide, aPlayLeft - 340.0);
                var aDeathRight = Math.Max(roomW * 0.5 + aDeathPadSide, aPlayRight + 340.0);
                BuildTilesAndLedges(aTiles, cols, rows, centerX, centerY, aDeathLeft, aDeathRight, procDir, "roa_a",
                    m => alt.SolidTerrainMask = m, alt.Ledges, alt.SoftPlatformMasks);
            }

            var aOverrides = ParseLoadGmlOverrides(stageDir, useAetherVariant: true, out _);
            var spritesDir = Path.Combine(stageDir, "sprites");
            if (Directory.Exists(spritesDir))
            {
                BuildVisualLayers(ini, spritesDir, aOverrides, useAetherVariant: true, hasGmlScripts, centerX, centerY, procDir, "roa_a",
                    alt.WorldSprites, toSsf2X, toSsf2Y);
                alt.WorldSprites.Sort((a, b) => b.DepthOrder.CompareTo(a.DepthOrder));
                alt.BackdropColorRgb = SampleBackdropColor(alt.WorldSprites);
            }

            return alt;
        }

        private static uint? SampleBackdropColor(List<PortedWorldSprite> sprites)
        {
            var backmost = sprites.FirstOrDefault(w => !w.Foreground);
            if (backmost == null || !File.Exists(backmost.PngPath))
                return null;
            try
            {
                using var bmp = new Bitmap(backmost.PngPath);
                var px = bmp.GetPixel(0, 0);
                return px.A >= 240 ? (uint)((px.R << 16) | (px.G << 8) | px.B) : 0x10141Cu;
            }
            catch
            {
                return 0x10141Cu;
            }
        }

        private static void BuildVisualLayers(
            Dictionary<string, Dictionary<string, string>> ini,
            string spritesDir,
            Dictionary<int, LayerOverride> loadOverrides,
            bool useAetherVariant,
            bool hasGmlScripts,
            double centerX,
            double centerY,
            string procDir,
            string tagPrefix,
            List<PortedWorldSprite> dest,
            Func<double, double> toSsf2X,
            Func<double, double> toSsf2Y)
        {
            for (var layerNum = 1; layerNum <= 6; layerNum++)
            {
                var spr = FindLayerSprite(spritesDir, $"bg{layerNum}", useAetherVariant);
                if (spr == null) continue;
                var sec = GetSec(ini, $"layer{layerNum}");
                loadOverrides.TryGetValue(layerNum, out var ov);
                AddRoaLayer(spr.Value, sec, ov, layerNum, isForeground: false, hasGmlScripts, centerX, centerY, procDir, tagPrefix, dest);
            }

            var groundSpr = FindLayerSprite(spritesDir, "ground", useAetherVariant);
            if (groundSpr != null)
            {
                var lg = GetSec(ini, "layer_ground");
                loadOverrides.TryGetValue(7, out var gov);
                var lx = gov?.X ?? GetDouble(lg, "x", 0);
                var ly = gov?.Y ?? GetDouble(lg, "y", 0);
                if (hasGmlScripts || (Math.Abs(lx) < 4000 && Math.Abs(ly) < 4000))
                {
                    var norm = StageImageProcessor.NormalizeSprite(
                        groundSpr.Value.Path, procDir, $"{tagPrefix}_ground", groundSpr.Value.FrameCount, pixelUpscale: 2);
                    var animSpd = GetInt(lg, "animspd", 4);
                    var origFw = norm.FrameWidth / (double)norm.PixelScale;
                    var topLeftX = centerX - origFw * 0.5 + lx;
                    var topLeftY = centerY - 192.0 + ly;

                    dest.Add(new PortedWorldSprite
                    {
                        PngPath = norm.PngPath,
                        ExtraStripPngPaths = norm.ExtraStripPngPaths,
                        FrameCount = norm.FrameCount,
                        FrameWidth = norm.FrameWidth,
                        FrameHeight = norm.FrameHeight,
                        FramesPerChunk = norm.FramesPerChunk,
                        TicksPerFrame = RoaAnimTicks(animSpd),
                        X = toSsf2X(topLeftX),
                        Y = toSsf2Y(topLeftY),
                        ScaleX = RoaToSsf2Scale / norm.PixelScale,
                        ScaleY = RoaToSsf2Scale / norm.PixelScale,
                        Alpha = 1.0,
                        AutoScrollX = (gov?.AutoScrollX ?? 0) * RoaToSsf2Scale,
                        AutoScrollY = (gov?.AutoScrollY ?? 0) * RoaToSsf2Scale,
                        Foreground = false,
                        DepthOrder = 20.0,
                        RoaLayerIndex = 7,
                        RoaOffsetX = lx * 2.0,
                        RoaOffsetY = ly * 2.0
                    });
                }
            }

            for (var fgNum = 1; fgNum <= 2; fgNum++)
            {
                var spr = FindLayerSprite(spritesDir, $"fg{fgNum}", useAetherVariant);
                if (spr == null) continue;
                var sec = GetSec(ini, $"layer{6 + fgNum}");
                loadOverrides.TryGetValue(7 + fgNum, out var ov);
                AddRoaLayer(spr.Value, sec, ov, 6 + fgNum, isForeground: true, hasGmlScripts, centerX, centerY, procDir, tagPrefix, dest);
            }
        }

        private static (double PlayLeft, double PlayRight, double PlayTop, double MainFloorY) ComputePlayableEnvelope(
            string tiles, int cols, int rows, double centerX, double centerY)
        {
            static bool IsFullSolid(char c) =>
                c is '1' or '3' or '4' or 'D' or 'd' or 'E' or 'e' or 'F' or 'f';
            static bool IsBottomHalfSolid(char c) =>
                c is '7' or '9' or 'A' or 'a';
            static bool IsSolid(char c) => IsFullSolid(c) || IsBottomHalfSolid(c);
            static bool IsTopPlat(char c) => c is '2' or '5' or '6';
            static bool IsMidPlat(char c) => c is '8' or 'B' or 'b' or 'C' or 'c';

            char At(int r, int c)
            {
                if (r < 0 || r >= rows || c < 0 || c >= cols) return '0';
                var idx = r * cols + c;
                return idx < tiles.Length ? tiles[idx] : '0';
            }

            double minX = double.PositiveInfinity, maxX = double.NegativeInfinity;
            double minY = double.PositiveInfinity;
            double maxSolidTopY = double.NegativeInfinity;
            double maxPlatY = double.NegativeInfinity;

            for (var r = 0; r < rows; r++)
            {
                for (var c = 0; c < cols; c++)
                {
                    var ch = At(r, c);
                    var isExposedSolid = IsSolid(ch) && !IsSolid(At(r - 1, c));
                    var isTop = IsTopPlat(ch);
                    var isMid = IsMidPlat(ch);
                    if (!isExposedSolid && !isTop && !isMid)
                        continue;

                    var x0 = (c * SubTilePx - centerX) * RoaToSsf2Scale;
                    var x1 = ((c + 1) * SubTilePx - centerX) * RoaToSsf2Scale;
                    var y = (r * SubTilePx + (isMid || (isExposedSolid && IsBottomHalfSolid(ch)) ? 8.0 : 0.0) - centerY) * RoaToSsf2Scale;

                    if (x0 < minX) minX = x0;
                    if (x1 > maxX) maxX = x1;
                    if (y < minY) minY = y;
                    if (isExposedSolid && y > maxSolidTopY) maxSolidTopY = y;
                    if ((isTop || isMid) && y > maxPlatY) maxPlatY = y;
                }
            }

            if (!double.IsFinite(minX))
                return (-260.0, 260.0, -40.0, 112.0);

            var mainFloorY = double.IsFinite(maxSolidTopY) ? maxSolidTopY
                : (double.IsFinite(maxPlatY) ? maxPlatY : 112.0);
            return (minX, maxX, minY, mainFloorY);
        }

        private static void AddRoaLayer(
            (string Path, int FrameCount) spr,
            Dictionary<string, string> sec,
            LayerOverride? ov,
            int layerIdx,
            bool isForeground,
            bool hasGmlScripts,
            double centerX,
            double centerY,
            string procDir,
            string tagPrefix,
            List<PortedWorldSprite> dest)
        {
            var lx = ov?.X ?? GetDouble(sec, "x", 0);
            var ly = ov?.Y ?? GetDouble(sec, "y", 0);
            if (!hasGmlScripts && (Math.Abs(lx) >= 4000 || Math.Abs(ly) >= 4000))
                return;

            var norm = StageImageProcessor.NormalizeSprite(
                spr.Path, procDir, $"{tagPrefix}_l{layerIdx}", spr.FrameCount, pixelUpscale: 1);
            var px = ov?.ParallaxX ?? GetDouble(sec, "parallax_x", 0);
            var py = ov?.ParallaxY ?? GetDouble(sec, "parallax_y", 0);
            var ax = ov?.AutoScrollX ?? GetDouble(sec, "autoscroll_x", 0);
            var ay = ov?.AutoScrollY ?? GetDouble(sec, "autoscroll_y", 0);
            var repeat = GetInt(sec, "repeat", 0);
            var animSpd = GetInt(sec, "animspd", 4);

            var origFw = norm.FrameWidth / (double)norm.PixelScale;
            var origFh = norm.FrameHeight / (double)norm.PixelScale;
            var topLeftX = centerX - origFw * 0.5 + lx;
            var topLeftY = centerY - origFh * 0.5 + ly - 8.0;

            dest.Add(new PortedWorldSprite
            {
                PngPath = norm.PngPath,
                ExtraStripPngPaths = norm.ExtraStripPngPaths,
                FrameCount = norm.FrameCount,
                FrameWidth = norm.FrameWidth,
                FrameHeight = norm.FrameHeight,
                FramesPerChunk = norm.FramesPerChunk,
                TicksPerFrame = RoaAnimTicks(animSpd),
                X = (topLeftX - centerX) * RoaToSsf2Scale,
                Y = (topLeftY - centerY) * RoaToSsf2Scale,
                ScaleX = RoaToSsf2Scale / norm.PixelScale,
                ScaleY = RoaToSsf2Scale / norm.PixelScale,
                Alpha = 1.0,
                ParallaxX = px,
                ParallaxY = py,
                AutoScrollX = ax * RoaToSsf2Scale,
                AutoScrollY = ay * RoaToSsf2Scale,
                TileX = repeat is 1 or 2,
                TileY = repeat is 1 or 3,
                Foreground = isForeground,
                DepthOrder = isForeground ? (-20.5 - (layerIdx - 6)) : (36.5 - layerIdx),
                RoaLayerIndex = isForeground ? (layerIdx + 1) : layerIdx,
                RoaOffsetX = lx * 2.0,
                RoaOffsetY = ly * 2.0
            });
        }

        private static void ExtractSpriteOffsets(string gmlText, Dictionary<string, (double Ox, double Oy)> target)
        {
            var vars = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            var clean = Regex.Replace(gmlText ?? "", @"/\*.*?\*/", "", RegexOptions.Singleline);
            clean = Regex.Replace(clean, @"//[^\r\n]*", "");

            foreach (var rawLine in clean.Split('\n'))
            {
                var line = rawLine.Trim();
                if (line.Length == 0) continue;

                foreach (Match am in LocalNumAssignRegex.Matches(line))
                {
                    if (double.TryParse(am.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var num))
                        vars[am.Groups[1].Value.Trim()] = num;
                }

                // Balanced-paren scan for sprite_change_offset("name", exprX, exprY) so nested calls like round(368/2)+4 work
                int searchPos = 0;
                while (true)
                {
                    int idx = line.IndexOf("sprite_change_offset", searchPos, StringComparison.OrdinalIgnoreCase);
                    if (idx < 0) break;
                    int openParen = line.IndexOf('(', idx + 20);
                    if (openParen < 0) break;
                    int depth = 1, p = openParen + 1;
                    bool inStr = false;
                    var args = new List<string>();
                    int argStart = p;
                    while (p < line.Length && depth > 0)
                    {
                        char c = line[p];
                        if (c == '"') inStr = !inStr;
                        else if (!inStr)
                        {
                            if (c == '(') depth++;
                            else if (c == ')')
                            {
                                depth--;
                                if (depth == 0)
                                    args.Add(line.Substring(argStart, p - argStart).Trim());
                            }
                            else if (c == ',' && depth == 1)
                            {
                                args.Add(line.Substring(argStart, p - argStart).Trim());
                                argStart = p + 1;
                            }
                        }
                        p++;
                    }
                    searchPos = p;
                    if (args.Count >= 3)
                    {
                        var nameMatch = Regex.Match(args[0], @"""([^""]+)""");
                        if (nameMatch.Success
                            && TryEvalOffsetExpr(args[1], vars, out var ox)
                            && TryEvalOffsetExpr(args[2], vars, out var oy))
                        {
                            target[nameMatch.Groups[1].Value.Trim()] = (ox, oy);
                        }
                    }
                }
            }
        }

        private static bool TryEvalOffsetExpr(string expr, Dictionary<string, double> vars, out double value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(expr)) return false;
            int pos = 0;
            if (!ParseAddSub(expr, ref pos, vars, out var res)) return false;
            SkipWs(expr, ref pos);
            if (pos != expr.Length || double.IsNaN(res) || double.IsInfinity(res)) return false;
            value = res;
            return true;
        }

        private static void SkipWs(string s, ref int pos)
        {
            while (pos < s.Length && char.IsWhiteSpace(s[pos])) pos++;
        }

        private static bool ParseAddSub(string s, ref int pos, Dictionary<string, double> vars, out double val)
        {
            if (!ParseMulDiv(s, ref pos, vars, out val)) return false;
            while (true)
            {
                SkipWs(s, ref pos);
                if (pos >= s.Length || (s[pos] != '+' && s[pos] != '-')) break;
                char op = s[pos++];
                if (!ParseMulDiv(s, ref pos, vars, out var rhs)) return false;
                val = op == '+' ? val + rhs : val - rhs;
            }
            return true;
        }

        private static bool ParseMulDiv(string s, ref int pos, Dictionary<string, double> vars, out double val)
        {
            if (!ParseUnary(s, ref pos, vars, out val)) return false;
            while (true)
            {
                SkipWs(s, ref pos);
                if (pos >= s.Length || (s[pos] != '*' && s[pos] != '/')) break;
                char op = s[pos++];
                if (!ParseUnary(s, ref pos, vars, out var rhs)) return false;
                if (op == '/')
                {
                    if (Math.Abs(rhs) < 1e-9) return false;
                    val /= rhs;
                }
                else val *= rhs;
            }
            return true;
        }

        private static bool ParseUnary(string s, ref int pos, Dictionary<string, double> vars, out double val)
        {
            SkipWs(s, ref pos);
            if (pos < s.Length && (s[pos] == '+' || s[pos] == '-'))
            {
                char op = s[pos++];
                if (!ParseUnary(s, ref pos, vars, out val)) return false;
                if (op == '-') val = -val;
                return true;
            }
            return ParsePrimary(s, ref pos, vars, out val);
        }

        private static bool ParsePrimary(string s, ref int pos, Dictionary<string, double> vars, out double val)
        {
            val = 0;
            SkipWs(s, ref pos);
            if (pos >= s.Length) return false;
            if (s[pos] == '(')
            {
                pos++;
                if (!ParseAddSub(s, ref pos, vars, out val)) return false;
                SkipWs(s, ref pos);
                if (pos >= s.Length || s[pos] != ')') return false;
                pos++;
                return true;
            }
            if (char.IsDigit(s[pos]) || s[pos] == '.')
            {
                int start = pos;
                while (pos < s.Length && (char.IsDigit(s[pos]) || s[pos] == '.')) pos++;
                return double.TryParse(s.Substring(start, pos - start), NumberStyles.Float, CultureInfo.InvariantCulture, out val);
            }
            if (char.IsLetter(s[pos]) || s[pos] == '_')
            {
                int start = pos;
                while (pos < s.Length && (char.IsLetterOrDigit(s[pos]) || s[pos] == '_')) pos++;
                var ident = s.Substring(start, pos - start);
                SkipWs(s, ref pos);
                if (pos < s.Length && s[pos] == '(')
                {
                    pos++;
                    if (!ParseAddSub(s, ref pos, vars, out var inner)) return false;
                    SkipWs(s, ref pos);
                    if (pos >= s.Length || s[pos] != ')') return false;
                    pos++;
                    switch (ident.ToLowerInvariant())
                    {
                        case "round": val = Math.Round(inner); return true;
                        case "floor": val = Math.Floor(inner); return true;
                        case "ceil": val = Math.Ceiling(inner); return true;
                        case "abs": val = Math.Abs(inner); return true;
                        default: return false;
                    }
                }
                return vars.TryGetValue(ident, out val);
            }
            return false;
        }

        private static Dictionary<int, LayerOverride> ParseLoadGmlOverrides(
            string stageDir,
            bool useAetherVariant,
            out Dictionary<string, (double Ox, double Oy)> spriteOffsets)
        {
            spriteOffsets = new Dictionary<string, (double Ox, double Oy)>(StringComparer.OrdinalIgnoreCase);
            var result = new Dictionary<int, LayerOverride>();
            var loadPath = Path.Combine(stageDir, "scripts", "load.gml");
            if (!File.Exists(loadPath))
                return result;

            var text = File.ReadAllText(loadPath);
            ExtractSpriteOffsets(text, spriteOffsets);
            text = Regex.Replace(text, @"/\*.*?\*/", "", RegexOptions.Singleline);
            text = Regex.Replace(text, @"//[^\r\n]*", "");

            var vars = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var ifStack = new Stack<bool>();
            var braceDepth = 0;

            void ApplySetBgData(Match m)
            {
                if (!int.TryParse(m.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var layerIdx))
                    return;
                if (!double.TryParse(m.Groups[3].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var val))
                    return;
                if (!result.TryGetValue(layerIdx, out var ov))
                {
                    ov = new LayerOverride();
                    result[layerIdx] = ov;
                }
                var prop = m.Groups[2].Value.ToUpperInvariant();
                switch (prop)
                {
                    case "BG_LAYER_X":
                    case "1":
                        ov.X = val * 0.5;
                        break;
                    case "BG_LAYER_Y":
                    case "2":
                        ov.Y = val * 0.5;
                        break;
                    case "BG_LAYER_PARALLAX_X":
                    case "3":
                        ov.ParallaxX = val;
                        break;
                    case "BG_LAYER_PARALLAX_Y":
                    case "4":
                        ov.ParallaxY = val;
                        break;
                    case "BG_LAYER_AUTOSCROLL_X":
                    case "5":
                        ov.AutoScrollX = val;
                        break;
                    case "BG_LAYER_AUTOSCROLL_Y":
                    case "6":
                        ov.AutoScrollY = val;
                        break;
                }
            }

            foreach (var rawLine in text.Split('\n'))
            {
                var line = rawLine.Trim();
                if (line.Length == 0)
                    continue;

                var openBraces = line.Count(c => c == '{');
                var closeBraces = line.Count(c => c == '}');

                var aetherMatch = IsAetherIfRegex.Match(line);
                if (aetherMatch.Success)
                {
                    var negated = !string.IsNullOrWhiteSpace(aetherMatch.Groups[1].Value);
                    var condTrue = negated ? !useAetherVariant : useAetherVariant;
                    var rest = aetherMatch.Groups[2].Value.Trim();
                    if (openBraces > 0)
                    {
                        ifStack.Push(condTrue);
                        braceDepth += openBraces;
                        if (condTrue)
                        {
                            foreach (Match m in SetBgDataRegex.Matches(rest))
                                ApplySetBgData(m);
                        }
                        if (closeBraces > 0)
                        {
                            for (var k = 0; k < closeBraces && ifStack.Count > 0; k++)
                                ifStack.Pop();
                            braceDepth = Math.Max(0, braceDepth - closeBraces);
                        }
                    }
                    else if (condTrue)
                    {
                        foreach (Match m in SetBgDataRegex.Matches(rest))
                            ApplySetBgData(m);
                    }
                    continue;
                }

                var ifMatch = IfEqRegex.Match(line);
                if (ifMatch.Success)
                {
                    var varName = ifMatch.Groups[1].Value;
                    var target = int.Parse(ifMatch.Groups[2].Value, CultureInfo.InvariantCulture);
                    var condTrue = vars.TryGetValue(varName, out var curVal) && curVal == target;
                    var rest = ifMatch.Groups[3].Value.Trim();
                    if (openBraces > 0)
                    {
                        ifStack.Push(condTrue);
                        braceDepth += openBraces;
                        if (condTrue)
                        {
                            foreach (Match m in SetBgDataRegex.Matches(rest))
                                ApplySetBgData(m);
                        }
                        if (closeBraces > 0)
                        {
                            for (var k = 0; k < closeBraces && ifStack.Count > 0; k++)
                                ifStack.Pop();
                            braceDepth = Math.Max(0, braceDepth - closeBraces);
                        }
                    }
                    else if (condTrue)
                    {
                        foreach (Match m in SetBgDataRegex.Matches(rest))
                            ApplySetBgData(m);
                    }
                    continue;
                }

                if (line.StartsWith("if ", StringComparison.OrdinalIgnoreCase) || line.StartsWith("if(", StringComparison.OrdinalIgnoreCase))
                {
                    if (openBraces > 0)
                    {
                        ifStack.Push(false);
                        braceDepth += openBraces;
                    }
                    if (closeBraces > 0)
                    {
                        for (var k = 0; k < closeBraces && ifStack.Count > 0; k++)
                            ifStack.Pop();
                        braceDepth = Math.Max(0, braceDepth - closeBraces);
                    }
                    continue;
                }

                var active = ifStack.All(b => b);
                if (active)
                {
                    var bgMatches = SetBgDataRegex.Matches(line);
                    if (bgMatches.Count > 0)
                    {
                        foreach (Match m in bgMatches)
                            ApplySetBgData(m);
                    }
                    else
                    {
                        var clean = line.TrimEnd(';', '{', '}').Trim();
                        var am = VarAssignRegex.Match(clean);
                        if (am.Success && !clean.Contains("=="))
                        {
                            var expr = RandomFuncRegex.Replace(am.Groups[2].Value, "0").Replace("(", "").Replace(")", "").Replace(" ", "");
                            if (TryEvalSimpleIntSum(expr, out var iv))
                                vars[am.Groups[1].Value] = iv;
                        }
                    }
                }

                braceDepth += openBraces;
                if (closeBraces > 0)
                {
                    for (var k = 0; k < closeBraces && ifStack.Count > 0; k++)
                        ifStack.Pop();
                    braceDepth = Math.Max(0, braceDepth - closeBraces);
                }
            }

            return result;
        }

        private static bool TryEvalSimpleIntSum(string expr, out int value)
        {
            value = 0;
            if (string.IsNullOrEmpty(expr))
                return false;
            var total = 0;
            var i = 0;
            var sign = 1;
            while (i < expr.Length)
            {
                if (expr[i] == '+') { sign = 1; i++; continue; }
                if (expr[i] == '-') { sign = -1; i++; continue; }
                var start = i;
                while (i < expr.Length && char.IsDigit(expr[i])) i++;
                if (i == start) return false;
                if (!int.TryParse(expr[start..i], NumberStyles.Integer, CultureInfo.InvariantCulture, out var num))
                    return false;
                total += sign * num;
            }
            value = total;
            return true;
        }

        /// <summary>
        /// Renders a clean RoA Stage Creator grid backdrop and beveled tile visuals for Basic Mode
        /// (<c>advanced_mode="0"</c>) stages that have no custom <c>sprites/</c> directory.
        /// </summary>
        private static void BuildBasicModeVisuals(
            string tiles,
            int cols,
            int rows,
            double centerX,
            double centerY,
            string procDir,
            string tagPrefix,
            PortedStageSpec spec)
        {
            var bmpW = Math.Max(16, cols * SubTilePx);
            var bmpH = Math.Max(16, rows * SubTilePx);
            var bgPath = Path.Combine(procDir, tagPrefix + "_grid.png");
            var fgPath = Path.Combine(procDir, tagPrefix + "_tiles.png");

            using (var bg = new Bitmap(bmpW, bmpH, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bg))
            {
                g.Clear(Color.FromArgb(255, 0x15, 0x13, 0x29));
                using var minorPen = new Pen(Color.FromArgb(255, 0x22, 0x1F, 0x42), 1f);
                using var majorPen = new Pen(Color.FromArgb(255, 0x33, 0x2E, 0x62), 1f);
                for (var x = 0; x < bmpW; x += SubTilePx)
                    g.DrawLine((x % (SubTilePx * 4) == 0) ? majorPen : minorPen, x, 0, x, bmpH);
                for (var y = 0; y < bmpH; y += SubTilePx)
                    g.DrawLine((y % (SubTilePx * 4) == 0) ? majorPen : minorPen, 0, y, bmpW, y);
                bg.Save(bgPath, ImageFormat.Png);
            }

            static bool IsFullSolid(char c) => c is '1' or '3' or '4' or 'D' or 'd' or 'E' or 'e' or 'F' or 'f';
            static bool IsBottomHalfSolid(char c) => c is '7' or '9' or 'A' or 'a';
            static bool IsTopPlatform(char c) => c is '2' or '5' or '6';
            static bool IsMidPlatform(char c) => c is '8' or 'B' or 'b' or 'C' or 'c';
            static bool IsRightHalfTile(char c) => c is '3' or '5' or '9' or 'B' or 'b';
            static bool IsLeftHalfTile(char c) => c is '4' or '6' or 'A' or 'a' or 'C' or 'c';

            using (var fg = new Bitmap(bmpW, bmpH, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(fg))
            {
                g.Clear(Color.Transparent);
                using var solidFill = new SolidBrush(Color.FromArgb(255, 0x5E, 0x58, 0x8A));
                using var solidHi = new SolidBrush(Color.FromArgb(255, 0x8C, 0x86, 0xBA));
                using var solidBorder = new Pen(Color.FromArgb(255, 0x2C, 0x28, 0x4A), 1f);
                using var platFill = new SolidBrush(Color.FromArgb(255, 0xA4, 0x9F, 0xD1));
                using var platHi = new SolidBrush(Color.FromArgb(255, 0xD4, 0xD0, 0xF5));
                using var platBorder = new Pen(Color.FromArgb(255, 0x3B, 0x36, 0x5E), 1f);

                for (var r = 0; r < rows; r++)
                {
                    for (var c = 0; c < cols; c++)
                    {
                        var idx = r * cols + c;
                        var ch = idx < tiles.Length ? tiles[idx] : '0';
                        if (ch == '0') continue;

                        var lx = c * SubTilePx + (IsRightHalfTile(ch) ? 8 : 0);
                        var rx = c * SubTilePx + (IsLeftHalfTile(ch) ? 8 : SubTilePx);
                        var w = rx - lx;
                        if (w <= 0) continue;

                        if (IsFullSolid(ch) || IsBottomHalfSolid(ch))
                        {
                            var ty = IsBottomHalfSolid(ch) ? r * SubTilePx + 8 : r * SubTilePx;
                            var h = IsBottomHalfSolid(ch) ? 8 : SubTilePx;
                            g.FillRectangle(solidFill, lx, ty, w, h);
                            g.FillRectangle(solidHi, lx, ty, w, 2);
                            g.DrawRectangle(solidBorder, lx, ty, Math.Max(1, w - 1), Math.Max(1, h - 1));
                        }
                        else if (IsTopPlatform(ch) || IsMidPlatform(ch))
                        {
                            var ty = IsMidPlatform(ch) ? r * SubTilePx + 8 : r * SubTilePx;
                            var h = 6;
                            g.FillRectangle(platFill, lx, ty, w, h);
                            g.FillRectangle(platHi, lx, ty, w, 2);
                            g.DrawRectangle(platBorder, lx, ty, Math.Max(1, w - 1), h - 1);
                        }
                    }
                }
                fg.Save(fgPath, ImageFormat.Png);
            }

            var normBg = StageImageProcessor.NormalizeSprite(bgPath, procDir, tagPrefix + "_bg_n", 1);
            var normFg = StageImageProcessor.NormalizeSprite(fgPath, procDir, tagPrefix + "_fg_n", 1);
            var drawScale = RoaToSsf2Scale;
            var worldX = -centerX * RoaToSsf2Scale;
            var worldY = -centerY * RoaToSsf2Scale;

            spec.BackdropColorRgb = 0x151329;
            spec.WorldSprites.Add(new PortedWorldSprite
            {
                PngPath = normBg.PngPath,
                ExtraStripPngPaths = normBg.ExtraStripPngPaths,
                FrameCount = 1,
                FrameWidth = normBg.FrameWidth,
                FrameHeight = normBg.FrameHeight,
                FramesPerChunk = 1,
                TicksPerFrame = 999999,
                X = worldX,
                Y = worldY,
                ScaleX = drawScale,
                ScaleY = drawScale,
                Alpha = 1.0,
                TileX = true,
                TileY = true,
                Foreground = false,
                DepthOrder = 100.0,
                RoaLayerIndex = 7
            });
            spec.WorldSprites.Add(new PortedWorldSprite
            {
                PngPath = normFg.PngPath,
                ExtraStripPngPaths = normFg.ExtraStripPngPaths,
                FrameCount = 1,
                FrameWidth = normFg.FrameWidth,
                FrameHeight = normFg.FrameHeight,
                FramesPerChunk = 1,
                TicksPerFrame = 999999,
                X = worldX,
                Y = worldY,
                ScaleX = drawScale,
                ScaleY = drawScale,
                Alpha = 1.0,
                Foreground = false,
                DepthOrder = 10.0,
                RoaLayerIndex = 0
            });
        }

        private static void BuildTilesAndLedges(
            string tiles,
            int cols,
            int rows,
            double centerX,
            double centerY,
            double deathLeft,
            double deathRight,
            string procDir,
            string tagPrefix,
            Action<PortedMaskImage> setSolidMask,
            List<PortedLedge> ledges,
            List<PortedMaskImage> softPlatMasks)
        {
            if (string.IsNullOrEmpty(tiles))
                return;

            static bool IsFullSolid(char c) =>
                c is '1' or '3' or '4' or 'D' or 'd' or 'E' or 'e' or 'F' or 'f';
            static bool IsBottomHalfSolid(char c) =>
                c is '7' or '9' or 'A' or 'a';
            static bool IsSolid(char c) => IsFullSolid(c) || IsBottomHalfSolid(c);

            static bool IsTopPlatform(char c) => c is '2' or '5' or '6';
            static bool IsMidPlatform(char c) => c is '8' or 'B' or 'b' or 'C' or 'c';

            char At(int r, int c)
            {
                if (r < 0 || r >= rows || c < 0 || c >= cols) return '0';
                var idx = r * cols + c;
                return idx < tiles.Length ? tiles[idx] : '0';
            }

            static bool IsRightHalfTile(char c) => c is '3' or '5' or '9' or 'B' or 'b';
            static bool IsLeftHalfTile(char c) => c is '4' or '6' or 'A' or 'a' or 'C' or 'c';
            static int TileLeftPx(int c, char ch) => c * SubTilePx + (IsRightHalfTile(ch) ? 8 : 0);
            static int TileRightPx(int c, char ch) => c * SubTilePx + (IsLeftHalfTile(ch) ? 8 : SubTilePx);

            // 1. Solid terrain bitmap (3/9 right-half, 4/A left-half, 7/9/A bottom-half of the 16x16 sub-tile)
            using (var solidBmp = new Bitmap(cols * SubTilePx, rows * SubTilePx, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(solidBmp))
                {
                    g.Clear(Color.Transparent);
                    using var brush = new SolidBrush(Color.White);
                    for (var r = 0; r < rows; r++)
                    {
                        for (var c = 0; c < cols; c++)
                        {
                            var ch = At(r, c);
                            if (!IsSolid(ch)) continue;
                            var lx = TileLeftPx(c, ch);
                            var rx = TileRightPx(c, ch);
                            var ty = IsBottomHalfSolid(ch) ? r * SubTilePx + 8 : r * SubTilePx;
                            var th = IsBottomHalfSolid(ch) ? 8 : SubTilePx;
                            g.FillRectangle(brush, lx, ty, rx - lx, th);
                        }
                    }
                }
                var solidOut = Path.Combine(procDir, $"{tagPrefix}_solid.png");
                var crop = StageImageProcessor.CropToOpaqueMask(solidBmp, 0, 0, solidOut);
                if (crop != null)
                {
                    setSolidMask(new PortedMaskImage
                    {
                        PngPath = crop.PngPath,
                        X = (crop.WorldX - centerX) * RoaToSsf2Scale,
                        Y = (crop.WorldY - centerY) * RoaToSsf2Scale,
                        ScaleX = RoaToSsf2Scale,
                        ScaleY = RoaToSsf2Scale
                    });
                }
            }

            // 2. Auto-ledges on exposed top corners of solid blocks (honoring half-width '3'/'4'/'9'/'A' edges)
            for (var r = 0; r < rows; r++)
            {
                for (var c = 0; c < cols; c++)
                {
                    var ch = At(r, c);
                    if (!IsSolid(ch) || IsSolid(At(r - 1, c)))
                        continue;

                    var topY = (r * SubTilePx + (IsBottomHalfSolid(ch) ? 8.0 : 0.0) - centerY) * RoaToSsf2Scale;
                    var leftEdgeX = (TileLeftPx(c, ch) - centerX) * RoaToSsf2Scale;
                    var rightEdgeX = (TileRightPx(c, ch) - centerX) * RoaToSsf2Scale;

                    var leftOpen = c > 0
                        ? (!IsSolid(At(r, c - 1)) && !IsSolid(At(r + 1, c - 1)))
                        : (leftEdgeX > deathLeft + 48.0);
                    if (leftOpen)
                        ledges.Add(new PortedLedge(leftEdgeX, topY, false));

                    var rightOpen = (c + 1 < cols)
                        ? (!IsSolid(At(r, c + 1)) && !IsSolid(At(r + 1, c + 1)))
                        : (rightEdgeX < deathRight - 48.0);
                    if (rightOpen)
                        ledges.Add(new PortedLedge(rightEdgeX, topY, true));
                }
            }

            // 3. Soft pass-through platforms (top-aligned '2/5/6' at r*16, mid-tile '8/B/C' at r*16+8)
            var platIdx = 0;
            void EmitPlatformRuns(bool midTile)
            {
                for (var r = 0; r < rows; r++)
                {
                    var c = 0;
                    while (c < cols)
                    {
                        var ch = At(r, c);
                        if (!(midTile ? IsMidPlatform(ch) : IsTopPlatform(ch))) { c++; continue; }
                        var startPx = TileLeftPx(c, ch);
                        var endPx = TileRightPx(c, ch);
                        c++;
                        while (c < cols)
                        {
                            var next = At(r, c);
                            if (!(midTile ? IsMidPlatform(next) : IsTopPlatform(next))) break;
                            if (TileLeftPx(c, next) != endPx) break;
                            endPx = TileRightPx(c, next);
                            c++;
                        }
                        var pw = Math.Max(1, endPx - startPx);
                        var ph = 8;
                        var pPath = Path.Combine(procDir, $"{tagPrefix}_plat_{platIdx++}.png");
                        using (var pb = new Bitmap(pw, ph, PixelFormat.Format32bppArgb))
                        {
                            using (var g = Graphics.FromImage(pb))
                                g.Clear(Color.White);
                            pb.Save(pPath, ImageFormat.Png);
                        }
                        softPlatMasks.Add(new PortedMaskImage
                        {
                            PngPath = pPath,
                            X = (startPx - centerX) * RoaToSsf2Scale,
                            Y = (r * SubTilePx + (midTile ? 8.0 : 0.0) - centerY) * RoaToSsf2Scale,
                            ScaleX = RoaToSsf2Scale,
                            ScaleY = RoaToSsf2Scale
                        });
                    }
                }
            }

            EmitPlatformRuns(midTile: false);
            EmitPlatformRuns(midTile: true);
        }

        private static void ParseStageArticles(
            string stageDir,
            Dictionary<string, Dictionary<string, string>> ini,
            Dictionary<string, (double Ox, double Oy)> loadOffsets,
            bool useAetherVariant,
            int cols,
            int rows,
            double centerX,
            double centerY,
            string procDir,
            PortedStageSpec spec)
        {
            var articlesDir = Path.Combine(stageDir, "sprites", "articles");
            if (!Directory.Exists(articlesDir))
                return;

            var articleSprites = new Dictionary<string, (string Path, int FrameCount)>(StringComparer.OrdinalIgnoreCase);
            foreach (var file in Directory.GetFiles(articlesDir, "*.png", SearchOption.TopDirectoryOnly)
                         .OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
            {
                var stem = Path.GetFileNameWithoutExtension(file);
                var m = StripRegex.Match(stem);
                if (m.Success && int.TryParse(m.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var frames))
                {
                    var spriteName = stem[..m.Index];
                    articleSprites.TryAdd(spriteName, (file, Math.Max(1, frames)));
                }
                else
                {
                    articleSprites.TryAdd(stem, (file, 1));
                }
            }
            if (articleSprites.Count == 0)
                return;

            var objSections = ini
                .Where(kv => kv.Key.StartsWith("obj", StringComparison.OrdinalIgnoreCase) && kv.Key.Length > 3)
                .OrderBy(kv => int.TryParse(kv.Key[3..], NumberStyles.Integer, CultureInfo.InvariantCulture, out var idx) ? idx : int.MaxValue)
                .ToList();

            var scriptsDir = Path.Combine(stageDir, "scripts");
            var artIdx = 0;
            foreach (var (secName, obj) in objSections)
            {
                var layouts = GetStr(obj, "layouts", "0").Trim();
                if (!useAetherVariant && layouts == "1")
                    continue;
                if (useAetherVariant && layouts == "2")
                    continue;

                var articleNum = GetStr(obj, "article", "").Trim();
                if (string.IsNullOrEmpty(articleNum))
                    continue;

                var initPath = Path.Combine(scriptsDir, $"article{articleNum}_init.gml");
                if (!File.Exists(initPath))
                    continue;

                var updatePath = Path.Combine(scriptsDir, $"article{articleNum}_update.gml");
                var updateTxt = File.Exists(updatePath) ? File.ReadAllText(updatePath) : "";
                if (updateTxt.Contains("view_get_xview", StringComparison.OrdinalIgnoreCase)
                    || updateTxt.Contains("cap_chance !=", StringComparison.OrdinalIgnoreCase)
                    || updateTxt.Contains("camera_chance !=", StringComparison.OrdinalIgnoreCase)
                    || updateTxt.Contains("korok_visible", StringComparison.OrdinalIgnoreCase))
                    continue;

                var ox = GetDouble(obj, "x", 84);
                var oy = GetDouble(obj, "y", 45);
                if ((ox <= 46 || ox >= 122)
                    && (updateTxt.Contains("cameos_", StringComparison.OrdinalIgnoreCase)
                        || Regex.IsMatch(updateTxt, @"\bhsp\s*=\s*[-+]?\d", RegexOptions.IgnoreCase)))
                    continue;

                var initTxt = File.ReadAllText(initPath);
                initTxt = Regex.Replace(initTxt, @"/\*.*?\*/", "", RegexOptions.Singleline);
                initTxt = Regex.Replace(initTxt, @"//[^\r\n]*", "");

                var localOffsets = new Dictionary<string, (double Ox, double Oy)>(loadOffsets, StringComparer.OrdinalIgnoreCase);
                ExtractSpriteOffsets(initTxt, localOffsets);

                string? spriteName = null;
                var depth = GetDouble(obj, "depth", 0);
                var xscale = 1.0;
                var yscale = 1.0;
                var alpha = GetDouble(obj, "alpha", 1.0);
                var imgIndex = GetDouble(obj, "image", 0.0);
                var explicitImgIndex = Math.Abs(imgIndex) > 0.001;
                var parX = GetDouble(obj, "parallax_x", 0.0);
                var parY = GetDouble(obj, "parallax_y", 0.0);
                var sprDir = 1.0;
                double? animSpeed = null;
                double? overrideX = null;

                var ifStack = new Stack<bool>();
                foreach (var rawLine in initTxt.Split('\n'))
                {
                    var line = rawLine.Trim();
                    if (line.Length == 0) continue;
                    var openBraces = line.Count(c => c == '{');
                    var closeBraces = line.Count(c => c == '}');

                    var aetherMatch = IsAetherIfRegex.Match(line);
                    if (aetherMatch.Success)
                    {
                        var negated = !string.IsNullOrWhiteSpace(aetherMatch.Groups[1].Value);
                        var condTrue = negated ? !useAetherVariant : useAetherVariant;
                        var rest = aetherMatch.Groups[2].Value.Trim();
                        if (openBraces > 0)
                        {
                            ifStack.Push(condTrue);
                            if (condTrue && rest.Length > 0)
                                ApplyInitLine(rest);
                            for (var k = 0; k < closeBraces && ifStack.Count > 0; k++)
                                ifStack.Pop();
                        }
                        else if (condTrue && rest.Length > 0)
                        {
                            ApplyInitLine(rest);
                        }
                        continue;
                    }

                    if (line.StartsWith("if ", StringComparison.OrdinalIgnoreCase) || line.StartsWith("if(", StringComparison.OrdinalIgnoreCase))
                    {
                        if (openBraces > 0)
                        {
                            ifStack.Push(false);
                            for (var k = 0; k < closeBraces && ifStack.Count > 0; k++)
                                ifStack.Pop();
                        }
                        continue;
                    }

                    if (ifStack.All(b => b))
                        ApplyInitLine(line);

                    for (var k = 0; k < closeBraces && ifStack.Count > 0; k++)
                        ifStack.Pop();
                }

                void ApplyInitLine(string stmt)
                {
                    var sm = SpriteGetRegex.Match(stmt);
                    if (sm.Success)
                        spriteName = sm.Groups[1].Value.Trim();

                    foreach (var part in stmt.Split(';'))
                    {
                        var s = part.Trim();
                        if (s.Length == 0) continue;
                        var am = VarAssignRegex.Match(s);
                        if (!am.Success || s.Contains("==")) continue;
                        var key = am.Groups[1].Value.Trim().ToLowerInvariant();
                        var valStr = am.Groups[2].Value.Trim();
                        if (!double.TryParse(valStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var val))
                            continue;
                        switch (key)
                        {
                            case "depth": depth = val; break;
                            case "image_xscale": xscale = val; break;
                            case "image_yscale": yscale = val; break;
                            case "image_alpha": alpha = val; break;
                            case "image_index": imgIndex = val; explicitImgIndex = true; break;
                            case "parallax_x": parX = val; break;
                            case "parallax_y": parY = val; break;
                            case "spr_dir": sprDir = val < 0 ? -1.0 : 1.0; break;
                            case "anim_speed":
                            case "image_speed": animSpeed = val; break;
                            case "x": overrideX = val; break;
                        }
                    }
                }

                if (string.IsNullOrWhiteSpace(spriteName)
                    || spriteName.Equals("cover", StringComparison.OrdinalIgnoreCase)
                    || spriteName.Equals("music_display_bg", StringComparison.OrdinalIgnoreCase)
                    || spriteName.Equals("introo", StringComparison.OrdinalIgnoreCase)
                    || spriteName.Equals("empty", StringComparison.OrdinalIgnoreCase)
                    || spriteName.Equals("empty_sprite", StringComparison.OrdinalIgnoreCase)
                    || alpha <= 0.01
                    || (overrideX.HasValue && Math.Abs(overrideX.Value) >= 2000))
                    continue;

                if (!articleSprites.TryGetValue(spriteName, out var spr))
                    continue;

                StageImageProcessor.NormalizedSprite norm;
                var ticksPerFrame = 5;

                // Platform-state articles (e.g. Fantasy Night Scroll plat_id = depth, plat_amount = 4)
                if (updateTxt.Contains("plat_id", StringComparison.OrdinalIgnoreCase)
                    && updateTxt.Contains("plat_amount", StringComparison.OrdinalIgnoreCase)
                    && spr.FrameCount > 1)
                {
                    var platAmtMatch = Regex.Match(initTxt, @"plat_amount\s*=\s*(\d+)", RegexOptions.IgnoreCase);
                    var platAmount = platAmtMatch.Success && int.TryParse(platAmtMatch.Groups[1].Value, out var pa) ? Math.Max(1, pa) : 4;
                    var perPlat = Math.Max(1, spr.FrameCount / platAmount);
                    var staticFrame = Math.Clamp((int)Math.Round(GetDouble(obj, "depth", 0)) * perPlat + perPlat - 1, 0, spr.FrameCount - 1);
                    norm = StageImageProcessor.ExtractSingleFrame(spr.Path, procDir, $"roa_art_{artIdx}", spr.FrameCount, staticFrame);
                    ticksPerFrame = 999999;
                }
                else if (spr.FrameCount > 1
                    && explicitImgIndex
                    && !Regex.IsMatch(updateTxt, @"\bimage_index\b", RegexOptions.IgnoreCase))
                {
                    var staticFrame = ((int)Math.Round(imgIndex) % spr.FrameCount + spr.FrameCount) % spr.FrameCount;
                    norm = StageImageProcessor.ExtractSingleFrame(spr.Path, procDir, $"roa_art_{artIdx}", spr.FrameCount, staticFrame);
                    ticksPerFrame = 999999;
                }
                else
                {
                    norm = StageImageProcessor.NormalizeSprite(spr.Path, procDir, $"roa_art_{artIdx}", spr.FrameCount, pixelUpscale: 1);
                    if (spr.FrameCount <= 1)
                        ticksPerFrame = 999999;
                    else if (animSpeed.HasValue && animSpeed.Value > 0.001)
                        ticksPerFrame = Math.Max(1, (int)Math.Round(0.5 / animSpeed.Value));
                }

                localOffsets.TryGetValue(spriteName, out var off);
                var pxScaleX = 0.5 * RoaToSsf2Scale * Math.Abs(xscale);
                var pxScaleY = 0.5 * RoaToSsf2Scale * Math.Abs(yscale);
                var anchorX = ((cols * 0.5 + (ox - 84.0) * 0.5) * SubTilePx - centerX) * RoaToSsf2Scale;
                var anchorY = ((rows * 0.5 + (oy - 45.0) * 0.5) * SubTilePx - centerY) * RoaToSsf2Scale;
                var flipX = norm.FrameCount == 1 && (xscale * sprDir) < 0;

                spec.WorldSprites.Add(new PortedWorldSprite
                {
                    PngPath = norm.PngPath,
                    ExtraStripPngPaths = norm.ExtraStripPngPaths,
                    FrameCount = norm.FrameCount,
                    FrameWidth = norm.FrameWidth,
                    FrameHeight = norm.FrameHeight,
                    FramesPerChunk = norm.FramesPerChunk,
                    TicksPerFrame = ticksPerFrame,
                    X = flipX ? anchorX + off.Ox * pxScaleX : anchorX - off.Ox * pxScaleX,
                    Y = anchorY - off.Oy * pxScaleY,
                    ScaleX = (flipX ? -pxScaleX : pxScaleX) / norm.PixelScale,
                    ScaleY = pxScaleY / norm.PixelScale,
                    Alpha = Math.Clamp(alpha, 0.0, 1.0),
                    ParallaxX = -parX,
                    ParallaxY = -parY,
                    Foreground = depth < 0,
                    DepthOrder = depth,
                    ManagedByGml = true
                });
                artIdx++;
            }
        }

        private static void PackNamedArticleSprites(
            string stageDir,
            Dictionary<string, (double Ox, double Oy)> loadOffsets,
            string procDir,
            PortedStageSpec spec)
        {
            var articlesDir = Path.Combine(stageDir, "sprites", "articles");
            if (!Directory.Exists(articlesDir))
                return;

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var idx = 0;
            foreach (var file in Directory.GetFiles(articlesDir, "*.png", SearchOption.TopDirectoryOnly)
                         .OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
            {
                var stem = Path.GetFileNameWithoutExtension(file);
                var m = StripRegex.Match(stem);
                var frames = 1;
                var spriteName = stem;
                if (m.Success && int.TryParse(m.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var f))
                {
                    frames = Math.Max(1, f);
                    spriteName = stem[..m.Index];
                }

                if (spriteName.StartsWith("steve_", StringComparison.OrdinalIgnoreCase)
                    || spriteName.StartsWith("wsc_farsteve_", StringComparison.OrdinalIgnoreCase)
                    || spriteName.Equals("cover", StringComparison.OrdinalIgnoreCase)
                    || spriteName.Equals("music_display_bg", StringComparison.OrdinalIgnoreCase)
                    || spriteName.StartsWith("DG_", StringComparison.OrdinalIgnoreCase)
                    || !seen.Add(spriteName))
                    continue;

                var norm = StageImageProcessor.NormalizeSprite(file, procDir, $"roa_ns_{idx++}", frames, pixelUpscale: 1);
                loadOffsets.TryGetValue(spriteName, out var off);
                spec.RoaNamedSprites.Add(new PortedRoaNamedSprite
                {
                    Name = spriteName,
                    PngPath = norm.PngPath,
                    ExtraStripPngPaths = norm.ExtraStripPngPaths,
                    FrameCount = norm.FrameCount,
                    FrameWidth = norm.FrameWidth,
                    FrameHeight = norm.FrameHeight,
                    FramesPerChunk = norm.FramesPerChunk,
                    OffsetX = off.Ox,
                    OffsetY = off.Oy,
                    TexScale = norm.PixelScale
                });
            }
        }

        private static void AttachGmlRuntimeMetadata(
            Newtonsoft.Json.Linq.JObject gmlProg,
            Dictionary<string, Dictionary<string, string>> ini,
            HashSet<int> hudMusicArticles,
            HashSet<string> refPlatSprites,
            int cols,
            int rows,
            double roaRoomW,
            double roaRoomH,
            PortedStageSpec spec)
        {
            gmlProg["roomW"] = roaRoomW;
            gmlProg["roomH"] = roaRoomH;
            gmlProg["gmlRoomH"] = (rows % 4 != 0) ? (roaRoomH - 32.0) : roaRoomH;
            gmlProg["gmlScale"] = GmlToSsf2Scale;

            var markers = new Newtonsoft.Json.Linq.JObject();
            foreach (var kv in ini)
            {
                if (!kv.Key.StartsWith("marker", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!int.TryParse(kv.Key[6..], NumberStyles.Integer, CultureInfo.InvariantCulture, out var mNum))
                    continue;
                var mx = GetDouble(kv.Value, "x", 84);
                var my = GetDouble(kv.Value, "y", 45);
                var roaX = (cols * 0.5 + (mx - 84.0) * 0.5) * 32.0;
                var roaY = (rows * 0.5 + (my - 45.0) * 0.5) * 32.0;
                markers[mNum.ToString(CultureInfo.InvariantCulture)] = new Newtonsoft.Json.Linq.JObject
                {
                    ["x"] = roaX,
                    ["y"] = roaY
                };
            }
            gmlProg["markers"] = markers;

            var dynPlatKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var spritesByName = spec.RoaNamedSprites.ToDictionary(s => s.Name, StringComparer.OrdinalIgnoreCase);

            var objects = new Newtonsoft.Json.Linq.JArray();
            var objSections = ini
                .Where(kv => kv.Key.StartsWith("obj", StringComparison.OrdinalIgnoreCase) && kv.Key.Length > 3)
                .OrderBy(kv => int.TryParse(kv.Key[3..], NumberStyles.Integer, CultureInfo.InvariantCulture, out var idx) ? idx : int.MaxValue)
                .ToList();

            foreach (var (_, obj) in objSections)
            {
                var artNum = GetInt(obj, "article", 0);
                if (artNum <= 0 || hudMusicArticles.Contains(artNum))
                    continue;

                var ox = GetDouble(obj, "x", 84);
                var oy = GetDouble(obj, "y", 45);
                var roaX = (cols * 0.5 + (ox - 84.0) * 0.5) * 32.0;
                var roaY = (rows * 0.5 + (oy - 45.0) * 0.5) * 32.0;
                var objType = GetInt(obj, "type", 0);
                var layouts = GetInt(obj, "layouts", 0);

                var objJson = new Newtonsoft.Json.Linq.JObject
                {
                    ["article"] = artNum,
                    ["type"] = objType,
                    ["layouts"] = layouts,
                    ["x"] = roaX,
                    ["y"] = roaY,
                    ["depth"] = GetDouble(obj, "depth", 0),
                    ["alpha"] = GetDouble(obj, "alpha", 1),
                    ["image"] = GetDouble(obj, "image", 0),
                    ["parX"] = GetDouble(obj, "parallax_x", 0),
                    ["parY"] = GetDouble(obj, "parallax_y", 0),
                    ["args"] = new Newtonsoft.Json.Linq.JArray
                    {
                        GetDouble(obj, "arg0", 0),
                        GetDouble(obj, "arg1", 0),
                        GetDouble(obj, "arg2", 0),
                        GetDouble(obj, "arg3", 0),
                        GetDouble(obj, "arg4", 0),
                        GetDouble(obj, "arg5", 0),
                        GetDouble(obj, "arg6", 0),
                        GetDouble(obj, "arg7", 0)
                    }
                };

                // Register dedicated dynamic MovingPlatform collision for each platform/solid stage object
                if (objType is 1 or 2)
                {
                    var instKey = $"inst_{objects.Count}";
                    objJson["instKey"] = instKey;
                    var initKey = $"article_{artNum}_init";
                    var sprName = "";
                    var artScale = 1.0;
                    if (gmlProg["scripts"]?[initKey] != null)
                    {
                        var astStr = gmlProg["scripts"]![initKey]!.ToString();
                        var maskM = Regex.Match(astStr, "\"id\"\\s*,\\s*\"mask_index\"\\s*\\].*?\"sprite_get\"\\s*,\\s*\"([^\"]+)\"", RegexOptions.Singleline);
                        var sprM = Regex.Match(astStr, "\"sprite_get\"\\s*,\\s*\"([^\"]+)\"");
                        if (maskM.Success) sprName = maskM.Groups[1].Value;
                        else if (sprM.Success) sprName = sprM.Groups[1].Value;
                        if (Regex.IsMatch(astStr, "\"image_xscale\"\\s*\\]\\s*,\\s*2(?:\\.0)?\\b"))
                            artScale = 2.0;
                    }
                    if (spritesByName.TryGetValue(sprName, out var sMeta) && dynPlatKeys.Add(instKey))
                    {
                        var ts = Math.Max(1, sMeta.TexScale);
                        spec.RoaDynamicPlatforms.Add(new PortedRoaDynamicPlatform
                        {
                            Key = instKey,
                            IsSolid = objType == 2,
                            Width = Math.Max(16, (int)Math.Round((sMeta.FrameWidth / (double)ts) * artScale * GmlToSsf2Scale)),
                            Height = objType == 2 ? Math.Max(16, (int)Math.Round((sMeta.FrameHeight / (double)ts) * artScale * GmlToSsf2Scale)) : 14,
                            OffsetX = sMeta.OffsetX * artScale * GmlToSsf2Scale,
                            OffsetY = sMeta.OffsetY * artScale * GmlToSsf2Scale,
                            SpriteName = sprName
                        });
                    }
                }
                objects.Add(objJson);
            }
            gmlProg["objects"] = objects;

            var spriteCounts = gmlProg["dynPlatSpriteCounts"] as Newtonsoft.Json.Linq.JObject;
            var spriteMeta = gmlProg["dynPlatSpriteMeta"] as Newtonsoft.Json.Linq.JObject;
            foreach (var sprName in refPlatSprites)
            {
                if (!spritesByName.TryGetValue(sprName, out var sMeta))
                    continue;
                var metaObj = spriteMeta?[sprName] as Newtonsoft.Json.Linq.JObject;
                var isSolid = metaObj != null
                    ? (bool?)metaObj["isSolid"] ?? sprName.StartsWith("solid", StringComparison.OrdinalIgnoreCase)
                    : sprName.StartsWith("solid", StringComparison.OrdinalIgnoreCase);
                var artScale = metaObj != null ? Math.Max(0.25, (double?)metaObj["scale"] ?? 1.0) : 1.0;
                var count = Math.Clamp((int?)spriteCounts?[sprName] ?? 2, 2, 6);
                var baseKey = sprName.ToLowerInvariant();
                for (var k = 0; k < count; k++)
                {
                    var poolKey = $"{baseKey}#{k}";
                    if (!dynPlatKeys.Add(poolKey))
                        continue;
                    var ts = Math.Max(1, sMeta.TexScale);
                    spec.RoaDynamicPlatforms.Add(new PortedRoaDynamicPlatform
                    {
                        Key = poolKey,
                        IsSolid = isSolid,
                        Width = Math.Max(16, (int)Math.Round((sMeta.FrameWidth / (double)ts) * artScale * GmlToSsf2Scale)),
                        Height = isSolid ? Math.Max(16, (int)Math.Round((sMeta.FrameHeight / (double)ts) * artScale * GmlToSsf2Scale)) : 14,
                        OffsetX = sMeta.OffsetX * artScale * GmlToSsf2Scale,
                        OffsetY = sMeta.OffsetY * artScale * GmlToSsf2Scale,
                        SpriteName = sprName
                    });
                }
            }
        }

        private static readonly Regex AssetSfxRegex = new(
            @"asset_get\(\s*""((?:sfx|mfx)_[a-zA-Z0-9_]+)""\s*\)",
            RegexOptions.Compiled);

        private static readonly Regex SoundGetRegex = new(
            @"sound_get\s*\(\s*""([^""]+)""\s*\)",
            RegexOptions.Compiled);

        private static void LoadCustomStageSfx(string stageDir, PortedStageSpec spec)
        {
            var candidates = new List<(string Name, string File)>();
            var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var scriptsDir = Path.Combine(stageDir, "scripts");
            var referencedSfxStems = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var roaRefs = new List<string>();
            if (Directory.Exists(scriptsDir))
            {
                foreach (var gml in Directory.GetFiles(scriptsDir, "*.gml", SearchOption.TopDirectoryOnly))
                {
                    try
                    {
                        var gmlTxt = File.ReadAllText(gml);
                        foreach (Match sm in SoundGetRegex.Matches(gmlTxt))
                        {
                            var stem = Path.GetFileNameWithoutExtension(sm.Groups[1].Value.Trim());
                            if (!string.IsNullOrEmpty(stem))
                                referencedSfxStems.Add(stem);
                        }
                        foreach (Match m in AssetSfxRegex.Matches(gmlTxt))
                        {
                            var sName = m.Groups[1].Value;
                            if (seenNames.Add(sName))
                                roaRefs.Add(sName);
                        }
                    }
                    catch { }
                }
            }

            var soundsDir = Path.Combine(stageDir, "sounds");
            if (Directory.Exists(soundsDir))
            {
                var musicPaths = new HashSet<string>(
                    spec.MusicTracks.Select(t => Path.GetFullPath(t.FilePath)),
                    StringComparer.OrdinalIgnoreCase);
                foreach (var t in spec.MusicTracks)
                {
                    if (!string.IsNullOrWhiteSpace(t.IntroFilePath))
                        musicPaths.Add(Path.GetFullPath(t.IntroFilePath));
                }

                var customFiles = new List<(string Name, string File, bool Referenced)>();
                foreach (var file in Directory.GetFiles(soundsDir, "*.*", SearchOption.AllDirectories)
                             .OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
                {
                    var ext = Path.GetExtension(file);
                    if (!ext.Equals(".ogg", StringComparison.OrdinalIgnoreCase)
                        && !ext.Equals(".wav", StringComparison.OrdinalIgnoreCase)
                        && !ext.Equals(".mp3", StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (musicPaths.Contains(Path.GetFullPath(file)))
                        continue;
                    var sName = Path.GetFileNameWithoutExtension(file);
                    var isReferenced = referencedSfxStems.Contains(sName);
                    var maxBytes = isReferenced ? 1048576L : 614400L;
                    var fi = new FileInfo(file);
                    if (fi.Length == 0 || fi.Length > maxBytes)
                        continue;
                    customFiles.Add((sName, file, isReferenced));
                }

                foreach (var item in customFiles
                             .OrderByDescending(x => x.Referenced)
                             .ThenBy(x => x.File, StringComparer.OrdinalIgnoreCase))
                {
                    if (seenNames.Add(item.Name))
                        candidates.Add((item.Name, item.File));
                    if (candidates.Count >= 32)
                        break;
                }
            }

            // Also extract any built-in RoA sfx_* / mfx_* referenced via asset_get("...") from local data.win
            if (candidates.Count < 40 && roaRefs.Count > 0)
            {
                var roaDir = RoaDataWinReader.FindRoaInstallDirectory();
                var dataWin = roaDir != null ? Path.Combine(roaDir, "data.win") : null;
                if (dataWin != null && File.Exists(dataWin))
                {
                    try
                    {
                        var rawCache = Path.Combine(ManagerTemp.Root, "roa-vanilla-sfx-raw");
                        Directory.CreateDirectory(rawCache);
                        using var reader = new RoaDataWinReader(dataWin);
                        foreach (var sName in roaRefs)
                        {
                            if (candidates.Count >= 40) break;
                            var bytes = reader.ExtractSoundBytes(sName, out var ext);
                            if (bytes == null || bytes.Length < 64) continue;
                            var rawPath = Path.Combine(rawCache, sName + ext);
                            if (!File.Exists(rawPath)) File.WriteAllBytes(rawPath, bytes);
                            candidates.Add((sName, rawPath));
                        }
                    }
                    catch { }
                }
            }

            if (candidates.Count == 0)
                return;

            var ffmpeg = AppPaths.FfmpegExe;
            if (string.IsNullOrWhiteSpace(ffmpeg) || !File.Exists(ffmpeg))
            {
                DebugLogger.Log($"[roa_sfx] skipped {candidates.Count} SFX for {spec.DisplayName}: ffmpeg not found");
                return;
            }

            var cacheDir = Path.Combine(ManagerTemp.Root, "roa-sfx-cache-v1");
            Directory.CreateDirectory(cacheDir);
            var results = new PortedStageSfx?[candidates.Count];

            System.Threading.Tasks.Parallel.For(0, candidates.Count, i =>
            {
                var (name, src) = candidates[i];
                try
                {
                    if (Path.GetExtension(src).Equals(".mp3", StringComparison.OrdinalIgnoreCase))
                    {
                        results[i] = new PortedStageSfx { Name = name, Mp3Bytes = File.ReadAllBytes(src) };
                        return;
                    }

                    var fi = new FileInfo(src);
                    var key = Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(
                        System.Text.Encoding.UTF8.GetBytes($"{src}|{fi.Length}|{fi.LastWriteTimeUtc.Ticks}")))[..16];
                    var cachedMp3 = Path.Combine(cacheDir, key + ".mp3");
                    if (!File.Exists(cachedMp3))
                    {
                        var tmpMp3 = Path.Combine(cacheDir, key + "." + Guid.NewGuid().ToString("N")[..8] + ".tmp.mp3");
                        var psi = new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = ffmpeg,
                            UseShellExecute = false,
                            CreateNoWindow = true,
                            RedirectStandardError = true,
                            RedirectStandardOutput = true
                        };
                        psi.ArgumentList.Add("-y");
                        psi.ArgumentList.Add("-i");
                        psi.ArgumentList.Add(src);
                        psi.ArgumentList.Add("-vn");
                        psi.ArgumentList.Add("-ac");
                        psi.ArgumentList.Add("1");
                        psi.ArgumentList.Add("-ar");
                        psi.ArgumentList.Add("44100");
                        psi.ArgumentList.Add("-b:a");
                        psi.ArgumentList.Add("64k");
                        psi.ArgumentList.Add(tmpMp3);

                        using var proc = System.Diagnostics.Process.Start(psi);
                        if (proc != null)
                        {
                            proc.WaitForExit(10000);
                            if (proc.ExitCode == 0 && File.Exists(tmpMp3))
                            {
                                try { File.Move(tmpMp3, cachedMp3, overwrite: true); } catch { }
                            }
                            else
                            {
                                DebugLogger.Log($"[roa_sfx] ffmpeg failed ({proc.ExitCode}) for {spec.DisplayName} ({name})");
                                try { File.Delete(tmpMp3); } catch { }
                            }
                        }
                    }

                    if (File.Exists(cachedMp3))
                        results[i] = new PortedStageSfx { Name = name, Mp3Bytes = File.ReadAllBytes(cachedMp3) };
                }
                catch { }
            });

            foreach (var r in results)
            {
                if (r != null)
                    spec.StageSfx.Add(r);
            }
        }

        private static (string Path, int FrameCount)? FindLayerSprite(string spritesDir, string prefix, bool preferAether = false)
        {
            (string Path, int FrameCount)? ScanPrefix(string pfx)
            {
                foreach (var file in Directory.GetFiles(spritesDir, "*.png")
                             .OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
                {
                    var stem = Path.GetFileNameWithoutExtension(file);
                    if (stem.Equals(pfx, StringComparison.OrdinalIgnoreCase))
                        return (file, 1);
                    if (stem.StartsWith(pfx + "_strip", StringComparison.OrdinalIgnoreCase))
                    {
                        var m = StripRegex.Match(stem);
                        var frames = m.Success && int.TryParse(m.Groups[1].Value, out var n) ? Math.Max(1, n) : 1;
                        return (file, frames);
                    }
                }
                return null;
            }

            if (preferAether)
            {
                var aether = ScanPrefix("a_" + prefix);
                if (aether != null)
                    return aether;
            }
            return ScanPrefix(prefix);
        }

        public static string? FindPreviewPath(string stageDir)
        {
            foreach (var name in new[] { "thumb_big.png", "thumb.png", "preview.png" })
            {
                var p = Path.Combine(stageDir, name);
                if (File.Exists(p)) return p;
            }
            return Directory.GetFiles(stageDir, "thumb_big*.png").FirstOrDefault();
        }

        public static int CountMusicTracks(string stageDir)
        {
            var iniPath = Path.Combine(stageDir, "config.ini");
            var name = Path.GetFileName(stageDir);
            if (File.Exists(iniPath))
            {
                try
                {
                    var ini = ParseIni(File.ReadAllText(iniPath));
                    name = GetStr(GetSec(ini, "general"), "name", name);
                }
                catch { }
            }
            return FindMusicTracks(stageDir, name).Count;
        }

        private static List<PortedAudioTrack> FindMusicTracks(string stageDir, string stageName)
        {
            var tracks = new List<PortedAudioTrack>();
            var sounds = Path.Combine(stageDir, "sounds");
            if (!Directory.Exists(sounds))
                return tracks;

            var indexedTitles = new Dictionary<int, string>();
            var stemTitles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var explicitFiles = new List<string>();

            var scriptsDir = Path.Combine(stageDir, "scripts");
            if (Directory.Exists(scriptsDir))
            {
                foreach (var gml in Directory.GetFiles(scriptsDir, "*.gml", SearchOption.TopDirectoryOnly)
                             .OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
                {
                    string txt;
                    try { txt = File.ReadAllText(gml); }
                    catch { continue; }

                    foreach (Match m in SongNameArrayRegex.Matches(txt))
                    {
                        if (int.TryParse(m.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var idx))
                            indexedTitles.TryAdd(idx, m.Groups[2].Value.Trim());
                    }

                    var mtStandalone = MusicTitlesListRegex.Match(txt);
                    if (mtStandalone.Success)
                    {
                        var listTitles = QuotedStringRegex.Matches(mtStandalone.Groups[1].Value)
                            .Select(q => q.Groups[1].Value.Trim())
                            .ToList();
                        for (var i = 0; i < listTitles.Count; i++)
                        {
                            if (!string.IsNullOrWhiteSpace(listTitles[i]))
                                indexedTitles.TryAdd(i + 1, listTitles[i]);
                        }
                    }

                    var mfMatch = MusicFilesListRegex.Match(txt);
                    if (mfMatch.Success)
                    {
                        var fileStems = QuotedStringRegex.Matches(mfMatch.Groups[1].Value)
                            .Select(q => q.Groups[1].Value.Trim())
                            .Where(s => !string.IsNullOrEmpty(s) && !s.Equals("MUSIC_FILE_NAME_HERE", StringComparison.OrdinalIgnoreCase))
                            .ToList();
                        var mtMatch = MusicTitlesListRegex.Match(txt);
                        var fileTitles = mtMatch.Success
                            ? QuotedStringRegex.Matches(mtMatch.Groups[1].Value).Select(q => q.Groups[1].Value.Trim()).ToList()
                            : new List<string>();

                        for (var i = 0; i < fileStems.Count; i++)
                        {
                            var stem = Path.GetFileNameWithoutExtension(fileStems[i]);
                            if (!explicitFiles.Contains(stem, StringComparer.OrdinalIgnoreCase))
                                explicitFiles.Add(stem);
                            if (i < fileTitles.Count && !string.IsNullOrWhiteSpace(fileTitles[i]))
                                stemTitles.TryAdd(stem, fileTitles[i]);
                        }
                    }
                }
            }

            var addedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // 1. Explicit music_files = [...] list (Harbourtown, Stooge Mac Bank titles, etc.)
            foreach (var stem in explicitFiles)
            {
                var found = new[] { ".ogg", ".mp3", ".wav" }
                    .Select(ext => Path.Combine(sounds, stem + ext))
                    .FirstOrDefault(File.Exists);
                if (found == null || !addedFiles.Add(found))
                    continue;
                var intro = Path.Combine(sounds, stem + "_intro.ogg");
                var title = stemTitles.TryGetValue(stem, out var st) && !string.IsNullOrWhiteSpace(st)
                    ? st
                    : stem;
                tracks.Add(new PortedAudioTrack
                {
                    FilePath = found,
                    Title = title,
                    IntroFilePath = File.Exists(intro) ? intro : null
                });
            }

            // 2. Standard music_loop*.ogg and music_track*.ogg (sorted numerically)
            var namedMatches = new List<(string File, string Prefix, int Index, string Stem)>();
            foreach (var file in Directory.GetFiles(sounds, "*.ogg", SearchOption.TopDirectoryOnly))
            {
                if (addedFiles.Contains(file))
                    continue;
                var fn = Path.GetFileName(file);
                var m = MusicNamedRegex.Match(fn);
                if (!m.Success)
                    continue;
                var prefix = m.Groups[1].Value.ToLowerInvariant();
                var idx = string.IsNullOrEmpty(m.Groups[2].Value)
                    ? 1
                    : int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                namedMatches.Add((file, prefix, idx, Path.GetFileNameWithoutExtension(fn)));
            }

            namedMatches = namedMatches
                .OrderBy(x => x.Prefix, StringComparer.OrdinalIgnoreCase)
                .ThenBy(x => x.Index)
                .ToList();

            var totalNamed = namedMatches.Count + tracks.Count;
            var fallbackNum = tracks.Count;
            var usedTitles = new HashSet<string>(tracks.Select(t => t.Title), StringComparer.OrdinalIgnoreCase);
            foreach (var item in namedMatches)
            {
                if (!addedFiles.Add(item.File))
                    continue;
                fallbackNum++;
                var intro = Path.Combine(sounds, item.Stem + "_intro.ogg");
                var oggMeta = StageAudioImporter.TryReadOggMetadata(item.File);
                string title;
                if (stemTitles.TryGetValue(item.Stem, out var st) && !string.IsNullOrWhiteSpace(st))
                    title = st;
                else if (indexedTitles.TryGetValue(item.Index, out var it) && !string.IsNullOrWhiteSpace(it) && !usedTitles.Contains(it))
                    title = it;
                else if (!string.IsNullOrWhiteSpace(oggMeta?.Title))
                    title = oggMeta.Title;
                else
                    title = (totalNamed == 1) ? stageName : $"{stageName} ({fallbackNum})";

                if (!usedTitles.Add(title))
                {
                    var suffix = 2;
                    var candidate = $"{title} ({suffix})";
                    while (!usedTitles.Add(candidate))
                    {
                        suffix++;
                        candidate = $"{title} ({suffix})";
                    }
                    title = candidate;
                }

                tracks.Add(new PortedAudioTrack
                {
                    FilePath = item.File,
                    Title = title,
                    IntroFilePath = File.Exists(intro) ? intro : null
                });
            }

            // 3. Fallback: any top-level .ogg in sounds/ (excluding *_intro.ogg, sfx_*, mfx_*)
            if (tracks.Count == 0)
            {
                foreach (var file in Directory.GetFiles(sounds, "*.ogg", SearchOption.TopDirectoryOnly)
                             .OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
                {
                    var stem = Path.GetFileNameWithoutExtension(file);
                    if (stem.EndsWith("_intro", StringComparison.OrdinalIgnoreCase)
                        || stem.StartsWith("sfx_", StringComparison.OrdinalIgnoreCase)
                        || stem.StartsWith("mfx_", StringComparison.OrdinalIgnoreCase))
                        continue;
                    var intro = Path.Combine(sounds, stem + "_intro.ogg");
                    tracks.Add(new PortedAudioTrack
                    {
                        FilePath = file,
                        Title = tracks.Count == 0 ? stageName : $"{stageName} ({tracks.Count + 1})",
                        IntroFilePath = File.Exists(intro) ? intro : null
                    });
                }
            }

            // Drop tiny/silent placeholder .ogg stubs (many RoA stages ship 4KB silent music_loop2/3/4.ogg files)
            if (tracks.Count > 1)
            {
                var nonStub = tracks.Where(t =>
                {
                    try
                    {
                        var fi = new FileInfo(t.FilePath);
                        if (!fi.Exists || fi.Length < 16384) return false;
                        var dur = StageAudioImporter.TryReadOggDurationMs(t.FilePath);
                        if (dur > 0 && dur < 2000) return false;
                        return true;
                    }
                    catch { return true; }
                }).ToList();
                if (nonStub.Count > 0)
                    tracks = nonStub;
            }

            return tracks;
        }

        public static Dictionary<string, Dictionary<string, string>> ParseIni(string text)
        {
            var root = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            var section = "";
            foreach (var rawLine in (text ?? "").Split('\n'))
            {
                var line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith(';') || line.StartsWith('#'))
                    continue;
                if (line.StartsWith('[') && line.EndsWith(']'))
                {
                    section = line[1..^1].Trim();
                    if (!root.ContainsKey(section))
                        root[section] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    continue;
                }
                var eq = line.IndexOf('=');
                if (eq <= 0) continue;
                var key = line[..eq].Trim();
                var val = line[(eq + 1)..].Trim();
                if (val.Length >= 2 && val[0] == '"' && val[^1] == '"')
                    val = val[1..^1];
                if (!root.TryGetValue(section, out var sec))
                {
                    sec = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    root[section] = sec;
                }
                sec[key] = val;
            }
            return root;
        }

        private static Dictionary<string, string> GetSec(
            Dictionary<string, Dictionary<string, string>> ini, string name) =>
            ini.TryGetValue(name, out var sec) ? sec : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private static string GetStr(Dictionary<string, string> sec, string key, string fallback) =>
            sec.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v) ? v : fallback;

        private static int GetInt(Dictionary<string, string> sec, string key, int fallback) =>
            sec.TryGetValue(key, out var v) && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : fallback;

        private static double GetDouble(Dictionary<string, string> sec, string key, double fallback) =>
            sec.TryGetValue(key, out var v) && double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : fallback;
    }
}
