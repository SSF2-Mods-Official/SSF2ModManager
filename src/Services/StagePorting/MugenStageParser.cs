using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace SSF2ModManager.Services.StagePorting
{
    /// <summary>
    /// Detects and parses M.U.G.E.N / IKEMEN GO stages (<c>.def</c> + <c>.sff</c>) into
    /// <see cref="PortedStageSpec"/> walk-off stages for SSF2.
    /// </summary>
    public static class MugenStageParser
    {
        private static readonly string[] AudioExts = { ".mp3", ".ogg", ".wav", ".flac" };
        private static readonly Regex BeginActionRegex = new(@"^begin\s+action\s+(-?\d+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private sealed class MugenActionFrame
        {
            public int Group { get; init; }
            public int Item { get; init; }
            public int OffsetX { get; init; }
            public int OffsetY { get; init; }
            public int Ticks { get; init; } = 1;
            public bool FlipH { get; init; }
            public bool FlipV { get; init; }
            public string Trans { get; init; } = "";
        }

        private sealed class MugenBgElement
        {
            public string Name { get; init; } = "";
            public string Type { get; set; } = "normal";
            public int SpriteGroup { get; set; }
            public int SpriteItem { get; set; }
            public bool HasSpriteNo { get; set; }
            public int ActionNo { get; set; } = -1;
            public string? VideoPathRaw { get; set; }
            public double StartX { get; set; }
            public double StartY { get; set; }
            public double DeltaX { get; set; } = 1.0;
            public double DeltaY { get; set; } = 1.0;
            public double VelocityX { get; set; }
            public double VelocityY { get; set; }
            public double SinAmpX { get; set; }
            public double SinPeriodX { get; set; }
            public double SinPhaseX { get; set; }
            public double SinAmpY { get; set; }
            public double SinPeriodY { get; set; }
            public double SinPhaseY { get; set; }
            public double ScaleX { get; set; } = 1.0;
            public double ScaleY { get; set; } = 1.0;
            public double ParallaxWidthTop { get; set; }
            public int LayerNo { get; set; }
            public bool? MaskExplicit { get; set; }
            public string Trans { get; set; } = "none";
            public double AlphaSrc { get; set; } = 256.0;
            public double AlphaDst { get; set; } = 256.0;
            public int TileX { get; set; }
            public int TileY { get; set; }
            public int TileSpacingX { get; set; }
            public int TileSpacingY { get; set; }
            public bool PositionLink { get; set; }
            public int? Id { get; set; }
        }

        private sealed class MugenBgVisEvent
        {
            public int Time { get; init; }
            public int LoopTime { get; init; }
            public List<int> CtrlIds { get; init; } = new();
            public bool Visible { get; init; }
        }

        private sealed class ParsedDef
        {
            public string DefPath { get; init; } = "";
            public string Name { get; set; } = "";
            public string DisplayName { get; set; } = "";
            public string Author { get; set; } = "";
            public double LocalCoordW { get; set; } = 320.0;
            public double LocalCoordH { get; set; } = 240.0;
            public bool HasLocalCoord { get; set; }
            public bool HiRes { get; set; }
            public double ZOffset { get; set; } = 200.0;
            public bool HasZOffset { get; set; }
            public int? ZOffsetLink { get; set; }
            public double StageXScale { get; set; } = 1.0;
            public double StageYScale { get; set; } = 1.0;
            public double BoundLeft { get; set; } = -150.0;
            public double BoundRight { get; set; } = 150.0;
            public double BoundHigh { get; set; } = -25.0;
            public double BoundLow { get; set; } = 0.0;
            public double CameraStartX { get; set; }
            public double CameraStartY { get; set; }
            public double VerticalFollow { get; set; } = 0.5;
            public double FloorTension { get; set; } = 50.0;
            public double ZoomIn { get; set; } = 1.0;
            public double ZoomOut { get; set; } = 1.0;
            public double CameraFov { get; set; } = 55.0;
            public string? SprPathRaw { get; set; }
            public string? ModelPathRaw { get; set; }
            public double ModelOffX { get; set; }
            public double ModelOffY { get; set; }
            public double ModelOffZ { get; set; }
            public double ModelScaleX { get; set; } = 1.0;
            public double ModelScaleY { get; set; } = 1.0;
            public double ModelScaleZ { get; set; } = 1.0;
            public string? BgMusicRaw { get; set; }
            public uint? BgClearColor { get; set; }
            public List<MugenBgElement> BgElements { get; } = new();
            public Dictionary<int, List<MugenActionFrame>> Actions { get; } = new();
            public HashSet<int> InitiallyHiddenBgIds { get; } = new();
            public List<MugenBgVisEvent> BgVisEvents { get; } = new();
        }

        /// <summary>
        /// Scans an extracted folder for MUGEN/IKEMEN stage <c>.def</c> files (those containing <c>[BGdef]</c> and a resolvable <c>.sff</c>).
        /// </summary>
        public static List<DetectedExternalStage> DetectStages(string extractedRoot)
        {
            var results = new List<DetectedExternalStage>();
            if (string.IsNullOrWhiteSpace(extractedRoot) || !Directory.Exists(extractedRoot))
                return results;

            var defFiles = Directory.GetFiles(extractedRoot, "*.def", SearchOption.AllDirectories)
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var bySff = new Dictionary<string, List<(string DefPath, ParsedDef Parsed, string SffPath)>>(StringComparer.OrdinalIgnoreCase);

            foreach (var defPath in defFiles)
            {
                if (!seen.Add(defPath))
                    continue;

                if (!LooksLikeStageDef(defPath, out var parsed))
                    continue;

                var sffPath = ResolveSffPath(defPath, parsed.SprPathRaw, extractedRoot);
                if (sffPath == null)
                    continue;

                var fullSff = Path.GetFullPath(sffPath);
                if (!bySff.TryGetValue(fullSff, out var group))
                {
                    group = new List<(string, ParsedDef, string)>();
                    bySff[fullSff] = group;
                }
                group.Add((defPath, parsed, fullSff));
            }

            // When an archive bundles multiple .def variants for one .sff (e.g. 1.0, 1.1NoZoom, 1.1Zoom),
            // pick the best single variant so it imports as one stage instead of duplicates.
            foreach (var group in bySff.Values)
            {
                var best = group
                    .OrderByDescending(g => ScoreDefVariant(g.DefPath, g.Parsed))
                    .ThenBy(g => g.DefPath.Length)
                    .First();

                var defPath = best.DefPath;
                var parsed = best.Parsed;
                var rawId = Path.GetFileNameWithoutExtension(defPath);
                var sffBase = Path.GetFileNameWithoutExtension(best.SffPath);
                var id = CrusadeStageParser.SanitizeId(group.Count > 1 ? sffBase : rawId);
                var displayName = !string.IsNullOrWhiteSpace(parsed.DisplayName)
                    ? parsed.DisplayName
                    : !string.IsNullOrWhiteSpace(parsed.Name)
                        ? parsed.Name
                        : (group.Count > 1 ? sffBase : rawId).Replace('_', ' ').Replace('-', ' ').Trim();

                var preview = FindCompanionPreview(Path.GetDirectoryName(defPath)!, group.Count > 1 ? sffBase : rawId);

                results.Add(new DetectedExternalStage
                {
                    Kind = ExternalStageSourceKind.Mugen,
                    SourceId = id,
                    DisplayName = displayName,
                    HasExplicitName = !string.IsNullOrWhiteSpace(parsed.DisplayName) || !string.IsNullOrWhiteSpace(parsed.Name),
                    RootPath = defPath,
                    PreviewPath = preview,
                    Author = string.IsNullOrWhiteSpace(parsed.Author) ? null : parsed.Author,
                    Description = "M.U.G.E.N Stage"
                });
            }

            return results;
        }

        private static int ScoreDefVariant(string defPath, ParsedDef parsed)
        {
            var name = Path.GetFileNameWithoutExtension(defPath).ToLowerInvariant();
            var score = 0;
            if (name.Contains("1.1") || name.Contains("1_1") || name.Contains("11")) score += 30;
            if (name.Contains("zoom") && !name.Contains("nozoom") && !name.Contains("no_zoom")) score += 20;
            if (name.Contains("nozoom") || name.Contains("no_zoom")) score -= 10;
            if (name.Contains("1.0") || name.Contains("1_0")) score += 10;
            if (name.Contains("wide") || name.Contains("16x9") || name.Contains("hd")) score += 15;
            if (name.Contains("lowres") || name.Contains("sd")) score -= 15;
            if (parsed.ZoomOut < parsed.ZoomIn - 0.001) score += 10;
            return score;
        }

        public static PortedStageSpec Parse(string defOrDirPath, string workDir, string? displayNameOverride = null)
        {
            Directory.CreateDirectory(workDir);

            string defPath;
            if (File.Exists(defOrDirPath) && defOrDirPath.EndsWith(".def", StringComparison.OrdinalIgnoreCase))
            {
                defPath = defOrDirPath;
            }
            else if (Directory.Exists(defOrDirPath))
            {
                var detected = DetectStages(defOrDirPath);
                if (detected.Count == 0)
                    throw new InvalidDataException($"No M.U.G.E.N stage .def + .sff found in '{defOrDirPath}'.");
                defPath = detected[0].RootPath;
            }
            else
            {
                throw new FileNotFoundException("M.U.G.E.N stage path was not found.", defOrDirPath);
            }

            var parsed = ParseDefFile(defPath);
            var stageDir = Path.GetDirectoryName(defPath) ?? ".";
            var searchRoot = FindArchiveSearchRoot(stageDir);
            var sffPath = ResolveSffPath(defPath, parsed.SprPathRaw, searchRoot)
                ?? throw new FileNotFoundException($"Could not locate SFF sprite file '{parsed.SprPathRaw}' for M.U.G.E.N stage '{Path.GetFileName(defPath)}'.");

            var sff = MugenSffArchive.Load(sffPath);

            var rawId = Path.GetFileNameWithoutExtension(defPath);
            var sourceId = CrusadeStageParser.SanitizeId(rawId);
            var displayName = !string.IsNullOrWhiteSpace(displayNameOverride)
                ? displayNameOverride.Trim()
                : !string.IsNullOrWhiteSpace(parsed.DisplayName)
                    ? parsed.DisplayName
                    : !string.IsNullOrWhiteSpace(parsed.Name)
                        ? parsed.Name
                        : rawId.Replace('_', ' ').Replace('-', ' ').Trim();

            var coordW = parsed.LocalCoordW > 16 ? parsed.LocalCoordW : 320.0;
            var coordH = parsed.LocalCoordH > 16 ? parsed.LocalCoordH : 240.0;

            // WinMUGEN legacy hires=1 (without explicit localcoord) scales 640x480 sprites by 0.5 into 320x240 space
            var hiResFactor = (parsed.HiRes && !parsed.HasLocalCoord) ? 0.5 : 1.0;
            var rawStageXScale = (parsed.StageXScale > 0.01 ? parsed.StageXScale : 1.0) * hiResFactor;
            var rawStageYScale = (parsed.StageYScale > 0.01 ? parsed.StageYScale : 1.0) * hiResFactor;

            var zOffset = parsed.HasZOffset ? parsed.ZOffset : coordH * 0.8333;
            if (parsed.ZOffsetLink.HasValue)
            {
                var linkedBg = parsed.BgElements.FirstOrDefault(b =>
                    b.Id == parsed.ZOffsetLink.Value && !b.Type.Equals("dummy", StringComparison.OrdinalIgnoreCase));
                if (linkedBg != null)
                    zOffset = (parsed.HasZOffset ? parsed.ZOffset : 0.0) + linkedBg.StartY * rawStageYScale;
            }

            // Scale MUGEN stage to ~195px viewport height (16:9 -> 346.67x195) so SSF2's ~65px fighters
            // occupy ~33-38% of the screen height — matching classic MUGEN / 2D fighter proportions.
            const double baseCamH = 195.0;
            const double baseCamW = baseCamH * (16.0 / 9.0);
            var scale = baseCamH / coordH;
            var stageSx = scale * rawStageXScale;
            var stageSy = scale * rawStageYScale;

            // SSF2 world (0,0) = MUGEN camera center (0, coordH / 2)
            double MapY(double my) => (my - coordH * 0.5) * scale;
            // In MUGEN, [StageInfo] xscale/yscale scale [BG] start positions and velocities along with sprites.
            double MapBgX(double mx) => mx * stageSx;
            double MapBgY(double my) => (my * rawStageYScale - coordH * 0.5) * scale;

            var floorY = MapY(zOffset);

            var zoomIn = Math.Clamp(parsed.ZoomIn, 0.5, 2.0);
            var zoomOut = Math.Clamp(parsed.ZoomOut, 0.5, zoomIn);
            var lockZoom = zoomOut >= zoomIn - 0.001;

            // Clamp extreme/meme MUGEN camera bounds (e.g. boundhigh = -9001) so SSF2 camera stays sane
            var clampedBoundLeft = Math.Clamp(parsed.BoundLeft, -coordW * 3.0, -coordW * 0.25);
            var clampedBoundRight = Math.Clamp(parsed.BoundRight, coordW * 0.25, coordW * 3.0);
            var clampedBoundHigh = Math.Clamp(parsed.BoundHigh, -coordH * 2.0, 0.0);
            var clampedBoundLow = Math.Clamp(parsed.BoundLow, -coordH * 0.5, coordH * 0.5);

            var boundLeft = clampedBoundLeft;
            var boundRight = clampedBoundRight;
            var camLeft = (boundLeft - coordW * 0.5) * scale;
            var camRight = (boundRight + coordW * 0.5) * scale;
            if (camRight - camLeft < baseCamW)
            {
                var cx = (camLeft + camRight) * 0.5;
                camLeft = cx - baseCamW * 0.5;
                camRight = cx + baseCamW * 0.5;
            }
            var camWidth = camRight - camLeft;

            var camTop = Math.Min((clampedBoundHigh - coordH * 0.5) * scale, -baseCamH * 0.5);
            var camBottom = Math.Max((clampedBoundLow + coordH * 0.5) * scale, baseCamH * 0.5);
            var camHeight = Math.Max(baseCamH, camBottom - camTop);

            // Clamp floorY into visible camera range (some 3D IKEMEN stages set zoffset > coordH)
            if (floorY > camBottom - 8.0 || floorY < camTop + 40.0)
                floorY = MapY(coordH * 0.82);

            // Wide Smash-balanced blast zones so launches don't kill too early at 195p MUGEN scale
            var deathLeft = camLeft - 240.0;
            var deathRight = camRight + 240.0;
            var deathTop = camTop - 260.0;
            var deathBottom = camBottom + 200.0;

            var spec = new PortedStageSpec
            {
                SourceId = sourceId,
                DisplayName = displayName,
                Author = string.IsNullOrWhiteSpace(parsed.Author) ? null : parsed.Author,
                Description = "Ported from M.U.G.E.N",
                SourceKind = ExternalStageSourceKind.Mugen,
                CameraBounds = new RectD(camLeft, camTop, camWidth, camHeight),
                DeathBounds = new RectD(deathLeft, deathTop, deathRight - deathLeft, deathBottom - deathTop),
                CameraCenterY = 0.0,
                MinZoomHeight = baseCamH / zoomIn,
                LockCameraZoom = lockZoom,
                FixedCameraWidth = baseCamW,
                FixedCameraHeight = baseCamH,
                MugenCamera = new PortedMugenCamera
                {
                    BoundLeft = clampedBoundLeft * scale,
                    BoundRight = clampedBoundRight * scale,
                    BoundHigh = clampedBoundHigh * scale,
                    BoundLow = clampedBoundLow * scale,
                    FloorY = floorY,
                    FloorTension = Math.Max(15.0, parsed.FloorTension * scale),
                    VerticalFollow = Math.Clamp(parsed.VerticalFollow, 0.0, 1.0),
                    ZoomIn = zoomIn,
                    ZoomOut = zoomOut,
                    BaseWidth = baseCamW,
                    BaseHeight = baseCamH,
                    WallLeft = camLeft + 14.0,
                    WallRight = camRight - 14.0
                },
                BackdropColorRgb = parsed.BgClearColor ?? 0x000000u
            };

            // IKEMEN GO 3D glTF/GLB stage model (rendered live via Mesh3DANE in SSF2 Shell)
            string? resolvedGlbPath = null;
            if (!string.IsNullOrWhiteSpace(parsed.ModelPathRaw))
            {
                var glbPath = ResolveAssetPath(defPath, parsed.ModelPathRaw, searchRoot);
                if (glbPath != null && glbPath.EndsWith(".glb", StringComparison.OrdinalIgnoreCase))
                    resolvedGlbPath = glbPath;
            }

            const double floorThickness = 110.0;
            if (resolvedGlbPath != null)
            {
                // Lock 3D platform stages (e.g. Final Destination) 1:1 to a Smash-proportioned floating platform
                // so the 3D deck top surface IS the playable terrain with real ledges and world-locked Vcam projection.
                const double platHalfW = 138.0;
                const double platWidth = platHalfW * 2.0;
                const double glbFloorY = 26.0;
                const double glbFloorThick = 42.0;

                floorY = glbFloorY;
                camLeft = -255.0;
                camRight = 255.0;
                camWidth = camRight - camLeft;
                camTop = -175.0;
                camBottom = 145.0;
                camHeight = camBottom - camTop;
                deathLeft = camLeft - 220.0;
                deathRight = camRight + 220.0;
                deathTop = camTop - 240.0;
                deathBottom = camBottom + 180.0;

                spec.CameraBounds = new RectD(camLeft, camTop, camWidth, camHeight);
                spec.DeathBounds = new RectD(deathLeft, deathTop, deathRight - deathLeft, deathBottom - deathTop);
                spec.CameraCenterY = 0.0;
                spec.MinZoomHeight = baseCamH * 0.85;
                spec.LockCameraZoom = false;
                spec.MugenCamera = new PortedMugenCamera
                {
                    BoundLeft = camLeft,
                    BoundRight = camRight,
                    BoundHigh = camTop,
                    BoundLow = camBottom,
                    FloorY = glbFloorY,
                    FloorTension = 40.0,
                    VerticalFollow = 0.75,
                    ZoomIn = 1.15,
                    ZoomOut = 0.65,
                    BaseWidth = baseCamW,
                    BaseHeight = baseCamH,
                    WallLeft = 0.0,
                    WallRight = 0.0
                };
                spec.GlbModel = new PortedGlbModel
                {
                    SourcePath = resolvedGlbPath,
                    OffsetX = parsed.ModelOffX,
                    OffsetY = parsed.ModelOffY,
                    OffsetZ = parsed.ModelOffZ,
                    ScaleX = parsed.ModelScaleX,
                    ScaleY = parsed.ModelScaleY,
                    ScaleZ = parsed.ModelScaleZ,
                    FovDeg = Math.Clamp(parsed.CameraFov, 25.0, 75.0),
                    CamY = 0.25,
                    CamZ = 3.2,
                    FloorY = glbFloorY,
                    PlatformCenterX = 0.0,
                    PlatformWidth = platWidth,
                    EyeLiftFactor = 0.65
                };

                var glbFloorPng = Path.Combine(workDir, "solid_floor.png");
                CreateSolidRectPng(glbFloorPng, 64, 64);
                spec.SolidTerrainMask = new PortedMaskImage
                {
                    PngPath = glbFloorPng,
                    X = -platHalfW,
                    Y = glbFloorY,
                    ScaleX = platWidth / 64.0,
                    ScaleY = glbFloorThick / 64.0
                };
                spec.Ledges.Add(new PortedLedge(-platHalfW, glbFloorY, IsRight: false));
                spec.Ledges.Add(new PortedLedge(platHalfW, glbFloorY, IsRight: true));

                const double glbSpawnSpan = 68.0;
                const double glbInnerSpan = 28.0;
                spec.Spawns.Add(new PortedSpawnPoint(-glbSpawnSpan, glbFloorY - 4.0, FaceLeft: false));
                spec.Spawns.Add(new PortedSpawnPoint(glbSpawnSpan, glbFloorY - 4.0, FaceLeft: true));
                spec.Spawns.Add(new PortedSpawnPoint(-glbInnerSpan, glbFloorY - 4.0, FaceLeft: false));
                spec.Spawns.Add(new PortedSpawnPoint(glbInnerSpan, glbFloorY - 4.0, FaceLeft: true));

                spec.Respawns.Add(new PortedSpawnPoint(-glbInnerSpan, glbFloorY - 82.0));
                spec.Respawns.Add(new PortedSpawnPoint(glbInnerSpan, glbFloorY - 82.0));
                spec.Respawns.Add(new PortedSpawnPoint(-glbSpawnSpan * 0.65, glbFloorY - 82.0));
                spec.Respawns.Add(new PortedSpawnPoint(glbSpawnSpan * 0.65, glbFloorY - 82.0));
            }
            else
            {
                // Hazards OFF (Basic layout): Flat solid floor + scripted invisible MUGEN corner walls (KoF Stadium style)
                // No physical wall tops to stand on; normal hits bounce in the corner, huge KO launches break through!
                var basicFloorPng = Path.Combine(workDir, "solid_floor.png");
                CreateSolidRectPng(basicFloorPng, 64, 64);
                spec.SolidTerrainMask = new PortedMaskImage
                {
                    PngPath = basicFloorPng,
                    X = camLeft - 16.0,
                    Y = floorY,
                    ScaleX = ((camRight - camLeft) + 32.0) / 64.0,
                    ScaleY = floorThickness / 64.0
                };

                // 4 spawns on the floor + 4 respawns above center
                var spawnSpan = Math.Min(85.0, camWidth * 0.22);
                var innerSpan = spawnSpan * 0.40;
                spec.Spawns.Add(new PortedSpawnPoint(-spawnSpan, floorY - 4.0, FaceLeft: false));
                spec.Spawns.Add(new PortedSpawnPoint(spawnSpan, floorY - 4.0, FaceLeft: true));
                spec.Spawns.Add(new PortedSpawnPoint(-innerSpan, floorY - 4.0, FaceLeft: false));
                spec.Spawns.Add(new PortedSpawnPoint(innerSpan, floorY - 4.0, FaceLeft: true));

                spec.Respawns.Add(new PortedSpawnPoint(-innerSpan, floorY - 85.0));
                spec.Respawns.Add(new PortedSpawnPoint(innerSpan, floorY - 85.0));
                spec.Respawns.Add(new PortedSpawnPoint(-spawnSpan * 0.65, floorY - 85.0));
                spec.Respawns.Add(new PortedSpawnPoint(spawnSpan * 0.65, floorY - 85.0));

                // Hazards ON (Aether layout): Open offstage drop-off with ledges at camLeft / camRight
                var dropoffMaskPng = Path.Combine(workDir, "solid_dropoff.png");
                CreateSolidRectPng(dropoffMaskPng, 64, 64);
                var aether = new PortedStageAlternateLayout
                {
                    SolidTerrainMask = new PortedMaskImage
                    {
                        PngPath = dropoffMaskPng,
                        X = camLeft,
                        Y = floorY,
                        ScaleX = (camRight - camLeft) / 64.0,
                        ScaleY = floorThickness / 64.0
                    }
                };
                aether.Ledges.Add(new PortedLedge(camLeft, floorY, IsRight: false));
                aether.Ledges.Add(new PortedLedge(camRight, floorY, IsRight: true));
                aether.Spawns.AddRange(spec.Spawns);
                aether.Respawns.AddRange(spec.Respawns);
                spec.AetherLayout = aether;
            }

            // Render BG elements into PortedWorldSprites
            var spritesDir = Path.Combine(workDir, "sprites");
            Directory.CreateDirectory(spritesDir);

            // Preview compositor canvas (at camera center 0, 0)
            using var previewBmp = new Bitmap(480, 270, PixelFormat.Format32bppArgb);
            using (var pg = Graphics.FromImage(previewBmp))
            {
                var bgRgb = spec.BackdropColorRgb ?? 0u;
                pg.Clear(Color.FromArgb(255, (int)((bgRgb >> 16) & 0xFF), (int)((bgRgb >> 8) & 0xFF), (int)(bgRgb & 0xFF)));
                pg.InterpolationMode = InterpolationMode.NearestNeighbor;
                pg.PixelOffsetMode = PixelOffsetMode.Half;
            }

            var bgIndex = 0;
            var previewScaleX = 480.0 / baseCamW;
            var previewScaleY = 270.0 / baseCamH;

            // Detect multi-scene BGCtrl visibility cycles (e.g. stages that swap between distinct scenes)
            var sceneHiddenSets = ExtractBGCtrlSceneHiddenSets(parsed);
            var primaryHidden = sceneHiddenSets.Count > 0 ? sceneHiddenSets[0] : parsed.InitiallyHiddenBgIds;
            var allRequiredVisibleIds = new HashSet<int>();
            if (sceneHiddenSets.Count > 1)
            {
                var allBgIds = parsed.BgElements.Where(b => b.Id.HasValue).Select(b => b.Id!.Value).ToHashSet();
                foreach (var hiddenSet in sceneHiddenSets)
                {
                    foreach (var id in allBgIds)
                    {
                        if (!hiddenSet.Contains(id))
                            allRequiredVisibleIds.Add(id);
                    }
                }
            }

            var builtEntries = new List<(MugenBgElement Bg, PortedWorldSprite Sprite)>();
            // Track total pixel budget and active animated layer cap so heavy/HD stages (e.g. 92-layer FD or 1280x720 HD)
            // stay lagless in Flash/AIR CPU compositing without sacrificing visual quality.
            long remainingAnimPixelBudget = 10_000_000L;
            const int maxActiveAnimatedLayers = 8;
            var activeAnimatedCount = 0;

            foreach (var bg in parsed.BgElements)
            {
                if (bg.Type.Equals("dummy", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (bg.Id.HasValue)
                {
                    if (sceneHiddenSets.Count > 1)
                    {
                        if (!allRequiredVisibleIds.Contains(bg.Id.Value))
                            continue;
                    }
                    else if (primaryHidden.Contains(bg.Id.Value))
                    {
                        continue;
                    }
                }
                var visibleInPrimary = !bg.Id.HasValue || !primaryHidden.Contains(bg.Id.Value);

                // IKEMEN GO [BG] type = video (e.g. .webm/.mp4 background): stream full-length native video via NetStream + Video
                if (bg.Type.Equals("video", StringComparison.OrdinalIgnoreCase))
                {
                    var videoPath = ResolveAssetPath(defPath, bg.VideoPathRaw, searchRoot);
                    if (videoPath != null)
                    {
                        spec.BackgroundVideoPath = videoPath;
                        using var vidPreview = TryExtractSingleVideoFrame(videoPath, spritesDir);
                        if (vidPreview != null && visibleInPrimary)
                        {
                            DrawLayerOnPreview(previewBmp, vidPreview, -baseCamW * 0.5, -baseCamH * 0.5,
                                baseCamW / Math.Max(1, vidPreview.Width), baseCamH / Math.Max(1, vidPreview.Height),
                                1.0, false, false, baseCamW, baseCamH, previewScaleX, previewScaleY);
                        }
                    }
                    continue;
                }

                var isAnim = bg.Type.Equals("anim", StringComparison.OrdinalIgnoreCase);
                var mask = bg.MaskExplicit ?? isAnim;
                var (blendMode, alpha) = ComputeBlendAndAlpha(bg);
                if (alpha <= 0.001)
                    continue;

                var worldScaleX = stageSx * bg.ScaleX;
                var worldScaleY = stageSy * bg.ScaleY;
                var parX = 1.0 - bg.DeltaX;
                var parY = 1.0 - bg.DeltaY;
                // MUGEN velocity is pixels per 60fps tick; SSF2 runs at 30fps
                var autoX = bg.VelocityX * stageSx * 2.0;
                var autoY = bg.VelocityY * stageSy * 2.0;
                var isFg = bg.LayerNo > 0;
                var depth = bgIndex++;
                // Don't bob the zoffsetlink floor visual vertically away from the static solid collision floor
                var lockFloorSinY = parsed.ZOffsetLink.HasValue && bg.Id == parsed.ZOffsetLink.Value;
                var effSinAmpY = lockFloorSinY ? 0.0 : bg.SinAmpY * stageSy;

                if (isAnim)
                {
                    if (!parsed.Actions.TryGetValue(bg.ActionNo, out var frames) || frames.Count == 0)
                        continue;

                    // Honor per-frame [Begin Action] column-7 transparency (A, A1, S, AS<src>D<dst>) when BG trans is none
                    if (blendMode == "normal" && bg.Trans == "none")
                    {
                        var (actBlend, actAlpha) = ResolveActionTrans(frames);
                        if (actBlend != "normal" || actAlpha < 0.999)
                        {
                            blendMode = actBlend;
                            alpha = actAlpha;
                            if (alpha <= 0.001)
                                continue;
                        }
                    }

                    // If we've already hit the active animated layer cap, freeze excess background animations on frame 0
                    var freezeAnim = activeAnimatedCount >= maxActiveAnimatedLayers;
                    var built = BuildAnimatedSpriteStrip(
                        sff, frames, mask, bg.TileSpacingX, bg.TileSpacingY,
                        spritesDir, $"bg_{depth:D3}",
                        freezeAnim,
                        ref remainingAnimPixelBudget,
                        out var anchorOffsetX, out var anchorOffsetY, out var ticksPerFrame, out var downscaleFactor, out var firstFrameBmp);

                    if (built == null)
                        continue;
                    if (built.FrameCount > 1)
                        activeAnimatedCount++;

                    // Position in MUGEN: sprite top-left is (startX - anchorOffsetX, startY - anchorOffsetY)
                    var wx = MapBgX(bg.StartX) - anchorOffsetX * worldScaleX;
                    var wy = MapBgY(bg.StartY) - anchorOffsetY * worldScaleY;

                    var wsAnim = new PortedWorldSprite
                    {
                        PngPath = built.PngPath,
                        ExtraStripPngPaths = built.ExtraStripPngPaths,
                        FrameCount = built.FrameCount,
                        FrameWidth = built.FrameWidth,
                        FrameHeight = built.FrameHeight,
                        FramesPerChunk = built.FramesPerChunk,
                        TicksPerFrame = ticksPerFrame,
                        X = wx,
                        Y = wy,
                        ScaleX = (worldScaleX * downscaleFactor) / built.PixelScale,
                        ScaleY = (worldScaleY * downscaleFactor) / built.PixelScale,
                        Alpha = alpha,
                        BlendMode = blendMode,
                        ParallaxX = parX,
                        ParallaxY = parY,
                        AutoScrollX = autoX,
                        AutoScrollY = autoY,
                        SinAmpX = bg.SinAmpX * stageSx,
                        SinPeriodX = bg.SinPeriodX,
                        SinPhaseX = bg.SinPhaseX,
                        SinAmpY = effSinAmpY,
                        SinPeriodY = bg.SinPeriodY,
                        SinPhaseY = bg.SinPhaseY,
                        TileX = bg.TileX != 0,
                        TileY = bg.TileY != 0,
                        Foreground = isFg,
                        DepthOrder = depth
                    };
                    builtEntries.Add((bg, wsAnim));
                    if (visibleInPrimary)
                        spec.WorldSprites.Add(wsAnim);

                    if (firstFrameBmp != null)
                    {
                        if (visibleInPrimary && blendMode == "normal")
                            DrawLayerOnPreview(previewBmp, firstFrameBmp, wx, wy, worldScaleX * downscaleFactor, worldScaleY * downscaleFactor, alpha, bg.TileX != 0, bg.TileY != 0, baseCamW, baseCamH, previewScaleX, previewScaleY);
                        firstFrameBmp.Dispose();
                    }
                }
                else
                {
                    if (!bg.HasSpriteNo)
                        continue;

                    var entry = sff.GetSprite(bg.SpriteGroup, bg.SpriteItem);
                    if (entry == null)
                        continue;

                    if (bg.Type.Equals("parallax", StringComparison.OrdinalIgnoreCase) && bg.ParallaxWidthTop > 0 && entry.Width > 0)
                    {
                        worldScaleX = stageSx * (bg.ParallaxWidthTop / entry.Width);
                    }

                    using var rawBmp = entry.ToBitmap(mask);
                    if (rawBmp == null)
                        continue;

                    Bitmap? paddedBmp = null;
                    Bitmap? scaledBmp = null;
                    var bmpToSave = rawBmp;
                    double staticDownscale = 1.0;

                    if ((bg.TileX != 0 && bg.TileSpacingX > rawBmp.Width) || (bg.TileY != 0 && bg.TileSpacingY > rawBmp.Height))
                    {
                        var pw = bg.TileX != 0 ? Math.Max(rawBmp.Width, bg.TileSpacingX) : rawBmp.Width;
                        var ph = bg.TileY != 0 ? Math.Max(rawBmp.Height, bg.TileSpacingY) : rawBmp.Height;
                        paddedBmp = new Bitmap(pw, ph, PixelFormat.Format32bppArgb);
                        using (var g = Graphics.FromImage(paddedBmp))
                        {
                            g.CompositingMode = CompositingMode.SourceCopy;
                            g.DrawImage(rawBmp, 0, 0, rawBmp.Width, rawBmp.Height);
                        }
                        bmpToSave = paddedBmp;
                    }

                    // Downscale oversized HD static layers (> 1024x576) with high-quality bicubic filtering
                    // so Flash/AIR CPU compositing stays lagless without visible quality loss.
                    if (bmpToSave.Width > 1024 || bmpToSave.Height > 576)
                    {
                        var f = Math.Max(bmpToSave.Width / 1024.0, bmpToSave.Height / 576.0);
                        var nw = Math.Max(1, (int)Math.Round(bmpToSave.Width / f));
                        var nh = Math.Max(1, (int)Math.Round(bmpToSave.Height / f));
                        staticDownscale = (double)bmpToSave.Width / nw;
                        scaledBmp = new Bitmap(nw, nh, PixelFormat.Format32bppArgb);
                        using (var g = Graphics.FromImage(scaledBmp))
                        {
                            g.CompositingMode = CompositingMode.SourceCopy;
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            g.DrawImage(bmpToSave, 0, 0, nw, nh);
                        }
                        bmpToSave = scaledBmp;
                    }

                    try
                    {
                        var rawPng = Path.Combine(spritesDir, $"bg_{depth:D3}_raw.png");
                        bmpToSave.Save(rawPng, ImageFormat.Png);
                        var norm = StageImageProcessor.NormalizeSprite(rawPng, spritesDir, $"bg_{depth:D3}", requestedFrames: 1);

                        var wx = MapBgX(bg.StartX) - entry.AxisX * worldScaleX;
                        var wy = MapBgY(bg.StartY) - entry.AxisY * worldScaleY;

                        var wsStatic = new PortedWorldSprite
                        {
                            PngPath = norm.PngPath,
                            ExtraStripPngPaths = norm.ExtraStripPngPaths,
                            FrameCount = norm.FrameCount,
                            FrameWidth = norm.FrameWidth,
                            FrameHeight = norm.FrameHeight,
                            FramesPerChunk = norm.FramesPerChunk,
                            TicksPerFrame = 4,
                            X = wx,
                            Y = wy,
                            ScaleX = (worldScaleX * staticDownscale) / norm.PixelScale,
                            ScaleY = (worldScaleY * staticDownscale) / norm.PixelScale,
                            Alpha = alpha,
                            BlendMode = blendMode,
                            ParallaxX = parX,
                            ParallaxY = parY,
                            AutoScrollX = autoX,
                            AutoScrollY = autoY,
                            SinAmpX = bg.SinAmpX * stageSx,
                            SinPeriodX = bg.SinPeriodX,
                            SinPhaseX = bg.SinPhaseX,
                            SinAmpY = effSinAmpY,
                            SinPeriodY = bg.SinPeriodY,
                            SinPhaseY = bg.SinPhaseY,
                            TileX = bg.TileX != 0,
                            TileY = bg.TileY != 0,
                            Foreground = isFg,
                            DepthOrder = depth
                        };
                        builtEntries.Add((bg, wsStatic));
                        if (visibleInPrimary)
                            spec.WorldSprites.Add(wsStatic);

                        if (visibleInPrimary && blendMode == "normal")
                            DrawLayerOnPreview(previewBmp, bmpToSave, wx, wy, worldScaleX * staticDownscale, worldScaleY * staticDownscale, alpha, bg.TileX != 0, bg.TileY != 0, baseCamW, baseCamH, previewScaleX, previewScaleY);
                    }
                    finally
                    {
                        scaledBmp?.Dispose();
                        paddedBmp?.Dispose();
                    }
                }
            }

            // Pre-bake adjacent static normal-blend layers with identical parallax/foreground into one bitmap
            // (cuts Flash CPU compositing overhead on multi-layer HD stages with zero visual quality loss).
            if (sceneHiddenSets.Count <= 1 && spec.WorldSprites.Count > 1)
            {
                var baked = PrebakeAdjacentStaticLayers(spec.WorldSprites, spritesDir);
                spec.WorldSprites.Clear();
                spec.WorldSprites.AddRange(baked);
            }

            // Clamp camera & corner walls inside actual world-locked floor/stage artwork so 4:3 stages
            // never pan past the cutoff edge of their floor sprite in SSF2's 16:9 viewport.
            if (spec.GlbModel == null)
                ClampBoundsToStageArtwork(spec, baseCamW, floorY, floorThickness);

            // Populate random visual variants when BGCtrl cycles between 2+ distinct scenes
            if (sceneHiddenSets.Count > 1)
            {
                foreach (var hiddenSet in sceneHiddenSets)
                {
                    var variant = new PortedStageVisualVariant();
                    foreach (var (bg, ws) in builtEntries)
                    {
                        if (!bg.Id.HasValue || !hiddenSet.Contains(bg.Id.Value))
                            variant.WorldSprites.Add(ws);
                    }
                    if (variant.WorldSprites.Count > 0)
                        spec.VisualVariants.Add(variant);
                }
            }

            // Save preview image (prefer companion preview, then rendered stage, with SFF 9000,1 portrait fallback if rendered is dark)
            var companionPreview = FindCompanionPreview(stageDir, rawId);
            if (companionPreview != null)
            {
                spec.PreviewImagePath = companionPreview;
            }
            else
            {
                var renderedPreview = Path.Combine(workDir, "preview.png");
                if (IsMostlyBlack(previewBmp))
                {
                    var portrait = sff.GetSprite(9000, 1) ?? sff.GetSprite(9000, 0);
                    using var portBmp = portrait?.ToBitmap(mask: false);
                    if (portBmp != null)
                        portBmp.Save(renderedPreview, ImageFormat.Png);
                    else
                        previewBmp.Save(renderedPreview, ImageFormat.Png);
                }
                else
                {
                    previewBmp.Save(renderedPreview, ImageFormat.Png);
                }
                spec.PreviewImagePath = renderedPreview;
            }

            // Music tracks
            var musicPath = ResolveMusicPath(defPath, parsed.BgMusicRaw, searchRoot);
            if (musicPath != null)
            {
                spec.MusicTracks.Add(new PortedAudioTrack
                {
                    FilePath = musicPath,
                    Title = displayName
                });
            }

            return spec;
        }

        // =========================================================================
        // Animation Strip Builder
        // =========================================================================

        private static StageImageProcessor.NormalizedSprite? BuildAnimatedSpriteStrip(
            MugenSffArchive sff,
            List<MugenActionFrame> frames,
            bool mask,
            int tileSpacingX,
            int tileSpacingY,
            string workDir,
            string baseName,
            bool freezeToSingleFrame,
            ref long remainingAnimPixelBudget,
            out double anchorOffsetX,
            out double anchorOffsetY,
            out int ticksPerFrame,
            out double downscaleFactor,
            out Bitmap? firstFrameOut)
        {
            anchorOffsetX = 0;
            anchorOffsetY = 0;
            ticksPerFrame = 4;
            downscaleFactor = 1.0;
            firstFrameOut = null;

            // Resolve valid sprite entries & compute common bounding box around (0,0) origin
            var resolved = new List<(MugenActionFrame Frame, MugenSffArchive.SpriteEntry Sprite)>();
            var minX = int.MaxValue;
            var minY = int.MaxValue;
            var maxX = int.MinValue;
            var maxY = int.MinValue;

            foreach (var f in frames)
            {
                var sp = sff.GetSprite(f.Group, f.Item);
                if (sp == null || sp.Width <= 0 || sp.Height <= 0)
                    continue;

                var left = f.FlipH ? (f.OffsetX - (sp.Width - sp.AxisX)) : (f.OffsetX - sp.AxisX);
                var top = f.FlipV ? (f.OffsetY - (sp.Height - sp.AxisY)) : (f.OffsetY - sp.AxisY);
                var right = left + sp.Width;
                var bottom = top + sp.Height;

                if (left < minX) minX = left;
                if (top < minY) minY = top;
                if (right > maxX) maxX = right;
                if (bottom > maxY) maxY = bottom;
                resolved.Add((f, sp));
            }

            if (resolved.Count == 0)
                return null;

            // Collapse actions that only ever reference a single unique sprite/offset/flip (e.g. alpha-fade actions) to 1 static frame
            var allSameVisual = resolved.All(r =>
                r.Frame.Group == resolved[0].Frame.Group
                && r.Frame.Item == resolved[0].Frame.Item
                && r.Frame.OffsetX == resolved[0].Frame.OffsetX
                && r.Frame.OffsetY == resolved[0].Frame.OffsetY
                && r.Frame.FlipH == resolved[0].Frame.FlipH
                && r.Frame.FlipV == resolved[0].Frame.FlipV);
            if (freezeToSingleFrame || allSameVisual)
            {
                var best = resolved.OrderByDescending(r => r.Frame.Ticks <= 0 ? 600 : r.Frame.Ticks).First();
                resolved = new List<(MugenActionFrame, MugenSffArchive.SpriteEntry)> { best };
                // Recompute tight bounds for the single frame
                var sp0 = best.Sprite;
                var f0 = best.Frame;
                minX = f0.FlipH ? (f0.OffsetX - (sp0.Width - sp0.AxisX)) : (f0.OffsetX - sp0.AxisX);
                minY = f0.FlipV ? (f0.OffsetY - (sp0.Height - sp0.AxisY)) : (f0.OffsetY - sp0.AxisY);
                maxX = minX + sp0.Width;
                maxY = minY + sp0.Height;
            }

            var rawW = Math.Max(1, maxX - minX);
            var rawH = Math.Max(1, maxY - minY);
            var canvasW = tileSpacingX > rawW ? tileSpacingX : rawW;
            var canvasH = tileSpacingY > rawH ? tileSpacingY : rawH;
            anchorOffsetX = -minX;
            anchorOffsetY = -minY;

            // Compute frame timing (MUGEN is 60fps, SSF2 is 30fps)
            var positiveTicks = resolved.Select(r => r.Frame.Ticks <= 0 ? 60 : r.Frame.Ticks).ToList();
            var gcd = positiveTicks[0];
            for (var i = 1; i < positiveTicks.Count; i++)
                gcd = Gcd(gcd, positiveTicks[i]);
            gcd = Math.Max(1, gcd);

            var expanded = new List<(MugenActionFrame Frame, MugenSffArchive.SpriteEntry Sprite)>();
            var totalExpanded = positiveTicks.Sum(t => Math.Max(1, t / gcd));
            if (totalExpanded <= 32)
            {
                for (var i = 0; i < resolved.Count; i++)
                {
                    var repeats = Math.Max(1, positiveTicks[i] / gcd);
                    for (var r = 0; r < repeats; r++)
                        expanded.Add(resolved[i]);
                }
                ticksPerFrame = Math.Max(1, (int)Math.Round(gcd * 0.5));
            }
            else
            {
                expanded.AddRange(resolved);
                var avgTicks = positiveTicks.Average();
                ticksPerFrame = Math.Max(1, (int)Math.Round(avgTicks * 0.5));
            }

            // Downscale oversized animated canvases (> 640x360) and subsample frames to stay within pixel budget
            var outW = canvasW;
            var outH = canvasH;
            if (expanded.Count > 1 && (outW > 640 || outH > 360))
            {
                var factor = Math.Max(outW / 640.0, outH / 360.0);
                outW = Math.Max(1, (int)Math.Round(outW / factor));
                outH = Math.Max(1, (int)Math.Round(outH / factor));
                downscaleFactor = (double)canvasW / outW;
            }

            const int maxFramesPerAnim = 32;
            var framePixels = (long)outW * outH;
            var budgetMaxFrames = remainingAnimPixelBudget > 0 && framePixels > 0
                ? (int)Math.Clamp(remainingAnimPixelBudget / framePixels, 1, maxFramesPerAnim)
                : 1;
            var targetMaxFrames = Math.Min(maxFramesPerAnim, budgetMaxFrames);

            if (expanded.Count > targetMaxFrames)
            {
                var step = (double)expanded.Count / targetMaxFrames;
                var subsampled = new List<(MugenActionFrame Frame, MugenSffArchive.SpriteEntry Sprite)>(targetMaxFrames);
                for (var k = 0; k < targetMaxFrames; k++)
                    subsampled.Add(expanded[Math.Min(expanded.Count - 1, (int)Math.Floor(k * step))]);
                expanded = subsampled;
                ticksPerFrame = Math.Max(1, (int)Math.Round(ticksPerFrame * step));
            }

            remainingAnimPixelBudget = Math.Max(0, remainingAnimPixelBudget - framePixels * expanded.Count);

            // Render only the unique frames actually used in `expanded`
            var renderedFrames = new Dictionary<(MugenActionFrame, MugenSffArchive.SpriteEntry), Bitmap>();
            try
            {
                foreach (var pair in expanded)
                {
                    if (renderedFrames.ContainsKey(pair))
                        continue;
                    var (f, sp) = pair;
                    using var spBmp = sp.ToBitmap(mask);
                    if (spBmp == null) continue;
                    if (f.FlipH && f.FlipV) spBmp.RotateFlip(RotateFlipType.RotateNoneFlipXY);
                    else if (f.FlipH) spBmp.RotateFlip(RotateFlipType.RotateNoneFlipX);
                    else if (f.FlipV) spBmp.RotateFlip(RotateFlipType.RotateNoneFlipY);

                    var frameBmp = new Bitmap(outW, outH, PixelFormat.Format32bppArgb);
                    var left = f.FlipH ? (f.OffsetX - (sp.Width - sp.AxisX)) : (f.OffsetX - sp.AxisX);
                    var top = f.FlipV ? (f.OffsetY - (sp.Height - sp.AxisY)) : (f.OffsetY - sp.AxisY);
                    using (var g = Graphics.FromImage(frameBmp))
                    {
                        g.CompositingMode = CompositingMode.SourceCopy;
                        g.InterpolationMode = downscaleFactor > 1.01 ? InterpolationMode.Bilinear : InterpolationMode.NearestNeighbor;
                        var dx = (float)((left - minX) / downscaleFactor);
                        var dy = (float)((top - minY) / downscaleFactor);
                        var dw = (float)(sp.Width / downscaleFactor);
                        var dh = (float)(sp.Height / downscaleFactor);
                        g.DrawImage(spBmp, dx, dy, dw, dh);
                    }
                    renderedFrames[pair] = frameBmp;
                }

                var maxFramesPerChunk = Math.Max(1, StageImageProcessor.MaxFlashBitmapDimension / outW);
                var perChunk = Math.Min(expanded.Count, maxFramesPerChunk);
                var chunkCount = (expanded.Count + perChunk - 1) / perChunk;
                var extraPaths = new List<string>();
                string firstPng = "";

                for (var c = 0; c < chunkCount; c++)
                {
                    var start = c * perChunk;
                    var count = Math.Min(perChunk, expanded.Count - start);
                    using var strip = new Bitmap(outW * count, outH, PixelFormat.Format32bppArgb);
                    using (var g = Graphics.FromImage(strip))
                    {
                        g.CompositingMode = CompositingMode.SourceCopy;
                        for (var fIdx = 0; fIdx < count; fIdx++)
                        {
                            if (renderedFrames.TryGetValue(expanded[start + fIdx], out var fb))
                                g.DrawImage(fb, fIdx * outW, 0, outW, outH);
                        }
                    }

                    var outPath = c == 0
                        ? Path.Combine(workDir, baseName + ".png")
                        : Path.Combine(workDir, $"{baseName}_c{c}.png");
                    strip.Save(outPath, ImageFormat.Png);
                    if (c == 0)
                        firstPng = outPath;
                    else
                        extraPaths.Add(outPath);
                }

                if (expanded.Count > 0 && renderedFrames.TryGetValue(expanded[0], out var f0))
                    firstFrameOut = new Bitmap(f0);

                return new StageImageProcessor.NormalizedSprite(
                    firstPng, extraPaths, expanded.Count, outW, outH, perChunk, PixelScale: 1);
            }
            finally
            {
                foreach (var bmp in renderedFrames.Values)
                    bmp.Dispose();
            }
        }

        private static Bitmap? TryExtractSingleVideoFrame(string videoPath, string workDir)
        {
            try
            {
                var ffmpeg = AppPaths.FfmpegExe;
                if (string.IsNullOrWhiteSpace(ffmpeg) || !File.Exists(ffmpeg))
                    return null;
                var outPng = Path.Combine(workDir, "vid_preview.png");
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = ffmpeg,
                    Arguments = $"-y -v error -ss 3 -i \"{videoPath}\" -vf \"scale=480:270:force_original_aspect_ratio=increase,crop=480:270\" -frames:v 1 \"{outPng}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (var proc = System.Diagnostics.Process.Start(psi))
                    proc?.WaitForExit(15000);
                return File.Exists(outPng) ? new Bitmap(outPng) : null;
            }
            catch
            {
                return null;
            }
        }

        // =========================================================================
        // .DEF Parsing
        // =========================================================================

        private static bool LooksLikeStageDef(string defPath, out ParsedDef parsed)
        {
            parsed = new ParsedDef { DefPath = defPath };
            try
            {
                var info = new FileInfo(defPath);
                if (!info.Exists || info.Length == 0 || info.Length > 4 * 1024 * 1024)
                    return false;

                var text = File.ReadAllText(defPath, Encoding.Latin1);
                if (!text.Contains("[BGdef]", StringComparison.OrdinalIgnoreCase))
                    return false;

                parsed = ParseDefText(defPath, text);
                return !string.IsNullOrWhiteSpace(parsed.SprPathRaw) || parsed.BgElements.Count > 0;
            }
            catch
            {
                return false;
            }
        }

        private static ParsedDef ParseDefFile(string defPath)
        {
            var text = File.ReadAllText(defPath, Encoding.Latin1);
            return ParseDefText(defPath, text);
        }

        private static ParsedDef ParseDefText(string defPath, string text)
        {
            var def = new ParsedDef { DefPath = defPath };
            string currentSection = "";
            MugenBgElement? currentBg = null;
            MugenBgElement? prevBg = null;
            List<MugenActionFrame>? currentAction = null;
            List<int>? currentCtrlDefIds = null;
            int currentCtrlDefLoopTime = 0;
            bool inBgCtrlDef = false;
            bool inBgCtrl = false;
            string ctrlType = "";
            int? ctrlTime = null;
            int? ctrlValue = null;
            List<int>? ctrlOverrideIds = null;

            void FlushBgCtrl()
            {
                if (inBgCtrl
                    && ctrlType.Equals("visible", StringComparison.OrdinalIgnoreCase)
                    && ctrlTime.HasValue
                    && ctrlValue.HasValue)
                {
                    var ids = ctrlOverrideIds ?? currentCtrlDefIds;
                    if (ids != null && ids.Count > 0)
                    {
                        def.BgVisEvents.Add(new MugenBgVisEvent
                        {
                            Time = ctrlTime.Value,
                            LoopTime = currentCtrlDefLoopTime,
                            CtrlIds = new List<int>(ids),
                            Visible = ctrlValue.Value != 0
                        });

                        if (ctrlTime.Value == 0)
                        {
                            foreach (var id in ids)
                            {
                                if (ctrlValue.Value == 0)
                                    def.InitiallyHiddenBgIds.Add(id);
                                else
                                    def.InitiallyHiddenBgIds.Remove(id);
                            }
                        }
                    }
                }
                inBgCtrl = false;
                ctrlType = "";
                ctrlTime = null;
                ctrlValue = null;
                ctrlOverrideIds = null;
            }

            using var reader = new StringReader(text);
            string? rawLine;
            while ((rawLine = reader.ReadLine()) != null)
            {
                var semi = rawLine.IndexOf(';');
                var line = (semi >= 0 ? rawLine[..semi] : rawLine).Trim();
                if (line.Length == 0)
                    continue;

                if (line.StartsWith('[') && line.EndsWith(']'))
                {
                    FlushBgCtrl();
                    if (currentBg != null)
                    {
                        FinalizeBgLink(currentBg, prevBg);
                        def.BgElements.Add(currentBg);
                        prevBg = currentBg;
                        currentBg = null;
                    }
                    currentAction = null;
                    inBgCtrlDef = false;

                    var sec = line[1..^1].Trim();
                    currentSection = sec;

                    if (sec.StartsWith("BG ", StringComparison.OrdinalIgnoreCase)
                        || sec.Equals("BG", StringComparison.OrdinalIgnoreCase))
                    {
                        currentBg = new MugenBgElement { Name = sec.Length > 2 ? sec[2..].Trim() : "" };
                    }
                    else if (sec.StartsWith("BGCtrlDef", StringComparison.OrdinalIgnoreCase))
                    {
                        inBgCtrlDef = true;
                        currentCtrlDefIds = new List<int>();
                        currentCtrlDefLoopTime = 0;
                    }
                    else if (sec.StartsWith("BGCtrl", StringComparison.OrdinalIgnoreCase))
                    {
                        inBgCtrl = true;
                    }
                    else
                    {
                        var m = BeginActionRegex.Match(sec);
                        if (m.Success && int.TryParse(m.Groups[1].Value, out var actionNo))
                        {
                            currentAction = new List<MugenActionFrame>();
                            def.Actions[actionNo] = currentAction;
                        }
                    }
                    continue;
                }

                // Inside [Begin Action N]
                if (currentAction != null)
                {
                    if (line.StartsWith("Loopstart", StringComparison.OrdinalIgnoreCase))
                        continue;

                    var parts = line.Split(',');
                    if (parts.Length >= 5
                        && TryParseInt(parts[0], out var grp)
                        && TryParseInt(parts[1], out var itm)
                        && TryParseInt(parts[2], out var ox)
                        && TryParseInt(parts[3], out var oy)
                        && TryParseInt(parts[4], out var ticks))
                    {
                        var flip = parts.Length >= 6 ? parts[5].Trim().ToUpperInvariant() : "";
                        var transTok = parts.Length >= 7 ? parts[6].Trim().ToUpperInvariant() : "";
                        currentAction.Add(new MugenActionFrame
                        {
                            Group = grp,
                            Item = itm,
                            OffsetX = ox,
                            OffsetY = oy,
                            Ticks = ticks,
                            FlipH = flip.Contains('H'),
                            FlipV = flip.Contains('V'),
                            Trans = transTok
                        });
                    }
                    continue;
                }

                var eq = line.IndexOf('=');
                if (eq <= 0)
                    continue;

                var key = line[..eq].Trim().ToLowerInvariant();
                var val = line[(eq + 1)..].Trim();

                if (currentBg != null)
                {
                    ApplyBgProperty(currentBg, key, val);
                    continue;
                }

                if (inBgCtrlDef)
                {
                    if (key == "ctrlid")
                    {
                        currentCtrlDefIds ??= new List<int>();
                        foreach (var tok in val.Split(','))
                            if (TryParseInt(tok, out var cid))
                                currentCtrlDefIds.Add(cid);
                    }
                    else if (key == "looptime" && TryParseInt(val, out var lt))
                    {
                        currentCtrlDefLoopTime = lt;
                    }
                    continue;
                }

                if (inBgCtrl)
                {
                    if (key == "type") ctrlType = val;
                    else if (key == "time")
                    {
                        var firstTok = val.Split(',')[0];
                        if (TryParseInt(firstTok, out var t))
                            ctrlTime = t;
                    }
                    else if (key == "value" && TryParseInt(val, out var v))
                    {
                        ctrlValue = v;
                    }
                    else if (key == "ctrlid")
                    {
                        ctrlOverrideIds ??= new List<int>();
                        foreach (var tok in val.Split(','))
                            if (TryParseInt(tok, out var cid))
                                ctrlOverrideIds.Add(cid);
                    }
                    continue;
                }

                if (currentSection.Equals("Info", StringComparison.OrdinalIgnoreCase))
                {
                    if (key == "name") def.Name = Unquote(val);
                    else if (key == "displayname") def.DisplayName = Unquote(val);
                    else if (key == "author") def.Author = Unquote(val);
                }
                else if (currentSection.Equals("StageInfo", StringComparison.OrdinalIgnoreCase))
                {
                    if (key == "localcoord" && TryParseDoublePair(val, out var cw, out var ch))
                    {
                        def.LocalCoordW = cw;
                        def.LocalCoordH = ch;
                        def.HasLocalCoord = true;
                    }
                    else if (key == "hires" && TryParseInt(val, out var hr))
                    {
                        def.HiRes = hr != 0;
                    }
                    else if (key == "zoffset" && TryParseDouble(val, out var zo))
                    {
                        def.ZOffset = zo;
                        def.HasZOffset = true;
                    }
                    else if (key == "zoffsetlink" && TryParseInt(val, out var zol))
                    {
                        def.ZOffsetLink = zol;
                    }
                    else if (key == "xscale" && TryParseDouble(val, out var xs))
                    {
                        def.StageXScale = xs;
                    }
                    else if (key == "yscale" && TryParseDouble(val, out var ys))
                    {
                        def.StageYScale = ys;
                    }
                }
                else if (currentSection.Equals("Camera", StringComparison.OrdinalIgnoreCase))
                {
                    if (key == "startx" && TryParseDouble(val, out var sx)) def.CameraStartX = sx;
                    else if (key == "starty" && TryParseDouble(val, out var sy)) def.CameraStartY = sy;
                    else if (key == "boundleft" && TryParseDouble(val, out var bl)) def.BoundLeft = bl;
                    else if (key == "boundright" && TryParseDouble(val, out var br)) def.BoundRight = br;
                    else if (key == "boundhigh" && TryParseDouble(val, out var bh)) def.BoundHigh = bh;
                    else if (key == "boundlow" && TryParseDouble(val, out var bw)) def.BoundLow = bw;
                    else if (key == "verticalfollow" && TryParseDouble(val, out var vf)) def.VerticalFollow = vf;
                    else if (key == "floortension" && TryParseDouble(val, out var ft)) def.FloorTension = ft;
                    else if (key == "zoomin" && TryParseDouble(val, out var zi)) def.ZoomIn = zi;
                    else if (key == "zoomout" && TryParseDouble(val, out var zo)) def.ZoomOut = zo;
                    else if (key == "fov" && TryParseDouble(val, out var fov)) def.CameraFov = fov;
                }
                else if (currentSection.Equals("BGdef", StringComparison.OrdinalIgnoreCase))
                {
                    if (key == "spr") def.SprPathRaw = Unquote(val);
                    else if (key == "model") def.ModelPathRaw = Unquote(val);
                    else if (key == "bgclearcolor")
                    {
                        var rgb = val.Split(',');
                        if (rgb.Length >= 3
                            && TryParseInt(rgb[0], out var r)
                            && TryParseInt(rgb[1], out var g)
                            && TryParseInt(rgb[2], out var b))
                        {
                            def.BgClearColor = ((uint)Math.Clamp(r, 0, 255) << 16)
                                             | ((uint)Math.Clamp(g, 0, 255) << 8)
                                             | (uint)Math.Clamp(b, 0, 255);
                        }
                    }
                }
                else if (currentSection.Equals("Music", StringComparison.OrdinalIgnoreCase))
                {
                    if (key == "bgmusic" && !string.IsNullOrWhiteSpace(val))
                        def.BgMusicRaw = Unquote(val);
                }
                else if (currentSection.Equals("Model", StringComparison.OrdinalIgnoreCase))
                {
                    if (key == "offset" && TryParseDoubleTriple(val, out var mx, out var my, out var mz))
                    {
                        def.ModelOffX = mx;
                        def.ModelOffY = my;
                        def.ModelOffZ = mz;
                    }
                    else if (key == "scale" && TryParseDoubleTriple(val, out var sx, out var sy, out var sz))
                    {
                        def.ModelScaleX = sx;
                        def.ModelScaleY = sy;
                        def.ModelScaleZ = sz;
                    }
                }
            }

            FlushBgCtrl();
            if (currentBg != null)
            {
                FinalizeBgLink(currentBg, prevBg);
                def.BgElements.Add(currentBg);
            }

            return def;
        }

        private static void FinalizeBgLink(MugenBgElement bg, MugenBgElement? prev)
        {
            if (bg.PositionLink && prev != null)
            {
                bg.StartX += prev.StartX;
                bg.StartY += prev.StartY;
                bg.DeltaX = prev.DeltaX;
                bg.DeltaY = prev.DeltaY;
                bg.VelocityX = prev.VelocityX;
                bg.VelocityY = prev.VelocityY;
            }
        }

        private static void ApplyBgProperty(MugenBgElement bg, string key, string val)
        {
            switch (key)
            {
                case "type":
                    bg.Type = val.ToLowerInvariant();
                    break;
                case "spriteno":
                    if (TryParseIntPair(val, out var g, out var it))
                    {
                        bg.SpriteGroup = g;
                        bg.SpriteItem = it;
                        bg.HasSpriteNo = true;
                    }
                    break;
                case "actionno":
                    if (TryParseInt(val, out var act))
                        bg.ActionNo = act;
                    break;
                case "path":
                    bg.VideoPathRaw = Unquote(val);
                    break;
                case "start":
                    if (TryParseDoublePair(val, out var sx, out var sy))
                    {
                        bg.StartX = sx;
                        bg.StartY = sy;
                    }
                    break;
                case "delta":
                    if (TryParseDoublePair(val, out var dx, out var dy))
                    {
                        bg.DeltaX = dx;
                        bg.DeltaY = dy;
                    }
                    else if (TryParseDouble(val.Trim().TrimEnd(','), out var dxOnly))
                    {
                        bg.DeltaX = dxOnly;
                        bg.DeltaY = 1.0;
                    }
                    break;
                case "velocity":
                    if (TryParseDoublePair(val, out var vx, out var vy))
                    {
                        bg.VelocityX = vx;
                        bg.VelocityY = vy;
                    }
                    break;
                case "sin.x":
                    if (TryParseSinTriple(val, out var sax, out var spx, out var sphx))
                    {
                        bg.SinAmpX = sax;
                        bg.SinPeriodX = spx;
                        bg.SinPhaseX = sphx;
                    }
                    break;
                case "sin.y":
                    if (TryParseSinTriple(val, out var say, out var spy, out var sphy))
                    {
                        bg.SinAmpY = say;
                        bg.SinPeriodY = spy;
                        bg.SinPhaseY = sphy;
                    }
                    break;
                case "scalestart":
                    if (TryParseDoublePair(val, out var scx, out var scy))
                    {
                        bg.ScaleX = scx;
                        bg.ScaleY = scy;
                    }
                    else if (TryParseDouble(val, out var sc))
                    {
                        bg.ScaleX = sc;
                    }
                    break;
                case "xscale":
                    // On type=parallax, xscale = topXScale, bottomXScale (horizontal perspective, NOT ScaleY!)
                    if (TryParseDoublePair(val, out var topX, out _))
                    {
                        bg.ScaleX = topX;
                    }
                    else if (TryParseDouble(val, out var singleX))
                    {
                        bg.ScaleX = singleX;
                    }
                    break;
                case "layerno":
                    if (TryParseInt(val, out var ln))
                        bg.LayerNo = ln;
                    break;
                case "mask":
                    if (TryParseInt(val, out var m))
                        bg.MaskExplicit = m != 0;
                    break;
                case "trans":
                    bg.Trans = val.ToLowerInvariant();
                    break;
                case "alpha":
                    if (TryParseDoublePair(val, out var aSrc, out var aDst))
                    {
                        bg.AlphaSrc = aSrc;
                        bg.AlphaDst = aDst;
                    }
                    else if (TryParseDouble(val, out var aSingle))
                    {
                        bg.AlphaSrc = aSingle;
                        bg.AlphaDst = 256.0;
                    }
                    break;
                case "tile":
                    if (TryParseIntPair(val, out var tx, out var ty))
                    {
                        bg.TileX = tx;
                        bg.TileY = ty;
                    }
                    else if (TryParseInt(val, out var txOnly))
                    {
                        bg.TileX = txOnly;
                    }
                    break;
                case "width":
                    if (TryParseDoublePair(val, out var wt, out _))
                        bg.ParallaxWidthTop = wt;
                    else if (TryParseDouble(val.Trim().TrimEnd(','), out var wSingle))
                        bg.ParallaxWidthTop = wSingle;
                    break;
                case "tilespacing":
                    if (TryParseIntPair(val, out var tsx, out var tsy))
                    {
                        bg.TileSpacingX = tsx;
                        bg.TileSpacingY = tsy;
                    }
                    else if (TryParseInt(val.Trim().TrimEnd(','), out var tsxOnly))
                    {
                        bg.TileSpacingX = tsxOnly;
                    }
                    break;
                case "positionlink":
                    if (TryParseInt(val, out var pl))
                        bg.PositionLink = pl != 0;
                    break;
                case "id":
                    if (TryParseInt(val, out var bgId))
                        bg.Id = bgId;
                    break;
            }
        }

        // =========================================================================
        // File & Asset Resolution Helpers
        // =========================================================================

        private static string? ResolveAssetPath(string defPath, string? rawPath, string searchRoot)
        {
            if (string.IsNullOrWhiteSpace(rawPath))
                return null;
            var defDir = Path.GetDirectoryName(defPath) ?? ".";
            var rel = rawPath.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar).Trim();
            var candidates = new List<string>
            {
                Path.Combine(defDir, rel),
                Path.Combine(defDir, Path.GetFileName(rel))
            };
            var parent = Directory.GetParent(defDir)?.FullName;
            if (!string.IsNullOrWhiteSpace(parent))
                candidates.Add(Path.Combine(parent, rel));

            foreach (var c in candidates)
                if (File.Exists(c))
                    return c;

            var fileName = Path.GetFileName(rel);
            if (!string.IsNullOrWhiteSpace(fileName) && Directory.Exists(searchRoot))
            {
                return Directory.GetFiles(searchRoot, "*.*", SearchOption.AllDirectories)
                    .FirstOrDefault(p => string.Equals(Path.GetFileName(p), fileName, StringComparison.OrdinalIgnoreCase));
            }
            return null;
        }

        private static string? ResolveSffPath(string defPath, string? rawSpr, string searchRoot)
        {
            var defDir = Path.GetDirectoryName(defPath) ?? ".";
            if (!string.IsNullOrWhiteSpace(rawSpr))
            {
                var rel = rawSpr.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar).Trim();
                var candidates = new List<string>
                {
                    Path.Combine(defDir, rel),
                    Path.Combine(defDir, Path.GetFileName(rel))
                };
                var parent = Directory.GetParent(defDir)?.FullName;
                if (!string.IsNullOrWhiteSpace(parent))
                    candidates.Add(Path.Combine(parent, rel));

                foreach (var c in candidates)
                {
                    if (File.Exists(c))
                        return c;
                }

                // Case-insensitive filename search within searchRoot
                var fileName = Path.GetFileName(rel);
                if (!string.IsNullOrWhiteSpace(fileName) && Directory.Exists(searchRoot))
                {
                    var match = Directory.GetFiles(searchRoot, "*.sff", SearchOption.AllDirectories)
                        .FirstOrDefault(p => string.Equals(Path.GetFileName(p), fileName, StringComparison.OrdinalIgnoreCase));
                    if (match != null)
                        return match;
                }
            }

            // Fallback: same basename .sff next to .def
            var sameBase = Path.ChangeExtension(defPath, ".sff");
            if (File.Exists(sameBase))
                return sameBase;

            // Last resort: single .sff in the same folder
            var inDir = Directory.GetFiles(defDir, "*.sff", SearchOption.TopDirectoryOnly);
            if (inDir.Length == 1)
                return inDir[0];

            return null;
        }

        private static string? ResolveMusicPath(string defPath, string? rawMusic, string searchRoot)
        {
            var defDir = Path.GetDirectoryName(defPath) ?? ".";
            if (!string.IsNullOrWhiteSpace(rawMusic))
            {
                var rel = rawMusic.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar).Trim();
                var candidates = new List<string>
                {
                    Path.Combine(defDir, rel),
                    Path.Combine(defDir, Path.GetFileName(rel))
                };
                var parent = Directory.GetParent(defDir)?.FullName;
                if (!string.IsNullOrWhiteSpace(parent))
                {
                    candidates.Add(Path.Combine(parent, rel));
                    candidates.Add(Path.Combine(parent, "sound", Path.GetFileName(rel)));
                }

                foreach (var c in candidates)
                {
                    if (File.Exists(c))
                        return c;
                }

                var fileName = Path.GetFileName(rel);
                if (!string.IsNullOrWhiteSpace(fileName) && Directory.Exists(searchRoot))
                {
                    var match = Directory.GetFiles(searchRoot, "*.*", SearchOption.AllDirectories)
                        .FirstOrDefault(p => string.Equals(Path.GetFileName(p), fileName, StringComparison.OrdinalIgnoreCase));
                    if (match != null)
                        return match;
                }
            }

            // Fallback: any single audio file in stageDir or sibling sound/ folder
            var audioFiles = Directory.GetFiles(defDir, "*.*", SearchOption.TopDirectoryOnly)
                .Where(p => AudioExts.Contains(Path.GetExtension(p), StringComparer.OrdinalIgnoreCase))
                .ToList();
            if (audioFiles.Count > 0)
                return audioFiles[0];

            var soundSub = Path.Combine(defDir, "sound");
            if (Directory.Exists(soundSub))
            {
                var subAudio = Directory.GetFiles(soundSub, "*.*", SearchOption.TopDirectoryOnly)
                    .Where(p => AudioExts.Contains(Path.GetExtension(p), StringComparer.OrdinalIgnoreCase))
                    .ToList();
                if (subAudio.Count > 0)
                    return subAudio[0];
            }

            return null;
        }

        private static string FindArchiveSearchRoot(string stageDir)
        {
            var parent = Directory.GetParent(stageDir);
            if (parent != null && string.Equals(Path.GetFileName(stageDir), "stages", StringComparison.OrdinalIgnoreCase))
                return parent.FullName;
            return stageDir;
        }

        private static string? FindCompanionPreview(string stageDir, string rawId)
        {
            var names = new[] { rawId + ".png", rawId + ".jpg", "preview.png", "preview.jpg", "icon.png", "thumb.png" };
            foreach (var name in names)
            {
                var p = Path.Combine(stageDir, name);
                if (File.Exists(p))
                    return p;
            }
            return null;
        }

        private static void CreateSolidRectPng(string path, int w, int h)
        {
            using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
                g.Clear(Color.FromArgb(255, 255, 0, 255));
            bmp.Save(path, ImageFormat.Png);
        }

        private static void CreateCornerWallMaskPng(string path, int w, int h, int wallW, int floorTopY)
        {
            w = Math.Max(4, w);
            h = Math.Max(4, h);
            wallW = Math.Clamp(wallW, 2, w / 3);
            floorTopY = Math.Clamp(floorTopY, 1, h - 2);
            using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                using var brush = new SolidBrush(Color.FromArgb(255, 255, 0, 255));
                // Left corner wall
                g.FillRectangle(brush, 0, 0, wallW, h);
                // Right corner wall
                g.FillRectangle(brush, w - wallW, 0, wallW, h);
                // Solid floor connecting the walls
                g.FillRectangle(brush, 0, floorTopY, w, h - floorTopY);
            }
            bmp.Save(path, ImageFormat.Png);
        }

        private static void DrawLayerOnPreview(
            Bitmap preview,
            Bitmap layer,
            double wx,
            double wy,
            double scaleX,
            double scaleY,
            double alpha,
            bool tileX,
            bool tileY,
            double baseCamW,
            double baseCamH,
            double pvScaleX,
            double pvScaleY)
        {
            try
            {
                // Center preview camera at (0, 0) matching MUGEN default camera
                var drawW = layer.Width * scaleX * pvScaleX;
                var drawH = layer.Height * scaleY * pvScaleY;
                if (drawW < 1 || drawH < 1 || drawW > 8000 || drawH > 8000)
                    return;

                var baseX = (wx + baseCamW * 0.5) * pvScaleX;
                var baseY = (wy + baseCamH * 0.5) * pvScaleY;

                using var g = Graphics.FromImage(preview);
                g.InterpolationMode = InterpolationMode.Bilinear;
                using var attrs = new ImageAttributes();
                if (alpha < 0.999)
                {
                    var cm = new ColorMatrix { Matrix33 = (float)Math.Clamp(alpha, 0.0, 1.0) };
                    attrs.SetColorMatrix(cm, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                }

                var startX = baseX;
                var endX = baseX + drawW;
                if (tileX && drawW >= 4)
                {
                    while (startX > 0) startX -= drawW;
                    endX = preview.Width + drawW;
                }

                var startY = baseY;
                var endY = baseY + drawH;
                if (tileY && drawH >= 4)
                {
                    while (startY > 0) startY -= drawH;
                    endY = preview.Height + drawH;
                }

                for (var y = startY; y < endY; y += Math.Max(drawH, 1))
                {
                    for (var x = startX; x < endX; x += Math.Max(drawW, 1))
                    {
                        var dest = new Rectangle((int)Math.Round(x), (int)Math.Round(y), (int)Math.Ceiling(drawW), (int)Math.Ceiling(drawH));
                        g.DrawImage(layer, dest, 0, 0, layer.Width, layer.Height, GraphicsUnit.Pixel, attrs);
                        if (!tileX) break;
                    }
                    if (!tileY) break;
                }
            }
            catch { }
        }

        private static readonly Regex ActionAlphaRegex = new(@"^AS(\d+)D(\d+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static (string BlendMode, double Alpha) ResolveActionTrans(List<MugenActionFrame> frames)
        {
            // Evaluate the dominant (longest-duration) frame with a trans token so brief fade frames don't override the main look
            MugenActionFrame? dominant = null;
            var bestTicks = -1;
            var anyNonZeroAlpha = false;
            var anyTrans = false;

            foreach (var f in frames)
            {
                var t = f.Trans;
                if (string.IsNullOrEmpty(t))
                {
                    anyNonZeroAlpha = true;
                    continue;
                }
                anyTrans = true;
                var dur = f.Ticks <= 0 ? 600 : f.Ticks;
                if (t == "A" || t == "A1" || t == "S")
                {
                    anyNonZeroAlpha = true;
                    if (dur > bestTicks) { bestTicks = dur; dominant = f; }
                }
                else
                {
                    var m = ActionAlphaRegex.Match(t);
                    if (m.Success && int.TryParse(m.Groups[1].Value, out var srcA))
                    {
                        if (srcA > 0) anyNonZeroAlpha = true;
                        if (dur > bestTicks) { bestTicks = dur; dominant = f; }
                    }
                }
            }

            if (!anyTrans)
                return ("normal", 1.0);
            if (!anyNonZeroAlpha)
                return ("normal", 0.0);
            if (dominant == null)
                return ("normal", 1.0);

            var dt = dominant.Trans;
            if (dt == "A") return ("add", 1.0);
            if (dt == "A1") return ("add", 0.85);
            if (dt == "S") return ("sub", 1.0);

            var dm = ActionAlphaRegex.Match(dt);
            if (dm.Success
                && int.TryParse(dm.Groups[1].Value, out var sA)
                && int.TryParse(dm.Groups[2].Value, out var dA))
            {
                var a = Math.Clamp(sA / 256.0, 0.0, 1.0);
                if (dA >= 128)
                    return ("add", a);
                return ("normal", a);
            }

            return ("normal", 1.0);
        }

        private static List<PortedWorldSprite> PrebakeAdjacentStaticLayers(List<PortedWorldSprite> sprites, string spritesDir)
        {
            var result = new List<PortedWorldSprite>(sprites.Count);
            var i = 0;
            var bakeIdx = 0;
            while (i < sprites.Count)
            {
                var first = sprites[i];
                if (!IsBakeableStatic(first))
                {
                    result.Add(first);
                    i++;
                    continue;
                }

                var j = i + 1;
                while (j < sprites.Count
                    && IsBakeableStatic(sprites[j])
                    && sprites[j].Foreground == first.Foreground
                    && Math.Abs(sprites[j].ParallaxX - first.ParallaxX) < 0.001
                    && Math.Abs(sprites[j].ParallaxY - first.ParallaxY) < 0.001)
                {
                    j++;
                }

                if (j - i <= 1)
                {
                    result.Add(first);
                    i++;
                    continue;
                }

                // Compute combined world bounding box
                var minX = double.MaxValue;
                var minY = double.MaxValue;
                var maxX = double.MinValue;
                var maxY = double.MinValue;
                for (var k = i; k < j; k++)
                {
                    var s = sprites[k];
                    var w = s.FrameWidth * s.ScaleX;
                    var h = s.FrameHeight * s.ScaleY;
                    if (s.X < minX) minX = s.X;
                    if (s.Y < minY) minY = s.Y;
                    if (s.X + w > maxX) maxX = s.X + w;
                    if (s.Y + h > maxY) maxY = s.Y + h;
                }

                var worldW = maxX - minX;
                var worldH = maxY - minY;
                // Choose crisp pixel density (2.5 px per world unit, capped at 1024x576)
                var pxPerWorld = Math.Min(2.5, Math.Min(1024.0 / Math.Max(1.0, worldW), 576.0 / Math.Max(1.0, worldH)));
                var bmpW = Math.Clamp((int)Math.Ceiling(worldW * pxPerWorld), 1, 1024);
                var bmpH = Math.Clamp((int)Math.Ceiling(worldH * pxPerWorld), 1, 576);
                var sx = worldW / bmpW;
                var sy = worldH / bmpH;

                try
                {
                    using var composite = new Bitmap(bmpW, bmpH, PixelFormat.Format32bppArgb);
                    using (var g = Graphics.FromImage(composite))
                    {
                        g.Clear(Color.Transparent);
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        for (var k = i; k < j; k++)
                        {
                            var s = sprites[k];
                            if (!File.Exists(s.PngPath)) continue;
                            using var sb = new Bitmap(s.PngPath);
                            var dx = (float)((s.X - minX) / sx);
                            var dy = (float)((s.Y - minY) / sy);
                            var dw = (float)((s.FrameWidth * s.ScaleX) / sx);
                            var dh = (float)((s.FrameHeight * s.ScaleY) / sy);
                            g.DrawImage(sb, dx, dy, dw, dh);
                        }
                    }

                    var outPath = Path.Combine(spritesDir, $"baked_{bakeIdx++:D2}.png");
                    composite.Save(outPath, ImageFormat.Png);
                    result.Add(new PortedWorldSprite
                    {
                        PngPath = outPath,
                        FrameCount = 1,
                        FrameWidth = bmpW,
                        FrameHeight = bmpH,
                        FramesPerChunk = 1,
                        TicksPerFrame = 4,
                        X = minX,
                        Y = minY,
                        ScaleX = sx,
                        ScaleY = sy,
                        Alpha = 1.0,
                        BlendMode = "normal",
                        ParallaxX = first.ParallaxX,
                        ParallaxY = first.ParallaxY,
                        Foreground = first.Foreground,
                        DepthOrder = first.DepthOrder
                    });
                }
                catch
                {
                    for (var k = i; k < j; k++)
                        result.Add(sprites[k]);
                }

                i = j;
            }
            return result;
        }

        private static bool IsBakeableStatic(PortedWorldSprite s) =>
            s.FrameCount <= 1
            && !s.TileX && !s.TileY
            && Math.Abs(s.AutoScrollX) < 0.0001 && Math.Abs(s.AutoScrollY) < 0.0001
            && Math.Abs(s.SinAmpX) < 0.0001 && Math.Abs(s.SinAmpY) < 0.0001
            && s.BlendMode == "normal"
            && s.Alpha >= 0.999;

        private static void ClampBoundsToStageArtwork(PortedStageSpec spec, double baseCamW, double floorY, double floorThickness)
        {
            // Find the horizontal span of the widest world-locked (parX <= 0.20, non-tiled) floor/ground artwork
            double bestSpan = 0;
            double artMinX = double.MinValue;
            double artMaxX = double.MaxValue;

            foreach (var ws in spec.WorldSprites)
            {
                if (ws.TileX || Math.Abs(ws.ParallaxX) > 0.20 || ws.BlendMode != "normal")
                    continue;
                var left = ws.X;
                var right = ws.X + ws.FrameWidth * ws.ScaleX;
                var top = ws.Y;
                var bottom = ws.Y + ws.FrameHeight * ws.ScaleY;
                // Must overlap or sit near the floor vertical band
                if (bottom < floorY - 40.0 || top > floorY + 80.0)
                    continue;
                var span = right - left;
                if (span > bestSpan && span >= baseCamW * 0.75)
                {
                    bestSpan = span;
                    artMinX = left;
                    artMaxX = right;
                }
            }

            if (bestSpan <= 0)
                return;

            var oldCam = spec.CameraBounds;
            var newLeft = Math.Max(oldCam.X, artMinX);
            var newRight = Math.Min(oldCam.X + oldCam.Width, artMaxX);
            if (newRight - newLeft < baseCamW)
            {
                var cx = (newLeft + newRight) * 0.5;
                newLeft = cx - baseCamW * 0.5;
                newRight = cx + baseCamW * 0.5;
            }

            if (newLeft <= oldCam.X + 0.5 && newRight >= oldCam.X + oldCam.Width - 0.5)
                return;

            spec.CameraBounds = new RectD(newLeft, oldCam.Y, newRight - newLeft, oldCam.Height);
            spec.DeathBounds = new RectD(newLeft - 240.0, spec.DeathBounds.Y, (newRight - newLeft) + 480.0, spec.DeathBounds.Height);

            if (spec.MugenCamera != null)
            {
                spec.MugenCamera = new PortedMugenCamera
                {
                    BoundLeft = spec.MugenCamera.BoundLeft,
                    BoundRight = spec.MugenCamera.BoundRight,
                    BoundHigh = spec.MugenCamera.BoundHigh,
                    BoundLow = spec.MugenCamera.BoundLow,
                    FloorY = spec.MugenCamera.FloorY,
                    FloorTension = spec.MugenCamera.FloorTension,
                    VerticalFollow = spec.MugenCamera.VerticalFollow,
                    ZoomIn = spec.MugenCamera.ZoomIn,
                    ZoomOut = spec.MugenCamera.ZoomOut,
                    BaseWidth = spec.MugenCamera.BaseWidth,
                    BaseHeight = spec.MugenCamera.BaseHeight,
                    WallLeft = newLeft + 16.0,
                    WallRight = newRight - 16.0
                };
            }

            if (spec.SolidTerrainMask != null)
            {
                spec.SolidTerrainMask = new PortedMaskImage
                {
                    PngPath = spec.SolidTerrainMask.PngPath,
                    X = newLeft - 16.0,
                    Y = floorY,
                    ScaleX = ((newRight - newLeft) + 32.0) / 64.0,
                    ScaleY = floorThickness / 64.0
                };
            }

            if (spec.AetherLayout?.SolidTerrainMask != null)
            {
                spec.AetherLayout.SolidTerrainMask = new PortedMaskImage
                {
                    PngPath = spec.AetherLayout.SolidTerrainMask.PngPath,
                    X = newLeft,
                    Y = floorY,
                    ScaleX = (newRight - newLeft) / 64.0,
                    ScaleY = floorThickness / 64.0
                };
                spec.AetherLayout.Ledges.Clear();
                spec.AetherLayout.Ledges.Add(new PortedLedge(newLeft, floorY, IsRight: false));
                spec.AetherLayout.Ledges.Add(new PortedLedge(newRight, floorY, IsRight: true));
            }
        }

        private static (string BlendMode, double Alpha) ComputeBlendAndAlpha(MugenBgElement bg)
        {
            return bg.Trans switch
            {
                "add" => ("add", 1.0),
                "add1" => ("add", 0.85),
                "addalpha" => bg.AlphaDst >= 128.0
                    ? ("add", Math.Clamp(bg.AlphaSrc / 256.0, 0.0, 1.0))
                    : ("normal", Math.Clamp(bg.AlphaSrc / 256.0, 0.0, 1.0)),
                "sub" => ("sub", 1.0),
                _ => ("normal", 1.0)
            };
        }

        /// <summary>
        /// Simulates <c>[BGCtrl]</c> <c>Type = Visible</c> timeline events to detect distinct long-lived scenes
        /// (e.g. stages that cycle through 2-4 visual themes) while filtering out brief transition flashes (&lt; 60 ticks).
        /// Returns a list of hidden-BG-ID sets, one per scene, or empty when the stage has only one static scene.
        /// </summary>
        private static List<HashSet<int>> ExtractBGCtrlSceneHiddenSets(ParsedDef parsed)
        {
            if (parsed.BgVisEvents.Count == 0)
                return new List<HashSet<int>>();

            var controlledIds = parsed.BgVisEvents.SelectMany(e => e.CtrlIds).Distinct().OrderBy(x => x).ToList();
            if (controlledIds.Count < 2)
                return new List<HashSet<int>>();

            var maxLoop = parsed.BgVisEvents.Max(e => Math.Max(e.LoopTime, e.Time));
            if (maxLoop <= 0)
                return new List<HashSet<int>>();

            var keyTimes = parsed.BgVisEvents
                .Select(e => e.Time)
                .Append(0)
                .Distinct()
                .OrderBy(t => t)
                .ToList();

            var hidden = new HashSet<int>();
            var scenes = new List<HashSet<int>>();
            var seenKeys = new HashSet<string>(StringComparer.Ordinal);

            for (var i = 0; i < keyTimes.Count; i++)
            {
                var t = keyTimes[i];
                foreach (var ev in parsed.BgVisEvents)
                {
                    if (ev.Time != t)
                        continue;
                    foreach (var id in ev.CtrlIds)
                    {
                        if (ev.Visible) hidden.Remove(id);
                        else hidden.Add(id);
                    }
                }

                var nextT = i + 1 < keyTimes.Count ? keyTimes[i + 1] : maxLoop;
                var duration = nextT - t;
                // Ignore brief transition overlays (like a 20-tick TV static flash between scenes)
                if (duration < 60)
                    continue;

                var key = string.Join(",", hidden.OrderBy(x => x));
                if (seenKeys.Add(key))
                    scenes.Add(new HashSet<int>(hidden));
            }

            return scenes.Count > 1 ? scenes : new List<HashSet<int>>();
        }

        private static bool IsMostlyBlack(Bitmap bmp)
        {
            var bright = 0;
            var total = 0;
            for (var y = 0; y < bmp.Height; y += 16)
            {
                for (var x = 0; x < bmp.Width; x += 16)
                {
                    var c = bmp.GetPixel(x, y);
                    if (c.R > 12 || c.G > 12 || c.B > 12)
                        bright++;
                    total++;
                }
            }
            return total > 0 && bright * 20 < total;
        }

        private static int Gcd(int a, int b)
        {
            a = Math.Abs(a);
            b = Math.Abs(b);
            while (b != 0)
            {
                var t = a % b;
                a = b;
                b = t;
            }
            return a == 0 ? 1 : a;
        }

        private static string Unquote(string s)
        {
            s = s.Trim();
            if (s.Length >= 2 && s[0] == '"' && s[^1] == '"')
                return s[1..^1].Trim();
            return s;
        }

        private static bool TryParseInt(string s, out int v) =>
            int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v);

        private static bool TryParseDouble(string s, out double v) =>
            double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v);

        private static bool TryParseIntPair(string s, out int a, out int b)
        {
            a = b = 0;
            var parts = s.Split(',');
            return parts.Length >= 2 && TryParseInt(parts[0], out a) && TryParseInt(parts[1], out b);
        }

        private static bool TryParseDoublePair(string s, out double a, out double b)
        {
            a = b = 0;
            var parts = s.Split(',');
            return parts.Length >= 2 && TryParseDouble(parts[0], out a) && TryParseDouble(parts[1], out b);
        }

        private static bool TryParseDoubleTriple(string s, out double a, out double b, out double c)
        {
            a = b = c = 0;
            var parts = s.Split(',');
            return parts.Length >= 3 && TryParseDouble(parts[0], out a) && TryParseDouble(parts[1], out b) && TryParseDouble(parts[2], out c);
        }

        private static bool TryParseSinTriple(string s, out double amp, out double period, out double phase)
        {
            amp = period = phase = 0;
            var parts = s.Split(',');
            if (parts.Length < 2)
                return false;
            if (!TryParseDouble(parts[0], out amp) || !TryParseDouble(parts[1], out period))
                return false;
            if (parts.Length >= 3)
                TryParseDouble(parts[2], out phase);
            return true;
        }
    }
}
