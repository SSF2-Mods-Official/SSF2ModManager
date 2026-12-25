using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services.StagePorting
{
    /// <summary>
    /// Detects and parses Super Smash Bros. Crusade / CMC+ stage mods (both <c>.bin</c> and unbinned folders)
    /// into <see cref="PortedStageSpec"/> in Hazards-OFF mode.
    /// </summary>
    public static class CrusadeStageParser
    {
        public const double CrusadeToSsf2Scale = 1.5;

        private static readonly string[] AudioExts = { ".mp3", ".ogg", ".wav", ".flac" };
        private static readonly Regex LoopSamplesRegex = new(@"__(\d+)_(\d+)$", RegexOptions.Compiled);

        public static List<DetectedExternalStage> DetectStages(string extractedRoot)
        {
            var results = new List<DetectedExternalStage>();
            if (string.IsNullOrWhiteSpace(extractedRoot) || !Directory.Exists(extractedRoot))
                return results;

            var seenRoots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // 1. Binned Crusade stages: **/stage/*.bin or any *.bin that CrusadeBinUnpacker recognizes
            var bins = Directory.GetFiles(extractedRoot, "*.bin", SearchOption.AllDirectories)
                .OrderBy(p => p.Replace('\\', '/').Contains("/stage/", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                .ThenBy(p => p, StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (var bin in bins)
            {
                if (!CrusadeBinUnpacker.CanUnpack(bin))
                    continue;

                var id = SanitizeId(Path.GetFileNameWithoutExtension(bin));
                var modRoot = FindModRootForStageFile(extractedRoot, bin);
                if (!seenRoots.Add(bin))
                    continue;

                var meta = ReadCompanionMetadata(modRoot, id);
                var preview = FindPreviewImage(modRoot, id, null);
                var displayName = !string.IsNullOrWhiteSpace(meta.DisplayName)
                    ? meta.DisplayName!
                    : PrettifyId(Path.GetFileNameWithoutExtension(bin));

                results.Add(new DetectedExternalStage
                {
                    Kind = ExternalStageSourceKind.Crusade,
                    SourceId = id,
                    DisplayName = displayName,
                    HasExplicitName = !string.IsNullOrWhiteSpace(meta.DisplayName),
                    RootPath = bin,
                    PreviewPath = preview,
                    Author = meta.Author,
                    Description = meta.Series
                });
            }

            // 2. Unbinned Crusade stages: folders with scr_init.txt (when not already covered by a .bin)
            if (results.Count == 0)
            {
                foreach (var initTxt in Directory.GetFiles(extractedRoot, "scr_init.txt", SearchOption.AllDirectories))
                {
                    var stageDir = Path.GetDirectoryName(initTxt)!;
                    if (!seenRoots.Add(stageDir))
                        continue;

                    var modRoot = FindModRootForStageFile(extractedRoot, initTxt);
                    var rawId = Path.GetFileName(stageDir);
                    var id = SanitizeId(rawId);
                    var meta = ReadCompanionMetadata(modRoot, id);
                    var preview = FindPreviewImage(modRoot, id, stageDir);
                    var displayName = !string.IsNullOrWhiteSpace(meta.DisplayName)
                        ? meta.DisplayName!
                        : PrettifyId(rawId);

                    results.Add(new DetectedExternalStage
                    {
                        Kind = ExternalStageSourceKind.Crusade,
                        SourceId = id,
                        DisplayName = displayName,
                        HasExplicitName = !string.IsNullOrWhiteSpace(meta.DisplayName),
                        RootPath = stageDir,
                        PreviewPath = preview,
                        Author = meta.Author,
                        Description = meta.Series
                    });
                }
            }

            return results;
        }

        public static PortedStageSpec Parse(string rootOrBinPath, string workDir, string? displayNameOverride = null)
        {
            Directory.CreateDirectory(workDir);
            var assetDir = Path.Combine(workDir, "crusade_raw");
            Directory.CreateDirectory(assetDir);

            string rawId;
            string modRoot;
            if (File.Exists(rootOrBinPath) && rootOrBinPath.EndsWith(".bin", StringComparison.OrdinalIgnoreCase))
            {
                rawId = Path.GetFileNameWithoutExtension(rootOrBinPath);
                CrusadeBinUnpacker.UnpackFile(rootOrBinPath, assetDir);
                modRoot = FindModRootForStageFile(Path.GetPathRoot(rootOrBinPath) ?? Path.GetDirectoryName(rootOrBinPath)!, rootOrBinPath);
            }
            else if (Directory.Exists(rootOrBinPath))
            {
                rawId = Path.GetFileName(rootOrBinPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                assetDir = rootOrBinPath;
                modRoot = FindModRootForStageFile(Path.GetPathRoot(rootOrBinPath) ?? rootOrBinPath, rootOrBinPath);
            }
            else
            {
                throw new FileNotFoundException("Crusade stage path was not found.", rootOrBinPath);
            }

            var sourceId = SanitizeId(rawId);
            var meta = ReadCompanionMetadata(modRoot, sourceId);
            var displayName = !string.IsNullOrWhiteSpace(displayNameOverride)
                ? displayNameOverride!.Trim()
                : !string.IsNullOrWhiteSpace(meta.DisplayName)
                    ? meta.DisplayName!
                    : PrettifyId(rawId);

            var initPath = FindAssetFile(assetDir, "scr_init.txt")
                ?? throw new InvalidDataException($"Crusade stage '{rawId}' does not contain scr_init.txt.");
            var drawPath = FindAssetFile(assetDir, "scr_draw.txt");

            var initSrc = File.ReadAllText(initPath, Encoding.Latin1);
            var drawSrc = drawPath != null ? File.ReadAllText(drawPath, Encoding.Latin1) : null;

            var primaryStageFolder = DetectPrimaryStageFolder(initSrc, rawId);
            var ctx = new GmlContext(assetDir, hazardsOn: false, primaryStageFolder: primaryStageFolder);
            ctx.Run(initSrc);
            if (drawSrc != null)
                ctx.RunDraw(drawSrc);

            var scale = ctx.GetVar("scale", 1.0);
            if (scale <= 0.01 || scale > 20)
                scale = 1.0;

            var camL = ctx.GetVar("camera_boundary_l", 0);
            var camR = ctx.GetVar("camera_boundary_r", 640);
            var camU = ctx.GetVar("camera_boundary_u", 0);
            var camD = ctx.GetVar("camera_boundary_d", 360);
            if (camR <= camL) { camL = 0; camR = 640; }
            if (camD <= camU) { camU = 0; camD = 360; }

            var deathL = ctx.GetVar("death_l", camL - 150 * scale);
            var deathU = ctx.GetVar("death_u", camU - 190 * scale);
            var deathR = ctx.GetVar("death_r", camR + 150 * scale);
            var deathD = ctx.GetVar("death_d", camD + 190 * scale);
            if (deathR <= deathL) { deathL = camL - 150; deathR = camR + 150; }
            if (deathD <= deathU) { deathU = camU - 190; deathD = camD + 190; }

            var centerX = (camL + camR) * 0.5;
            var centerY = (camU + camD) * 0.5;

            double ToSsf2X(double wx) => (wx - centerX) * CrusadeToSsf2Scale;
            double ToSsf2Y(double wy) => (wy - centerY) * CrusadeToSsf2Scale;

            var camW = Math.Max(640.0, (camR - camL) * CrusadeToSsf2Scale);
            var camH = Math.Max(360.0, (camD - camU) * CrusadeToSsf2Scale);
            var zoomVar = ctx.GetVar("camera_boundary_zoom", 200 * scale);
            var minZoom = Math.Clamp(zoomVar * CrusadeToSsf2Scale * 1.4, 240.0, camH);

            var camRect = new RectD(ToSsf2X(camL), ToSsf2Y(camU), camW, camH);
            var marginL = Math.Clamp((camL - deathL) * CrusadeToSsf2Scale, 150.0, 320.0);
            var marginR = Math.Clamp((deathR - camR) * CrusadeToSsf2Scale, 150.0, 320.0);
            var marginU = Math.Clamp((camU - deathU) * CrusadeToSsf2Scale, 170.0, 340.0);
            var marginD = Math.Clamp((deathD - camD) * CrusadeToSsf2Scale, 130.0, 260.0);
            var deathRect = new RectD(
                camRect.X - marginL,
                camRect.Y - marginU,
                camRect.Width + marginL + marginR,
                camRect.Height + marginU + marginD);
            var smashBallRect = new RectD(
                camRect.X + camRect.Width * 0.10,
                camRect.Y + camRect.Height * 0.10,
                camRect.Width * 0.80,
                Math.Max(120.0, camRect.Height * 0.65));

            uint? backdropRgb = null;
            if (ctx.TryGetVar("background_color", out var bgColorVal) && bgColorVal > 0)
            {
                var bgr = (int)Math.Round(bgColorVal);
                var r = bgr & 0xFF;
                var g = (bgr >> 8) & 0xFF;
                var b = (bgr >> 16) & 0xFF;
                backdropRgb = (uint)((r << 16) | (g << 8) | b);
            }

            var spec = new PortedStageSpec
            {
                SourceId = sourceId,
                DisplayName = displayName,
                Author = meta.Author,
                Series = meta.Series,
                SourceKind = ExternalStageSourceKind.Crusade,
                CameraBounds = camRect,
                DeathBounds = deathRect,
                SmashBallBounds = smashBallRect,
                MinZoomHeight = minZoom,
                BackdropColorRgb = backdropRgb,
                PreviewImagePath = FindPreviewImage(modRoot, sourceId, assetDir)
            };

            // Spawns (0..3)
            var spawnsFromScript = false;
            for (var i = 0; i < 4; i++)
            {
                if (ctx.TryGetArray("player_spawn_x", i, out var sx) &&
                    ctx.TryGetArray("player_spawn_y", i, out var sy))
                {
                    var rx = ToSsf2X(sx);
                    var ry = ToSsf2Y(sy);
                    spec.Spawns.Add(new PortedSpawnPoint(rx, ry, FaceLeft: rx > 0));
                    spawnsFromScript = true;
                }
            }
            if (spec.Spawns.Count == 0)
            {
                spec.Spawns.Add(new PortedSpawnPoint(-120, -20, false));
                spec.Spawns.Add(new PortedSpawnPoint(120, -20, true));
                spec.Spawns.Add(new PortedSpawnPoint(-60, -20, false));
                spec.Spawns.Add(new PortedSpawnPoint(60, -20, true));
            }

            // Respawns
            double respY = 0;
            var hasExplicitRespawn = ctx.TryGetVar("respawn_x", out var respX) && ctx.TryGetVar("respawn_y", out respY);
            if (!hasExplicitRespawn)
            {
                respX = centerX;
                respY = centerY - 80 * scale;
            }
            var ssf2RespX = ToSsf2X(respX);
            var ssf2RespY = ToSsf2Y(respY);
            double[] respOffsets = { -36, 36, -12, 12 };
            for (var i = 0; i < 4; i++)
                spec.Respawns.Add(new PortedSpawnPoint(ssf2RespX + respOffsets[i], ssf2RespY));

            // Process objects
            var procDir = Path.Combine(workDir, "processed");
            Directory.CreateDirectory(procDir);

            var solidSources = new List<StageImageProcessor.MaskSource>();
            var platformSources = new List<StageImageProcessor.MaskSource>();
            var collisionOnlySpriteIds = new HashSet<int>();
            var visualInstanceSpriteIds = new HashSet<int>();

            foreach (var inst in ctx.Instances)
            {
                var kind = inst.ObjectType.ToLowerInvariant();
                if (kind is "obj_edge_left" or "obj_edge_right" or "obj_ledge_left" or "obj_ledge_right")
                {
                    var isRight = kind is "obj_edge_right" or "obj_ledge_right";
                    spec.Ledges.Add(new PortedLedge(ToSsf2X(inst.X), ToSsf2Y(inst.Y), isRight));
                    continue;
                }

                if (Math.Abs(inst.ScaleX) < 1e-6 || Math.Abs(inst.ScaleY) < 1e-6)
                    continue;

                var isSolid = IsSolidCollisionObject(kind);
                var isPlat = IsSoftPlatformObject(kind);
                var isCollision = isSolid || isPlat;
                var sprId = (isCollision && inst.MaskIndex >= 0 && ctx.Sprites.ContainsKey(inst.MaskIndex))
                    ? inst.MaskIndex
                    : inst.SpriteIndex;
                if (!ctx.Sprites.TryGetValue(sprId, out var spr))
                    continue;

                if (isSolid)
                {
                    collisionOnlySpriteIds.Add(sprId);
                    solidSources.Add(new StageImageProcessor.MaskSource(
                        spr.FilePath, inst.X, inst.Y, spr.OriginX, spr.OriginY, inst.ScaleX, inst.ScaleY, spr.RemoveBack));
                }
                else if (isPlat)
                {
                    collisionOnlySpriteIds.Add(sprId);
                    platformSources.Add(new StageImageProcessor.MaskSource(
                        spr.FilePath, inst.X, inst.Y, spr.OriginX, spr.OriginY, inst.ScaleX, inst.ScaleY, spr.RemoveBack));
                }
                else if (kind is "obj_stage_extra" or "obj_stage_bgd")
                {
                    visualInstanceSpriteIds.Add(sprId);
                    if (!inst.Visible)
                        continue;
                    var norm = StageImageProcessor.NormalizeSprite(
                        spr.FilePath, procDir, $"ws_{spec.WorldSprites.Count}", spr.Frames, removeBack: spr.RemoveBack);
                    var speed = Math.Abs(inst.ImageSpeed);
                    var ticksPerFrame = norm.FrameCount > 1
                        ? (speed > 0.001 ? Math.Max(1, (int)Math.Round(1.0 / speed)) : 4)
                        : 4;
                    var worldX = ToSsf2X(inst.X - spr.OriginX * inst.ScaleX);
                    var worldY = ToSsf2Y(inst.Y - spr.OriginY * inst.ScaleY);
                    var ws = new PortedWorldSprite
                    {
                        PngPath = norm.PngPath,
                        ExtraStripPngPaths = norm.ExtraStripPngPaths,
                        FrameCount = norm.FrameCount,
                        FrameWidth = norm.FrameWidth,
                        FrameHeight = norm.FrameHeight,
                        FramesPerChunk = norm.FramesPerChunk,
                        TicksPerFrame = ticksPerFrame,
                        X = worldX,
                        Y = worldY,
                        ScaleX = inst.ScaleX * CrusadeToSsf2Scale,
                        ScaleY = inst.ScaleY * CrusadeToSsf2Scale,
                        Alpha = Math.Clamp(inst.Alpha, 0.0, 1.0),
                        Foreground = inst.Depth < 0,
                        DepthOrder = inst.Depth
                    };
                    spec.WorldSprites.Add(ws);
                }
            }

            // Sort world sprites back-to-front (largest depth first in GameMaker)
            spec.WorldSprites.Sort((a, b) => b.DepthOrder.CompareTo(a.DepthOrder));

            var airSeeds = CollectCrusadeAirSeeds(ctx, respX, respY);
            var solidCrop = StageImageProcessor.BuildCompositeMask(
                solidSources, Path.Combine(procDir, "solid_mask.png"), fillSolidInterior: true, airSeeds: airSeeds, minFloorThicknessPx: 28,
                clipBounds: (deathL - 64, deathU - 64, deathR + 64, deathD + 64));
            if (solidCrop != null)
            {
                spec.SolidTerrainMask = new PortedMaskImage
                {
                    PngPath = solidCrop.PngPath,
                    X = ToSsf2X(solidCrop.WorldX),
                    Y = ToSsf2Y(solidCrop.WorldY),
                    ScaleX = CrusadeToSsf2Scale,
                    ScaleY = CrusadeToSsf2Scale
                };

                var floorTopY = ToSsf2Y(solidCrop.WorldY);
                var solidLeftX = ToSsf2X(solidCrop.WorldX);
                var solidRightX = solidLeftX + solidCrop.Width * CrusadeToSsf2Scale;

                if (spec.Ledges.Count == 0)
                {
                    var ledgeY = floorTopY;
                    try
                    {
                        using var bmp = new Bitmap(solidCrop.PngPath);
                        var topScanMax = Math.Min(bmp.Height, 12);
                        var leftPx = -1;
                        var rightPx = -1;
                        var topRow = 0;
                        for (var y = 0; y < bmp.Height && leftPx < 0; y++)
                        {
                            for (var x = 0; x < bmp.Width; x++)
                            {
                                if (bmp.GetPixel(x, y).A > 20)
                                {
                                    topRow = y;
                                    leftPx = x;
                                    break;
                                }
                            }
                        }
                        if (leftPx >= 0)
                        {
                            for (var x = bmp.Width - 1; x >= leftPx; x--)
                            {
                                var found = false;
                                for (var y = topRow; y < Math.Min(bmp.Height, topRow + topScanMax); y++)
                                {
                                    if (bmp.GetPixel(x, y).A > 20) { found = true; break; }
                                }
                                if (found) { rightPx = x; break; }
                            }
                            if (rightPx > leftPx + 8)
                            {
                                ledgeY = floorTopY + topRow * CrusadeToSsf2Scale;
                                spec.Ledges.Add(new PortedLedge(solidLeftX + leftPx * CrusadeToSsf2Scale, ledgeY, IsRight: false));
                                spec.Ledges.Add(new PortedLedge(solidLeftX + rightPx * CrusadeToSsf2Scale, ledgeY, IsRight: true));
                            }
                        }
                    }
                    catch
                    {
                        spec.Ledges.Add(new PortedLedge(solidLeftX, floorTopY, IsRight: false));
                        spec.Ledges.Add(new PortedLedge(solidRightX, floorTopY, IsRight: true));
                    }
                }

                if (!spawnsFromScript)
                {
                    var span = Math.Max(120.0, solidRightX - solidLeftX);
                    var midX = (solidLeftX + solidRightX) * 0.5;
                    var spread = Math.Min(160.0, span * 0.30);
                    spec.Spawns.Clear();
                    spec.Spawns.Add(new PortedSpawnPoint(midX - spread, floorTopY - 24, false));
                    spec.Spawns.Add(new PortedSpawnPoint(midX + spread, floorTopY - 24, true));
                    spec.Spawns.Add(new PortedSpawnPoint(midX - spread * 0.45, floorTopY - 24, false));
                    spec.Spawns.Add(new PortedSpawnPoint(midX + spread * 0.45, floorTopY - 24, true));
                }

                if (!hasExplicitRespawn)
                {
                    var midX = (solidLeftX + solidRightX) * 0.5;
                    spec.Respawns.Clear();
                    for (var i = 0; i < 4; i++)
                        spec.Respawns.Add(new PortedSpawnPoint(midX + respOffsets[i], floorTopY - 110));
                }

                spec.SmashBallBounds = new RectD(
                    camRect.X + camRect.Width * 0.10,
                    camRect.Y + camRect.Height * 0.10,
                    camRect.Width * 0.80,
                    Math.Max(120.0, Math.Min(camRect.Height * 0.65, floorTopY - 40 - (camRect.Y + camRect.Height * 0.10))));
            }

            var platCrops = StageImageProcessor.BuildSplitComponentMasks(
                platformSources, procDir, "plat_mask");
            foreach (var p in platCrops)
            {
                spec.SoftPlatformMasks.Add(new PortedMaskImage
                {
                    PngPath = p.PngPath,
                    X = ToSsf2X(p.WorldX),
                    Y = ToSsf2Y(p.WorldY),
                    ScaleX = CrusadeToSsf2Scale,
                    ScaleY = CrusadeToSsf2Scale
                });
            }

            // Camera backgrounds
            void PopulateCameraLayers(GmlContext c, List<PortedCameraLayer> dest, string prefix)
            {
                var bgIndices = c.DrawnBackgrounds.Count > 0
                    ? c.DrawnBackgrounds.Distinct().ToList()
                    : c.Backgrounds.Keys.OrderBy(k => k).ToList();

                foreach (var bgIdx in bgIndices)
                {
                    if (!c.Backgrounds.TryGetValue(bgIdx, out var bgPath))
                        continue;
                    var norm = StageImageProcessor.NormalizeSprite(
                        bgPath, procDir, $"{prefix}_{dest.Count}", 1);
                    var pan = Math.Clamp(c.BgPanFactor, 0.0, 0.4);
                    var targetW = 640.0 * (1.0 + pan * 0.5);
                    var targetH = 360.0 * (1.0 + pan * 0.5);
                    var sx = targetW / Math.Max(1, norm.FrameWidth);
                    var sy = targetH / Math.Max(1, norm.FrameHeight);
                    var coverScale = Math.Max(sx, sy);

                    dest.Add(new PortedCameraLayer
                    {
                        PngPath = norm.PngPath,
                        FrameCount = 1,
                        FrameWidth = norm.FrameWidth,
                        FrameHeight = norm.FrameHeight,
                        Width = norm.FrameWidth * coverScale,
                        Height = norm.FrameHeight * coverScale,
                        ScaleX = coverScale,
                        ScaleY = coverScale,
                        XPanMultiplier = pan,
                        YPanMultiplier = pan * 0.5,
                        AutoScrollX = c.GetArray("background_hspeed", bgIdx, 0) * CrusadeToSsf2Scale,
                        AutoScrollY = c.GetArray("background_vspeed", bgIdx, 0) * CrusadeToSsf2Scale,
                        HorizontalTile = c.GetArray("background_htiled", bgIdx, 0) > 0,
                        Foreground = false
                    });
                }
            }

            PopulateCameraLayers(ctx, spec.CameraLayers, "bg");

            // Alternate visual variants driven by choose(...) / irandom(...) in scr_init
            if (ctx.MaxChooseBranches > 1)
            {
                var variantCount = Math.Min(ctx.MaxChooseBranches, 8);
                var collected = new List<(string Sig, PortedStageVisualVariant Variant)>();

                static string VariantSignature(IEnumerable<PortedCameraLayer> cls, IEnumerable<PortedWorldSprite> wss) =>
                    string.Join("|", cls.Select(c => Path.GetFileName(c.PngPath)))
                    + "||"
                    + string.Join("|", wss.Select(w => $"{Path.GetFileName(w.PngPath)}@{w.X:0.#},{w.Y:0.#}"));

                var v0 = new PortedStageVisualVariant();
                v0.CameraLayers.AddRange(spec.CameraLayers);
                v0.WorldSprites.AddRange(spec.WorldSprites);
                collected.Add((VariantSignature(v0.CameraLayers, v0.WorldSprites), v0));

                for (var branchIdx = 1; branchIdx < variantCount; branchIdx++)
                {
                    var vCtx = new GmlContext(assetDir, hazardsOn: false, primaryStageFolder: primaryStageFolder)
                    {
                        ChooseBranchIndex = branchIdx
                    };
                    vCtx.Run(initSrc);
                    if (drawSrc != null)
                        vCtx.RunDraw(drawSrc);

                    var variant = new PortedStageVisualVariant();
                    PopulateCameraLayers(vCtx, variant.CameraLayers, $"bg_v{branchIdx}");

                    foreach (var inst in vCtx.Instances)
                    {
                        var kind = inst.ObjectType.ToLowerInvariant();
                        if (kind is not ("obj_stage_extra" or "obj_stage_bgd"))
                            continue;
                        if (!inst.Visible || Math.Abs(inst.ScaleX) < 1e-6 || Math.Abs(inst.ScaleY) < 1e-6)
                            continue;
                        if (!vCtx.Sprites.TryGetValue(inst.SpriteIndex, out var spr))
                            continue;
                        var norm = StageImageProcessor.NormalizeSprite(
                            spr.FilePath, procDir, $"ws_v{branchIdx}_{variant.WorldSprites.Count}", spr.Frames, removeBack: spr.RemoveBack);
                        var speed = Math.Abs(inst.ImageSpeed);
                        var ticksPerFrame = norm.FrameCount > 1
                            ? (speed > 0.001 ? Math.Max(1, (int)Math.Round(1.0 / speed)) : 4)
                            : 4;
                        variant.WorldSprites.Add(new PortedWorldSprite
                        {
                            PngPath = norm.PngPath,
                            ExtraStripPngPaths = norm.ExtraStripPngPaths,
                            FrameCount = norm.FrameCount,
                            FrameWidth = norm.FrameWidth,
                            FrameHeight = norm.FrameHeight,
                            FramesPerChunk = norm.FramesPerChunk,
                            TicksPerFrame = ticksPerFrame,
                            X = ToSsf2X(inst.X - spr.OriginX * inst.ScaleX),
                            Y = ToSsf2Y(inst.Y - spr.OriginY * inst.ScaleY),
                            ScaleX = inst.ScaleX * CrusadeToSsf2Scale,
                            ScaleY = inst.ScaleY * CrusadeToSsf2Scale,
                            Alpha = Math.Clamp(inst.Alpha, 0.0, 1.0),
                            Foreground = inst.Depth < 0,
                            DepthOrder = inst.Depth
                        });
                    }
                    variant.WorldSprites.Sort((a, b) => b.DepthOrder.CompareTo(a.DepthOrder));

                    var sig = VariantSignature(variant.CameraLayers, variant.WorldSprites);
                    if (!collected.Any(x => string.Equals(x.Sig, sig, StringComparison.OrdinalIgnoreCase)))
                        collected.Add((sig, variant));
                }

                if (collected.Count > 1)
                {
                    foreach (var (_, variant) in collected)
                        spec.VisualVariants.Add(variant);
                }
            }

            // Music tracks
            foreach (var track in FindMusicTracks(modRoot, rawId, sourceId))
                spec.MusicTracks.Add(track);

            // Dynamic Crusade hazards & scripts (scr_step.txt / scr_user*.txt)
            var stepFile = FindAssetFile(assetDir, "scr_step.txt");
            var hasDynamicStepScript = stepFile != null && !string.IsNullOrWhiteSpace(StripCommentsPublic(File.ReadAllText(stepFile, Encoding.Latin1)));
            if (hasDynamicStepScript)
                ctx.HarvestScriptSpritesAndBackgrounds(assetDir);

            var spriteIdToKey = new Dictionary<int, string>();
            void AddNamedSprite(int id, GmlSprite spr, bool forceKeep = false)
            {
                if (spriteIdToKey.ContainsKey(id)) return;
                if (!forceKeep && collisionOnlySpriteIds.Contains(id) && !visualInstanceSpriteIds.Contains(id))
                    return;
                var key = "cspr_" + id.ToString(CultureInfo.InvariantCulture);
                spriteIdToKey[id] = key;
                var norm = StageImageProcessor.NormalizeSprite(spr.FilePath, procDir, key, spr.Frames);
                spec.RoaNamedSprites.Add(new PortedRoaNamedSprite
                {
                    Name = key,
                    PngPath = norm.PngPath,
                    ExtraStripPngPaths = norm.ExtraStripPngPaths,
                    FrameCount = norm.FrameCount,
                    FrameWidth = norm.FrameWidth,
                    FrameHeight = norm.FrameHeight,
                    FramesPerChunk = norm.FramesPerChunk,
                    OffsetX = spr.OriginX,
                    OffsetY = spr.OriginY,
                    TexScale = 1
                });
            }
            if (hasDynamicStepScript)
            {
                foreach (var kv in ctx.Sprites)
                    AddNamedSprite(kv.Key, kv.Value);
            }

            var soundIdToName = new Dictionary<int, string>();
            var ffmpeg = AppPaths.FfmpegExe;
            void AddStageSfx(int id, string path)
            {
                if (soundIdToName.ContainsKey(id)) return;
                var sfxName = "csfx_" + id.ToString(CultureInfo.InvariantCulture);
                byte[]? mp3Bytes = null;
                try
                {
                    if (Path.GetExtension(path).Equals(".mp3", StringComparison.OrdinalIgnoreCase))
                    {
                        mp3Bytes = File.ReadAllBytes(path);
                    }
                    else if (!string.IsNullOrWhiteSpace(ffmpeg) && File.Exists(ffmpeg))
                    {
                        var outMp3 = Path.Combine(procDir, sfxName + ".mp3");
                        var psi = new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = ffmpeg,
                            Arguments = $"-y -hide_banner -loglevel error -i \"{path}\" -vn -acodec libmp3lame -q:a 5 \"{outMp3}\"",
                            CreateNoWindow = true,
                            UseShellExecute = false
                        };
                        using var p = System.Diagnostics.Process.Start(psi);
                        p?.WaitForExit(15000);
                        if (File.Exists(outMp3))
                            mp3Bytes = File.ReadAllBytes(outMp3);
                    }
                }
                catch { }
                if (mp3Bytes != null && mp3Bytes.Length > 0)
                {
                    soundIdToName[id] = sfxName;
                    spec.StageSfx.Add(new PortedStageSfx { Name = sfxName, Mp3Bytes = mp3Bytes });
                }
            }
            if (hasDynamicStepScript)
            {
                foreach (var kv in ctx.Sounds)
                    AddStageSfx(kv.Key, kv.Value);
            }

            // Dual-layout Hazards ON support when scr_init.txt branches on global.gs_hazard
            if (initSrc.Contains("gs_hazard", StringComparison.OrdinalIgnoreCase))
            {
                var hazCtx = new GmlContext(assetDir, hazardsOn: true, primaryStageFolder: primaryStageFolder);
                hazCtx.Run(initSrc);
                if (drawSrc != null)
                    hazCtx.RunDraw(drawSrc);

                if (hasDynamicStepScript)
                {
                    foreach (var kv in hazCtx.Sounds)
                        AddStageSfx(kv.Key, kv.Value);
                }

                var aetherLayout = new PortedStageAlternateLayout();
                var hazSolidSources = new List<StageImageProcessor.MaskSource>();
                var hazPlatSources = new List<StageImageProcessor.MaskSource>();

                foreach (var inst in hazCtx.Instances)
                {
                    var kind = inst.ObjectType.ToLowerInvariant();
                    if (kind is "obj_edge_left" or "obj_edge_right" or "obj_ledge_left" or "obj_ledge_right")
                    {
                        aetherLayout.Ledges.Add(new PortedLedge(ToSsf2X(inst.X), ToSsf2Y(inst.Y), kind is "obj_edge_right" or "obj_ledge_right"));
                        continue;
                    }

                    var isSolid = IsSolidCollisionObject(kind);
                    var isPlat = IsSoftPlatformObject(kind);
                    var isCollision = isSolid || isPlat;
                    var sprId = (isCollision && inst.MaskIndex >= 0 && hazCtx.Sprites.ContainsKey(inst.MaskIndex))
                        ? inst.MaskIndex
                        : inst.SpriteIndex;
                    if (!hazCtx.Sprites.TryGetValue(sprId, out var spr))
                        continue;

                    if (isSolid)
                    {
                        hazSolidSources.Add(new StageImageProcessor.MaskSource(
                            spr.FilePath, inst.X, inst.Y, spr.OriginX, spr.OriginY, inst.ScaleX, inst.ScaleY, spr.RemoveBack));
                    }
                    else if (isPlat)
                    {
                        hazPlatSources.Add(new StageImageProcessor.MaskSource(
                            spr.FilePath, inst.X, inst.Y, spr.OriginX, spr.OriginY, inst.ScaleX, inst.ScaleY, spr.RemoveBack));
                    }
                    else if (kind is "obj_stage_extra" or "obj_stage_bgd")
                    {
                        if (hasDynamicStepScript)
                            AddNamedSprite(sprId, spr, forceKeep: true);
                        var norm = StageImageProcessor.NormalizeSprite(
                            spr.FilePath, procDir, $"aether_ws_{aetherLayout.WorldSprites.Count}", spr.Frames);
                        var speed = Math.Abs(inst.ImageSpeed);
                        var ticksPerFrame = norm.FrameCount > 1
                            ? (speed > 0.001 ? Math.Max(1, (int)Math.Round(1.0 / speed)) : 4)
                            : 4;
                        var worldX = ToSsf2X(inst.X - spr.OriginX * inst.ScaleX);
                        var worldY = ToSsf2Y(inst.Y - spr.OriginY * inst.ScaleY);
                        aetherLayout.WorldSprites.Add(new PortedWorldSprite
                        {
                            PngPath = norm.PngPath,
                            ExtraStripPngPaths = norm.ExtraStripPngPaths,
                            FrameCount = norm.FrameCount,
                            FrameWidth = norm.FrameWidth,
                            FrameHeight = norm.FrameHeight,
                            FramesPerChunk = norm.FramesPerChunk,
                            TicksPerFrame = ticksPerFrame,
                            X = worldX,
                            Y = worldY,
                            ScaleX = inst.ScaleX * CrusadeToSsf2Scale,
                            ScaleY = inst.ScaleY * CrusadeToSsf2Scale,
                            Alpha = Math.Clamp(inst.Alpha, 0.0, 1.0),
                            Foreground = inst.Depth < 0,
                            DepthOrder = inst.Depth
                        });
                    }
                }

                aetherLayout.WorldSprites.Sort((a, b) => b.DepthOrder.CompareTo(a.DepthOrder));

                var hazAirSeeds = CollectCrusadeAirSeeds(hazCtx,
                    hazCtx.TryGetVar("respawn_x", out var hrx) ? hrx : respX,
                    hazCtx.TryGetVar("respawn_y", out var hry) ? hry : respY);
                var hazSolidCrop = StageImageProcessor.BuildCompositeMask(
                    hazSolidSources, Path.Combine(procDir, "aether_solid_mask.png"), fillSolidInterior: true, airSeeds: hazAirSeeds,
                    clipBounds: (deathL - 64, deathU - 64, deathR + 64, deathD + 64));
                if (hazSolidCrop != null)
                {
                    aetherLayout.SolidTerrainMask = new PortedMaskImage
                    {
                        PngPath = hazSolidCrop.PngPath,
                        X = ToSsf2X(hazSolidCrop.WorldX),
                        Y = ToSsf2Y(hazSolidCrop.WorldY),
                        ScaleX = CrusadeToSsf2Scale,
                        ScaleY = CrusadeToSsf2Scale
                    };
                }

                var hazPlatCrops = StageImageProcessor.BuildSplitComponentMasks(
                    hazPlatSources, procDir, "aether_plat_mask");
                foreach (var p in hazPlatCrops)
                {
                    aetherLayout.SoftPlatformMasks.Add(new PortedMaskImage
                    {
                        PngPath = p.PngPath,
                        X = ToSsf2X(p.WorldX),
                        Y = ToSsf2Y(p.WorldY),
                        ScaleX = CrusadeToSsf2Scale,
                        ScaleY = CrusadeToSsf2Scale
                    });
                }

                if (aetherLayout.Ledges.Count == 0)
                    aetherLayout.Ledges.AddRange(spec.Ledges);

                for (var i = 0; i < 4; i++)
                {
                    if (hazCtx.TryGetArray("player_spawn_x", i, out var sx) &&
                        hazCtx.TryGetArray("player_spawn_y", i, out var sy))
                    {
                        var rx = ToSsf2X(sx);
                        var ry = ToSsf2Y(sy);
                        aetherLayout.Spawns.Add(new PortedSpawnPoint(rx, ry, FaceLeft: rx > 0));
                    }
                }
                if (aetherLayout.Spawns.Count == 0)
                    aetherLayout.Spawns.AddRange(spec.Spawns);

                double hazRespY = 0;
                if (hazCtx.TryGetVar("respawn_x", out var hazRespX) && hazCtx.TryGetVar("respawn_y", out hazRespY))
                {
                    var ssf2HazRespX = ToSsf2X(hazRespX);
                    var ssf2HazRespY = ToSsf2Y(hazRespY);
                    for (var i = 0; i < 4; i++)
                        aetherLayout.Respawns.Add(new PortedSpawnPoint(ssf2HazRespX + respOffsets[i], ssf2HazRespY));
                }
                else
                {
                    aetherLayout.Respawns.AddRange(spec.Respawns);
                }

                if (hazCtx.TryGetVar("background_color", out var hazBgColorVal) && hazBgColorVal > 0)
                {
                    var bgr = (int)Math.Round(hazBgColorVal);
                    aetherLayout.BackdropColorRgb = (uint)(((bgr & 0xFF) << 16) | (((bgr >> 8) & 0xFF) << 8) | ((bgr >> 16) & 0xFF));
                }
                else
                {
                    aetherLayout.BackdropColorRgb = spec.BackdropColorRgb;
                }

                spec.AetherLayout = aetherLayout;
            }

            var initGlobals = new JObject();
            var initSelf = new JObject();
            foreach (var kv in ctx.Vars)
            {
                if (kv.Key.StartsWith("global.", StringComparison.OrdinalIgnoreCase))
                    initGlobals[kv.Key["global.".Length..]] = kv.Value;
                else
                    initSelf[kv.Key] = kv.Value;
            }
            foreach (var kv in ctx.Arrays)
            {
                var arr = new JArray();
                if (kv.Value.Count > 0)
                {
                    var maxIdx = kv.Value.Keys.Max();
                    if (maxIdx >= 0 && maxIdx <= 512)
                    {
                        for (var ai = 0; ai <= maxIdx; ai++)
                            arr.Add(kv.Value.TryGetValue(ai, out var av) ? av : 0.0);
                    }
                }
                if (kv.Key.StartsWith("global.", StringComparison.OrdinalIgnoreCase))
                    initGlobals[kv.Key["global.".Length..]] = arr;
                else
                    initSelf[kv.Key] = arr;
            }
            foreach (var gKey in new[] { "stg_x", "stg_y", "stg_msk_x", "stg_msk_y", "scale" })
            {
                if (!initGlobals.ContainsKey(gKey) && initSelf.TryGetValue(gKey, out var sv))
                    initGlobals[gKey] = sv.DeepClone();
            }

            var crusadeGml = RoaGmlParser.CompileCrusadeStageScripts(
                assetDir,
                initGlobals,
                initSelf,
                spriteIdToKey,
                soundIdToName,
                camR - camL,
                camD - camU,
                centerX,
                centerY,
                CrusadeToSsf2Scale);
            var unsupportedCrusadeCalls = RoaGmlParser.FindUnsupportedHazardCalls(crusadeGml);
            if (unsupportedCrusadeCalls.Count > 0)
            {
                DebugLogger.Log($"[crusade_stage] auto-disabling hazards for '{spec.DisplayName}' — unsupported GML: {string.Join(", ", unsupportedCrusadeCalls)}");
                spec.AetherLayout = null;
            }
            else if (crusadeGml != null)
            {
                spec.RoaGmlProgram = crusadeGml;
            }

            StageSpawnSanitizer.Sanitize(spec);
            return spec;
        }

        /// <summary>
        /// Scans an audio-only archive (such as a Crusade stage's Extra Music Pack on GameBanana)
        /// for music tracks (.mp3/.ogg/.wav/.flac) with loop sample parsing and OGG Vorbis metadata.
        /// Also extracts a stage id hint if files live under <c>music/stage/&lt;stageId&gt;/</c>.
        /// </summary>
        public static List<PortedAudioTrack> FindStandaloneMusicTracks(string rootDir, out string? stageIdHint)
        {
            stageIdHint = null;
            var tracks = new List<PortedAudioTrack>();
            if (string.IsNullOrWhiteSpace(rootDir) || !Directory.Exists(rootDir))
                return tracks;

            var allAudio = Directory.GetFiles(rootDir, "*.*", SearchOption.AllDirectories)
                .Where(f => AudioExts.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase))
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (allAudio.Count == 0)
                return tracks;

            // Prefer non-SFX files if the archive mixes SFX and BGM
            var nonSfx = allAudio.Where(f =>
            {
                var rel = Path.GetRelativePath(rootDir, f);
                var segs = rel.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                return !segs.Take(segs.Length - 1).Any(s =>
                    s.Equals("sfx", StringComparison.OrdinalIgnoreCase)
                    || s.Equals("se", StringComparison.OrdinalIgnoreCase)
                    || s.Equals("sound", StringComparison.OrdinalIgnoreCase)
                    || s.Equals("sounds", StringComparison.OrdinalIgnoreCase));
            }).ToList();
            var picked = nonSfx.Count > 0 ? nonSfx : allAudio;

            // Detect Crusade music/stage/<stageFolder>/ hint if present
            foreach (var file in picked)
            {
                var rel = Path.GetRelativePath(rootDir, file);
                var segs = rel.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                for (var i = 0; i + 2 < segs.Length; i++)
                {
                    if (segs[i].Equals("music", StringComparison.OrdinalIgnoreCase)
                        && segs[i + 1].Equals("stage", StringComparison.OrdinalIgnoreCase)
                        && !string.IsNullOrWhiteSpace(segs[i + 2]))
                    {
                        var sanitized = SanitizeId(segs[i + 2]);
                        if (!string.IsNullOrWhiteSpace(sanitized))
                        {
                            stageIdHint = sanitized;
                            break;
                        }
                    }
                }
                if (stageIdHint != null)
                    break;
            }

            foreach (var file in picked)
            {
                var stem = Path.GetFileNameWithoutExtension(file);
                long startSamples = 0;
                long endSamples = 0;
                var m = LoopSamplesRegex.Match(stem);
                if (m.Success && long.TryParse(m.Groups[1].Value, out var parsedStart))
                {
                    startSamples = parsedStart;
                    if (long.TryParse(m.Groups[2].Value, out var parsedEnd) && parsedEnd > parsedStart)
                        endSamples = parsedEnd;
                    stem = stem[..m.Index].TrimEnd('_', '-', ' ');
                }
                var oggMeta = StageAudioImporter.TryReadOggMetadata(file);
                var sampleRate = oggMeta?.SampleRate > 0 ? oggMeta.SampleRate : 44100;
                var loopMs = startSamples > 0 ? (int)Math.Round(startSamples * 1000.0 / sampleRate) : 0;
                var cleanTitle = Regex.Replace(stem.Replace('_', ' '), @"\s+", " ").Trim();
                if (string.IsNullOrWhiteSpace(cleanTitle) && !string.IsNullOrWhiteSpace(oggMeta?.Title))
                    cleanTitle = oggMeta.Title;
                tracks.Add(new PortedAudioTrack
                {
                    FilePath = file,
                    Title = string.IsNullOrWhiteSpace(cleanTitle) ? PrettifyId(stem) : cleanTitle,
                    LoopStartMs = loopMs,
                    LoopStartSamples = startSamples,
                    LoopEndSamples = endSamples
                });
            }
            return tracks;
        }

        private static List<PortedAudioTrack> FindMusicTracks(string modRoot, string rawId, string sourceId)
        {
            var tracks = new List<PortedAudioTrack>();
            if (string.IsNullOrWhiteSpace(modRoot) || !Directory.Exists(modRoot))
                return tracks;

            var musicDir = Path.Combine(modRoot, "music");
            if (!Directory.Exists(musicDir))
                return tracks;

            var stageSub = Path.Combine(musicDir, "stage", rawId);
            if (!Directory.Exists(stageSub))
                stageSub = Path.Combine(musicDir, "stage", sourceId);
            var searchDir = Directory.Exists(stageSub) ? stageSub : musicDir;

            foreach (var file in Directory.GetFiles(searchDir, "*.*", SearchOption.AllDirectories)
                         .OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
            {
                var ext = Path.GetExtension(file);
                if (!AudioExts.Contains(ext, StringComparer.OrdinalIgnoreCase))
                    continue;
                var stem = Path.GetFileNameWithoutExtension(file);
                long startSamples = 0;
                long endSamples = 0;
                var m = LoopSamplesRegex.Match(stem);
                if (m.Success && long.TryParse(m.Groups[1].Value, out var parsedStart))
                {
                    startSamples = parsedStart;
                    if (long.TryParse(m.Groups[2].Value, out var parsedEnd) && parsedEnd > parsedStart)
                        endSamples = parsedEnd;
                    stem = stem[..m.Index].TrimEnd('_', '-', ' ');
                }
                var oggMeta = StageAudioImporter.TryReadOggMetadata(file);
                var sampleRate = oggMeta?.SampleRate > 0 ? oggMeta.SampleRate : 44100;
                var loopMs = startSamples > 0 ? (int)Math.Round(startSamples * 1000.0 / sampleRate) : 0;
                var cleanTitle = Regex.Replace(stem.Replace('_', ' '), @"\s+", " ").Trim();
                if (string.IsNullOrWhiteSpace(cleanTitle) && !string.IsNullOrWhiteSpace(oggMeta?.Title))
                    cleanTitle = oggMeta.Title;
                tracks.Add(new PortedAudioTrack
                {
                    FilePath = file,
                    Title = string.IsNullOrWhiteSpace(cleanTitle) ? PrettifyId(rawId) : cleanTitle,
                    LoopStartMs = loopMs,
                    LoopStartSamples = startSamples,
                    LoopEndSamples = endSamples
                });
            }
            return tracks;
        }

        private static string? FindPreviewImage(string modRoot, string sourceId, string? assetDir)
        {
            if (!string.IsNullOrWhiteSpace(modRoot) && Directory.Exists(modRoot))
            {
                foreach (var sub in new[]
                         {
                             Path.Combine(modRoot, "gfx", "stgprevs"),
                             Path.Combine(modRoot, "gfx", "stgprev"),
                             Path.Combine(modRoot, "gfx", "stgicons")
                         })
                {
                    if (!Directory.Exists(sub)) continue;
                    var exact = Directory.GetFiles(sub)
                        .FirstOrDefault(f => Path.GetExtension(f).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg"
                            && SanitizeId(Path.GetFileNameWithoutExtension(f)).Equals(sourceId, StringComparison.OrdinalIgnoreCase));
                    if (exact != null) return exact;
                    var any = Directory.GetFiles(sub)
                        .FirstOrDefault(f => Path.GetExtension(f).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg");
                    if (any != null) return any;
                }
            }
            if (!string.IsNullOrWhiteSpace(assetDir) && Directory.Exists(assetDir))
            {
                foreach (var name in new[] { "bg.png", "rem_back.png", "mg.png", "sky.png" })
                {
                    var p = FindAssetFile(assetDir, name);
                    if (p != null) return p;
                }
                var largestPng = Directory.GetFiles(assetDir, "*.png", SearchOption.AllDirectories)
                    .Where(f =>
                    {
                        var fn = Path.GetFileNameWithoutExtension(f).ToLowerInvariant();
                        return !fn.Contains("mask") && !fn.Contains("coll") && !fn.Contains("floor") && !fn.Contains("wall");
                    })
                    .OrderByDescending(f => new FileInfo(f).Length)
                    .FirstOrDefault();
                if (largestPng != null) return largestPng;
            }
            return null;
        }

        private static (string? DisplayName, string? Author, string? Series) ReadCompanionMetadata(string modRoot, string sourceId)
        {
            if (string.IsNullOrWhiteSpace(modRoot) || !Directory.Exists(modRoot))
                return (null, null, null);

            // Check data/sinfo/<id>.json first if present
            var sinfoDir = Path.Combine(modRoot, "data", "sinfo");
            if (Directory.Exists(sinfoDir))
            {
                var jsonFile = Directory.GetFiles(sinfoDir, "*.json").FirstOrDefault();
                if (jsonFile != null)
                {
                    try
                    {
                        var obj = JObject.Parse(File.ReadAllText(jsonFile));
                        var name = obj["name"]?.ToString()?.Trim();
                        var author = obj["author"]?.ToString()?.Trim();
                        if (string.IsNullOrWhiteSpace(author))
                            author = obj["creator"]?.ToString()?.Trim();
                        var series = obj["series"]?.ToString()?.Trim();
                        if (!string.IsNullOrWhiteSpace(name))
                            return (name, string.IsNullOrWhiteSpace(author) ? null : author, series);
                    }
                    catch { }
                }
            }

            // Check 4-line Crusade stage.txt snippet in readme*.txt or *.txt at modRoot, plus Author: / "by <Author>"
            string? foundDisplay = null;
            string? foundSeries = null;
            string? foundAuthor = null;
            foreach (var txtFile in Directory.GetFiles(modRoot, "*.txt", SearchOption.TopDirectoryOnly))
            {
                try
                {
                    var lines = File.ReadAllLines(txtFile)
                        .Select(l => l.Trim())
                        .ToList();
                    for (var i = 0; i + 3 < lines.Count && foundDisplay == null; i++)
                    {
                        if (string.IsNullOrWhiteSpace(lines[i]) || string.IsNullOrWhiteSpace(lines[i + 1]))
                            continue;
                        if (SanitizeId(lines[i]).Equals(sourceId, StringComparison.OrdinalIgnoreCase) &&
                            !lines[i + 1].Contains("http", StringComparison.OrdinalIgnoreCase))
                        {
                            foundDisplay = lines[i + 1];
                            foundSeries = lines[i + 2];
                        }
                    }
                    if (foundAuthor == null)
                    {
                        foreach (var line in lines)
                        {
                            var am = Regex.Match(line, @"^(?:author|creator|made\s+by|stage\s+by|created\s+by)\s*[:\-]\s*(.+)$", RegexOptions.IgnoreCase);
                            if (am.Success)
                            {
                                var cand = am.Groups[1].Value.Trim();
                                if (cand.Length > 0 && cand.Length <= 40 && !cand.Contains("http", StringComparison.OrdinalIgnoreCase))
                                {
                                    foundAuthor = cand;
                                    break;
                                }
                            }
                        }
                    }
                }
                catch { }
            }

            if (foundAuthor == null)
            {
                var rootName = Path.GetFileName(modRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)) ?? "";
                var byMatch = Regex.Match(rootName, @"\bby\s+([A-Za-z0-9_\-\. ]{2,35})$", RegexOptions.IgnoreCase);
                if (byMatch.Success)
                    foundAuthor = byMatch.Groups[1].Value.Trim();
            }

            if (foundDisplay != null || foundAuthor != null)
                return (foundDisplay, foundAuthor, foundSeries);

            return (null, null, null);
        }

        private static List<(double WorldX, double WorldY)> CollectCrusadeAirSeeds(
            GmlContext ctx, double fallbackRespawnX, double fallbackRespawnY)
        {
            var seeds = new List<(double WorldX, double WorldY)>();
            for (var i = 0; i < 6; i++)
            {
                if (ctx.TryGetArray("player_spawn_x", i, out var sx) &&
                    ctx.TryGetArray("player_spawn_y", i, out var sy))
                {
                    seeds.Add((sx, sy - 6.0));
                }
            }
            seeds.Add((fallbackRespawnX, fallbackRespawnY));
            return seeds;
        }

        private static string FindModRootForStageFile(string stopRoot, string filePath)
        {
            var dir = File.Exists(filePath) ? Path.GetDirectoryName(filePath)! : filePath;
            for (var i = 0; i < 4 && !string.IsNullOrEmpty(dir); i++)
            {
                if (Directory.Exists(Path.Combine(dir, "gfx")) || Directory.Exists(Path.Combine(dir, "music")))
                    return dir;
                if (string.Equals(Path.GetFullPath(dir).TrimEnd('\\'), Path.GetFullPath(stopRoot).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                    break;
                var parent = Path.GetDirectoryName(dir);
                if (string.IsNullOrEmpty(parent) || parent == dir) break;
                dir = parent;
            }
            return File.Exists(filePath) ? Path.GetDirectoryName(filePath)! : filePath;
        }

        private static readonly Regex StageFolderPrefixRegex = new(
            @"(?:^|[""'])stage/([^/""']+)/",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static string? DetectPrimaryStageFolder(string scriptSrc, string rawId)
        {
            if (string.IsNullOrWhiteSpace(scriptSrc))
                return null;
            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (Match m in StageFolderPrefixRegex.Matches(scriptSrc))
            {
                var folder = m.Groups[1].Value.Trim();
                if (folder.Length > 0)
                    counts[folder] = counts.GetValueOrDefault(folder) + 1;
            }
            if (counts.Count == 0)
                return null;
            if (!string.IsNullOrWhiteSpace(rawId) && counts.ContainsKey(rawId))
                return rawId;
            var best = counts.OrderByDescending(kv => kv.Value).First();
            return best.Value >= 2 ? best.Key : null;
        }

        private static string? FindAssetFile(string assetDir, string requestedPath, string? primaryStageFolder = null)
        {
            var clean = requestedPath.Trim().Trim('\'', '"').Replace('\\', '/');
            var parts = clean.Split('/', StringSplitOptions.RemoveEmptyEntries);

            // In Crusade, modders disable leftover template masks/props by pointing them at a non-existent
            // stage folder (e.g. "stage/ps/mask_platform.png" or "stage/teststage/fire.png" inside ps5.bin).
            // Honor that mismatch so disabled invisible platforms and misplaced props are not resurrected.
            if (!string.IsNullOrWhiteSpace(primaryStageFolder) &&
                parts.Length >= 3 &&
                parts[0].Equals("stage", StringComparison.OrdinalIgnoreCase) &&
                !parts[1].Equals(primaryStageFolder, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var leaf = Path.GetFileName(clean);
            if (string.IsNullOrWhiteSpace(leaf))
                return null;

            var direct = Path.Combine(assetDir, leaf);
            if (File.Exists(direct))
                return direct;

            var allFiles = Directory.GetFiles(assetDir, "*", SearchOption.AllDirectories);
            var exactLeaf = allFiles.FirstOrDefault(f => Path.GetFileName(f).Equals(leaf, StringComparison.OrdinalIgnoreCase));
            if (exactLeaf != null)
                return exactLeaf;

            // Crusade .bin archives flatten subdirectories into ITEMFILE_<subdir>_<filename>
            // e.g. "stage/castlededede/backgrounds/bg0.png" -> "ITEMFILE_backgrounds_bg0.png"
            if (parts.Length >= 2)
            {
                var subRel = parts.Length >= 3 && parts[0].Equals("stage", StringComparison.OrdinalIgnoreCase)
                    ? string.Join("_", parts.Skip(2))
                    : string.Join("_", parts);
                var itemName = "ITEMFILE_" + subRel;
                var itemMatch = allFiles.FirstOrDefault(f => Path.GetFileName(f).Equals(itemName, StringComparison.OrdinalIgnoreCase));
                if (itemMatch != null)
                    return itemMatch;
            }

            var suffix = "_" + leaf;
            return allFiles.FirstOrDefault(f =>
                Path.GetFileName(f).StartsWith("ITEMFILE_", StringComparison.OrdinalIgnoreCase) &&
                Path.GetFileName(f).EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
        }

        public static string SanitizeId(string raw)
        {
            var s = Regex.Replace((raw ?? "").Trim().ToLowerInvariant(), @"[^a-z0-9_]+", "_").Trim('_');
            if (string.IsNullOrEmpty(s))
                s = "crusade_stage";
            if (!char.IsLetter(s[0]))
                s = "stage_" + s;
            return s;
        }

        public static string PrettifyId(string raw)
        {
            var s = Regex.Replace((raw ?? "").Replace('_', ' ').Trim(), @"\s+", " ");
            return string.IsNullOrWhiteSpace(s) ? "Crusade Stage" : s;
        }

        private static bool IsSolidCollisionObject(string kind) =>
            kind is "obj_floor" or "obj_leftwall" or "obj_rightwall" or "obj_ceiling"
                or "obj_slope" or "obj_slope_left" or "obj_slope_right"
                or "obj_solid" or "obj_solid_floor" or "obj_ground"
                or "obj_floor_moving" or "obj_wall";

        private static bool IsSoftPlatformObject(string kind) =>
            kind is "obj_platform" or "obj_plat" or "obj_semisolid" or "obj_plat_moving";

        private static string StripCommentsPublic(string src)
        {
            src = Regex.Replace(src, @"/\*[\s\S]*?\*/", " ");
            return Regex.Replace(src, @"//[^\r\n]*", "");
        }

        // ---- Lightweight GML Declarative Evaluator (Hazards OFF) ----
        private sealed class GmlSprite
        {
            public string FilePath { get; init; } = "";
            public int Frames { get; init; } = 1;
            public double OriginX { get; init; }
            public double OriginY { get; init; }
            public bool RemoveBack { get; init; }
        }

        private sealed class GmlInstance
        {
            public string ObjectType { get; init; } = "";
            public double X { get; set; }
            public double Y { get; set; }
            public int SpriteIndex { get; set; } = -1;
            public int MaskIndex { get; set; } = -1;
            public double ScaleX { get; set; } = 1.0;
            public double ScaleY { get; set; } = 1.0;
            public double Depth { get; set; }
            public double Alpha { get; set; } = 1.0;
            public double ImageSpeed { get; set; } = 1.0;
            public bool Visible { get; set; } = true;
        }

        private sealed class GmlContext
        {
            private const int MaxSteps = 50_000;
            private readonly string _assetDir;
            private readonly string? _primaryStageFolder;
            private readonly Dictionary<string, double> _vars = new(StringComparer.OrdinalIgnoreCase);
            private readonly Dictionary<string, Dictionary<int, double>> _arrays = new(StringComparer.OrdinalIgnoreCase);
            private readonly Dictionary<string, GmlInstance> _namedObjects = new(StringComparer.OrdinalIgnoreCase);
            private int _nextSpriteId = 100;
            private int _nextSoundId = 1;
            private int _steps;

            public Dictionary<int, GmlSprite> Sprites { get; } = new();
            public Dictionary<int, string> Sounds { get; } = new();
            public IReadOnlyDictionary<string, double> Vars => _vars;
            public IReadOnlyDictionary<string, Dictionary<int, double>> Arrays => _arrays;
            public Dictionary<int, string> Backgrounds { get; } = new();
            public List<GmlInstance> Instances { get; } = new();
            public List<int> DrawnBackgrounds { get; } = new();
            public double BgPanFactor { get; private set; }
            public int? ChooseBranchIndex { get; init; }
            public int MaxChooseBranches { get; private set; }

            public GmlContext(string assetDir, bool hazardsOn = false, string? primaryStageFolder = null)
            {
                _assetDir = assetDir;
                _primaryStageFolder = primaryStageFolder;
                _vars["global.gs_hazard"] = hazardsOn ? 1 : 0;
                _vars["hazards"] = hazardsOn ? 1 : 0;
                _vars["scale"] = 1.0;
                _vars["c_white"] = 16777215;
                _vars["pi"] = Math.PI;
            }

            public double GetVar(string name, double fallback = 0) =>
                _vars.TryGetValue(name, out var v) ? v : fallback;

            public bool TryGetVar(string name, out double val) =>
                _vars.TryGetValue(name, out val);

            public bool TryGetArray(string name, int index, out double val)
            {
                if (_arrays.TryGetValue(name, out var arr) && arr.TryGetValue(index, out val))
                    return true;
                val = 0;
                return false;
            }

            public double GetArray(string name, int index, double fallback = 0) =>
                TryGetArray(name, index, out var v) ? v : fallback;

            public void Run(string script)
            {
                var tokens = Tokenize(StripComments(script));
                var pos = 0;
                ExecBlock(tokens, ref pos, stopOnBrace: false, withTarget: null);
            }

            public void RunDraw(string script)
            {
                var clean = StripComments(script);
                var panMatch = Regex.Match(clean, @"stage_bg_projection\s*\(\s*([^,)]+)");
                if (panMatch.Success && double.TryParse(panMatch.Groups[1].Value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var pan))
                    BgPanFactor = pan;

                foreach (Match m in Regex.Matches(clean, @"draw_background\w*\s*\(\s*background_index\s*\[\s*(\d+)\s*\]"))
                {
                    if (int.TryParse(m.Groups[1].Value, out var idx))
                        DrawnBackgrounds.Add(idx);
                }
            }

            private static string StripComments(string src)
            {
                src = Regex.Replace(src, @"/\*[\s\S]*?\*/", " ");
                src = Regex.Replace(src, @"//[^\r\n]*", "");
                return src;
            }

            private void ExecBlock(List<string> tok, ref int pos, bool stopOnBrace, string? withTarget)
            {
                while (pos < tok.Count && _steps++ < MaxSteps)
                {
                    var before = pos;
                    var t = tok[pos];
                    if (stopOnBrace && t == "}") { pos++; return; }
                    if (t == ";" || t == "{") { pos++; continue; }

                    if (t == "var")
                    {
                        pos++;
                        // Support "var o = instance_create(...);" without skipping the initializer
                        if (pos + 1 < tok.Count && tok[pos + 1] == "=")
                            continue;
                        while (pos < tok.Count && tok[pos] != ";" && tok[pos] != "{" && tok[pos] != "}")
                        {
                            if (pos + 1 < tok.Count && tok[pos + 1] == "=")
                                break;
                            pos++;
                        }
                        continue;
                    }
                    if (t == "if")
                    {
                        pos++;
                        var cond = EvalExpr(tok, ref pos, withTarget);
                        var isTrue = Math.Abs(cond) > 1e-9;
                        if (isTrue)
                        {
                            ExecStatementOrBlock(tok, ref pos, withTarget);
                            if (pos < tok.Count && tok[pos] == "else")
                            {
                                pos++;
                                SkipStatementOrBlock(tok, ref pos);
                            }
                        }
                        else
                        {
                            SkipStatementOrBlock(tok, ref pos);
                            if (pos < tok.Count && tok[pos] == "else")
                            {
                                pos++;
                                ExecStatementOrBlock(tok, ref pos, withTarget);
                            }
                        }
                        continue;
                    }
                    if (t == "with")
                    {
                        pos++;
                        ExecWith(tok, ref pos, withTarget);
                        continue;
                    }
                    if (t == "repeat")
                    {
                        pos++;
                        var count = (int)Math.Clamp(Math.Round(EvalExpr(tok, ref pos, withTarget)), 0, 256);
                        var bodyStart = pos;
                        SkipStatementOrBlock(tok, ref pos);
                        var bodyEnd = pos;
                        if (count > 0 && bodyEnd > bodyStart)
                        {
                            var bodySlice = tok.GetRange(bodyStart, bodyEnd - bodyStart);
                            for (var r = 0; r < count && _steps < MaxSteps; r++)
                            {
                                var bp = 0;
                                ExecStatementOrBlock(bodySlice, ref bp, withTarget);
                            }
                        }
                        continue;
                    }
                    if (t == "while")
                    {
                        pos++;
                        var condStart = pos;
                        SkipParenOrExpr(tok, ref pos);
                        var condEnd = pos;
                        var bodyStart = pos;
                        SkipStatementOrBlock(tok, ref pos);
                        var bodyEnd = pos;
                        if (condEnd > condStart && bodyEnd > bodyStart)
                        {
                            var condSlice = tok.GetRange(condStart, condEnd - condStart);
                            var bodySlice = tok.GetRange(bodyStart, bodyEnd - bodyStart);
                            for (var iter = 0; iter < 256 && _steps < MaxSteps; iter++)
                            {
                                var cp = 0;
                                if (Math.Abs(EvalExpr(condSlice, ref cp, withTarget)) <= 1e-9)
                                    break;
                                var bp = 0;
                                ExecStatementOrBlock(bodySlice, ref bp, withTarget);
                            }
                        }
                        continue;
                    }
                    if (t == "for")
                    {
                        pos++;
                        if (pos < tok.Count && tok[pos] == "(")
                        {
                            pos++;
                            var initStart = pos;
                            while (pos < tok.Count && tok[pos] != ";" && tok[pos] != ")") pos++;
                            var initSlice = tok.GetRange(initStart, pos - initStart);
                            if (pos < tok.Count && tok[pos] == ";") pos++;
                            var condStart = pos;
                            while (pos < tok.Count && tok[pos] != ";" && tok[pos] != ")") pos++;
                            var condSlice = tok.GetRange(condStart, pos - condStart);
                            if (pos < tok.Count && tok[pos] == ";") pos++;
                            var stepStart = pos;
                            var depth = 1;
                            while (pos < tok.Count && depth > 0)
                            {
                                if (tok[pos] == "(") depth++;
                                else if (tok[pos] == ")") depth--;
                                if (depth > 0) pos++;
                            }
                            var stepSlice = tok.GetRange(stepStart, Math.Max(0, pos - stepStart));
                            if (pos < tok.Count && tok[pos] == ")") pos++;
                            var bodyStart = pos;
                            SkipStatementOrBlock(tok, ref pos);
                            var bodyEnd = pos;

                            if (initSlice.Count > 0)
                            {
                                var ip = 0;
                                ExecBlock(initSlice, ref ip, stopOnBrace: false, withTarget: withTarget);
                            }
                            if (bodyEnd > bodyStart)
                            {
                                var bodySlice = tok.GetRange(bodyStart, bodyEnd - bodyStart);
                                for (var iter = 0; iter < 256 && _steps < MaxSteps; iter++)
                                {
                                    if (condSlice.Count > 0)
                                    {
                                        var cp = 0;
                                        if (Math.Abs(EvalExpr(condSlice, ref cp, withTarget)) <= 1e-9)
                                            break;
                                    }
                                    var bp = 0;
                                    ExecStatementOrBlock(bodySlice, ref bp, withTarget);
                                    if (stepSlice.Count > 0)
                                    {
                                        var sp = 0;
                                        ExecBlock(stepSlice, ref sp, stopOnBrace: false, withTarget: withTarget);
                                    }
                                }
                            }
                        }
                        else
                        {
                            SkipStatementOrBlock(tok, ref pos);
                        }
                        continue;
                    }
                    if (t == "switch")
                    {
                        pos++;
                        var switchVal = EvalExpr(tok, ref pos, withTarget);
                        ExecSwitch(tok, ref pos, switchVal, withTarget);
                        continue;
                    }

                    // Statement: either func(...) or lhs = expr
                    if (pos + 1 < tok.Count && tok[pos + 1] == "(")
                    {
                        _ = EvalExpr(tok, ref pos, withTarget);
                        if (pos < tok.Count && tok[pos] == ";") pos++;
                        continue;
                    }

                    // Assignment LHS: ident or ident[idx] or ident[idx].prop or ident.prop
                    var lhs = tok[pos++];
                    if (pos < tok.Count && tok[pos] == "[")
                    {
                        pos++;
                        var idx = (int)Math.Round(EvalExpr(tok, ref pos, withTarget));
                        if (pos < tok.Count && tok[pos] == "]") pos++;
                        var arrKey = $"{lhs}[{idx}]";
                        if (pos < tok.Count && tok[pos].StartsWith(".", StringComparison.Ordinal))
                        {
                            var prop = tok[pos++][1..];
                            if (pos < tok.Count && tok[pos] is "=" or "+=" or "-=" or "*=" or "/=")
                            {
                                var op = tok[pos++];
                                var rhs = EvalExpr(tok, ref pos, withTarget);
                                if (_namedObjects.TryGetValue(arrKey, out var inst))
                                    SetInstanceProp(inst, prop, op, rhs);
                            }
                            continue;
                        }
                        if (pos < tok.Count && tok[pos] is "=" or "+=" or "-=" or "*=" or "/=")
                        {
                            var op = tok[pos++];
                            _lastCreatedInstance = null;
                            var rhs = EvalExpr(tok, ref pos, withTarget);
                            if (_lastCreatedInstance != null)
                            {
                                _namedObjects[arrKey] = _lastCreatedInstance;
                                _lastCreatedInstance = null;
                            }
                            if (!_arrays.TryGetValue(lhs, out var arr))
                            {
                                arr = new Dictionary<int, double>();
                                _arrays[lhs] = arr;
                            }
                            arr.TryGetValue(idx, out var cur);
                            arr[idx] = ApplyAssignOp(cur, op, rhs);
                            if (lhs.Equals("background_index", StringComparison.OrdinalIgnoreCase) && _lastBgPath != null)
                                Backgrounds[idx] = _lastBgPath;
                        }
                        continue;
                    }

                    if (pos < tok.Count && tok[pos] is "=" or "+=" or "-=" or "*=" or "/=")
                    {
                        var op = tok[pos++];
                        if (lhs.Contains('.', StringComparison.Ordinal) && !lhs.StartsWith("global.", StringComparison.OrdinalIgnoreCase))
                        {
                            var dot = lhs.IndexOf('.');
                            var objName = lhs[..dot];
                            var prop = lhs[(dot + 1)..];
                            var rhs = EvalExpr(tok, ref pos, withTarget);
                            if (_namedObjects.TryGetValue(objName, out var inst))
                                SetInstanceProp(inst, prop, op, rhs);
                            else
                                _vars[lhs] = ApplyAssignOp(GetVar(lhs), op, rhs);
                        }
                        else
                        {
                            // Check if rhs is an instance_create(...) that returns an object ref
                            _lastCreatedInstance = null;
                            var rhs = EvalExpr(tok, ref pos, withTarget);
                            if (_lastCreatedInstance != null)
                            {
                                _namedObjects[lhs] = _lastCreatedInstance;
                                _lastCreatedInstance = null;
                            }
                            else if (withTarget != null && _namedObjects.TryGetValue(withTarget, out var wtInst))
                            {
                                SetInstanceProp(wtInst, lhs, op, rhs);
                            }
                            else
                            {
                                _vars[lhs] = ApplyAssignOp(GetVar(lhs), op, rhs);
                            }
                        }
                        continue;
                    }

                    // Unknown token sequence — advance safely
                    if (pos == before) pos++;
                }
            }

            private void ExecStatementOrBlock(List<string> tok, ref int pos, string? withTarget)
            {
                if (pos < tok.Count && tok[pos] == "{")
                {
                    pos++;
                    ExecBlock(tok, ref pos, stopOnBrace: true, withTarget: withTarget);
                }
                else if (pos < tok.Count)
                {
                    var singleEnd = FindStatementEnd(tok, pos);
                    var sub = tok.GetRange(pos, singleEnd - pos);
                    var subPos = 0;
                    ExecBlock(sub, ref subPos, stopOnBrace: false, withTarget: withTarget);
                    pos = singleEnd;
                }
            }

            private static void SkipStatementOrBlock(List<string> tok, ref int pos)
            {
                if (pos >= tok.Count) return;
                if (tok[pos] == "(")
                {
                    var depth = 0;
                    do
                    {
                        if (tok[pos] == "(") depth++;
                        else if (tok[pos] == ")") depth--;
                        pos++;
                    } while (pos < tok.Count && depth > 0);
                }
                if (pos < tok.Count && tok[pos] == "{")
                {
                    var depth = 0;
                    do
                    {
                        if (tok[pos] == "{") depth++;
                        else if (tok[pos] == "}") depth--;
                        pos++;
                    } while (pos < tok.Count && depth > 0);
                }
                else
                {
                    pos = FindStatementEnd(tok, pos);
                }
            }

            private static int FindStatementEnd(List<string> tok, int start)
            {
                var p = start;
                var paren = 0;
                while (p < tok.Count)
                {
                    if (tok[p] == "(") paren++;
                    else if (tok[p] == ")") paren = Math.Max(0, paren - 1);
                    else if (paren == 0 && (tok[p] == ";" || tok[p] == "}"))
                    {
                        if (tok[p] == ";") p++;
                        else if (p == start) p++;
                        break;
                    }
                    p++;
                }
                return p;
            }

            private static void SkipParenOrExpr(List<string> tok, ref int pos)
            {
                if (pos >= tok.Count) return;
                if (tok[pos] == "(")
                {
                    var depth = 0;
                    do
                    {
                        if (tok[pos] == "(") depth++;
                        else if (tok[pos] == ")") depth--;
                        pos++;
                    } while (pos < tok.Count && depth > 0);
                    return;
                }
                while (pos < tok.Count && tok[pos] != "{" && tok[pos] != ";" && tok[pos] != ")")
                    pos++;
            }

            private void ExecSwitch(List<string> tok, ref int pos, double switchVal, string? withTarget)
            {
                if (pos >= tok.Count || tok[pos] != "{")
                {
                    SkipStatementOrBlock(tok, ref pos);
                    return;
                }
                pos++;
                var bodyStart = pos;
                var depth = 1;
                while (pos < tok.Count && depth > 0)
                {
                    if (tok[pos] == "{") depth++;
                    else if (tok[pos] == "}") depth--;
                    pos++;
                }
                var bodyEnd = Math.Max(bodyStart, pos - 1);
                if (bodyEnd <= bodyStart) return;
                var body = tok.GetRange(bodyStart, bodyEnd - bodyStart);

                var cases = new List<(bool IsDefault, double Val, int Start)>();
                for (var p = 0; p < body.Count; p++)
                {
                    if (body[p].Equals("case", StringComparison.OrdinalIgnoreCase))
                    {
                        var cp = p + 1;
                        var val = EvalExpr(body, ref cp, withTarget);
                        if (cp < body.Count && body[cp] == ":") cp++;
                        cases.Add((false, val, cp));
                        p = Math.Max(p, cp - 1);
                    }
                    else if (body[p].Equals("default", StringComparison.OrdinalIgnoreCase))
                    {
                        var cp = p + 1;
                        if (cp < body.Count && body[cp] == ":") cp++;
                        cases.Add((true, 0, cp));
                        p = Math.Max(p, cp - 1);
                    }
                }
                var matchStart = -1;
                var defaultStart = -1;
                foreach (var c in cases)
                {
                    if (c.IsDefault) { if (defaultStart < 0) defaultStart = c.Start; }
                    else if (Math.Abs(c.Val - switchVal) < 1e-9) { matchStart = c.Start; break; }
                }
                var execFrom = matchStart >= 0 ? matchStart : defaultStart;
                if (execFrom < 0) return;
                var sub = new List<string>();
                for (var p = execFrom; p < body.Count; p++)
                {
                    if (body[p].Equals("break", StringComparison.OrdinalIgnoreCase)) break;
                    if (body[p].Equals("case", StringComparison.OrdinalIgnoreCase) || body[p].Equals("default", StringComparison.OrdinalIgnoreCase))
                    {
                        while (p < body.Count && body[p] != ":") p++;
                        continue;
                    }
                    sub.Add(body[p]);
                }
                if (sub.Count > 0)
                {
                    var sp = 0;
                    ExecBlock(sub, ref sp, stopOnBrace: false, withTarget: withTarget);
                }
            }

            private int _withSeq;

            private void ExecWith(List<string> tok, ref int pos, string? outerWithTarget)
            {
                string? targetName = null;
                GmlInstance? created = null;

                if (pos < tok.Count && tok[pos] == "(")
                {
                    pos++;
                    if (pos + 1 < tok.Count && tok[pos + 1] == "(")
                    {
                        // e.g. with (instance_create(x, y, obj_floor)) { ... }
                        _lastCreatedInstance = null;
                        _ = EvalExpr(tok, ref pos, outerWithTarget);
                        created = _lastCreatedInstance;
                        _lastCreatedInstance = null;
                    }
                    else if (pos < tok.Count && tok[pos] != ")")
                    {
                        var ident = tok[pos++];
                        if (pos < tok.Count && tok[pos] == "[")
                        {
                            pos++;
                            var idx = (int)Math.Round(EvalExpr(tok, ref pos, outerWithTarget));
                            if (pos < tok.Count && tok[pos] == "]") pos++;
                            targetName = $"{ident}[{idx}]";
                        }
                        else
                        {
                            targetName = ident;
                        }
                    }
                    var depth = 1;
                    while (pos < tok.Count && depth > 0)
                    {
                        if (tok[pos] == "(") depth++;
                        else if (tok[pos] == ")") depth--;
                        pos++;
                    }
                }

                if (created != null)
                {
                    var key = $"__with_{++_withSeq}";
                    _namedObjects[key] = created;
                    try
                    {
                        ExecStatementOrBlock(tok, ref pos, key);
                    }
                    finally
                    {
                        _namedObjects.Remove(key);
                    }
                    return;
                }

                if (targetName != null && !_namedObjects.ContainsKey(targetName))
                {
                    var matching = Instances.Where(i => i.ObjectType.Equals(targetName, StringComparison.OrdinalIgnoreCase)).ToList();
                    if (matching.Count > 0)
                    {
                        var bodyStart = pos;
                        SkipStatementOrBlock(tok, ref pos);
                        var bodyEnd = pos;
                        if (bodyEnd > bodyStart)
                        {
                            var bodySlice = tok.GetRange(bodyStart, bodyEnd - bodyStart);
                            foreach (var inst in matching)
                            {
                                var key = $"__with_{++_withSeq}";
                                _namedObjects[key] = inst;
                                try
                                {
                                    var bp = 0;
                                    ExecStatementOrBlock(bodySlice, ref bp, key);
                                }
                                finally
                                {
                                    _namedObjects.Remove(key);
                                }
                            }
                        }
                        return;
                    }
                }

                ExecStatementOrBlock(tok, ref pos, targetName);
            }

            private static double ApplyAssignOp(double cur, string op, double rhs) => op switch
            {
                "+=" => cur + rhs,
                "-=" => cur - rhs,
                "*=" => cur * rhs,
                "/=" => Math.Abs(rhs) > 1e-9 ? cur / rhs : cur,
                _ => rhs
            };

            private static void SetInstanceProp(GmlInstance inst, string prop, string op, double val)
            {
                switch (prop.ToLowerInvariant())
                {
                    case "x": inst.X = ApplyAssignOp(inst.X, op, val); break;
                    case "y": inst.Y = ApplyAssignOp(inst.Y, op, val); break;
                    case "sprite_index": inst.SpriteIndex = (int)Math.Round(ApplyAssignOp(inst.SpriteIndex, op, val)); break;
                    case "mask_index": inst.MaskIndex = (int)Math.Round(ApplyAssignOp(inst.MaskIndex, op, val)); break;
                    case "image_xscale": inst.ScaleX = ApplyAssignOp(inst.ScaleX, op, val); break;
                    case "image_yscale": inst.ScaleY = ApplyAssignOp(inst.ScaleY, op, val); break;
                    case "depth": inst.Depth = ApplyAssignOp(inst.Depth, op, val); break;
                    case "image_alpha": inst.Alpha = ApplyAssignOp(inst.Alpha, op, val); break;
                    case "image_speed": inst.ImageSpeed = ApplyAssignOp(inst.ImageSpeed, op, val); break;
                    case "visible": inst.Visible = Math.Abs(ApplyAssignOp(inst.Visible ? 1 : 0, op, val)) > 1e-9; break;
                }
            }

            private GmlInstance? _lastCreatedInstance;
            private string? _lastBgPath;

            private double EvalExpr(List<string> tok, ref int pos, string? withTarget) =>
                EvalOr(tok, ref pos, withTarget);

            private double EvalOr(List<string> tok, ref int pos, string? wt)
            {
                var v = EvalAnd(tok, ref pos, wt);
                while (pos < tok.Count && tok[pos] == "||")
                {
                    pos++;
                    var r = EvalAnd(tok, ref pos, wt);
                    v = (Math.Abs(v) > 1e-9 || Math.Abs(r) > 1e-9) ? 1 : 0;
                }
                return v;
            }

            private double EvalAnd(List<string> tok, ref int pos, string? wt)
            {
                var v = EvalCmp(tok, ref pos, wt);
                while (pos < tok.Count && tok[pos] == "&&")
                {
                    pos++;
                    var r = EvalCmp(tok, ref pos, wt);
                    v = (Math.Abs(v) > 1e-9 && Math.Abs(r) > 1e-9) ? 1 : 0;
                }
                return v;
            }

            private double EvalCmp(List<string> tok, ref int pos, string? wt)
            {
                var v = EvalAdd(tok, ref pos, wt);
                while (pos < tok.Count && tok[pos] is "==" or "=" or "!=" or "<" or ">" or "<=" or ">=")
                {
                    var op = tok[pos++];
                    var r = EvalAdd(tok, ref pos, wt);
                    v = op switch
                    {
                        "==" or "=" => Math.Abs(v - r) < 1e-9 ? 1 : 0,
                        "!=" => Math.Abs(v - r) >= 1e-9 ? 1 : 0,
                        "<" => v < r ? 1 : 0,
                        ">" => v > r ? 1 : 0,
                        "<=" => v <= r ? 1 : 0,
                        ">=" => v >= r ? 1 : 0,
                        _ => 0
                    };
                }
                return v;
            }

            private double EvalAdd(List<string> tok, ref int pos, string? wt)
            {
                var v = EvalMul(tok, ref pos, wt);
                while (pos < tok.Count && (tok[pos] == "+" || tok[pos] == "-"))
                {
                    var op = tok[pos++];
                    var r = EvalMul(tok, ref pos, wt);
                    v = op == "+" ? v + r : v - r;
                }
                return v;
            }

            private double EvalMul(List<string> tok, ref int pos, string? wt)
            {
                var v = EvalUnary(tok, ref pos, wt);
                while (pos < tok.Count && (tok[pos] == "*" || tok[pos] == "/"))
                {
                    var op = tok[pos++];
                    var r = EvalUnary(tok, ref pos, wt);
                    v = op == "*" ? v * r : (Math.Abs(r) > 1e-9 ? v / r : 0);
                }
                return v;
            }

            private double EvalUnary(List<string> tok, ref int pos, string? wt)
            {
                if (pos >= tok.Count) return 0;
                if (tok[pos] == "-") { pos++; return -EvalUnary(tok, ref pos, wt); }
                if (tok[pos] == "+") { pos++; return EvalUnary(tok, ref pos, wt); }
                if (tok[pos] == "!") { pos++; return Math.Abs(EvalUnary(tok, ref pos, wt)) > 1e-9 ? 0 : 1; }
                return EvalPrimary(tok, ref pos, wt);
            }

            private double EvalPrimary(List<string> tok, ref int pos, string? wt)
            {
                if (pos >= tok.Count) return 0;
                var t = tok[pos];
                if (t == "(")
                {
                    pos++;
                    var v = EvalExpr(tok, ref pos, wt);
                    if (pos < tok.Count && tok[pos] == ")") pos++;
                    return v;
                }
                if (t.StartsWith("\"", StringComparison.Ordinal) || t.StartsWith("'", StringComparison.Ordinal))
                {
                    pos++;
                    return 0;
                }
                if (double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out var num))
                {
                    pos++;
                    return num;
                }

                pos++;
                // Function call?
                if (pos < tok.Count && tok[pos] == "(")
                {
                    pos++;
                    var args = new List<(double Num, string? Str)>();
                    while (pos < tok.Count && tok[pos] != ")")
                    {
                        if (tok[pos] == ",") { pos++; continue; }
                        var beforeArg = pos;
                        args.Add(EvalArg(tok, ref pos, wt));
                        if (pos == beforeArg) pos++;
                    }
                    if (pos < tok.Count && tok[pos] == ")") pos++;
                    return CallFunction(t, args);
                }

                // Array read?
                if (pos < tok.Count && tok[pos] == "[")
                {
                    pos++;
                    var idx = (int)Math.Round(EvalExpr(tok, ref pos, wt));
                    if (pos < tok.Count && tok[pos] == "]") pos++;
                    return GetArray(t, idx, 0);
                }

                // other.<var> in a with(...) block
                if (t.StartsWith("other.", StringComparison.OrdinalIgnoreCase))
                    return GetVar(t["other.".Length..], 0);

                if (t.Contains('.', StringComparison.Ordinal) && !t.StartsWith("global.", StringComparison.OrdinalIgnoreCase))
                {
                    var dot = t.IndexOf('.');
                    var obj = t[..dot];
                    var prop = t[(dot + 1)..];
                    if (_namedObjects.TryGetValue(obj, out var inst) && prop.Equals("id", StringComparison.OrdinalIgnoreCase))
                    {
                        _lastCreatedInstance = inst;
                        return 0;
                    }
                }

                return GetVar(t, 0);
            }

            private static bool IsStringLiteral(string token) =>
                token.Length >= 2 &&
                ((token[0] == '"' && token[^1] == '"') || (token[0] == '\'' && token[^1] == '\''));

            private (double Num, string? Str) EvalArg(List<string> tok, ref int pos, string? wt)
            {
                if (pos < tok.Count &&
                    pos + 1 < tok.Count && (tok[pos + 1] == "," || tok[pos + 1] == ")") &&
                    tok[pos].StartsWith("obj_", StringComparison.OrdinalIgnoreCase))
                {
                    var ident = tok[pos++];
                    return (0, ident);
                }

                if (pos < tok.Count && (IsStringLiteral(tok[pos]) ||
                    (tok[pos].Equals("string", StringComparison.OrdinalIgnoreCase) && pos + 1 < tok.Count && tok[pos + 1] == "(")))
                {
                    var sb = new StringBuilder();
                    while (pos < tok.Count && tok[pos] != "," && tok[pos] != ")")
                    {
                        var beforePart = pos;
                        if (tok[pos] == "+") { pos++; continue; }
                        if (IsStringLiteral(tok[pos]))
                        {
                            sb.Append(tok[pos][1..^1]);
                            pos++;
                        }
                        else if (tok[pos].Equals("string", StringComparison.OrdinalIgnoreCase) && pos + 1 < tok.Count && tok[pos + 1] == "(")
                        {
                            pos += 2;
                            var val = EvalExpr(tok, ref pos, wt);
                            if (pos < tok.Count && tok[pos] == ")") pos++;
                            sb.Append(FormatGmlNumber(val));
                        }
                        else
                        {
                            var val = EvalExpr(tok, ref pos, wt);
                            sb.Append(FormatGmlNumber(val));
                        }
                        if (pos == beforePart) pos++;
                    }
                    return (0, sb.ToString());
                }

                return (EvalExpr(tok, ref pos, wt), null);
            }

            private static string FormatGmlNumber(double val)
            {
                var rounded = Math.Round(val);
                if (Math.Abs(val - rounded) < 1e-6)
                    return ((long)rounded).ToString(CultureInfo.InvariantCulture);
                return val.ToString("0.####", CultureInfo.InvariantCulture);
            }

            private double CallFunction(string name, List<(double Num, string? Str)> args)
            {
                var fn = name.ToLowerInvariant();
                switch (fn)
                {
                    case "stage_msk_add2" when args.Count >= 6 && args[0].Str != null:
                        return RegisterSprite(args[0].Str!, (int)Math.Max(1, args[1].Num), args[4].Num, args[5].Num, removeBack: Math.Abs(args[2].Num) > 1e-9);
                    case "stage_msk_add" when args.Count >= 3 && args[0].Str != null:
                        return RegisterSprite(args[0].Str!, 1, args[1].Num, args[2].Num, removeBack: true);
                    case "stage_spr_add" when args.Count >= 4 && args[0].Str != null:
                        return RegisterSprite(args[0].Str!, (int)Math.Max(1, args[1].Num), args[2].Num, args[3].Num, removeBack: false);
                    case "stage_spr_add2" when args.Count >= 6 && args[0].Str != null:
                        return RegisterSprite(args[0].Str!, (int)Math.Max(1, args[1].Num), args[4].Num, args[5].Num, removeBack: Math.Abs(args[2].Num) > 1e-9);
                    case "spr_add_alpha" when args.Count >= 6 && args[0].Str != null:
                        return RegisterSprite(args[0].Str!, (int)Math.Max(1, args[1].Num), args[4].Num, args[5].Num, removeBack: Math.Abs(args[2].Num) > 1e-9);
                    case "spr_add_alpha" when args.Count >= 4 && args[0].Str != null:
                        return RegisterSprite(args[0].Str!, (int)Math.Max(1, args[1].Num), args[2].Num, args[3].Num, removeBack: false);
                    case "spr_add" when args.Count >= 8 && args[0].Str != null:
                        return RegisterSprite(args[0].Str!, (int)Math.Max(1, args[1].Num), args[6].Num, args[7].Num, removeBack: Math.Abs(args[2].Num) > 1e-9);
                    case "spr_add" when args.Count >= 6 && args[0].Str != null:
                        return RegisterSprite(args[0].Str!, (int)Math.Max(1, args[1].Num), args[4].Num, args[5].Num, removeBack: Math.Abs(args[2].Num) > 1e-9);
                    case "spr_add" when args.Count == 5 && args[0].Str != null:
                        return RegisterSprite(args[0].Str!, (int)Math.Max(1, args[1].Num), args[3].Num, args[4].Num, removeBack: Math.Abs(args[2].Num) > 1e-9);
                    case "spr_add" when args.Count == 4 && args[0].Str != null:
                        return RegisterSprite(args[0].Str!, (int)Math.Max(1, args[1].Num), args[2].Num, args[3].Num, removeBack: false);
                    case "sprite_add" when args.Count >= 6 && args[0].Str != null:
                        return RegisterSprite(args[0].Str!, (int)Math.Max(1, args[1].Num), args[4].Num, args[5].Num, removeBack: Math.Abs(args[2].Num) > 1e-9);
                    case "sprite_add" when args.Count >= 4 && args[0].Str != null:
                        return RegisterSprite(args[0].Str!, (int)Math.Max(1, args[1].Num), args[2].Num, args[3].Num, removeBack: false);
                    case "stage_bg_add" when args.Count >= 1 && args[0].Str != null:
                    case "bg_add" when args.Count >= 1 && args[0].Str != null:
                    case "background_add" when args.Count >= 1 && args[0].Str != null:
                        _lastBgPath = FindAssetFile(_assetDir, args[0].Str!, _primaryStageFolder);
                        return _nextSpriteId++;
                    case "sound_add" when args.Count >= 1 && args[0].Str != null:
                    {
                        var sp = FindAssetFile(_assetDir, args[0].Str!, _primaryStageFolder);
                        var sid = _nextSoundId++;
                        if (sp != null)
                            Sounds[sid] = sp;
                        return sid;
                    }
                    case "instance_create" when args.Count >= 3 && args[2].Str != null:
                    {
                        var inst = new GmlInstance { ObjectType = args[2].Str!, X = args[0].Num, Y = args[1].Num };
                        Instances.Add(inst);
                        _lastCreatedInstance = inst;
                        return Instances.Count;
                    }
                    case "instance_create_depth" when args.Count >= 4 && args[3].Str != null:
                    {
                        var inst = new GmlInstance { ObjectType = args[3].Str!, X = args[0].Num, Y = args[1].Num, Depth = args[2].Num };
                        Instances.Add(inst);
                        _lastCreatedInstance = inst;
                        return Instances.Count;
                    }
                    case "instance_create_layer" when args.Count >= 4 && args[3].Str != null:
                    {
                        var inst = new GmlInstance { ObjectType = args[3].Str!, X = args[0].Num, Y = args[1].Num };
                        Instances.Add(inst);
                        _lastCreatedInstance = inst;
                        return Instances.Count;
                    }
                    case "date_current_time":
                        // Deterministic midday (0.5) so day/night stages consistently load default daytime assets (night=0)
                        return 0.5;
                    case "choose":
                        if (args.Count > 1)
                            MaxChooseBranches = Math.Max(MaxChooseBranches, args.Count);
                        return args.Count > 0 ? args[(ChooseBranchIndex ?? 0) % args.Count].Num : 0;
                    case "irandom_range":
                    {
                        if (args.Count >= 2)
                        {
                            var lo = (int)Math.Ceiling(Math.Min(args[0].Num, args[1].Num));
                            var hi = (int)Math.Floor(Math.Max(args[0].Num, args[1].Num));
                            var cnt = Math.Max(1, hi - lo + 1);
                            if (cnt > 1)
                                MaxChooseBranches = Math.Max(MaxChooseBranches, Math.Min(8, cnt));
                            return ChooseBranchIndex.HasValue
                                ? lo + (ChooseBranchIndex.Value % cnt)
                                : (args[0].Num + args[1].Num) * 0.5;
                        }
                        return 0;
                    }
                    case "random_range":
                        return args.Count >= 2 ? (args[0].Num + args[1].Num) * 0.5 : 0;
                    case "irandom":
                    {
                        if (args.Count >= 1)
                        {
                            var hi = Math.Max(0, (int)Math.Floor(args[0].Num));
                            var cnt = hi + 1;
                            if (cnt > 1)
                                MaxChooseBranches = Math.Max(MaxChooseBranches, Math.Min(8, cnt));
                            return ChooseBranchIndex.HasValue
                                ? ChooseBranchIndex.Value % cnt
                                : args[0].Num * 0.5;
                        }
                        return 0;
                    }
                    case "random":
                        return args.Count >= 1 ? args[0].Num * 0.5 : 0;
                    case "min":
                        return args.Count > 0 ? args.Min(a => a.Num) : 0;
                    case "max":
                        return args.Count > 0 ? args.Max(a => a.Num) : 0;
                    case "clamp" when args.Count >= 3:
                        return Math.Clamp(args[0].Num, args[1].Num, args[2].Num);
                    case "abs":
                        return args.Count > 0 ? Math.Abs(args[0].Num) : 0;
                    case "round":
                        return args.Count > 0 ? Math.Round(args[0].Num) : 0;
                    case "floor":
                        return args.Count > 0 ? Math.Floor(args[0].Num) : 0;
                    case "ceil":
                        return args.Count > 0 ? Math.Ceiling(args[0].Num) : 0;
                    case "sin":
                        return args.Count > 0 ? Math.Sin(args[0].Num) : 0;
                    case "cos":
                        return args.Count > 0 ? Math.Cos(args[0].Num) : 0;
                    case "degtorad":
                        return args.Count > 0 ? args[0].Num * Math.PI / 180.0 : 0;
                    case "merge_color":
                    case "make_color_rgb":
                        return 16777215;
                    default:
                        return 0;
                }
            }

            private static readonly Regex ScriptSpriteAddRegex = new(
                @"\b(stage_spr_add2?|stage_msk_add2?|spr_add_alpha|spr_add|sprite_add)\s*\(\s*""([^""]+)""\s*(?:,\s*([^,\)]+))?",
                RegexOptions.IgnoreCase | RegexOptions.Compiled);

            /// <summary>
            /// Registers literal sprite paths referenced in scr_step.txt / scr_user0..15.txt
            /// so multi-form transformations have their form sprites packed into StagePackRuntime.
            /// </summary>
            public void HarvestScriptSpritesAndBackgrounds(string assetDir)
            {
                var names = new List<string> { "scr_step.txt" };
                for (var u = 0; u < 16; u++) names.Add($"scr_user{u}.txt");
                var knownPaths = new HashSet<string>(Sprites.Values.Select(s => s.FilePath), StringComparer.OrdinalIgnoreCase);

                foreach (var scriptName in names)
                {
                    var path = FindAssetFile(assetDir, scriptName);
                    if (path == null) continue;
                    string clean;
                    try { clean = StripComments(File.ReadAllText(path, Encoding.Latin1)); }
                    catch { continue; }
                    foreach (Match m in ScriptSpriteAddRegex.Matches(clean))
                    {
                        var rel = m.Groups[2].Value;
                        var resolved = FindAssetFile(assetDir, rel, _primaryStageFolder);
                        if (resolved == null || !knownPaths.Add(resolved))
                            continue;
                        var frames = 1;
                        if (m.Groups[3].Success && int.TryParse(m.Groups[3].Value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var f) && f > 0)
                            frames = f;
                        var fn = m.Groups[1].Value.ToLowerInvariant();
                        RegisterSprite(rel, frames, 0, 0, removeBack: fn.StartsWith("stage_msk_add", StringComparison.Ordinal));
                    }
                }
            }

            private int RegisterSprite(string rawPath, int frames, double ox, double oy, bool removeBack = false)
            {
                var found = FindAssetFile(_assetDir, rawPath, _primaryStageFolder);
                if (found == null)
                    return -1;
                var id = _nextSpriteId++;
                Sprites[id] = new GmlSprite
                {
                    FilePath = found,
                    Frames = frames,
                    OriginX = ox,
                    OriginY = oy,
                    RemoveBack = removeBack
                };
                return id;
            }

            private static List<string> Tokenize(string src)
            {
                var raw = new List<string>();
                var i = 0;
                while (i < src.Length)
                {
                    var c = src[i];
                    if (char.IsWhiteSpace(c)) { i++; continue; }
                    if (c == '"' || c == '\'')
                    {
                        var q = c;
                        var start = i++;
                        while (i < src.Length && src[i] != q) i++;
                        if (i < src.Length) i++;
                        raw.Add(src[start..i]);
                        continue;
                    }
                    if (i + 1 < src.Length)
                    {
                        var two = src.Substring(i, 2);
                        if (two is "==" or "!=" or "<=" or ">=" or "+=" or "-=" or "*=" or "/=" or "&&" or "||")
                        {
                            raw.Add(two);
                            i += 2;
                            continue;
                        }
                    }
                    if ("(){}[],;:+-*/=<>!".Contains(c))
                    {
                        raw.Add(c.ToString());
                        i++;
                        continue;
                    }
                    if (char.IsDigit(c) || (c == '.' && i + 1 < src.Length && char.IsDigit(src[i + 1])))
                    {
                        var start = i;
                        var firstDot = -1;
                        var secondDot = -1;
                        while (i < src.Length && (char.IsDigit(src[i]) || src[i] == '.'))
                        {
                            if (src[i] == '.')
                            {
                                if (firstDot < 0) firstDot = i;
                                else if (secondDot < 0) secondDot = i;
                            }
                            i++;
                        }
                        // GM8 strtod stops at a second decimal point in malformed floats like "0.8.5" -> "0.8"
                        var end = secondDot >= 0 ? secondDot : i;
                        raw.Add(src[start..end]);
                        continue;
                    }
                    if (c == '.')
                    {
                        raw.Add(".");
                        i++;
                        continue;
                    }
                    if (char.IsLetter(c) || c == '_')
                    {
                        var start = i;
                        while (i < src.Length && (char.IsLetterOrDigit(src[i]) || src[i] == '_' || src[i] == '.')) i++;
                        var tok = src[start..i];
                        if (tok.EndsWith('.'))
                        {
                            raw.Add(tok.TrimEnd('.'));
                            raw.Add(".");
                        }
                        else
                        {
                            raw.Add(tok);
                        }
                        continue;
                    }
                    i++;
                }

                // Merge spaced member access like "o . sprite_index" -> "o.sprite_index"
                var merged = new List<string>(raw.Count);
                for (var k = 0; k < raw.Count; k++)
                {
                    if (raw[k] == "." && merged.Count > 0 && k + 1 < raw.Count &&
                        IsIdentifierToken(merged[^1]) && IsIdentifierToken(raw[k + 1]))
                    {
                        merged[^1] = merged[^1] + "." + raw[k + 1];
                        k++;
                        continue;
                    }
                    if (raw[k] != ".")
                        merged.Add(raw[k]);
                }
                return merged;
            }

            private static bool IsIdentifierToken(string tok) =>
                tok.Length > 0 && (char.IsLetter(tok[0]) || tok[0] == '_');
        }
    }
}
