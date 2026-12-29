using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services.StagePorting
{
    /// <summary>
    /// Compiles a <see cref="PortedStageSpec"/> into a native SSF2 Beta expansion stage SWF.
    /// Compiles a single universal stage template SWF once via Next2Flash <c>mxmlc</c> and stamps
    /// each ported stage's binary assets + metadata in pure C# in milliseconds.
    /// </summary>
    public static partial class ExternalStageCompiler
    {
        private static readonly SemaphoreSlim SdkGate = new(1, 1);
        private static readonly SemaphoreSlim TemplateGate = new(1, 1);
        private static byte[]? _cachedTemplateFws;

        private const string TemplatePlaceholderId = "__STAGE_TPL__";
        private const int MaxCameraBgClasses = 8;
        private static readonly byte[] PackMagic = Encoding.ASCII.GetBytes("SSF2STAGEPACK11\0");

        public static async Task<string> EnsureDonorStageLibraryAsync(
            string shellRoot,
            string n2fRoot,
            CancellationToken cancellationToken = default)
        {
            var cacheRoot = Path.Combine(ManagerTemp.Root, "stage-sdk-cache-v1");
            var marker = Path.Combine(cacheRoot, ".sdk-ready");
            if (File.Exists(marker) && Directory.EnumerateFiles(cacheRoot, "SSF2Stage.as", SearchOption.AllDirectories).Any())
                return SourceRootFromPulled(cacheRoot);

            await SdkGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (File.Exists(marker) && Directory.EnumerateFiles(cacheRoot, "SSF2Stage.as", SearchOption.AllDirectories).Any())
                    return SourceRootFromPulled(cacheRoot);

                var donor = FindSmallDonorStageSwf(shellRoot)
                    ?? throw new FileNotFoundException("No stock stage SWF was found in SSF2 Shell to pull SSF2 stage SDK classes.");

                if (Directory.Exists(cacheRoot))
                    Directory.Delete(cacheRoot, true);
                Directory.CreateDirectory(cacheRoot);

                var tempDonor = Path.Combine(cacheRoot, "donor.swf");
                var bytes = SwfPackage.ToSwf(await File.ReadAllBytesAsync(donor, cancellationToken).ConfigureAwait(false));
                await File.WriteAllBytesAsync(tempDonor, bytes, cancellationToken).ConfigureAwait(false);

                var (code, log) = await RunN2fAsync(n2fRoot, new[] { "decompile", tempDonor, "--all", "-d", cacheRoot }, cancellationToken).ConfigureAwait(false);
                try { File.Delete(tempDonor); } catch { }

                if (!Directory.EnumerateFiles(cacheRoot, "SSF2Stage.as", SearchOption.AllDirectories).Any())
                    throw new InvalidOperationException($"Next2Flash decompile of donor stage failed (exit {code}):\n" + log);

                PruneDonorClasses(cacheRoot);

                if (!Directory.EnumerateFiles(cacheRoot, "SSF2Stage.as", SearchOption.AllDirectories).Any())
                    throw new InvalidOperationException("Pulled donor library did not contain SSF2Stage.as.\n" + log);

                await File.WriteAllTextAsync(marker, DateTime.UtcNow.ToString("O"), cancellationToken).ConfigureAwait(false);
                return SourceRootFromPulled(cacheRoot);
            }
            finally
            {
                SdkGate.Release();
            }
        }

        public static Task PrewarmTemplateAsync(string shellRoot, CancellationToken cancellationToken = default) =>
            EnsureTemplateSwfBytesAsync(shellRoot, cancellationToken);

        public static async Task<byte[]> EnsureTemplateSwfBytesAsync(
            string shellRoot,
            CancellationToken cancellationToken = default)
        {
            if (_cachedTemplateFws != null)
                return _cachedTemplateFws;

            // Keyed by this build's module id so AS3 runtime/VM template edits always invalidate the cached template
            var buildKey = typeof(ExternalStageCompiler).Assembly.ManifestModule.ModuleVersionId.ToString("N")[..12];
            var cachePath = Path.Combine(ManagerTemp.Root, $"ported-stage-template-v28-{buildKey}.swf");
            if (File.Exists(cachePath))
            {
                try
                {
                    var diskFws = SwfPackage.ToSwf(await File.ReadAllBytesAsync(cachePath, cancellationToken).ConfigureAwait(false));
                    if (diskFws.Length > 100 && diskFws.AsSpan().IndexOf(PackMagic) >= 0)
                    {
                        _cachedTemplateFws = diskFws;
                        return diskFws;
                    }
                }
                catch { /* rebuild template */ }
            }

            await TemplateGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (_cachedTemplateFws != null)
                    return _cachedTemplateFws;

                if (File.Exists(cachePath))
                {
                    try
                    {
                        var diskFws = SwfPackage.ToSwf(await File.ReadAllBytesAsync(cachePath, cancellationToken).ConfigureAwait(false));
                        if (diskFws.Length > 100 && diskFws.AsSpan().IndexOf(PackMagic) >= 0)
                        {
                            _cachedTemplateFws = diskFws;
                            return diskFws;
                        }
                    }
                    catch { /* rebuild template */ }
                }

                var n2fRoot = AppPaths.Next2FlashRoot;
                if (string.IsNullOrWhiteSpace(n2fRoot) || !Directory.Exists(n2fRoot))
                    throw new InvalidOperationException("Next2Flash was not found. Run setup in Settings to install Next2Flash.");

                var airConfig = AirConfig(n2fRoot)
                    ?? throw new FileNotFoundException("air-config.xml was not found under Next2Flash.");

                var sdkSourceRoot = await EnsureDonorStageLibraryAsync(shellRoot, n2fRoot, cancellationToken).ConfigureAwait(false);
                var work = ManagerTemp.NewJob("port-stage-tpl");
                var scriptsDir = Path.Combine(work, "scripts");
                var assetsDir = Path.Combine(scriptsDir, "assets");
                Directory.CreateDirectory(scriptsDir);
                Directory.CreateDirectory(assetsDir);

                try
                {
                    // Seed pack.bin with magic header
                    var seed = new byte[32];
                    Buffer.BlockCopy(PackMagic, 0, seed, 0, PackMagic.Length);
                    await File.WriteAllBytesAsync(Path.Combine(assetsDir, "pack.bin"), seed, cancellationToken).ConfigureAwait(false);

                    await File.WriteAllTextAsync(Path.Combine(scriptsDir, "StagePackRuntime.as"), BuildTemplateRuntimeClass(), Encoding.UTF8, cancellationToken).ConfigureAwait(false);
                    await File.WriteAllTextAsync(Path.Combine(scriptsDir, "StageCameraBgBase.as"), BuildTemplateCameraBgBaseClass(), Encoding.UTF8, cancellationToken).ConfigureAwait(false);
                    await File.WriteAllTextAsync(Path.Combine(scriptsDir, "RoaGmlVm.as"), BuildTemplateRoaGmlVmClass(), Encoding.UTF8, cancellationToken).ConfigureAwait(false);

                    var bgClasses = new List<string>(MaxCameraBgClasses);
                    for (var i = 0; i < MaxCameraBgClasses; i++)
                    {
                        var cls = $"{TemplatePlaceholderId}_bg{i}";
                        bgClasses.Add(cls);
                        var subAs = $@"package
{{
   public dynamic class {cls} extends StageCameraBgBase
   {{
      public function {cls}()
      {{
         super({i});
      }}
   }}
}}
";
                        await File.WriteAllTextAsync(Path.Combine(scriptsDir, cls + ".as"), subAs, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
                    }

                    var stageClipName = "stage_" + TemplatePlaceholderId;
                    var scriptClassName = TemplatePlaceholderId + "_StageScript";
                    await File.WriteAllTextAsync(Path.Combine(scriptsDir, stageClipName + ".as"), BuildTemplateStageClipClass(stageClipName), Encoding.UTF8, cancellationToken).ConfigureAwait(false);
                    await File.WriteAllTextAsync(Path.Combine(scriptsDir, scriptClassName + ".as"), BuildTemplateStageScriptClass(scriptClassName), Encoding.UTF8, cancellationToken).ConfigureAwait(false);
                    await File.WriteAllTextAsync(Path.Combine(scriptsDir, "Main.as"), BuildTemplateMainClass(stageClipName, scriptClassName, bgClasses), Encoding.UTF8, cancellationToken).ConfigureAwait(false);

                    var compileArgs = new List<string>
                    {
                        "mxmlc",
                        "--",
                        "+flexlib=" + Path.GetDirectoryName(airConfig),
                        "-strict=false",
                        "-warnings=false",
                        "-swf-version=40",
                        "-load-config+=" + airConfig,
                        "-source-path+=" + sdkSourceRoot,
                        "-source-path+=" + scriptsDir,
                        "-includes=StagePackRuntime",
                        "-includes=StageCameraBgBase",
                        "-includes=RoaGmlVm",
                        "-includes=" + scriptClassName,
                        "-includes=" + stageClipName
                    };
                    foreach (var bg in bgClasses)
                        compileArgs.Add("-includes=" + bg);
                    compileArgs.Add("-output");
                    compileArgs.Add(cachePath);
                    compileArgs.Add(Path.Combine(scriptsDir, "Main.as"));

                    Directory.CreateDirectory(Path.GetDirectoryName(cachePath)!);
                    var (code, log) = await RunN2fAsync(n2fRoot, compileArgs.ToArray(), cancellationToken).ConfigureAwait(false);
                    if (code != 0 || !File.Exists(cachePath))
                        throw new InvalidOperationException("Next2Flash template stage compile failed:\n" + log);

                    var fws = SwfPackage.ToSwf(await File.ReadAllBytesAsync(cachePath, cancellationToken).ConfigureAwait(false));
                    _cachedTemplateFws = fws;
                    DebugLogger.Log($"[stage_port] compiled universal stage template bytes={fws.Length}");
                    return fws;
                }
                finally
                {
                    try { Directory.Delete(work, true); } catch { }
                }
            }
            finally
            {
                TemplateGate.Release();
            }
        }

        public static async Task CompileAsync(
            string shellRoot,
            PortedStageSpec spec,
            string linkageId,
            IReadOnlyList<string> musicIds,
            string outputSwfPath,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default)
        {
            progress?.Report($"Building {spec.DisplayName} SWF…");
            linkageId = SanitizeLinkageId(linkageId);
            var tplFws = await EnsureTemplateSwfBytesAsync(shellRoot, cancellationToken).ConfigureAwait(false);

            var effectiveMusic = (musicIds != null && musicIds.Count > 0)
                ? musicIds
                : new[] { "bgm_battlefield" };

            var outDir = Path.GetDirectoryName(outputSwfPath)!;
            Directory.CreateDirectory(outDir);
            string? glbRelPath = null;
            if (spec.GlbModel != null && File.Exists(spec.GlbModel.SourcePath))
            {
                var glbDest = Path.Combine(outDir, "stage_model.glb");
                if (!string.Equals(Path.GetFullPath(spec.GlbModel.SourcePath), Path.GetFullPath(glbDest), StringComparison.OrdinalIgnoreCase))
                    File.Copy(spec.GlbModel.SourcePath, glbDest, overwrite: true);
                glbRelPath = Path.GetRelativePath(shellRoot, glbDest).Replace('\\', '/');
            }

            string? bgVideoRelPath = null;
            if (!string.IsNullOrWhiteSpace(spec.BackgroundVideoPath) && File.Exists(spec.BackgroundVideoPath))
            {
                var mp4Dest = Path.Combine(outDir, "stage_bg.mp4");
                if (TryTranscodeStageBgMp4(spec.BackgroundVideoPath, mp4Dest))
                    bgVideoRelPath = Path.GetRelativePath(shellRoot, mp4Dest).Replace('\\', '/');
            }

            var packBytes = BuildStagePackBlob(spec, linkageId, effectiveMusic, glbRelPath, bgVideoRelPath);
            var stampedCws = StampTemplateSwf(tplFws, packBytes, linkageId);

            await File.WriteAllBytesAsync(outputSwfPath, stampedCws, cancellationToken).ConfigureAwait(false);
            DebugLogger.Log($"[stage_port] stamped id={linkageId} swf={outputSwfPath} size={stampedCws.Length}");
        }

        private static bool TryTranscodeStageBgMp4(string srcVideo, string dstMp4)
        {
            try
            {
                if (srcVideo.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase))
                {
                    if (!string.Equals(Path.GetFullPath(srcVideo), Path.GetFullPath(dstMp4), StringComparison.OrdinalIgnoreCase))
                        File.Copy(srcVideo, dstMp4, overwrite: true);
                    return true;
                }
                var ffmpeg = AppPaths.FfmpegExe;
                if (string.IsNullOrWhiteSpace(ffmpeg) || !File.Exists(ffmpeg))
                    return false;
                var psi = new ProcessStartInfo
                {
                    FileName = ffmpeg,
                    Arguments = $"-y -v error -ss 2 -i \"{srcVideo}\" -an -c:v libx264 -profile:v baseline -level 3.1 -pix_fmt yuv420p -preset veryfast -crf 24 -vf \"scale=640:360:force_original_aspect_ratio=increase,crop=640:360\" -movflags +faststart \"{dstMp4}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using var proc = Process.Start(psi);
                proc?.WaitForExit(120000);
                return File.Exists(dstMp4) && new FileInfo(dstMp4).Length > 1024;
            }
            catch
            {
                return false;
            }
        }

        private static byte[] BuildStagePackBlob(
            PortedStageSpec spec,
            string linkageId,
            IReadOnlyList<string> musicIds,
            string? glbRelPath = null,
            string? bgVideoRelPath = null)
        {
            var imagePaths = new List<string>();
            var imageIndexByPath = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            int RegisterImage(string pngPath)
            {
                if (imageIndexByPath.TryGetValue(pngPath, out var existing))
                    return existing;
                var idx = imagePaths.Count;
                imageIndexByPath[pngPath] = idx;
                imagePaths.Add(pngPath);
                return idx;
            }

            JArray RegisterStripIndices(string firstPng, IReadOnlyList<string> extraPngs)
            {
                var arr = new JArray { RegisterImage(firstPng) };
                foreach (var ep in extraPngs)
                    arr.Add(RegisterImage(ep));
                return arr;
            }

            JArray BuildCameraLayersArray(IReadOnlyList<PortedCameraLayer> layers)
            {
                var arr = new JArray();
                var count = Math.Min(MaxCameraBgClasses, layers.Count);
                for (var i = 0; i < count; i++)
                {
                    var layer = layers[i];
                    arr.Add(new JObject
                    {
                        ["strips"] = RegisterStripIndices(layer.PngPath, layer.ExtraStripPngPaths),
                        ["total"] = Math.Max(1, layer.FrameCount),
                        ["fw"] = Math.Max(1, layer.FrameWidth),
                        ["fh"] = Math.Max(1, layer.FrameHeight),
                        ["perChunk"] = Math.Max(1, layer.FramesPerChunk),
                        ["ticks"] = Math.Max(1, layer.TicksPerFrame),
                        ["autoScrollX"] = layer.AutoScrollX,
                        ["autoScrollY"] = layer.AutoScrollY,
                        ["scaleX"] = layer.ScaleX,
                        ["scaleY"] = layer.ScaleY,
                        ["width"] = layer.Width,
                        ["height"] = layer.Height,
                        ["offsetX"] = layer.OffsetX,
                        ["offsetY"] = layer.OffsetY,
                        ["hTile"] = layer.HorizontalTile || Math.Abs(layer.AutoScrollX) > 0.0001
                    });
                }
                return arr;
            }

            var movieclips = new JArray { "stage_" + linkageId };
            var camBackgrounds = new JArray();
            var camLayers = BuildCameraLayersArray(spec.CameraLayers);
            var camCount = Math.Min(MaxCameraBgClasses, spec.CameraLayers.Count);
            for (var i = 0; i < camCount; i++)
            {
                var layer = spec.CameraLayers[i];
                var bgCls = $"{linkageId}_bg{i}";
                movieclips.Add(bgCls);

                camBackgrounds.Add(new JObject
                {
                    ["linkage_id"] = bgCls,
                    ["mode"] = (layer.XPanMultiplier > 0.001 || layer.YPanMultiplier > 0.001) ? "panMode" : "boundsMode",
                    ["autoPanMultiplier"] = false,
                    ["width_override"] = Math.Max(1.0, layer.Width),
                    ["height_override"] = Math.Max(1.0, layer.Height),
                    ["horizontalScroll"] = false,
                    ["verticalScroll"] = false,
                    ["xPanMultiplier"] = layer.XPanMultiplier,
                    ["yPanMultiplier"] = layer.YPanMultiplier,
                    ["foreground"] = layer.Foreground
                });
            }

            JArray BuildWorldSpritesArray(IEnumerable<PortedWorldSprite> list)
            {
                var arr = new JArray();
                foreach (var ws in list)
                {
                    arr.Add(new JObject
                    {
                        ["strips"] = RegisterStripIndices(ws.PngPath, ws.ExtraStripPngPaths),
                        ["fg"] = ws.Foreground,
                        ["x"] = ws.X,
                        ["y"] = ws.Y,
                        ["sx"] = ws.ScaleX,
                        ["sy"] = ws.ScaleY,
                        ["alpha"] = ws.Alpha,
                        ["blend"] = string.IsNullOrWhiteSpace(ws.BlendMode) ? "normal" : ws.BlendMode,
                        ["total"] = Math.Max(1, ws.FrameCount),
                        ["fw"] = Math.Max(1, ws.FrameWidth),
                        ["fh"] = Math.Max(1, ws.FrameHeight),
                        ["perChunk"] = Math.Max(1, ws.FramesPerChunk),
                        ["ticks"] = Math.Max(1, ws.TicksPerFrame),
                        ["parX"] = ws.ParallaxX,
                        ["parY"] = ws.ParallaxY,
                        ["autoX"] = ws.AutoScrollX,
                        ["autoY"] = ws.AutoScrollY,
                        ["sinAx"] = ws.SinAmpX,
                        ["sinPx"] = ws.SinPeriodX,
                        ["sinPhx"] = ws.SinPhaseX,
                        ["sinAy"] = ws.SinAmpY,
                        ["sinPy"] = ws.SinPeriodY,
                        ["sinPhy"] = ws.SinPhaseY,
                        ["tileX"] = ws.TileX,
                        ["tileY"] = ws.TileY,
                        ["managedByGml"] = ws.ManagedByGml,
                        ["layerIdx"] = ws.RoaLayerIndex,
                        ["roaDepth"] = ws.DepthOrder,
                        ["roaOffX"] = ws.RoaOffsetX,
                        ["roaOffY"] = ws.RoaOffsetY
                    });
                }
                return arr;
            }

            JObject? BuildMaskObj(PortedMaskImage? m) => m == null ? null : new JObject
            {
                ["img"] = RegisterImage(m.PngPath),
                ["x"] = m.X,
                ["y"] = m.Y,
                ["sx"] = m.ScaleX,
                ["sy"] = m.ScaleY
            };

            JArray BuildMaskArr(IEnumerable<PortedMaskImage> list)
            {
                var arr = new JArray();
                foreach (var pm in list) arr.Add(BuildMaskObj(pm)!);
                return arr;
            }

            JArray BuildLedgesArr(IEnumerable<PortedLedge> list)
            {
                var arr = new JArray();
                foreach (var l in list)
                {
                    arr.Add(new JObject
                    {
                        ["type"] = l.IsRight ? "r_ledge" : "l_ledge",
                        ["x"] = l.X,
                        ["y"] = l.Y
                    });
                }
                return arr;
            }

            JArray BuildSpawnsArr(IReadOnlyList<PortedSpawnPoint> list, bool isStart)
            {
                var arr = new JArray();
                for (var i = 0; i < list.Count && i < 4; i++)
                {
                    var sp = list[i];
                    var obj = new JObject
                    {
                        ["name"] = isStart ? $"p{i + 1}_start" : $"p{i + 1}_spawn",
                        ["x"] = sp.X,
                        ["y"] = sp.Y
                    };
                    if (isStart) obj["dir"] = sp.FaceLeft ? -1 : 1;
                    arr.Add(obj);
                }
                return arr;
            }

            var worldSprites = BuildWorldSpritesArray(spec.WorldSprites);
            var solidMaskObj = BuildMaskObj(spec.SolidTerrainMask);
            var platMasks = BuildMaskArr(spec.SoftPlatformMasks);
            var ledges = BuildLedgesArr(spec.Ledges);
            var spawns = BuildSpawnsArr(spec.Spawns, isStart: true);
            var respawns = BuildSpawnsArr(spec.Respawns, isStart: false);

            JObject? aetherLayoutObj = null;
            if (spec.AetherLayout != null)
            {
                var sameSolid = spec.SolidTerrainMask != null && spec.AetherLayout.SolidTerrainMask != null
                    && Math.Abs(spec.SolidTerrainMask.X - spec.AetherLayout.SolidTerrainMask.X) < 0.5
                    && Math.Abs(spec.SolidTerrainMask.Y - spec.AetherLayout.SolidTerrainMask.Y) < 0.5
                    && File.Exists(spec.SolidTerrainMask.PngPath)
                    && File.Exists(spec.AetherLayout.SolidTerrainMask.PngPath)
                    && File.ReadAllBytes(spec.SolidTerrainMask.PngPath).AsSpan().SequenceEqual(File.ReadAllBytes(spec.AetherLayout.SolidTerrainMask.PngPath));
                var sameLedges = spec.Ledges.Count == spec.AetherLayout.Ledges.Count
                    && spec.Ledges.Zip(spec.AetherLayout.Ledges, (a, b) =>
                        a.IsRight == b.IsRight && Math.Abs(a.X - b.X) < 0.5 && Math.Abs(a.Y - b.Y) < 0.5).All(x => x);

                aetherLayoutObj = new JObject
                {
                    ["solidMask"] = BuildMaskObj(spec.AetherLayout.SolidTerrainMask),
                    ["platMasks"] = BuildMaskArr(spec.AetherLayout.SoftPlatformMasks),
                    ["ledges"] = BuildLedgesArr(spec.AetherLayout.Ledges),
                    ["sameSolid"] = sameSolid,
                    ["sameLedges"] = sameLedges,
                    ["spawns"] = BuildSpawnsArr(spec.AetherLayout.Spawns, isStart: true),
                    ["respawns"] = BuildSpawnsArr(spec.AetherLayout.Respawns, isStart: false),
                    ["worldSprites"] = BuildWorldSpritesArray(spec.AetherLayout.WorldSprites),
                    ["backdropRgb"] = spec.AetherLayout.BackdropColorRgb.HasValue ? (long)spec.AetherLayout.BackdropColorRgb.Value : -1
                };
            }

            var roaSpritesObj = new JObject();
            foreach (var rs in spec.RoaNamedSprites)
            {
                roaSpritesObj[rs.Name.ToLowerInvariant()] = new JObject
                {
                    ["name"] = rs.Name,
                    ["strips"] = RegisterStripIndices(rs.PngPath, rs.ExtraStripPngPaths),
                    ["total"] = Math.Max(1, rs.FrameCount),
                    ["fw"] = Math.Max(1, rs.FrameWidth),
                    ["fh"] = Math.Max(1, rs.FrameHeight),
                    ["perChunk"] = Math.Max(1, rs.FramesPerChunk),
                    ["ox"] = rs.OffsetX,
                    ["oy"] = rs.OffsetY,
                    ["texScale"] = Math.Max(1, rs.TexScale)
                };
            }

            var dynPlatsArr = new JArray();
            foreach (var dp in spec.RoaDynamicPlatforms)
            {
                dynPlatsArr.Add(new JObject
                {
                    ["key"] = dp.Key,
                    ["solid"] = dp.IsSolid,
                    ["w"] = dp.Width,
                    ["h"] = dp.Height,
                    ["ox"] = dp.OffsetX,
                    ["oy"] = dp.OffsetY,
                    ["spr"] = dp.SpriteName
                });
            }

            var sfxNamesArr = new JArray();
            foreach (var sfx in spec.StageSfx)
                sfxNamesArr.Add(sfx.Name.ToLowerInvariant());

            var musicArr = new JArray();
            foreach (var mId in musicIds)
                musicArr.Add(new JObject { ["id"] = mId });

            static JObject RectObj(RectD r) => new()
            {
                ["x"] = r.X,
                ["y"] = r.Y,
                ["w"] = r.Width,
                ["h"] = r.Height
            };

            var camW = spec.MugenCamera != null
                ? spec.MugenCamera.BaseWidth
                : (spec.LockCameraZoom ? spec.FixedCameraWidth : 640.0);
            var camH = spec.MugenCamera != null
                ? spec.MugenCamera.BaseHeight
                : (spec.LockCameraZoom ? spec.FixedCameraHeight : 360.0);
            var camYStart = spec.LockCameraZoom
                ? Math.Clamp(spec.CameraCenterY, spec.CameraBounds.Y + camH * 0.5, spec.CameraBounds.Y + spec.CameraBounds.Height - camH * 0.5)
                : (spec.MugenCamera != null ? spec.CameraCenterY : 0.0);

            var maxPeekDown = Math.Max(0.0, (spec.CameraBounds.Y + spec.CameraBounds.Height - camH * 0.5) - camYStart);
            var camObj = new JObject
            {
                ["x_start"] = 0,
                ["y_start"] = camYStart,
                ["x_zoom"] = 0,
                ["y_zoom"] = 0,
                ["width"] = camW,
                ["height"] = camH,
                ["minZoomHeight"] = spec.MinZoomHeight,
                ["lockZoom"] = spec.LockCameraZoom,
                ["roaCamera"] = spec.LockCameraZoom && spec.MugenCamera == null,
                ["roaHomeX"] = 0,
                ["roaHomeY"] = camYStart,
                ["roaDeadzoneX"] = Math.Max(260.0, camW * 0.44),
                ["roaDeadzoneTop"] = Math.Max(195.0, camH * 0.50),
                ["roaDeadzoneBot"] = Math.Max(125.0, camH * 0.38),
                ["roaPeekX"] = Math.Max(90.0, (spec.CameraBounds.Width - camW) * 0.45),
                ["roaPeekUp"] = 95.0,
                ["roaPeekDown"] = Math.Min(95.0, maxPeekDown),
                ["backgrounds"] = camBackgrounds
            };

            BuildWarningBoundsAndBeacons(spec, out var warningBoundsArr, out var beaconsArr);

            JArray? visualVariantsArr = null;
            if (spec.VisualVariants.Count > 1)
            {
                visualVariantsArr = new JArray();
                foreach (var variant in spec.VisualVariants)
                {
                    visualVariantsArr.Add(new JObject
                    {
                        ["cameraLayers"] = BuildCameraLayersArray(variant.CameraLayers),
                        ["worldSprites"] = BuildWorldSpritesArray(variant.WorldSprites)
                    });
                }
            }

            RectD effectiveSmashBallBounds;
            if (spec.SmashBallBounds.HasValue)
            {
                effectiveSmashBallBounds = spec.SmashBallBounds.Value;
            }
            else if (spec.SolidTerrainMask != null)
            {
                var sm = spec.SolidTerrainMask;
                var smW = Math.Max(120.0, sm.ScaleX * 64.0);
                var sbLeft = Math.Max(spec.CameraBounds.X + 20.0, sm.X - 36.0);
                var sbRight = Math.Min(spec.CameraBounds.X + spec.CameraBounds.Width - 20.0, sm.X + smW + 36.0);
                var sbTop = Math.Max(spec.CameraBounds.Y + 24.0, sm.Y - 190.0);
                var sbBot = Math.Max(sbTop + 80.0, sm.Y - 24.0);
                effectiveSmashBallBounds = new RectD(sbLeft, sbTop, Math.Max(100.0, sbRight - sbLeft), Math.Max(80.0, sbBot - sbTop));
            }
            else
            {
                effectiveSmashBallBounds = spec.CameraBounds;
            }

            var movingGlbPlatsArr = new JArray();
            if (spec.GlbModel != null)
            {
                foreach (var mp in spec.GlbModel.MovingPlatforms)
                {
                    movingGlbPlatsArr.Add(new JObject
                    {
                        ["nodeIdx"] = mp.NodeIndex,
                        ["platIdx"] = mp.PlatformIndex,
                        ["amp"] = mp.AmplitudeSsf2,
                        ["speed"] = mp.SpeedRad,
                        ["phase"] = mp.PhaseRad,
                        ["uPerPx"] = mp.UnitsPerPx
                    });
                }
            }

            var root = new JObject
            {
                ["id"] = linkageId,
                ["guid"] = Guid.NewGuid().ToString(),
                ["movieclips"] = movieclips,
                ["music"] = musicArr,
                ["camera"] = camObj,
                ["mugenCamera"] = spec.MugenCamera != null ? new JObject
                {
                    ["boundLeft"] = spec.MugenCamera.BoundLeft,
                    ["boundRight"] = spec.MugenCamera.BoundRight,
                    ["boundHigh"] = spec.MugenCamera.BoundHigh,
                    ["boundLow"] = spec.MugenCamera.BoundLow,
                    ["floorY"] = spec.MugenCamera.FloorY,
                    ["floorTension"] = spec.MugenCamera.FloorTension,
                    ["verticalFollow"] = spec.MugenCamera.VerticalFollow,
                    ["zoomIn"] = spec.MugenCamera.ZoomIn,
                    ["zoomOut"] = spec.MugenCamera.ZoomOut,
                    ["baseW"] = spec.MugenCamera.BaseWidth,
                    ["baseH"] = spec.MugenCamera.BaseHeight,
                    ["wallLeft"] = spec.MugenCamera.WallLeft,
                    ["wallRight"] = spec.MugenCamera.WallRight
                } : null,
                ["glbModel"] = spec.GlbModel != null ? new JObject
                {
                    ["file"] = "stage_model.glb",
                    ["relPath"] = glbRelPath ?? "",
                    ["offX"] = spec.GlbModel.OffsetX,
                    ["offY"] = spec.GlbModel.OffsetY,
                    ["offZ"] = spec.GlbModel.OffsetZ,
                    ["scX"] = spec.GlbModel.ScaleX,
                    ["scY"] = spec.GlbModel.ScaleY,
                    ["scZ"] = spec.GlbModel.ScaleZ,
                    ["fov"] = spec.GlbModel.FovDeg,
                    ["camY"] = spec.GlbModel.CamY,
                    ["camZ"] = spec.GlbModel.CamZ,
                    ["floorY"] = spec.GlbModel.FloorY,
                    ["platCenterX"] = spec.GlbModel.PlatformCenterX,
                    ["platWidth"] = spec.GlbModel.PlatformWidth,
                    ["eyeLift"] = spec.GlbModel.EyeLiftFactor,
                    ["animated"] = spec.GlbModel.Animated || movingGlbPlatsArr.Count > 0 || spec.GlbModel.StudioMode || spec.GlbModel.StageBuilderRuntime,
                    ["studioMode"] = spec.GlbModel.StudioMode,
                    ["stageBuilder"] = spec.GlbModel.StageBuilderRuntime,
                    ["movingPlats"] = movingGlbPlatsArr.Count > 0 ? movingGlbPlatsArr : null,
                    ["baseW"] = camW,
                    ["baseH"] = camH
                } : null,
                ["bgVideo"] = !string.IsNullOrWhiteSpace(bgVideoRelPath) ? new JObject
                {
                    ["relPath"] = bgVideoRelPath,
                    ["baseW"] = camW,
                    ["baseH"] = camH
                } : null,
                ["cameraLayers"] = camLayers,
                ["visualVariants"] = visualVariantsArr,
                ["backdropRgb"] = spec.BackdropColorRgb.HasValue ? (long)spec.BackdropColorRgb.Value : -1,
                ["camBounds"] = RectObj(spec.CameraBounds),
                ["smashBallBounds"] = RectObj(effectiveSmashBallBounds),
                ["deathBounds"] = RectObj(spec.DeathBounds),
                ["solidMask"] = solidMaskObj,
                ["platMasks"] = platMasks,
                ["ledges"] = ledges,
                ["spawns"] = spawns,
                ["respawns"] = respawns,
                ["warningBounds"] = warningBoundsArr,
                ["beacons"] = beaconsArr,
                ["worldSprites"] = worldSprites,
                ["forceAether"] = spec.ForceAetherMode,
                ["aetherLayout"] = aetherLayoutObj,
                ["roaSprites"] = roaSpritesObj,
                ["dynPlats"] = dynPlatsArr,
                ["roaSfxNames"] = sfxNamesArr,
                ["roaGml"] = spec.RoaGmlProgram,
                ["enableReflection"] = spec.EnableReflection || (spec.GlbModel != null && (spec.GlbModel.StudioMode || spec.GlbModel.StageBuilderRuntime)),
                ["pictoHazards"] = !string.IsNullOrWhiteSpace(spec.PictoHazardsJson) ? JToken.Parse(spec.PictoHazardsJson) : null
            };

            var jsonBytes = Encoding.UTF8.GetBytes(root.ToString(Formatting.None));
            var markerBytes = Encoding.UTF8.GetBytes("stage_" + linkageId);

            using var ms = new MemoryStream(65536);
            ms.Write(PackMagic);
            ms.WriteByte(0);
            ms.Write(markerBytes);
            ms.WriteByte(0);

            Span<byte> u32 = stackalloc byte[4];
            Span<byte> u16 = stackalloc byte[2];
            BinaryPrimitives.WriteUInt32BigEndian(u32, (uint)jsonBytes.Length);
            ms.Write(u32);
            ms.Write(jsonBytes);

            BinaryPrimitives.WriteUInt16BigEndian(u16, (ushort)imagePaths.Count);
            ms.Write(u16);

            foreach (var path in imagePaths)
            {
                using var bmp = new Bitmap(path);
                var w = bmp.Width;
                var h = bmp.Height;
                BinaryPrimitives.WriteUInt16BigEndian(u16, (ushort)w);
                ms.Write(u16);
                BinaryPrimitives.WriteUInt16BigEndian(u16, (ushort)h);
                ms.Write(u16);

                var rect = new Rectangle(0, 0, w, h);
                var data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                try
                {
                    var rowBuf = new byte[w * 4];
                    var outBuf = new byte[w * 4];
                    for (var y = 0; y < h; y++)
                    {
                        var srcPtr = IntPtr.Add(data.Scan0, y * data.Stride);
                        System.Runtime.InteropServices.Marshal.Copy(srcPtr, rowBuf, 0, rowBuf.Length);
                        // Windows Format32bppArgb bytes in memory are [B, G, R, A] -> Flash setPixels expects [A, R, G, B]
                        for (var x = 0; x < w * 4; x += 4)
                        {
                            outBuf[x] = rowBuf[x + 3];
                            outBuf[x + 1] = rowBuf[x + 2];
                            outBuf[x + 2] = rowBuf[x + 1];
                            outBuf[x + 3] = rowBuf[x];
                        }
                        ms.Write(outBuf);
                    }
                }
                finally
                {
                    bmp.UnlockBits(data);
                }
            }

            BinaryPrimitives.WriteUInt16BigEndian(u16, (ushort)spec.StageSfx.Count);
            ms.Write(u16);
            foreach (var sfx in spec.StageSfx)
            {
                BinaryPrimitives.WriteUInt32BigEndian(u32, (uint)sfx.Mp3Bytes.Length);
                ms.Write(u32);
                ms.Write(sfx.Mp3Bytes);
            }

            return ms.ToArray();
        }

        private static void BuildWarningBoundsAndBeacons(
            PortedStageSpec spec,
            out JArray warningBounds,
            out JArray beacons)
        {
            var wbList = new JArray();
            warningBounds = wbList;
            beacons = new JArray();

            double stageLeft = double.PositiveInfinity;
            double stageRight = double.NegativeInfinity;
            double floorY = double.NegativeInfinity;

            if (spec.Ledges.Count >= 2)
            {
                stageLeft = spec.Ledges.Min(l => l.X);
                stageRight = spec.Ledges.Max(l => l.X);
                floorY = spec.Ledges.Max(l => l.Y);
            }

            if (spec.Spawns.Count > 0)
            {
                var minSpX = spec.Spawns.Min(s => s.X) - 65.0;
                var maxSpX = spec.Spawns.Max(s => s.X) + 65.0;
                if (!double.IsFinite(stageLeft)) stageLeft = minSpX;
                else stageLeft = Math.Min(stageLeft, minSpX);
                if (!double.IsFinite(stageRight)) stageRight = maxSpX;
                else stageRight = Math.Max(stageRight, maxSpX);

                var maxSpY = spec.Spawns.Max(s => s.Y) + 4.0;
                if (!double.IsFinite(floorY) || Math.Abs(floorY - maxSpY) > 180.0)
                    floorY = maxSpY;
            }

            if (!double.IsFinite(stageLeft) || !double.IsFinite(stageRight) || stageRight - stageLeft < 80.0)
            {
                stageLeft = -220.0;
                stageRight = 220.0;
            }
            if (!double.IsFinite(floorY))
                floorY = 80.0;

            var stageMidX = (stageLeft + stageRight) * 0.5;
            var db = spec.DeathBounds;
            var dLeft = Math.Min(db.X - 600.0, stageLeft - 900.0);
            var dRight = Math.Max((db.X + db.Width) + 600.0, stageRight + 900.0);
            var dTop = Math.Min(db.Y - 600.0, floorY - 900.0);
            var dBot = Math.Max((db.Y + db.Height) + 600.0, floorY + 900.0);

            var lEdge = stageLeft - 2.0;
            var rEdge = stageRight + 2.0;
            var splitY = floorY - 10.0;
            var underY = floorY + 52.0;

            void AddBound(string type, double x0, double y0, double x1, double y1)
            {
                var w = Math.Max(32.0, x1 - x0);
                var h = Math.Max(32.0, y1 - y0);
                wbList.Add(new JObject
                {
                    ["type"] = type,
                    ["x"] = x0,
                    ["y"] = y0,
                    ["w"] = w,
                    ["h"] = h
                });
            }

            // Off-stage left/right: push INWARD toward the nearest ledge
            AddBound("l_bound_upper", dLeft, dTop, lEdge, splitY);
            AddBound("r_bound_upper", rEdge, dTop, dRight, splitY);
            AddBound("l_bound_lower", dLeft, splitY, lEdge, dBot);
            AddBound("r_bound_lower", rEdge, splitY, dRight, dBot);
            // Directly underneath the solid deck: push OUTWARD around the nearest ledge (never into the center underside!)
            AddBound("r_bound_lower", lEdge, underY, stageMidX, dBot);
            AddBound("l_bound_lower", stageMidX, underY, rEdge, dBot);

            var span = Math.Max(80.0, (stageRight - stageLeft) - 28.0);
            for (var k = 0; k < 5; k++)
            {
                var bx = (stageLeft + 14.0) + span * (k / 4.0);
                beacons.Add(new JObject { ["x"] = bx, ["y"] = floorY - 22.0 });
            }

            var platBeaconCount = 0;
            foreach (var pm in spec.SoftPlatformMasks)
            {
                if (platBeaconCount >= 8) break;
                double pw = 80.0;
                try
                {
                    if (File.Exists(pm.PngPath))
                    {
                        using var pImg = Image.FromFile(pm.PngPath);
                        pw = pImg.Width * pm.ScaleX;
                    }
                }
                catch { }
                beacons.Add(new JObject
                {
                    ["x"] = pm.X + pw * 0.5,
                    ["y"] = pm.Y - 20.0
                });
                platBeaconCount++;
            }
        }

        private static string SanitizeLinkageId(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "Custom_Stage";
            var sb = new StringBuilder(raw.Length);
            foreach (var ch in raw)
            {
                if ((ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9') || ch == '_')
                    sb.Append(ch);
                else
                    sb.Append('_');
            }
            var s = sb.ToString();
            if (s.Length == 0 || !((s[0] >= 'A' && s[0] <= 'Z') || (s[0] >= 'a' && s[0] <= 'z')))
                s = "S_" + s;
            return s;
        }

        private static byte[] StampTemplateSwf(byte[] tplFws, byte[] packBytes, string linkageId)
        {
            linkageId = SanitizeLinkageId(linkageId);
            var renames = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [TemplatePlaceholderId] = linkageId,
                ["stage_" + TemplatePlaceholderId] = "stage_" + linkageId,
                [TemplatePlaceholderId + "_StageScript"] = linkageId + "_StageScript",
                ["StagePackRuntime"] = linkageId + "_PackRuntime",
                ["StageCameraBgBase"] = linkageId + "_CamBgBase",
                ["RoaGmlVm"] = linkageId + "_RoaGmlVm"
            };
            for (var i = 0; i < MaxCameraBgClasses; i++)
                renames[$"{TemplatePlaceholderId}_bg{i}"] = $"{linkageId}_bg{i}";
            return StampTemplateSwfWithRenames(tplFws, packBytes, PackMagic, renames);
        }

        internal static void RenameSwfStringsInFile(string swfPath, Dictionary<string, string> renames)
        {
            if (string.IsNullOrWhiteSpace(swfPath) || !File.Exists(swfPath) || renames.Count == 0)
                return;
            var fws = SwfPackage.ToSwf(File.ReadAllBytes(swfPath));
            var cws = StampTemplateSwfWithRenames(fws, Array.Empty<byte>(), Array.Empty<byte>(), renames);
            File.WriteAllBytes(swfPath, cws);
        }

        internal static byte[] StampTemplateSwfWithRenames(
            byte[] tplFws,
            byte[] packBytes,
            byte[] packMagic,
            Dictionary<string, string> renames)
        {

            var version = tplFws[3];
            var nbits = tplFws[8] >> 3;
            var totalBits = 5 + nbits * 4;
            var rectLen = (totalBits + 7) / 8;
            var rectBytes = new byte[rectLen];
            Buffer.BlockCopy(tplFws, 8, rectBytes, 0, rectLen);
            var p = 8 + rectLen;
            var frameRate = (ushort)(tplFws[p] | (tplFws[p + 1] << 8));
            var frameCount = (ushort)(tplFws[p + 2] | (tplFws[p + 3] << 8));
            var pos = p + 4;

            var outTags = new List<(int Type, byte[] Payload)>();
            while (pos + 2 <= tplFws.Length)
            {
                var code = tplFws[pos] | (tplFws[pos + 1] << 8);
                pos += 2;
                var type = code >> 6;
                var len = code & 0x3F;
                if (len == 0x3F)
                {
                    len = tplFws[pos] | (tplFws[pos + 1] << 8) | (tplFws[pos + 2] << 16) | (tplFws[pos + 3] << 24);
                    pos += 4;
                }
                if (type == 0) break;
                var payload = new byte[len];
                Buffer.BlockCopy(tplFws, pos, payload, 0, len);
                pos += len;

                if (type == 87 && packMagic.Length > 0 && payload.Length >= 6 + packMagic.Length
                    && payload.AsSpan(6, packMagic.Length).SequenceEqual(packMagic))
                {
                    var next = new byte[6 + packBytes.Length];
                    Buffer.BlockCopy(payload, 0, next, 0, 6);
                    Buffer.BlockCopy(packBytes, 0, next, 6, packBytes.Length);
                    outTags.Add((type, next));
                }
                else if (type == 76)
                {
                    outTags.Add((type, RewriteSymbolClass(payload, renames)));
                }
                else if (type == 82)
                {
                    outTags.Add((type, RewriteDoAbc(payload, hasHeader: true, renames)));
                }
                else if (type == 72)
                {
                    outTags.Add((type, RewriteDoAbc(payload, hasHeader: false, renames)));
                }
                else
                {
                    outTags.Add((type, payload));
                }
            }

            using var fwsMs = new MemoryStream(packBytes.Length + 131072);
            fwsMs.WriteByte((byte)'F');
            fwsMs.WriteByte((byte)'W');
            fwsMs.WriteByte((byte)'S');
            fwsMs.WriteByte(version);
            fwsMs.Write(new byte[4], 0, 4);
            fwsMs.Write(rectBytes);
            fwsMs.WriteByte((byte)(frameRate & 0xFF));
            fwsMs.WriteByte((byte)(frameRate >> 8));
            fwsMs.WriteByte((byte)(frameCount & 0xFF));
            fwsMs.WriteByte((byte)(frameCount >> 8));

            foreach (var (type, payload) in outTags)
                WriteTag(fwsMs, type, payload);
            WriteTag(fwsMs, 0, Array.Empty<byte>());

            var fws = fwsMs.ToArray();
            var fwsLen = fws.Length;
            fws[4] = (byte)(fwsLen & 0xFF);
            fws[5] = (byte)((fwsLen >> 8) & 0xFF);
            fws[6] = (byte)((fwsLen >> 16) & 0xFF);
            fws[7] = (byte)((fwsLen >> 24) & 0xFF);

            using var cwsMs = new MemoryStream(fwsLen / 2);
            cwsMs.WriteByte((byte)'C');
            cwsMs.WriteByte((byte)'W');
            cwsMs.WriteByte((byte)'S');
            cwsMs.WriteByte(version);
            cwsMs.Write(fws, 4, 4);
            using (var zlib = new ZLibStream(cwsMs, CompressionLevel.Fastest, leaveOpen: true))
                zlib.Write(fws, 8, fws.Length - 8);
            return cwsMs.ToArray();
        }

        private static byte[] RewriteSymbolClass(byte[] payload, Dictionary<string, string> renames)
        {
            if (payload.Length < 2) return payload;
            var count = payload[0] | (payload[1] << 8);
            var pos = 2;
            var items = new List<(ushort Id, string Name)>(count);
            for (var i = 0; i < count && pos + 2 <= payload.Length; i++)
            {
                var id = (ushort)(payload[pos] | (payload[pos + 1] << 8));
                pos += 2;
                var end = Array.IndexOf(payload, (byte)0, pos);
                if (end < 0) break;
                var name = Encoding.UTF8.GetString(payload, pos, end - pos);
                items.Add((id, name));
                pos = end + 1;
            }
            using var ms = new MemoryStream(payload.Length + 64);
            ms.WriteByte((byte)(items.Count & 0xFF));
            ms.WriteByte((byte)((items.Count >> 8) & 0xFF));
            foreach (var (id, name) in items)
            {
                var next = renames.TryGetValue(name, out var mapped) ? mapped : name;
                ms.WriteByte((byte)(id & 0xFF));
                ms.WriteByte((byte)((id >> 8) & 0xFF));
                var bytes = Encoding.UTF8.GetBytes(next);
                ms.Write(bytes);
                ms.WriteByte(0);
            }
            return ms.ToArray();
        }

        private static byte[] RewriteDoAbc(byte[] payload, bool hasHeader, Dictionary<string, string> renames)
        {
            try
            {
                var abcOffset = 0;
                if (hasHeader)
                {
                    if (payload.Length < 6) return payload;
                    var nul = Array.IndexOf(payload, (byte)0, 4);
                    if (nul < 0) return payload;
                    abcOffset = nul + 1;
                }
                if (abcOffset + 4 > payload.Length) return payload;

                var p = abcOffset + 4;
                var intCount = ReadU30(payload, ref p);
                for (var i = 1; i < intCount; i++) ReadS32(payload, ref p);
                var uintCount = ReadU30(payload, ref p);
                for (var i = 1; i < uintCount; i++) ReadU30(payload, ref p);
                var dblCount = ReadU30(payload, ref p);
                if (dblCount > 1) p += (dblCount - 1) * 8;
                if (p > payload.Length) return payload;

                var strPoolStart = p;
                var strCount = ReadU30(payload, ref p);
                if (strCount <= 1) return payload;

                var strings = new List<string>(strCount - 1);
                var anyChanged = false;
                for (var i = 1; i < strCount; i++)
                {
                    var len = ReadU30(payload, ref p);
                    if (len < 0 || p + len > payload.Length) return payload;
                    var s = Encoding.UTF8.GetString(payload, p, len);
                    p += len;
                    if (renames.TryGetValue(s, out var mapped))
                    {
                        s = mapped;
                        anyChanged = true;
                    }
                    strings.Add(s);
                }
                if (!anyChanged) return payload;

                var strPoolEnd = p;
                using var ms = new MemoryStream(payload.Length + 64);
                ms.Write(payload, 0, strPoolStart);
                WriteU30(ms, (uint)strCount);
                foreach (var s in strings)
                {
                    var sb = Encoding.UTF8.GetBytes(s);
                    WriteU30(ms, (uint)sb.Length);
                    ms.Write(sb);
                }
                ms.Write(payload, strPoolEnd, payload.Length - strPoolEnd);
                return ms.ToArray();
            }
            catch
            {
                return payload;
            }
        }

        private static int ReadU30(byte[] buf, ref int pos)
        {
            var result = 0;
            for (var shift = 0; shift < 35; shift += 7)
            {
                if (pos >= buf.Length) throw new EndOfStreamException();
                var b = buf[pos++];
                result |= (b & 0x7F) << shift;
                if ((b & 0x80) == 0) return result;
            }
            return result;
        }

        private static void ReadS32(byte[] buf, ref int pos)
        {
            for (var i = 0; i < 5; i++)
            {
                if (pos >= buf.Length) throw new EndOfStreamException();
                if ((buf[pos++] & 0x80) == 0) return;
            }
        }

        private static void WriteU30(Stream s, uint val)
        {
            while (val >= 0x80)
            {
                s.WriteByte((byte)((val & 0x7F) | 0x80));
                val >>= 7;
            }
            s.WriteByte((byte)val);
        }

        private static void WriteTag(Stream ms, int type, byte[] payload)
        {
            if (payload.Length < 0x3F)
            {
                var code = (type << 6) | payload.Length;
                ms.WriteByte((byte)(code & 0xFF));
                ms.WriteByte((byte)(code >> 8));
            }
            else
            {
                var code = (type << 6) | 0x3F;
                ms.WriteByte((byte)(code & 0xFF));
                ms.WriteByte((byte)(code >> 8));
                var len = payload.Length;
                ms.WriteByte((byte)(len & 0xFF));
                ms.WriteByte((byte)((len >> 8) & 0xFF));
                ms.WriteByte((byte)((len >> 16) & 0xFF));
                ms.WriteByte((byte)((len >> 24) & 0xFF));
            }
            if (payload.Length > 0)
                ms.Write(payload);
        }

        private static string BuildTemplateRuntimeClass() => @"package
{
   import flash.display.BitmapData;
   import flash.display.Bitmap;
   import flash.display.BitmapData;
   import flash.geom.Point;
   import flash.geom.Rectangle;
   import flash.utils.getDefinitionByName;
   import flash.media.Sound;
   import flash.media.SoundChannel;
   import flash.media.SoundTransform;
   import flash.utils.ByteArray;
   import flash.utils.Endian;
   import flash.utils.getDefinitionByName;
   import flash.utils.getTimer;

   public class StagePackRuntime
   {
      public static var config:Object = null;
      private static var s_raw:ByteArray = null;
      private static var s_meta:Array = [];
      private static var s_cache:Array = [];
      private static var s_frameCache:Object = {};
      private static var s_sfxMeta:Object = {};
      private static var s_sfxSounds:Object = {};
      private static var s_channels:Object = {};
      private static var s_lastSfxMs:Object = {};
      private static var s_nextChanId:int = 1;
      private static var s_smooth:Boolean = false;

      public static function init(ba:ByteArray) : void
      {
         s_smooth = false;
         if (!ba)
         {
            return;
         }
         ba.endian = Endian.BIG_ENDIAN;
         ba.position = 16;
         if (ba.bytesAvailable > 0 && ba.readUnsignedByte() == 0)
         {
            while (ba.bytesAvailable > 0 && ba.readUnsignedByte() != 0) {}
         }
         var jsonLen:uint = ba.readUnsignedInt();
         var jsonStr:String = ba.readUTFBytes(jsonLen);
         config = JSON.parse(jsonStr);
         var imgCount:int = ba.readUnsignedShort();
         s_meta = [];
         s_cache = [];
         s_frameCache = {};
         var i:int = 0;
         for (i = 0; i < imgCount; i++)
         {
            var w:int = ba.readUnsignedShort();
            var h:int = ba.readUnsignedShort();
            var off:uint = ba.position;
            s_meta.push({ offset: off, w: w, h: h });
            ba.position = off + uint(w) * uint(h) * 4;
         }
         s_sfxMeta = {};
         s_sfxSounds = {};
         if (ba.bytesAvailable >= 2)
         {
            var sfxCount:int = ba.readUnsignedShort();
            var sfxNames:Array = (config && config.roaSfxNames) ? (config.roaSfxNames as Array) : [];
            for (i = 0; i < sfxCount; i++)
            {
               var slen:uint = ba.readUnsignedInt();
               var soff:uint = ba.position;
               if (i < sfxNames.length && slen > 0)
               {
                  s_sfxMeta[String(sfxNames[i]).toLowerCase()] = { offset: soff, len: slen };
               }
               ba.position = soff + slen;
            }
         }
         s_raw = ba;
      }

      public static function disposeAll() : void
      {
         stopAllSfx();
         var i:int = 0;
         if (s_cache)
         {
            for (i = 0; i < s_cache.length; i++)
            {
               if (s_cache[i] is BitmapData)
               {
                  try { (s_cache[i] as BitmapData).dispose(); } catch (e1:*) {}
               }
            }
         }
         s_cache = [];
         if (s_frameCache)
         {
            for (var k:String in s_frameCache)
            {
               if (s_frameCache[k] is BitmapData)
               {
                  try { (s_frameCache[k] as BitmapData).dispose(); } catch (e2:*) {}
               }
            }
         }
         s_frameCache = {};
      }

      public static function isSmooth() : Boolean
      {
         return s_smooth;
      }

      public static function snapMode() : String
      {
         return s_smooth ? ""auto"" : ""always"";
      }

      public static function getBitmapData(idx:int) : BitmapData
      {
         if (idx < 0 || idx >= s_meta.length || !s_raw)
         {
            return null;
         }
         if (s_cache[idx])
         {
            return s_cache[idx] as BitmapData;
         }
         var m:Object = s_meta[idx];
         var bmd:BitmapData = new BitmapData(m.w, m.h, true, 0);
         s_raw.position = m.offset;
         bmd.setPixels(new Rectangle(0, 0, m.w, m.h), s_raw);
         s_cache[idx] = bmd;
         return bmd;
      }

      public static function getSpriteFrame(sprMeta:Object, frameIdx:int) : BitmapData
      {
         if (!sprMeta || !sprMeta.strips)
         {
            return null;
         }
         var total:int = int(sprMeta.total || 1);
         if (total < 1) total = 1;
         var fi:int = ((frameIdx % total) + total) % total;
         var key:String = String(sprMeta.name || """") + ""#"" + fi;
         if (s_frameCache[key])
         {
            return s_frameCache[key] as BitmapData;
         }
         var perChunk:int = int(sprMeta.perChunk || 1);
         if (perChunk < 1) perChunk = 1;
         var chunkIdx:int = int(fi / perChunk);
         var localIdx:int = fi % perChunk;
         var strips:Array = sprMeta.strips as Array;
         if (chunkIdx < 0 || chunkIdx >= strips.length)
         {
            return null;
         }
         var sheet:BitmapData = getBitmapData(int(strips[chunkIdx]));
         if (!sheet)
         {
            return null;
         }
         var fw:int = int(sprMeta.fw || sheet.width);
         var fh:int = int(sprMeta.fh || sheet.height);
         if (total == 1 && fw == sheet.width && fh == sheet.height)
         {
            s_frameCache[key] = sheet;
            return sheet;
         }
         var fb:BitmapData = new BitmapData(fw, fh, true, 0);
         fb.copyPixels(sheet, new Rectangle(localIdx * fw, 0, fw, fh), new Point(0, 0));
         s_frameCache[key] = fb;
         return fb;
      }

      public static function pickRandomVisualVariant() : void
      {
         var cfg:Object = config;
         if (!cfg || !(cfg.visualVariants is Array) || cfg.visualVariants.length <= 1)
         {
            return;
         }
         var idx:int = int(Math.floor(Math.random() * cfg.visualVariants.length));
         if (idx < 0 || idx >= cfg.visualVariants.length) idx = 0;
         var v:Object = cfg.visualVariants[idx];
         if (!v) return;
         if (v.cameraLayers is Array) cfg.cameraLayers = v.cameraLayers;
         if (v.worldSprites is Array) cfg.worldSprites = v.worldSprites;
      }

      public static function hitMaskSolid(maskObj:Object, ssf2X:Number, ssf2Y:Number) : Boolean
      {
         if (!maskObj) return false;
         var sx:Number = Number(maskObj.sx || 1);
         var sy:Number = Number(maskObj.sy || 1);
         if (sx == 0 || sy == 0) return false;
         var bmd:BitmapData = getBitmapData(int(maskObj.img));
         if (!bmd) return false;
         var px:int = int(Math.floor((ssf2X - Number(maskObj.x || 0)) / sx));
         var py:int = int(Math.floor((ssf2Y - Number(maskObj.y || 0)) / sy));
         if (px < 0 || py < 0 || px >= bmd.width || py >= bmd.height) return false;
         return (bmd.getPixel32(px, py) >>> 24) > 16;
      }

      public static function playSfx(name:String, loop:Boolean = false, vol:Number = 1.0) : int
      {
         if (!name || !s_raw)
         {
            return -1;
         }
         var key:String = name.toLowerCase();
         var snd:Sound = s_sfxSounds[key] as Sound;
         if (!snd)
         {
            var meta:Object = s_sfxMeta[key];
            if (!meta)
            {
               var fallbackId:String = null;
               if (key.indexOf(""explode"") >= 0 || key.indexOf(""boom"") >= 0) fallbackId = ""global_explode"";
               else if (key.indexOf(""hit"") >= 0 || key.indexOf(""blow"") >= 0 || key.indexOf(""punch"") >= 0) fallbackId = ""global_punch2"";
               else if (key.indexOf(""shoot"") >= 0 || key.indexOf(""flare"") >= 0 || key.indexOf(""laser"") >= 0) fallbackId = ""global_laser"";
               if (fallbackId != null)
               {
                  try { SSF2API.playSound(fallbackId); } catch (fe:*) {}
                  return s_nextChanId++;
               }
               return -1;
            }
            try
            {
               var mp3:ByteArray = new ByteArray();
               s_raw.position = meta.offset;
               s_raw.readBytes(mp3, 0, meta.len);
               mp3.position = 0;
               snd = new Sound();
               snd.loadCompressedDataFromByteArray(mp3, mp3.length);
               s_sfxSounds[key] = snd;
            }
            catch (e:*)
            {
               return -1;
            }
         }
         try
         {
            var nowMs:int = getTimer();
            if (!loop)
            {
               var prevMs:int = int(s_lastSfxMs[key] || 0);
               if (prevMs > 0 && (nowMs - prevMs) < 32)
               {
                  return -1;
               }
               s_lastSfxMs[key] = nowMs;
            }
            var activeCount:int = 0;
            var oldestCid:int = -1;
            for (var ck:String in s_channels)
            {
               activeCount++;
               var cr:Object = s_channels[ck];
               if (oldestCid < 0 && cr && !cr.loop) oldestCid = int(ck);
            }
            if (activeCount >= 12 && oldestCid >= 0)
            {
               stopSfx(oldestCid);
            }
            var ch:SoundChannel = snd.play(0, loop ? 999 : 0, new SoundTransform(vol > 0 ? vol : 1.0));
            if (ch)
            {
               var cid:int = s_nextChanId++;
               s_channels[cid] = { ch: ch, name: key, loop: loop };
               return cid;
            }
         }
         catch (e2:*)
         {
         }
         return -1;
      }

      public static function stopSfx(idOrName:*) : void
      {
         if (idOrName is int || idOrName is Number)
         {
            var cid:int = int(idOrName);
            var rec:Object = s_channels[cid];
            if (rec && rec.ch)
            {
               try { SoundChannel(rec.ch).stop(); } catch (e:*) {}
            }
            delete s_channels[cid];
         }
         else if (idOrName is String)
         {
            var nm:String = String(idOrName).toLowerCase();
            for (var k:String in s_channels)
            {
               var r:Object = s_channels[k];
               if (r && r.name == nm && r.ch)
               {
                  try { SoundChannel(r.ch).stop(); } catch (e2:*) {}
                  delete s_channels[k];
               }
            }
         }
      }

      public static function stopAllSfx() : void
      {
         for (var k:String in s_channels)
         {
            var r:Object = s_channels[k];
            if (r && r.ch)
            {
               try { SoundChannel(r.ch).stop(); } catch (e:*) {}
            }
         }
         s_channels = {};
      }
   }
}
";

        private static string BuildTemplateCameraBgBaseClass() => @"package
{
   import flash.display.Bitmap;
   import flash.display.BitmapData;
   import flash.display.BlendMode;
   import flash.display.MovieClip;
   import flash.display.Sprite;
   import flash.display.Bitmap;
   import flash.display.BitmapData;
   import flash.geom.Point;
   import flash.geom.Rectangle;
   import flash.utils.getDefinitionByName;

   public dynamic class StageCameraBgBase extends MovieClip
   {
      private var m_strips:Array = [];
      private var m_holder:Sprite;
      private var m_bmp:Bitmap;
      private var m_bmpLeft:Bitmap;
      private var m_bmpRight:Bitmap;
      private var m_frame:int = 0;
      private var m_tick:int = 0;
      private var m_scrollX:Number = 0;
      private var m_baseX:Number = 0;
      private var m_totalFrames:int = 1;
      private var m_frameW:int = 1;
      private var m_frameH:int = 1;
      private var m_framesPerChunk:int = 1;
      private var m_ticksPerFrame:int = 4;
      private var m_scrollRect:Rectangle = new Rectangle(0, 0, 1, 1);
      public var autoScrollX:Number = 0;
      public var autoScrollY:Number = 0;

      public function StageCameraBgBase(layerIdx:int)
      {
         super();
         var cfg:Object = StagePackRuntime.config;
         var layers:Array = cfg ? cfg.cameraLayers : null;
         var layer:Object = (layers && layerIdx < layers.length) ? layers[layerIdx] : null;
         m_holder = new Sprite();
         m_holder.mouseEnabled = false;
         m_holder.mouseChildren = false;
         if (!layer)
         {
            addChild(m_holder);
            return;
         }
         m_totalFrames = layer.total || 1;
         m_frameW = layer.fw || 1;
         m_frameH = layer.fh || 1;
         m_framesPerChunk = layer.perChunk || 1;
         m_ticksPerFrame = layer.ticks || 4;
         autoScrollX = layer.autoScrollX || 0;
         autoScrollY = layer.autoScrollY || 0;

         var stripIndices:Array = layer.strips || [];
         var i:int = 0;
         for (i = 0; i < stripIndices.length; i++)
         {
            var bmd:BitmapData = StagePackRuntime.getBitmapData(int(stripIndices[i]));
            if (bmd)
            {
               m_strips.push(bmd);
            }
         }
         if (m_strips.length > 0)
         {
            var bmd0:BitmapData = m_strips[0] as BitmapData;
            m_bmp = new Bitmap(bmd0, StagePackRuntime.snapMode(), StagePackRuntime.isSmooth());
            m_holder.addChild(m_bmp);
            if ((Boolean(layer.hTile) || Math.abs(autoScrollX) > 0.0001) && m_totalFrames <= 1)
            {
               m_bmpLeft = new Bitmap(bmd0, StagePackRuntime.snapMode(), StagePackRuntime.isSmooth());
               m_bmpLeft.x = -m_frameW;
               m_holder.addChild(m_bmpLeft);
               m_bmpRight = new Bitmap(bmd0, StagePackRuntime.snapMode(), StagePackRuntime.isSmooth());
               m_bmpRight.x = m_frameW;
               m_holder.addChild(m_bmpRight);
            }
         }
         if (m_totalFrames > 1)
         {
            m_scrollRect.x = 0;
            m_scrollRect.y = 0;
            m_scrollRect.width = m_frameW;
            m_scrollRect.height = m_frameH;
            m_holder.scrollRect = m_scrollRect;
         }
         m_holder.scaleX = layer.scaleX || 1;
         m_holder.scaleY = layer.scaleY || 1;
         m_baseX = -(layer.width || m_frameW) * 0.5 + (layer.offsetX || 0);
         m_holder.x = m_baseX;
         m_holder.y = -(layer.height || m_frameH) * 0.5 + (layer.offsetY || 0);
         addChild(m_holder);
      }

      public function stepAnim() : void
      {
         if (Math.abs(autoScrollX) > 0.0001)
         {
            var span:Number = m_frameW * m_holder.scaleX;
            m_scrollX += autoScrollX;
            if (span > 0)
            {
               m_scrollX = m_scrollX % span;
            }
            m_holder.x = m_baseX + m_scrollX;
         }
         if (m_totalFrames <= 1 || !m_bmp)
         {
            return;
         }
         m_tick++;
         if (m_tick < m_ticksPerFrame)
         {
            return;
         }
         m_tick = 0;
         m_frame = (m_frame + 1) % m_totalFrames;
         var chunkIdx:int = int(m_frame / m_framesPerChunk);
         var localIdx:int = m_frame % m_framesPerChunk;
         if (chunkIdx < m_strips.length && m_bmp.bitmapData != m_strips[chunkIdx])
         {
            m_bmp.bitmapData = m_strips[chunkIdx] as BitmapData;
         }
         m_scrollRect.x = localIdx * m_frameW;
         m_scrollRect.y = 0;
         m_scrollRect.width = m_frameW;
         m_scrollRect.height = m_frameH;
         m_holder.scrollRect = m_scrollRect;
      }
   }
}
";

        private static string BuildTemplateMainClass(string stageClipName, string scriptClassName, IReadOnlyList<string> bgClasses)
        {
            var refs = new List<string> { stageClipName };
            refs.AddRange(bgClasses);
            return $@"package
{{
   import flash.utils.ByteArray;

   public dynamic class Main extends SSF2Asset
   {{
      [Embed(source=""assets/pack.bin"", mimeType=""application/octet-stream"")]
      public static const pack:Class;

      public static const linkages:Array = [{string.Join(", ", refs)}];

      public function Main()
      {{
         this[""isPortedStage""] = true;
         this[""v09b_frame_failed""] = true;
         StagePackRuntime.init(new pack() as ByteArray);
         var cfg:Object = StagePackRuntime.config;
         register(""id"", ""{TemplatePlaceholderId}"");
         register(""guid"", String(cfg.guid));
         register(""resources"", {{
            movieclips: cfg.movieclips,
            sounds: []
         }});
         register(""music"", cfg.music);
         register(""stage"", {scriptClassName});
         var cam:Object = cfg.camera;
         if (!cam[""backgrounds""])
         {{
            cam[""backgrounds""] = [];
         }}
         register(""camera"", cam);
      }}
   }}
}}
";
        }

        private static string BuildTemplateStageClipClass(string stageClipName) => $@"package
{{
   import flash.display.Bitmap;
   import flash.display.BitmapData;
   import flash.display.BlendMode;
   import flash.display.MovieClip;
   import flash.display.Shape;
   import flash.display.Sprite;
   import flash.events.Event;
   import flash.display.Bitmap;
   import flash.display.BitmapData;
   import flash.geom.Point;
   import flash.geom.Rectangle;
   import flash.utils.getDefinitionByName;

   public dynamic class {stageClipName} extends MovieClip
   {{
      public var background:MovieClip;
      public var terrain:MovieClip;
      public var foreground:MovieClip;
      public var shadowMask:MovieClip;
      public var reflectionMask:MovieClip;
      public var worldLayers:Array = [];
      public var basicWorldLayers:Array = [];
      public var aetherWorldLayers:Array = [];
      public var layoutLedges:Array = [];
      public var basicBackdrop:Shape;
      public var aetherBackdrop:Shape;
      public var onPostCameraSync:Function = null;
      public var hasParallaxLayers:Boolean = false;
      private var m_maskClips:Array = [];
      private var m_hideTicks:int = 0;

      public function {stageClipName}()
      {{
         super();
         StagePackRuntime.pickRandomVisualVariant();
         var cfg:Object = StagePackRuntime.config;
         var hasAlt:Boolean = Boolean(cfg && cfg.aetherLayout);
         var hasGml:Boolean = Boolean(cfg && cfg.roaGml);

         this.background = new MovieClip();
         this.background.name = ""background"";
         this.background.mouseEnabled = false;
         this.background.mouseChildren = false;
         this.addChild(this.background);
         var dbRect:Object = cfg && cfg.deathBounds ? cfg.deathBounds : null;
         var bdX:Number = dbRect ? (Number(dbRect.x) - 400) : -2400;
         var bdY:Number = dbRect ? (Number(dbRect.y) - 400) : -1800;
         var bdW:Number = dbRect ? (Number(dbRect.w) + 800) : 4800;
         var bdH:Number = dbRect ? (Number(dbRect.h) + 800) : 3600;
         if (cfg && cfg.backdropRgb >= 0)
         {{
            basicBackdrop = new Shape();
            basicBackdrop.graphics.beginFill(uint(cfg.backdropRgb), 1);
            basicBackdrop.graphics.drawRect(bdX, bdY, bdW, bdH);
            basicBackdrop.graphics.endFill();
            this.background.addChild(basicBackdrop);
         }}
         if (hasAlt && cfg.aetherLayout.backdropRgb >= 0)
         {{
            aetherBackdrop = new Shape();
            aetherBackdrop.graphics.beginFill(uint(cfg.aetherLayout.backdropRgb), 1);
            aetherBackdrop.graphics.drawRect(bdX, bdY, bdW, bdH);
            aetherBackdrop.graphics.endFill();
            aetherBackdrop.visible = false;
            this.background.addChild(aetherBackdrop);
         }}

         this.terrain = new MovieClip();
         this.terrain.name = ""terrain"";
         this.addChild(this.terrain);

         this.foreground = new MovieClip();
         this.foreground.name = ""foreground"";
         this.foreground.mouseEnabled = false;
         this.foreground.mouseChildren = false;
         this.addChild(this.foreground);

         var i:int = 0;
         var wsList:Array = cfg ? (cfg.worldSprites as Array) : null;
         if (wsList)
         {{
            for (i = 0; i < wsList.length; i++)
            {{
               var ws:Object = wsList[i];
               if (hasGml && ws.managedByGml) continue;
               addWorldSprite(ws.fg ? this.foreground : this.background, ws, basicWorldLayers, true);
            }}
         }}
         if (hasAlt && cfg.aetherLayout.worldSprites)
         {{
            var aWsList:Array = cfg.aetherLayout.worldSprites as Array;
            for (i = 0; i < aWsList.length; i++)
            {{
               var aws:Object = aWsList[i];
               if (hasGml && aws.managedByGml) continue;
               addWorldSprite(aws.fg ? this.foreground : this.background, aws, aetherWorldLayers, false);
            }}
         }}
         worldLayers = basicWorldLayers;

         if (cfg && cfg.camBounds)
         {{
            addBoundBox(""camBoundary"", cfg.camBounds);
            addBoundBox(""smashBallBoundary"", cfg.smashBallBounds ? cfg.smashBallBounds : cfg.camBounds);
            addDefaultItemGen(cfg.camBounds, cfg.solidMask);
         }}
         if (cfg && cfg.deathBounds)
         {{
            addBoundBox(""deathBoundary"", cfg.deathBounds);
         }}

         var sameSolidLayout:Boolean = hasAlt && Boolean(cfg.aetherLayout.sameSolid);
         var sameLedgeLayout:Boolean = hasAlt && Boolean(cfg.aetherLayout.sameLedges);
         var hasMovingGlbPlats:Boolean = Boolean(cfg && cfg.glbModel && ((cfg.glbModel.movingPlats && (cfg.glbModel.movingPlats as Array).length > 0) || cfg.glbModel.studioMode));
         var hasPictoHazards:Boolean = Boolean(cfg && cfg.pictoHazards);
         buildLayoutCollision(cfg, hasAlt ? ""basic"" : null, hasAlt || hasMovingGlbPlats || hasPictoHazards, hasAlt && !sameSolidLayout, true);
         if (hasAlt)
         {{
            buildLayoutCollision(cfg.aetherLayout, ""aether"", true, !sameSolidLayout, !sameLedgeLayout);
         }}

         var dps:Array = cfg ? (cfg.dynPlats as Array) : null;
         if (dps)
         {{
            for (i = 0; i < dps.length; i++)
            {{
               addDynPlatClip(dps[i]);
            }}
         }}

         var sps:Array = cfg ? (cfg.spawns as Array) : null;
         if (sps)
         {{
            for (i = 0; i < sps.length; i++)
            {{
               var sp:Object = sps[i];
               addPoint(String(sp.name), sp.x, sp.y, int(sp.dir));
            }}
         }}

         var rps:Array = cfg ? (cfg.respawns as Array) : null;
         if (rps)
         {{
            for (i = 0; i < rps.length; i++)
            {{
               var rp:Object = rps[i];
               addPoint(String(rp.name), rp.x, rp.y, 1);
            }}
         }}

         var wbs:Array = cfg ? (cfg.warningBounds as Array) : null;
         if (wbs)
         {{
            for (i = 0; i < wbs.length; i++)
            {{
               var wb:Object = wbs[i];
               addWarningBound(String(wb.type), Number(wb.x), Number(wb.y), Number(wb.w), Number(wb.h));
            }}
         }}

         var bcs:Array = cfg ? (cfg.beacons as Array) : null;
         if (bcs)
         {{
            for (i = 0; i < bcs.length; i++)
            {{
               var bc:Object = bcs[i];
               addPoint(""beacon"", Number(bc.x), Number(bc.y), 1);
            }}
         }}

         buildShadowMaskAndLight(cfg);

         this.addEventListener(Event.ENTER_FRAME, onSafetyHide);
         this.addEventListener(Event.EXIT_FRAME, onStageExitFrame);
         this.addEventListener(Event.REMOVED_FROM_STAGE, onStageRemoved);
      }}

      private function onStageExitFrame(e:Event) : void
      {{
         if (onPostCameraSync != null)
         {{
            try {{ onPostCameraSync(); }} catch (err:*) {{}}
         }}
      }}

      public function disposeStageListeners() : void
      {{
         onPostCameraSync = null;
         this.removeEventListener(Event.ENTER_FRAME, onSafetyHide);
         this.removeEventListener(Event.EXIT_FRAME, onStageExitFrame);
         this.removeEventListener(Event.REMOVED_FROM_STAGE, onStageRemoved);
      }}

      private function onStageRemoved(e:Event) : void
      {{
         StagePackRuntime.disposeAll();
         disposeStageListeners();
      }}

      private function buildLayoutCollision(layoutObj:Object, tag:String, useMovingPlat:Boolean, moveSolid:Boolean = true, includeLedges:Boolean = true) : void
      {{
         var i:int = 0;
         var solidContainer:MovieClip = null;
         if (layoutObj && layoutObj.solidMask && (tag != ""aether"" || moveSolid))
         {{
            var sm:Object = layoutObj.solidMask;
            solidContainer = addMaskClip(""terrain"", int(sm.img), sm.x, sm.y, sm.sx, sm.sy, (tag == ""basic"" && !moveSolid) ? null : tag, useMovingPlat && moveSolid);
         }}
         else if (tag != ""aether"")
         {{
            // Platform-only stages (e.g. RoA Stage Creator layouts) still need one terrain object for the engine,
            // but it must never become an invisible floor in the middle of the stage.
            var hasDynPlats:Boolean = Boolean(StagePackRuntime.config && StagePackRuntime.config.dynPlats && (StagePackRuntime.config.dynPlats as Array).length > 0);
            var hasPlats:Boolean = (layoutObj && layoutObj.platMasks && layoutObj.platMasks.length > 0) || hasDynPlats;
            var isLockedRoa:Boolean = Boolean(StagePackRuntime.config && StagePackRuntime.config.camera && StagePackRuntime.config.camera.lockZoom);
            var fbOff:Number = 0;
            if (hasPlats && isLockedRoa)
            {{
               var dbc:Object = StagePackRuntime.config ? StagePackRuntime.config.deathBounds : null;
               fbOff = dbc ? (Number(dbc.y) + Number(dbc.h) + 40 - 60) : 2000;
            }}
            addFallbackFloor(fbOff);
         }}

         var pms:Array = layoutObj ? (layoutObj.platMasks as Array) : null;
         if (pms)
         {{
            for (i = 0; i < pms.length; i++)
            {{
               var pm:Object = pms[i];
               var pmc:MovieClip = addMaskClip(""platform"", int(pm.img), pm.x, pm.y, pm.sx, pm.sy, tag, useMovingPlat);
               if (pmc) pmc.glbPlatIdx = i;
            }}
         }}

         var lgs:Array = includeLedges && layoutObj ? (layoutObj.ledges as Array) : null;
         if (lgs)
         {{
            for (i = 0; i < lgs.length; i++)
            {{
               var lg:Object = lgs[i];
               addLedge(this.terrain, String(lg.type), lg.x, lg.y, includeLedges && tag && !(tag == ""basic"" && cfgSameLedges()) ? tag : null);
            }}
         }}
      }}

      private function buildShadowMaskAndLight(cfg:Object) : void
      {{
         if (!cfg) return;
         var sm:Object = cfg.solidMask;
         var pms:Array = cfg.platMasks as Array;
         if (!sm && (!pms || pms.length == 0)) return;

         var maskMc:MovieClip = new MovieClip();
         maskMc.name = ""shadowMask"";
         maskMc.mouseEnabled = false;
         maskMc.mouseChildren = false;
         maskMc.graphics.beginFill(0xFFFFFF, 1);

         var lightX:Number = 0;
         var lightY:Number = -340;
         if (sm)
         {{
            var smBmp:BitmapData = StagePackRuntime.getBitmapData(int(sm.img));
            var smW:Number = (smBmp ? smBmp.width : 64) * Number(sm.sx);
            var smX:Number = Number(sm.x);
            var smY:Number = Number(sm.y);
            maskMc.graphics.drawRect(smX, smY - 14, smW, 28);
            lightX = smX + smW * 0.5;
            lightY = smY - 380;
         }}
         if (pms)
         {{
            for (var pi:int = 0; pi < pms.length; pi++)
            {{
               var pm:Object = pms[pi];
               var pmBmp:BitmapData = StagePackRuntime.getBitmapData(int(pm.img));
               var pmW:Number = (pmBmp ? pmBmp.width : 64) * Number(pm.sx);
               maskMc.graphics.drawRect(Number(pm.x), Number(pm.y) - 10, pmW, 22);
            }}
         }}
         maskMc.graphics.endFill();
         this.addChild(maskMc);
         this.shadowMask = maskMc;

         if (Boolean(cfg.enableReflection))
         {{
            var reflMc:MovieClip = new MovieClip();
            reflMc.name = ""reflectionMask"";
            reflMc.mouseEnabled = false;
            reflMc.mouseChildren = false;
            reflMc.graphics.beginFill(0xFFFFFF, 1);
            var is3dReflMask:Boolean = Boolean(cfg.glbModel);
            if (sm)
            {{
               var rSmBmp:BitmapData = StagePackRuntime.getBitmapData(int(sm.img));
               var rSmW:Number = (rSmBmp ? rSmBmp.width : 64) * Number(sm.sx);
               var rSmH:Number = (rSmBmp ? rSmBmp.height : 64) * Number(sm.sy);
               if (is3dReflMask)
               {{
                  // 3D top walking deck ONLY (never bleed onto vertical front/side walls!)
                  reflMc.graphics.drawRect(Number(sm.x) + 4, Number(sm.y), Math.max(8, rSmW - 8), 16);
               }}
               else
               {{
                  reflMc.graphics.drawRect(Number(sm.x), Number(sm.y), rSmW, Math.max(18, Math.min(rSmH, 54)));
               }}
            }}
            if (pms)
            {{
               for (var rpi:int = 0; rpi < pms.length; rpi++)
               {{
                  var rpm:Object = pms[rpi];
                  var rPmBmp:BitmapData = StagePackRuntime.getBitmapData(int(rpm.img));
                  var rPmW:Number = (rPmBmp ? rPmBmp.width : 64) * Number(rpm.sx);
                  if (is3dReflMask)
                  {{
                     reflMc.graphics.drawRect(Number(rpm.x) + 3, Number(rpm.y), Math.max(6, rPmW - 6), 7);
                  }}
                  else
                  {{
                     reflMc.graphics.drawRect(Number(rpm.x), Number(rpm.y), rPmW, 14);
                  }}
               }}
            }}
            reflMc.graphics.endFill();
            this.addChild(reflMc);
            this.reflectionMask = reflMc;
         }}

         var ls:MovieClip = new MovieClip();
         ls.name = ""light_source"";
         ls.type = ""light_source"";
         ls.x = lightX;
         ls.y = lightY;
         ls.visible = false;
         this.terrain.addChild(ls);
      }}

      public function rebuildFloorMasks(rects:Array) : void
      {{
         if (!rects) return;
         if (this.shadowMask)
         {{
            this.shadowMask.graphics.clear();
            this.shadowMask.graphics.beginFill(0xFFFFFF, 1);
            for (var si:int = 0; si < rects.length; si++)
            {{
               var sr:Object = rects[si];
               this.shadowMask.graphics.drawRect(Number(sr.x), Number(sr.y) - 12, Number(sr.w), 24);
            }}
            this.shadowMask.graphics.endFill();
         }}
         if (this.reflectionMask)
         {{
            this.reflectionMask.graphics.clear();
            this.reflectionMask.graphics.beginFill(0xFFFFFF, 1);
            for (var ri:int = 0; ri < rects.length; ri++)
            {{
               var rr:Object = rects[ri];
               var isPlatR:Boolean = Boolean(rr.isPlat) || (Number(rr.h || 44) <= 30);
               var insetX:Number = isPlatR ? 3 : 4;
               var topH:Number = isPlatR ? 7 : 15;
               // Strictly inside the top walking deck of each 3D block (never down vertical front/side walls!)
               this.reflectionMask.graphics.drawRect(Number(rr.x) + insetX, Number(rr.y), Math.max(6, Number(rr.w) - insetX * 2), topH);
            }}
            this.reflectionMask.graphics.endFill();
         }}
      }}

      private function cfgSameLedges() : Boolean
      {{
         return Boolean(StagePackRuntime.config && StagePackRuntime.config.aetherLayout && StagePackRuntime.config.aetherLayout.sameLedges);
      }}

      private function addDynPlatClip(dp:Object) : void
      {{
         var container:MovieClip = new MovieClip();
         container.type = dp.solid ? ""terrain"" : ""platform"";
         container.classAPI = SSF2Platform;
         container.dynPlatKey = String(dp.key);
         var ground:MovieClip = new MovieClip();
         var usedBitmapMask:Boolean = false;
         if (dp.solid && dp.spr)
         {{
            var cfgMask:Object = StagePackRuntime.config;
            var sprMap:Object = cfgMask ? (cfgMask.roaSprites as Object) : null;
            var sprMeta:Object = sprMap ? (sprMap[String(dp.spr).toLowerCase()] as Object) : null;
            if (sprMeta)
            {{
               var maskBmd:BitmapData = StagePackRuntime.getSpriteFrame(sprMeta, 0);
               if (maskBmd)
               {{
                  var maskBmp:Bitmap = new Bitmap(maskBmd, StagePackRuntime.snapMode(), false);
                  maskBmp.x = -Number(dp.ox || 0);
                  maskBmp.y = -Number(dp.oy || 0);
                  maskBmp.width = Number(dp.w || maskBmd.width);
                  maskBmp.height = Number(dp.h || maskBmd.height);
                  ground.addChild(maskBmp);
                  usedBitmapMask = true;
               }}
            }}
         }}
         if (!usedBitmapMask)
         {{
            ground.graphics.beginFill(0xFFFFFF, 1);
            ground.graphics.drawRect(-Number(dp.ox || 0), -Number(dp.oy || 0), Number(dp.w || 32), Number(dp.h || 16));
            ground.graphics.endFill();
         }}
         container.ground = ground;
         container.addChild(ground);
         if (dp.solid && !usedBitmapMask)
         {{
            container.ledgeL = addLedge(this.terrain, ""l_ledge"", 0, 30000);
            container.ledgeR = addLedge(this.terrain, ""r_ledge"", 0, 30000);
            container.ledgeOffLX = -Number(dp.ox || 0);
            container.ledgeOffRX = -Number(dp.ox || 0) + Number(dp.w || 32);
            container.ledgeOffY = -Number(dp.oy || 0) + 4;
         }}
         container.y = 30000;
         this.terrain.addChild(container);
         m_maskClips.push(ground);
      }}

      public function activateLayout(useAether:Boolean) : void
      {{
         var i:int = 0;
         var activeTag:String = useAether ? ""aether"" : ""basic"";
         for (i = 0; i < layoutLedges.length; i++)
         {{
            var lgBox:MovieClip = layoutLedges[i] as MovieClip;
            if (!lgBox || !lgBox.layoutTag) continue;
            lgBox.y = (lgBox.layoutTag == activeTag) ? Number(lgBox.origY) : 30000;
         }}
         if (aetherWorldLayers && aetherWorldLayers.length > 0)
         {{
            for (i = 0; i < basicWorldLayers.length; i++)
            {{
               basicWorldLayers[i].holder.visible = !useAether;
            }}
            for (i = 0; i < aetherWorldLayers.length; i++)
            {{
               aetherWorldLayers[i].holder.visible = useAether;
            }}
            worldLayers = useAether ? aetherWorldLayers : basicWorldLayers;
            if (basicBackdrop) basicBackdrop.visible = !useAether;
            if (aetherBackdrop) aetherBackdrop.visible = useAether;
         }}
      }}

      private function addBoundBox(name:String, r:Object) : void
      {{
         var mc:MovieClip = new MovieClip();
         mc.name = name;
         mc.x = r.x;
         mc.y = r.y;
         mc.graphics.beginFill(0, 0);
         mc.graphics.drawRect(0, 0, r.w, r.h);
         mc.graphics.endFill();
         this.terrain.addChild(mc);
         this.terrain[name] = mc;
      }}

      private function onSafetyHide(e:Event) : void
      {{
         try
         {{
            m_hideTicks++;
            if (m_hideTicks >= 2)
            {{
               hideCollisionMasks();
               this.removeEventListener(Event.ENTER_FRAME, onSafetyHide);
            }}
         }}
         catch (err:*) {{}}
      }}

      public function hideCollisionMasks() : void
      {{
         var i:int = 0;
         for (i = 0; i < m_maskClips.length; i++)
         {{
            m_maskClips[i].visible = false;
         }}
      }}

      private function addMaskClip(typeName:String, imgIdx:int, px:Number, py:Number, sx:Number, sy:Number, layoutTag:String = null, useMovingPlat:Boolean = false) : MovieClip
      {{
         var container:MovieClip = new MovieClip();
         container.type = typeName;
         if (useMovingPlat)
         {{
            container.classAPI = SSF2Platform;
         }}
         if (layoutTag)
         {{
            container.layoutTag = layoutTag;
         }}
         var ground:MovieClip = new MovieClip();
         var bmd:BitmapData = StagePackRuntime.getBitmapData(imgIdx);
         if (bmd)
         {{
            var bmp:Bitmap = new Bitmap(bmd, StagePackRuntime.snapMode(), StagePackRuntime.isSmooth());
            ground.addChild(bmp);
         }}
         ground.x = px;
         ground.y = py;
         ground.scaleX = sx;
         ground.scaleY = sy;
         container.ground = ground;
         container.addChild(ground);
         this.terrain.addChild(container);
         m_maskClips.push(ground);
         return container;
      }}

      private function addDefaultItemGen(cb:Object, sm:Object) : void
      {{
         if (!cb) return;
         var cx:Number = Number(cb.x);
         var cy:Number = Number(cb.y);
         var cw:Number = Number(cb.w);
         var ch:Number = Number(cb.h);
         var igX:Number = cx + cw * 0.22;
         var igW:Number = Math.max(80, cw * 0.56);
         var igY:Number = cy + ch * 0.22;
         if (sm && Number(sm.w) > 40)
         {{
            var sw:Number = Number(sm.w) * Number(sm.sx || 1);
            var sx:Number = Number(sm.x);
            if (sw > 40)
            {{
               var pad:Number = Math.min(24, sw * 0.1);
               igX = sx + pad;
               igW = Math.max(40, sw - pad * 2);
            }}
         }}
         var ig:MovieClip = new MovieClip();
         ig.type = ""itemGen"";
         ig.x = igX;
         ig.y = igY;
         ig.graphics.beginFill(0x00FF00, 1);
         ig.graphics.drawRect(0, 0, igW, 8);
         ig.graphics.endFill();
         ig.visible = false;
         this.terrain.addChild(ig);
      }}

      private function addFallbackFloor(yOff:Number = 0) : void
      {{
         var container:MovieClip = new MovieClip();
         container.type = ""terrain"";
         var ground:MovieClip = new MovieClip();
         ground.graphics.beginFill(0xFFFFFF, 1);
         ground.graphics.drawRect(-180, 60 + yOff, 360, 24);
         ground.graphics.endFill();
         container.ground = ground;
         container.addChild(ground);
         this.terrain.addChild(container);
         m_maskClips.push(ground);
      }}

      private function addLedge(host:MovieClip, typeName:String, px:Number, py:Number, layoutTag:String = null) : MovieClip
      {{
         var box:MovieClip = new MovieClip();
         box.type = typeName;
         box.x = px;
         box.y = py + 4;
         if (layoutTag)
         {{
            box.layoutTag = layoutTag;
            box.origY = py + 4;
            layoutLedges.push(box);
         }}
         box.graphics.beginFill(0xFFFFFF, 1);
         box.graphics.drawRect(-14, -10, 28, 28);
         box.graphics.endFill();
         host.addChild(box);
         m_maskClips.push(box);
         return box;
      }}

      private function addPoint(typeName:String, px:Number, py:Number, dir:int) : void
      {{
         var pt:MovieClip = new MovieClip();
         pt.type = typeName;
         pt.name = typeName;
         pt.x = px;
         pt.y = py;
         pt.scaleX = dir;
         this.terrain.addChild(pt);
      }}

      private function addWarningBound(typeName:String, bx:Number, by:Number, bw:Number, bh:Number) : void
      {{
         var box:MovieClip = new MovieClip();
         box.type = typeName;
         box.x = bx;
         box.y = by;
         box.graphics.beginFill(0xFF8800, 1);
         box.graphics.drawRect(0, 0, Math.max(16, bw), Math.max(16, bh));
         box.graphics.endFill();
         this.terrain.addChild(box);
         m_maskClips.push(box);
      }}

      private function addWorldSprite(host:MovieClip, ws:Object, targetList:Array, startVisible:Boolean) : void
      {{
         var strips:Array = [];
         var stripIndices:Array = ws.strips || [];
         var i:int = 0;
         for (i = 0; i < stripIndices.length; i++)
         {{
            var bmd:BitmapData = StagePackRuntime.getBitmapData(int(stripIndices[i]));
            if (bmd)
            {{
               strips.push(bmd);
            }}
         }}
         if (strips.length == 0)
         {{
            return;
         }}
         var holder:MovieClip = new MovieClip();
         holder.roaDepth = Number(ws.roaDepth || 0);
         holder.x = ws.x;
         holder.y = ws.y;
         holder.scaleX = ws.sx;
         holder.scaleY = ws.sy;
         holder.alpha = ws.alpha;
         var blendStr:String = String(ws.blend || ""normal"");
         if (blendStr == ""add"")
         {{
            holder.blendMode = BlendMode.ADD;
         }}
         else if (blendStr == ""sub"")
         {{
            holder.blendMode = BlendMode.SUBTRACT;
         }}
         holder.visible = startVisible;
         holder.mouseEnabled = false;
         holder.mouseChildren = false;
         var totalFrames:int = ws.total || 1;
         var fw:int = ws.fw || 1;
         var fh:int = ws.fh || 1;
         var perChunk:int = ws.perChunk || 1;
         var tileX:Boolean = Boolean(ws.tileX);
         var tileY:Boolean = Boolean(ws.tileY);
         var entry:Object = {{
            holder: holder,
            bmp: null,
            tileShape: null,
            strips: strips,
            frames: null,
            frame: 0,
            tick: 0,
            total: totalFrames,
            fw: fw,
            fh: fh,
            perChunk: perChunk,
            ticks: ws.ticks || 4,
            baseX: ws.x,
            baseY: ws.y,
            origBaseX: ws.x,
            origBaseY: ws.y,
            origRoaX: Number(ws.roaOffX || 0),
            origRoaY: Number(ws.roaOffY || 0),
            roaX: Number(ws.roaOffX || 0),
            roaY: Number(ws.roaOffY || 0),
            sx: ws.sx,
            sy: ws.sy,
            parX: ws.parX || 0,
            parY: ws.parY || 0,
            autoX: ws.autoX || 0,
            autoY: ws.autoY || 0,
            sinAx: Number(ws.sinAx || 0),
            sinPx: Number(ws.sinPx || 0),
            sinPhx: Number(ws.sinPhx || 0),
            sinAy: Number(ws.sinAy || 0),
            sinPy: Number(ws.sinPy || 0),
            sinPhy: Number(ws.sinPhy || 0),
            sinTick: 0,
            scrollX: 0,
            scrollY: 0,
            tileX: tileX,
            tileY: tileY,
            layerIdx: int(ws.layerIdx || 0),
            roaDepth: Number(ws.roaDepth || 0),
            fg: Boolean(ws.fg)
         }};
         if (!tileX && !tileY)
         {{
            var initBmd:BitmapData = strips[0] as BitmapData;
            if (totalFrames > 1)
            {{
               entry.frames = new Array(totalFrames);
               initBmd = getWorldFrame(entry, 0);
            }}
            else
            {{
               holder.cacheAsBitmap = true;
            }}
            var bmp:Bitmap = new Bitmap(initBmd, StagePackRuntime.snapMode(), StagePackRuntime.isSmooth());
            holder.addChild(bmp);
            entry.bmp = bmp;
         }}
         else
         {{
            var frames:Array = [];
            var bmd0:BitmapData = strips[0] as BitmapData;
            if (totalFrames <= 1 && bmd0 && bmd0.width == fw && bmd0.height == fh)
            {{
               frames.push(bmd0);
            }}
            else
            {{
               var f:int = 0;
               for (f = 0; f < totalFrames; f++)
               {{
                  var cIdx:int = int(f / perChunk);
                  var lIdx:int = f % perChunk;
                  if (cIdx < strips.length)
                  {{
                     var fb:BitmapData = new BitmapData(fw, fh, true, 0);
                     fb.copyPixels(strips[cIdx] as BitmapData, new Rectangle(lIdx * fw, 0, fw, fh), new Point(0, 0));
                     frames.push(fb);
                  }}
               }}
            }}
            var ts:Shape = new Shape();
            holder.addChild(ts);
            entry.tileShape = ts;
            entry.frames = frames;
            redrawTiledLayer(entry);
         }}
         if (Number(ws.parX || 0) != 0 || Number(ws.parY || 0) != 0)
         {{
            hasParallaxLayers = true;
         }}
         targetList.push(entry);
         host.addChild(holder);
      }}

      public function getWorldFrame(s:Object, frameIdx:int) : BitmapData
      {{
         if (!s || !s.frames) return null;
         var total:int = Math.max(1, int(s.total || 1));
         var f:int = ((frameIdx % total) + total) % total;
         var cached:BitmapData = s.frames[f] as BitmapData;
         if (cached) return cached;
         var ci:int = int(f / Math.max(1, int(s.perChunk || 1)));
         var li:int = f % Math.max(1, int(s.perChunk || 1));
         if (!s.strips || ci >= s.strips.length) return null;
         var sheet:BitmapData = s.strips[ci] as BitmapData;
         if (!sheet) return null;
         var fw:int = Math.max(1, int(s.fw || 1));
         var fh:int = Math.max(1, int(s.fh || 1));
         var fb:BitmapData = new BitmapData(fw, fh, true, 0);
         fb.copyPixels(sheet, new Rectangle(li * fw, 0, fw, fh), new Point(0, 0));
         s.frames[f] = fb;
         return fb;
      }}

      public function redrawTiledLayer(entry:Object) : void
      {{
         if (!entry || !entry.tileShape || !entry.frames || entry.frames.length == 0)
         {{
            return;
         }}
         var idx:int = entry.frame % entry.frames.length;
         if (!entry.tileShapes)
         {{
            var padX:Number = entry.tileX ? (Math.ceil(640.0 / Math.max(1, entry.fw)) * entry.fw) : 0;
            var padY:Number = entry.tileY ? (Math.ceil(420.0 / Math.max(1, entry.fh)) * entry.fh) : 0;
            var rx:Number = entry.tileX ? -padX : 0;
            var ry:Number = entry.tileY ? -padY : 0;
            var rw:Number = entry.tileX ? (padX * 2 + entry.fw) : entry.fw;
            var rh:Number = entry.tileY ? (padY * 2 + entry.fh) : entry.fh;
            var shapes:Array = [];
            var k:int = 0;
            for (k = 0; k < entry.frames.length; k++)
            {{
               var bmd:BitmapData = entry.frames[k] as BitmapData;
               var sh:Shape = (k == 0) ? (entry.tileShape as Shape) : new Shape();
               if (k > 0 && entry.tileShape.parent) entry.tileShape.parent.addChild(sh);
               if (bmd)
               {{
                  var fillBmd:BitmapData = bmd;
                  var drawRy:Number = ry;
                  var drawRh:Number = rh;
                  var drawRx:Number = rx;
                  var drawRw:Number = rw;
                  if (entry.tileX && !entry.tileY)
                  {{
                     // 1px transparent rows above/below so repeat=true never wraps the bottom row into the top edge (faint horizontal lines)
                     var padYb:BitmapData = new BitmapData(bmd.width, bmd.height + 2, true, 0);
                     padYb.copyPixels(bmd, bmd.rect, new Point(0, 1));
                     fillBmd = padYb;
                     drawRh = rh + 2;
                     sh.y = -1;
                  }}
                  else if (entry.tileY && !entry.tileX)
                  {{
                     var padXb:BitmapData = new BitmapData(bmd.width + 2, bmd.height, true, 0);
                     padXb.copyPixels(bmd, bmd.rect, new Point(1, 0));
                     fillBmd = padXb;
                     drawRw = rw + 2;
                     sh.x = -1;
                  }}
                  var g:* = sh.graphics;
                  g.clear();
                  g.beginBitmapFill(fillBmd, null, true, false);
                  g.drawRect(drawRx, drawRy, drawRw, drawRh);
                  g.endFill();
               }}
               sh.visible = (k == idx);
               shapes.push(sh);
            }}
            entry.tileShapes = shapes;
            return;
         }}
         for (var si:int = 0; si < entry.tileShapes.length; si++)
         {{
            entry.tileShapes[si].visible = (si == idx);
         }}
      }}
   }}
}}
";

        private static string BuildTemplateStageScriptClass(string scriptClassName) => $@"package
{{
   import flash.display.Bitmap;
   import flash.display.BitmapData;
   import flash.geom.Point;
   import flash.geom.Rectangle;
   import flash.utils.getDefinitionByName;

   public class {scriptClassName} extends SSF2Stage
   {{
      private var m_gml:RoaGmlVm = null;
      private var m_lastSyncCamX:Number = NaN;
      private var m_lastSyncCamY:Number = NaN;
      private var m_mugenCamInit:Boolean = false;
      private var m_mugenCamX:Number = 0;
      private var m_mugenCamY:Number = 0;
      private var m_mugenCamW:Number = 640;
      private var m_mugenCamH:Number = 360;
      private var m_lowQuality:Boolean = false;
      private var m_qualityTick:int = 0;
      private var m_useAether:Boolean = false;
      private var m_glbCtx:* = null;
      private var m_s3dCls:Class = null;
      private var m_glbHandle:int = -1;
      private var m_glbBmd:BitmapData = null;
      private var m_glbBmp:Bitmap = null;
      private var m_vidNc:* = null;
      private var m_vidNs:* = null;
      private var m_vidObj:* = null;
      private var m_vidFreezeBmd:BitmapData = null;
      private var m_vidFreezeBmp:Bitmap = null;
      private var m_vidDuration:Number = 0;
      private var m_vidLoopGuard:int = 0;
      private var m_vidSnapshotTick:int = 0;
      private var m_vidFrozenLowQ:Boolean = false;
      private var m_vidSeeking:Boolean = false;
      private var m_vidLowGpu:Boolean = false;
      private var m_glbAnimTick:int = 0;
      private var m_studioInited:Boolean = false;
      private var m_studioLayout:int = 0;
      private var m_studioStageCol:int = 0;
      private var m_studioBgCol:int = 0;
      private var m_studioHueMode:int = 0;
      private var m_studioFxMode:int = 0;
      private var m_lastStudioFxMode:int = -1;
      private var m_sbReplaceSprites:Array = [];
      private var m_studioHueDeg:Number = 0;
      private var m_studioHidden:Boolean = false;
      private var m_studioSelRow:int = 0;
      private var m_studioPrevDx:int = 0;
      private var m_studioPrevDy:int = 0;
      private var m_studioPrevOk:Boolean = false;
      private var m_studioPrevToggle:Boolean = false;
      private var m_studioPanel:* = null;
      private var m_studioRowLabels:Array = [];
      private var m_studioRowBgs:Array = [];
      private var m_drawOpen:Boolean = false;
      private var m_drawOverlay:* = null;
      private var m_drawCanvas:* = null;
      private var m_drawTool:int = 0;
      private var m_drawToolBtns:Array = [];
      private var m_drawSolids:Array = [];
      private var m_drawPlats:Array = [];
      private var m_drawLedges:Array = [];
      private var m_drawSpawns:Array = [];
      private var m_drawDrag:Boolean = false;
      private var m_drawX0:Number = 0;
      private var m_drawY0:Number = 0;
      private var m_drawX1:Number = 0;
      private var m_drawY1:Number = 0;
      private var m_studioPlatBaseX:Array = null;
      private var m_studioPlatBaseY:Array = null;
      private var m_sbMovers:Array = [];

      public function {scriptClassName}(api:*) : void
      {{
         super(api);
      }}

      private function safeGetCamera() : *
      {{
         try {{ return SSF2API.getCamera(); }}
         catch (e:*) {{ return null; }}
      }}

      private function safeIsHazardsOn() : Boolean
      {{
         try {{ return SSF2API.isHazardsOn(); }}
         catch (e:*) {{ return false; }}
      }}

      private function safeGetPlatforms() : Array
      {{
         try {{ return SSF2API.getPlatforms() || []; }}
         catch (e:*) {{ return []; }}
      }}

      private function safeGetCharacters() : Array
      {{
         try {{ return SSF2API.getCharacters() || []; }}
         catch (e:*) {{ return []; }}
      }}

      private function refreshQualitySetting() : void
      {{
         try
         {{
            var qs:Object = SSF2API.getQualitySettings();
            if (qs && (qs.stage_effects == ""disabled"" || qs.stage_effects === false))
            {{
               m_lowQuality = true;
               return;
            }}
         }}
         catch (e:*) {{}}
         m_lowQuality = false;
      }}

      override public function dispose() : void
      {{
         __dispose();
         try {{ super.dispose(); }} catch (e:*) {{}}
      }}

      override public function __dispose() : void
      {{
         m_disposed = true;
         m_gml = null;
         try
         {{
            if (m_glbRoot)
            {{
               m_glbRoot.onPostCameraSync = null;
               if (m_glbRoot.disposeStageListeners is Function) m_glbRoot.disposeStageListeners();
            }}
         }}
         catch (eR0:*) {{}}
         disposeGlb3D();
         try
         {{
            var mid:* = this.getMidground();
            var root:* = mid && mid.parent ? mid.parent : mid;
            if (root && root.disposeStageListeners is Function)
            {{
               root.disposeStageListeners();
            }}
         }}
         catch (e:*) {{}}
         try {{ super.__dispose(); }} catch (e:*) {{}}
      }}

      override public function initialize() : void
      {{
         var mid:* = this.getMidground();
         var root:* = mid && mid.parent ? mid.parent : mid;
         if (root && root.hideCollisionMasks is Function)
         {{
            root.hideCollisionMasks();
         }}
         refreshQualitySetting();
         var cfg:Object = StagePackRuntime.config;
         var useAether:Boolean = Boolean(cfg && cfg.forceAether) || safeIsHazardsOn();
         m_useAether = useAether;
         if (root && root.activateLayout is Function && cfg && cfg.aetherLayout)
         {{
            root.activateLayout(useAether);
            var plats:Array = safeGetPlatforms();
            var inactiveTag:String = useAether ? ""basic"" : ""aether"";
            var i:int = 0;
            for (i = 0; i < plats.length; i++)
            {{
               var pl:* = plats[i];
               var pmc:* = pl ? pl.getMC() : null;
               if (pmc && pmc.layoutTag == inactiveTag)
               {{
                  pl.setY(30000);
               }}
            }}
            if (useAether && cfg.aetherLayout.spawns && cfg.aetherLayout.spawns.length > 0)
            {{
               var chars:Array = safeGetCharacters();
               var asp:Array = cfg.aetherLayout.spawns as Array;
               for (i = 0; i < chars.length; i++)
               {{
                  var ch:* = chars[i];
                  var sp:Object = asp[i % asp.length];
                  if (ch && sp)
                  {{
                     ch.setX(sp.x);
                     ch.setY(sp.y);
                     ch.setStartPosition(new Point(sp.x, sp.y));
                  }}
               }}
               var arp:Array = cfg.aetherLayout.respawns as Array;
               if (arp && arp.length > 0)
               {{
                  for (i = 0; i < chars.length; i++)
                  {{
                     var ch2:* = chars[i];
                     var rp:Object = arp[i % arp.length];
                     if (ch2 && rp)
                     {{
                        ch2.setSpawnPosition(new Point(rp.x, rp.y));
                     }}
                  }}
               }}
            }}
         }}
         if (cfg && cfg.roaGml && root && safeGetCamera() != null)
         {{
            m_gml = new RoaGmlVm(root, cfg, useAether);
            m_gml.init();
         }}
         if (root && m_lowQuality && root.worldLayers)
         {{
            var qi:int = 0;
            for (qi = 0; qi < root.worldLayers.length; qi++)
            {{
               var qws:Object = root.worldLayers[qi];
               if (qws && qws.fg && Number(qws.holder ? qws.holder.alpha : 1) < 0.99 && qws.holder)
               {{
                  qws.holder.visible = false;
               }}
            }}
         }}
         if (root)
         {{
            root.onPostCameraSync = this.postCameraSync;
         }}
         initGlb3D(root);
         updateMugenCamera(true);
         syncWorldLayers(false);
         renderGlb3D();
         enforceLockedCameraZoom();
      }}

      private var m_glbInited:Boolean = false;
      private var m_disposed:Boolean = false;
      private var m_glbRoot:* = null;
      private var m_sbTargetMode:Boolean = false;
      private var m_sbTargetVanilla:Boolean = false;
      private var m_sbTargetVanillaHud:Boolean = false;
      private var m_sbTargetStageId:String = """";
      private var m_sbTargets:Array = [];
      private var m_sbTargetBursts:Array = [];
      private var m_sbTargetLayer:* = null;
      private var m_sbTargetHud:* = null;
      private var m_sbTargetTf:* = null;
      private var m_sbTargetBanner:* = null;
      private var m_sbTargetTotal:int = 0;
      private var m_sbTargetBroken:int = 0;
      private var m_sbTargetFrames:int = 0;
      private var m_sbTargetDone:Boolean = false;
      private var m_sbTargetDoneTicks:int = 0;
      private var m_lastGlbCamX:Number = NaN;
      private var m_lastGlbCamY:Number = NaN;
      private var m_lastGlbCamW:Number = NaN;
      private var m_lastGlbCamH:Number = NaN;
      private var m_orbitYaw:Number = 0;
      private var m_orbitPitch:Number = 0;
      private var m_orbitDirty:Boolean = false;
      private var m_glbFlushFrames:int = 0;
      private var m_midOrbitActive:Boolean = false;
      private var m_glbAnimTime:Number = 0;
      private var m_glbAnimDirty:Boolean = false;
      private var m_glbPlatBaseYs:Array = null;
      private var m_pictoTick:int = 0;
      private var m_pictoActiveIdx:int = -1;
      private var m_pictoDeck:Array = null;
      private var m_pictoCooldowns:Array = null;
      private var m_pictoInitDone:Boolean = false;

      private function log3d(msg:String) : void
      {{
         try
         {{
            if (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dLog"") && m_glbRoot[""__mesh3dLog""] is Function)
            {{
               m_glbRoot[""__mesh3dLog""](""[Mesh3D/stage] "" + msg);
            }}
            else if (m_glbRoot && m_glbRoot.hasOwnProperty(""__stage3dLog"") && m_glbRoot[""__stage3dLog""] is Function)
            {{
               m_glbRoot[""__stage3dLog""](""[Mesh3D/stage] "" + msg);
            }}
         }}
         catch (e:*) {{}}
      }}

      private function initGlb3D(root:*) : void
      {{
         var cfg:Object = StagePackRuntime.config;
         if (!cfg || !root || !root.background) return;
         if (!cfg.glbModel && !cfg.bgVideo) return;
         m_glbRoot = root;
         var readyCb:Function = function(cls:*):void
         {{
            attachStage3D(cls, root);
         }};
         root.onMesh3DReady = readyCb;
         root.onStage3DReady = readyCb;
         if (root.hasOwnProperty(""__mesh3d"") && root[""__mesh3d""])
         {{
            attachStage3D(root[""__mesh3d""], root);
         }}
         else if (root.hasOwnProperty(""__stage3d"") && root[""__stage3d""])
         {{
            attachStage3D(root[""__stage3d""], root);
         }}
      }}

      private function attachStage3D(s3dCls:*, root:*) : void
      {{
         if (m_glbInited || !s3dCls || !root || !root.background) return;
         m_glbInited = true;
         try {{ root[""__mesh3dDispose""] = disposeGlb3D; }} catch (eDp:*) {{}}
         var cfg:Object = StagePackRuntime.config;
         if (!cfg) return;
         m_s3dCls = s3dCls as Class;
         log3d(""attachMesh3D cls="" + s3dCls);

         // 1. Native full-framerate looping background video (NetStream + Video)
         if (cfg.bgVideo && cfg.bgVideo.relPath)
         {{
            try
            {{
               var vidUrl:String = String(s3dCls.resolveFileUrl(String(cfg.bgVideo.relPath)) || """");
               log3d(""bgVideo rel="" + cfg.bgVideo.relPath + "" url="" + vidUrl);
               if (vidUrl)
               {{
                  var ncCls:Class = flash.utils.getDefinitionByName(""flash.net.NetConnection"") as Class;
                  var nsCls:Class = flash.utils.getDefinitionByName(""flash.net.NetStream"") as Class;
                  var vidCls:Class = flash.utils.getDefinitionByName(""flash.media.Video"") as Class;
                  var nseCls:Class = flash.utils.getDefinitionByName(""flash.events.NetStatusEvent"") as Class;
                  m_vidNc = new ncCls();
                  m_vidNc.connect(null);
                  m_vidNs = new nsCls(m_vidNc);
                  m_vidDuration = 0;
                  m_vidLoopGuard = 0;
                  m_vidSnapshotTick = 0;
                  m_vidSeeking = false;
                  m_vidLowGpu = false;
                  try
                  {{
                     var dcCls:* = flash.utils.getDefinitionByName(""com.masterwex.ane.dxgicomp.DxgiCompositor"");
                     if (dcCls && dcCls.isLowPowerGpu()) m_vidLowGpu = true;
                  }}
                  catch (eLg:*) {{}}
                  m_vidNs.client = {{ onMetaData: function(info:Object):void {{
                     if (info && info.duration && Number(info.duration) > 0) m_vidDuration = Number(info.duration);
                  }} }};
                  m_vidNs.addEventListener(nseCls.NET_STATUS, onBgVideoNetStatus);
                  m_vidFreezeBmd = new BitmapData(640, 360, false, 0x050814);
                  m_vidFreezeBmp = new Bitmap(m_vidFreezeBmd, ""auto"", false);
                  m_vidFreezeBmp.visible = false;
                  root.background.addChild(m_vidFreezeBmp);
                  m_vidObj = new vidCls(640, 360);
                  m_vidObj.smoothing = false;
                  m_vidObj.attachNetStream(m_vidNs);
                  root.background.addChild(m_vidObj);
                  m_vidNs.play(vidUrl);
                  log3d(""bgVideo play started"");
               }}
            }}
            catch (ev:*)
            {{
               log3d(""bgVideo err: "" + ev);
            }}
         }}

         // 2. Live 3D glTF/GLB terrain OR Stage Builder Runtime (2D / 3D from stage.json)
         if (cfg.glbModel && cfg.glbModel.stageBuilder)
         {{
            initStageBuilderRuntime(root, s3dCls, cfg);
         }}
         else if (cfg.glbModel && cfg.glbModel.relPath)
         {{
            try
            {{
               // Render GLB at native 640x360 (2.25x fewer pixels than 960x540 -> 56% less MSAA/readback/Flash CPU blend!)
               var glbW:int = 640;
               var glbH:int = 360;
               m_glbHandle = int(s3dCls.loadGlbRelative(String(cfg.glbModel.relPath), glbW, glbH));
               log3d(""loadGlbRelative rel="" + cfg.glbModel.relPath + "" "" + glbW + ""x"" + glbH + "" handle="" + m_glbHandle + (m_glbHandle <= 0 ? ("" err="" + s3dCls.getLastError()) : """"));
               if (m_glbHandle > 0)
               {{
                  m_glbBmd = new BitmapData(glbW, glbH, true, 0);
                  m_glbBmp = new Bitmap(m_glbBmd, ""auto"", false);
                  if (cfg.pictoHazards && root.background.numChildren > 0)
                  {{
                     // Place 3D DS below PictoChat sketch WorldSprites so black-ink doodles draw ON the 3D screen!
                     var insertAt:int = (m_vidObj && m_vidObj.parent == root.background) ? (root.background.getChildIndex(m_vidObj) + 1) : 1;
                     if (insertAt > root.background.numChildren) insertAt = root.background.numChildren;
                     root.background.addChildAt(m_glbBmp, insertAt);
                  }}
                  else
                  {{
                     root.background.addChild(m_glbBmp);
                  }}
                  m_lastGlbCamX = NaN;
                  if (cfg.glbModel && cfg.glbModel.studioMode)
                  {{
                     initSquiggleStudio();
                  }}
                  renderGlb3D();
               }}
            }}
            catch (e:*)
            {{
               log3d(""glb err: "" + e);
               m_glbHandle = -1;
            }}
         }}
      }}

      private function snapshotBgVideoFrame() : void
      {{
         try
         {{
            if (m_vidFreezeBmd && m_vidObj && m_vidObj.videoWidth > 0)
            {{
               m_vidFreezeBmd.draw(m_vidObj);
            }}
         }}
         catch (sfErr:*) {{}}
      }}

      private function onBgVideoNetStatus(e:*) : void
      {{
         try
         {{
            var code:String = (e && e.info && e.info.code) ? String(e.info.code) : """";
            if (code == ""NetStream.Seek.Notify"" || code == ""NetStream.Seek.Complete"" || code == ""NetStream.Play.Start"")
            {{
               m_vidSeeking = false;
               if (m_vidLoopGuard > 4) m_vidLoopGuard = 4;
            }}
            else if (code == ""NetStream.Seek.Failed"")
            {{
               m_vidSeeking = false;
               m_vidLoopGuard = 45;
            }}
            else if (code == ""NetStream.Play.Stop"" && m_vidNs && !m_vidFrozenLowQ)
            {{
               if (!m_vidSeeking && m_vidLoopGuard <= 0)
               {{
                  snapshotBgVideoFrame();
                  if (m_vidFreezeBmp) m_vidFreezeBmp.visible = true;
                  m_vidSeeking = true;
                  m_vidLoopGuard = 90;
                  m_vidNs.seek(0);
               }}
            }}
         }}
         catch (err:*) {{}}
      }}

      private function renderGlb3D() : void
      {{
         if (m_disposed) return;
         var cfg:Object = StagePackRuntime.config;
         if (!cfg) return;
         var camX:Number = 0;
         var camY:Number = 0;
         var baseW:Number = Number((cfg.glbModel ? cfg.glbModel.baseW : (cfg.bgVideo ? cfg.bgVideo.baseW : 346.67)) || 346.67);
         var baseH:Number = Number((cfg.glbModel ? cfg.glbModel.baseH : (cfg.bgVideo ? cfg.bgVideo.baseH : 195.0)) || 195.0);
         var camW:Number = baseW;
         var camH:Number = baseH;
         var cam:* = safeGetCamera();
         var camMC:* = cam ? cam.getMC() : null;
         if (camMC)
         {{
            camX = camMC.x;
            camY = camMC.y;
            if (camMC.width > 10) camW = camMC.width;
            if (camMC.height > 10) camH = camMC.height;
         }}

         if (m_vidFreezeBmp && m_vidFreezeBmp.visible)
         {{
            m_vidFreezeBmp.x = camX - camW * 0.5;
            m_vidFreezeBmp.y = camY - camH * 0.5;
            m_vidFreezeBmp.width = camW;
            m_vidFreezeBmp.height = camH;
         }}
         if (m_vidObj)
         {{
            m_vidObj.x = camX - camW * 0.5;
            m_vidObj.y = camY - camH * 0.5;
            m_vidObj.width = camW;
            m_vidObj.height = camH;
            if (m_vidLoopGuard > 0)
            {{
               m_vidLoopGuard--;
               if (m_vidLoopGuard == 0)
               {{
                  m_vidSeeking = false;
                  if (!m_vidFrozenLowQ && m_vidFreezeBmp) m_vidFreezeBmp.visible = false;
               }}
            }}
            m_vidSnapshotTick++;
            if (m_vidNs && !m_vidFrozenLowQ)
            {{
               // On Low quality, low-power iGPU, or 4+ players, capture a decoded frame and pause H.264 decode to save Flash CPU!
               if (m_vidSnapshotTick >= 12 && m_vidObj.videoWidth > 0 && (m_lowQuality || m_vidLowGpu || safeGetCharacters().length >= 4))
               {{
                  snapshotBgVideoFrame();
                  if (m_vidFreezeBmp)
                  {{
                     m_vidFreezeBmp.x = camX - camW * 0.5;
                     m_vidFreezeBmp.y = camY - camH * 0.5;
                     m_vidFreezeBmp.width = camW;
                     m_vidFreezeBmp.height = camH;
                     m_vidFreezeBmp.visible = true;
                  }}
                  m_vidObj.visible = false;
                  try {{ m_vidNs.pause(); }} catch (ePv:*) {{}}
                  m_vidFrozenLowQ = true;
               }}
               else
               {{
                  var vt:Number = Number(m_vidNs.time || 0);
                  if (m_vidSeeking && m_vidDuration > 0.8 && vt < m_vidDuration * 0.5)
                  {{
                     m_vidSeeking = false;
                     if (m_vidLoopGuard > 3) m_vidLoopGuard = 3;
                  }}
                  if (!m_vidSeeking && m_vidDuration > 0.8 && vt >= m_vidDuration - 0.15 && m_vidLoopGuard <= 0)
                  {{
                     snapshotBgVideoFrame();
                     if (m_vidFreezeBmp)
                     {{
                        m_vidFreezeBmp.x = camX - camW * 0.5;
                        m_vidFreezeBmp.y = camY - camH * 0.5;
                        m_vidFreezeBmp.width = camW;
                        m_vidFreezeBmp.height = camH;
                        m_vidFreezeBmp.visible = true;
                     }}
                     m_vidSeeking = true;
                     m_vidLoopGuard = 90;
                     m_vidNs.seek(0);
                  }}
               }}
            }}
         }}

         if (!m_s3dCls || m_glbHandle <= 0 || !m_glbBmd || !m_glbBmp || !cfg.glbModel) return;
         var gm:Object = cfg.glbModel;

         // Pause 3D C-stick camera orbit (smoothly resets to 0,0 on unpause)
         if (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dPauseInput"") && m_glbRoot[""__mesh3dPauseInput""] is Function)
         {{
            try
            {{
               var pi:Object = m_glbRoot[""__mesh3dPauseInput""]();
               if (pi && pi.paused)
               {{
                  var cxIn:Number = Number(pi.cx || 0);
                  var cyIn:Number = Number(pi.cy || 0);
                  if (cxIn != 0 || cyIn != 0)
                  {{
                     m_orbitYaw = Math.max(-70, Math.min(70, m_orbitYaw + cxIn * 1.0));
                     m_orbitPitch = Math.max(-35, Math.min(50, m_orbitPitch + cyIn * 0.8));
                     m_orbitDirty = true;
                  }}
               }}
               else if (m_orbitYaw != 0 || m_orbitPitch != 0)
               {{
                  m_orbitYaw = 0;
                  m_orbitPitch = 0;
                  m_orbitDirty = true;
               }}
               if (m_orbitDirty && (""setOrbit"" in m_s3dCls))
               {{
                  m_s3dCls.setOrbit(m_glbHandle, m_orbitYaw, m_orbitPitch);
               }}
               syncPauseMidground3D(Number(gm.platCenterX || 0), Number(gm.floorY || 0), Number(gm.platWidth || 350));
               if (gm.studioMode)
               {{
                  stepSquigglePauseUi(pi);
               }}
            }}
            catch (eOrb:*) {{}}
         }}

         var camMoved:Boolean = m_orbitDirty
            || m_glbAnimDirty
            || isNaN(m_lastGlbCamX)
            || Math.abs(camX - m_lastGlbCamX) > 0.05
            || Math.abs(camY - m_lastGlbCamY) > 0.05
            || Math.abs(camW - m_lastGlbCamW) > 0.05
            || Math.abs(camH - m_lastGlbCamH) > 0.05;
         if (camMoved)
         {{
            m_glbFlushFrames = 1;
         }}
         else if (m_glbFlushFrames > 0)
         {{
            m_glbFlushFrames--;
            camMoved = true;
         }}
         if (camMoved)
         {{
            m_orbitDirty = false;
            m_glbAnimDirty = false;
            m_lastGlbCamX = camX;
            m_lastGlbCamY = camY;
            m_lastGlbCamW = camW;
            m_lastGlbCamH = camH;
            var platW:Number = Number(gm.platWidth || 0);
            try
            {{
               if (platW > 1.0)
               {{
                  // 1:1 world-space terrain lock mode (camZ = -platWidth)
                  var relX:Number = camX - Number(gm.platCenterX || 0);
                  var relY:Number = camY - Number(gm.floorY || 0);
                  var eyeLift:Number = Number(gm.eyeLift || 0.65);
                  m_s3dCls.render(m_glbHandle, m_glbBmd,
                     relX, relY, -platW,
                     camW, camH, eyeLift,
                     Number(gm.fov || 45.0),
                     Number(gm.offX || 0.0), Number(gm.offY || 0.0), Number(gm.offZ || 0.0),
                     Number(gm.scX || 1.0), Number(gm.scY || 1.0), Number(gm.scZ || 1.0));
               }}
               else
               {{
                  var zoomFactor:Number = camH / Math.max(1.0, baseH);
                  var normPanX:Number = camX / Math.max(1.0, baseW * 0.5);
                  var normPanY:Number = -camY / Math.max(1.0, baseH * 0.5);
                  m_s3dCls.render(m_glbHandle, m_glbBmd,
                     normPanX, normPanY, 0.0,
                     0.0, 0.0, zoomFactor,
                     Number(gm.fov || 45.0),
                     Number(gm.offX || 0.0), Number(gm.offY || 0.0), Number(gm.offZ || 0.0),
                     Number(gm.scX || 1.0), Number(gm.scY || 1.0), Number(gm.scZ || 1.0));
               }}
            }}
            catch (e:*) {{}}
         }}
         m_glbBmp.x = camX - camW * 0.5;
         m_glbBmp.y = camY - camH * 0.5;
         m_glbBmp.width = camW;
         m_glbBmp.height = camH;
      }}

      private function syncPauseMidground3D(platCenterX:Number, floorY:Number, platWidth:Number) : void
      {{
         try
         {{
            var mid:* = this.getMidground();
            if (!mid) return;
            var active:Boolean = (Math.abs(m_orbitYaw) > 0.01 || Math.abs(m_orbitPitch) > 0.01);
            if (!active)
            {{
               if (m_midOrbitActive)
               {{
                  mid.visible = true;
                  if (m_s3dCls && m_glbHandle > 0 && (""clearSpritePlane"" in m_s3dCls))
                  {{
                     m_s3dCls.clearSpritePlane(m_glbHandle);
                  }}
                  m_midOrbitActive = false;
                  m_orbitDirty = true;
               }}
               return;
            }}
            if (!m_midOrbitActive && m_s3dCls && m_glbHandle > 0 && (""setSpritePlane"" in m_s3dCls))
            {{
               var refSpace:* = m_glbRoot ? m_glbRoot : (mid.parent ? mid.parent : mid);
               var b:Rectangle = mid.getBounds(refSpace);
               var cfgCb:Object = StagePackRuntime.config ? StagePackRuntime.config.camBounds : null;
               if (b && cfgCb)
               {{
                  var clL:Number = Number(cfgCb.x) - 160;
                  var clT:Number = Number(cfgCb.y) - 160;
                  var clR:Number = Number(cfgCb.x) + Number(cfgCb.w) + 160;
                  var clB:Number = Number(cfgCb.y) + Number(cfgCb.h) + 160;
                  var ix0:Number = Math.max(b.x, clL);
                  var iy0:Number = Math.max(b.y, clT);
                  var ix1:Number = Math.min(b.x + b.width, clR);
                  var iy1:Number = Math.min(b.y + b.height, clB);
                  if (ix1 > ix0 + 8 && iy1 > iy0 + 8)
                  {{
                     b = new Rectangle(ix0, iy0, ix1 - ix0, iy1 - iy0);
                  }}
               }}
               if (b && b.width > 1 && b.height > 1)
               {{
                  var pad:Number = 8;
                  var bx:Number = b.x - pad;
                  var by:Number = b.y - pad;
                  var bw:Number = b.width + pad * 2;
                  var bh:Number = b.height + pad * 2;
                  var scale:Number = Math.min(3.0, Math.min(1536.0 / Math.max(1.0, bw), 1024.0 / Math.max(1.0, bh)));
                  scale = Math.max(1.0, scale);
                  var tw:int = Math.max(16, Math.min(2048, int(Math.ceil(bw * scale))));
                  var th:int = Math.max(16, Math.min(2048, int(Math.ceil(bh * scale))));
                  var exactBw:Number = tw / scale;
                  var exactBh:Number = th / scale;
                  var snap:BitmapData = new BitmapData(tw, th, true, 0);
                  var matCls:Class = flash.utils.getDefinitionByName(""flash.geom.Matrix"") as Class;
                  var mat:* = (mid != refSpace && mid.transform && mid.transform.matrix) ? mid.transform.matrix.clone() : new matCls();
                  mat.translate(-bx, -by);
                  mat.scale(scale, scale);
                  var prevVis:Boolean = mid.visible;
                  mid.visible = true;
                  snap.draw(mid, mat, null, null, null, false);
                  log3d(""spritePlane refBounds="" + bx.toFixed(1) + "","" + by.toFixed(1) + "" "" + exactBw.toFixed(1) + ""x"" + exactBh.toFixed(1) + "" midXY="" + mid.x + "","" + mid.y);
                  var ok:Boolean = Boolean(m_s3dCls.setSpritePlane(m_glbHandle, snap, bx, by, bx + exactBw, by + exactBh, platCenterX, floorY, platWidth));
                  snap.dispose();
                  if (ok)
                  {{
                     mid.visible = false;
                     m_midOrbitActive = true;
                     m_orbitDirty = true;
                  }}
                  else
                  {{
                     mid.visible = prevVis;
                  }}
               }}
            }}
         }}
         catch (eMid:*) {{}}
      }}

      private function initStageBuilderRuntime(root:*, s3dCls:Class, cfg:Object) : void
      {{
         try
         {{
            var id:String = (cfg && cfg.id) ? String(cfg.id) : ""Custom_Stage"";
            var baseDir:String = ""expansions/stages/"" + id + ""/"";
            var raw:String = (""readStageFile"" in s3dCls) ? String(s3dCls.readStageFile(baseDir + ""stage.json"") || """") : """";
            if (!raw || raw.length < 2) return;
            var doc:Object = JSON.parse(raw);
            if (!doc) return;

            var is3D:Boolean = (String(doc.mode || ""3d"").toLowerCase() == ""3d"");
            var hasStockBg:Boolean = Boolean(doc.stockBg && String(doc.stockBg) != ""None"" && String(doc.stockBg).length > 0);
            if (hasStockBg && m_glbRoot && m_glbRoot.basicBackdrop)
            {{
               m_glbRoot.basicBackdrop.visible = false;
            }}
            else
            {{
               if (m_glbRoot && m_glbRoot.basicBackdrop) m_glbRoot.basicBackdrop.visible = true;
               var bgHex:uint = (doc.bgColor !== undefined) ? uint(doc.bgColor) : 0x55A8DC;
               setBackdropColor(bgHex);
            }}
            if (doc.hueMode !== undefined) m_studioHueMode = int(doc.hueMode);
            if (doc.fxMode !== undefined) m_studioFxMode = int(doc.fxMode);
            m_lastStudioFxMode = -1;
            applyStudioFloorFx();
            m_lastStudioFxMode = m_studioFxMode;

            // Load uploaded BG / MG / Terrain / FG PNGs (2D or 3D)
            var loadImgInto:Function = function(relFile:String, parentMc:*, dx:Number, dy:Number, sx:Number, sy:Number, onBmp:Function = null):void
            {{
               if (!relFile || !(""resolveFileUrl"" in s3dCls)) return;
               var u:String = String(s3dCls.resolveFileUrl(baseDir + ""assets/"" + relFile) || """");
               if (!u) return;
               var ldrCls:Class = flash.utils.getDefinitionByName(""flash.display.Loader"") as Class;
               var reqCls:Class = flash.utils.getDefinitionByName(""flash.net.URLRequest"") as Class;
               var evCls:Class = flash.utils.getDefinitionByName(""flash.events.Event"") as Class;
               var ldr:* = new ldrCls();
               ldr.contentLoaderInfo.addEventListener(evCls.COMPLETE, function(ev:*):void
               {{
                  try
                  {{
                     var content:* = ldr.content;
                     if (content && parentMc)
                     {{
                        content.x = dx; content.y = dy;
                        content.scaleX = sx; content.scaleY = sy;
                        parentMc.addChild(content);
                        if (onBmp != null && content is Bitmap && (content as Bitmap).bitmapData)
                        {{
                           onBmp((content as Bitmap).bitmapData);
                        }}
                     }}
                  }}
                  catch (eImg:*) {{}}
               }});
               ldr.load(new reqCls(u));
            }};

            // Optional uploaded BG video
            if (doc.bgVideoFile && (""resolveFileUrl"" in s3dCls))
            {{
               try
               {{
                  var vUrl:String = String(s3dCls.resolveFileUrl(baseDir + ""assets/"" + String(doc.bgVideoFile)) || """");
                  if (vUrl)
                  {{
                     var ncCls2:Class = flash.utils.getDefinitionByName(""flash.net.NetConnection"") as Class;
                     var nsCls2:Class = flash.utils.getDefinitionByName(""flash.net.NetStream"") as Class;
                     var vidCls2:Class = flash.utils.getDefinitionByName(""flash.media.Video"") as Class;
                     var nseCls2:Class = flash.utils.getDefinitionByName(""flash.events.NetStatusEvent"") as Class;
                     m_vidNc = new ncCls2(); m_vidNc.connect(null);
                     m_vidNs = new nsCls2(m_vidNc);
                     m_vidNs.client = {{ onMetaData: function(info:Object):void {{}} }};
                     m_vidNs.addEventListener(nseCls2.NET_STATUS, onBgVideoNetStatus);
                     m_vidObj = new vidCls2(640, 360);
                     m_vidObj.smoothing = false;
                     m_vidObj.attachNetStream(m_vidNs);
                     root.background.addChild(m_vidObj);
                     m_vidNs.play(vUrl);
                  }}
               }}
               catch (eVid:*) {{}}
            }}
            else if (doc.bgImg)
            {{
               loadImgInto(String(doc.bgImg), root.background, -450, -290, 1, 1);
            }}

            var shapes:Array = doc.shapes is Array ? (doc.shapes as Array) : [];
            var solids:Array = [];
            var plats:Array = [];
            var maskRects:Array = [];
            var lines3d:Array = [];
            m_sbMovers = [];
            var nextShapeId:int = 0;

            var sprCls:Class = flash.utils.getDefinitionByName(""flash.display.Sprite"") as Class;
            var layer2dBg:* = !is3D ? new sprCls() : null;
            var layer2dPlay:* = !is3D ? new sprCls() : null;
            var layer2dFg:* = !is3D ? new sprCls() : null;
            if (!is3D)
            {{
               root.background.addChild(layer2dBg);
               root.background.addChild(layer2dPlay);
               root.foreground.addChild(layer2dFg);
            }}

            for (var i:int = 0; i < shapes.length; i++)
            {{
               var sh:Object = shapes[i];
               var pts:Array = sh.pts as Array;
               if (!pts || pts.length < 3) continue;
               var layer:String = String(sh.layer || ""play"");
               var kind:String = String(sh.kind || ""solid"");
               var mat:String = String(sh.mat || ""squiggle"");
               var col:uint = (sh.color !== undefined) ? uint(sh.color) : 0x0D1CE0;
               var outline:int = (sh.outline === false) ? 0 : 1;

               var minX:Number = 1e9; var maxX:Number = -1e9;
               var minY:Number = 1e9; var maxY:Number = -1e9;
               var ptTokens:Array = [];
               for (var pi:int = 0; pi < pts.length; pi++)
               {{
                  var px:Number = Number(pts[pi].x);
                  var py:Number = Number(pts[pi].y);
                  if (px < minX) minX = px; if (px > maxX) maxX = px;
                  if (py < minY) minY = py; if (py > maxY) maxY = py;
                  ptTokens.push(px.toFixed(1) + "","" + py.toFixed(1));
               }}

               var curSid:int = nextShapeId++;
               var isMoving:Boolean = Boolean(sh.moveMode && String(sh.moveMode) != ""off"");
               var moverRec:Object = null;
               if (layer == ""play"")
               {{
                  if (kind == ""plat"")
                  {{
                     plats.push({{ pts:pts, shapeId:curSid, moving:isMoving }});
                     maskRects.push({{ x:minX, y:minY, w:maxX - minX, h:28, isPlat:true }});
                  }}
                  else
                  {{
                     solids.push({{ pts:pts, shapeId:curSid, moving:isMoving }});
                     maskRects.push({{ x:minX, y:minY, w:maxX - minX, h:Math.max(40, maxY - minY), isPlat:false }});
                  }}
               }}
               if (isMoving)
               {{
                  var shAmpX:Number = Number(sh.moveAmp || 90);
                  var shAmpY:Number = (sh.moveAmpY !== undefined && Number(sh.moveAmpY) > 0) ? Number(sh.moveAmpY) : ((String(sh.moveMode) == ""circle"") ? (shAmpX * 0.65) : shAmpX);
                  var shPhaseRad:Number = Number(sh.movePhase || 0) * Math.PI / 180.0;
                  moverRec = {{
                     shapeId:curSid, mode:String(sh.moveMode),
                     amp:shAmpX, ampY:shAmpY,
                     speed:Number(sh.moveSpeed || 0.9),
                     phase:shPhaseRad,
                     reverse:Boolean(sh.moveReverse),
                     ease:String(sh.moveEase || ""sine""),
                     sprite:null, baseX:0, baseY:0
                  }};
                  m_sbMovers.push(moverRec);
               }}

               var hasTexFile:Boolean = Boolean(sh.texFile && String(sh.texFile).length > 0);
               var texMode:String = hasTexFile ? String(sh.texMode || (is3D ? ""faces3d"" : ""flat2d"")) : """";
               var effOutline:int = (layer == ""bg"" || layer == ""fg"") ? 0 : outline;

               if (hasTexFile && texMode == ""replace"")
               {{
                  // Replace Shape Mode: render uploaded transparent PNG/JPG fitted to shape bounds while keeping exact polygon hitbox!
                  var repParent:* = (layer == ""fg"") ? root.foreground : root.background;
                  var repWrap:* = new sprCls();
                  repWrap.x = minX;
                  repWrap.y = minY;
                  if (layer == ""bg"") repWrap.alpha = 0.78;
                  repParent.addChild(repWrap);
                  m_sbReplaceSprites.push(repWrap);
                  if (moverRec) {{ moverRec.sprite = repWrap; moverRec.baseX = minX; moverRec.baseY = minY; }}
                  (function(relF:String, wrap:*, bw:Number, bh:Number):void
                  {{
                     if (!(""resolveFileUrl"" in s3dCls)) return;
                     var uRep:String = String(s3dCls.resolveFileUrl(baseDir + ""assets/"" + relF) || """");
                     if (!uRep) return;
                     var lCls:Class = flash.utils.getDefinitionByName(""flash.display.Loader"") as Class;
                     var rCls:Class = flash.utils.getDefinitionByName(""flash.net.URLRequest"") as Class;
                     var eCls:Class = flash.utils.getDefinitionByName(""flash.events.Event"") as Class;
                     var lRep:* = new lCls();
                     lRep.contentLoaderInfo.addEventListener(eCls.COMPLETE, function(ev:*):void
                     {{
                        try
                        {{
                           var cRep:* = lRep.content;
                           if (cRep && wrap)
                           {{
                              if (cRep is Bitmap) (cRep as Bitmap).smoothing = true;
                              cRep.width = Math.max(4, bw);
                              cRep.height = Math.max(4, bh);
                              wrap.addChild(cRep);
                           }}
                        }}
                        catch (eRr:*) {{}}
                     }});
                     lRep.load(new rCls(uRep));
                  }})(String(sh.texFile), repWrap, maxX - minX, maxY - minY);
               }}
               else if (is3D)
               {{
                  // Push decorative BG shapes deeper and remove ink outlines on BG/FG so standable play blocks pop!
                  var z0:Number = (layer == ""bg"") ? -300 : ((layer == ""fg"") ? 90 : (kind == ""plat"" ? -42 : -70));
                  var z1:Number = (layer == ""bg"") ? -185 : ((layer == ""fg"") ? 170 : (kind == ""plat"" ? 42 : 70));
                  var matSpec:String = mat;
                  var resolvedTex:Boolean = false;
                  if (hasTexFile && (""resolveNativePath"" in s3dCls))
                  {{
                     var np:String = String(s3dCls.resolveNativePath(baseDir + ""assets/"" + String(sh.texFile)) || """");
                     if (np) {{ matSpec = ""file:"" + np; resolvedTex = true; }}
                  }}
                  var cr:Number = ((col >> 16) & 0xFF) / 255.0;
                  var cg:Number = ((col >> 8) & 0xFF) / 255.0;
                  var cb:Number = (col & 0xFF) / 255.0;
                  if (resolvedTex)
                  {{
                     if (sh.texTint !== true) {{ cr = 1; cg = 1; cb = 1; }}
                  }}
                  else if (mat != ""squiggle"" && mat != ""solid"" && mat != ""glass"" && mat != ""ice"" && mat != ""neon"" && mat != ""crystal"")
                  {{
                     cr = 1; cg = 1; cb = 1;
                  }}
                  if (layer == ""bg"")
                  {{
                     var bgLum:Number = cr * 0.299 + cg * 0.587 + cb * 0.114;
                     cr = (cr * 0.65 + bgLum * 0.35) * 0.64;
                     cg = (cg * 0.65 + bgLum * 0.35) * 0.68;
                     cb = (cb * 0.65 + bgLum * 0.35) * 0.78;
                  }}
                  var texFaces:String = resolvedTex ? ((texMode == ""flat2d"") ? ""front"" : String(sh.texFaces || ""all"")) : ""all"";
                  var texFit:String = resolvedTex ? String(sh.texFit || ""stretch"") : ""tile"";
                  lines3d.push(matSpec + ""|"" + z0 + ""|"" + z1 + ""|"" + effOutline + ""|"" + cr.toFixed(3) + "","" + cg.toFixed(3) + "","" + cb.toFixed(3) + ""|"" + ptTokens.join("";"") + ""|"" + texFaces + ""|"" + texFit + ""|"" + mat);
               }}
               else
               {{
                  var tgt:* = (layer == ""bg"") ? layer2dBg : ((layer == ""fg"") ? layer2dFg : layer2dPlay);
                  var shSpr:* = new sprCls();
                  tgt.addChild(shSpr);
                  if (moverRec) {{ moverRec.sprite = shSpr; moverRec.baseX = 0; moverRec.baseY = 0; }}
                  shSpr.graphics.beginFill(col, layer == ""bg"" ? 0.78 : 1.0);
                  if (effOutline) shSpr.graphics.lineStyle(2.5, 0x0A0A0E, 1.0);
                  else shSpr.graphics.lineStyle();
                  shSpr.graphics.moveTo(Number(pts[0].x), Number(pts[0].y));
                  for (var di:int = 1; di < pts.length; di++) shSpr.graphics.lineTo(Number(pts[di].x), Number(pts[di].y));
                  shSpr.graphics.lineTo(Number(pts[0].x), Number(pts[0].y));
                  shSpr.graphics.endFill();
                  if (hasTexFile && (""resolveFileUrl"" in s3dCls))
                  {{
                     (function(relF2:String, dstSpr:*, pArr:Array, xMin:Number, yMin:Number, bw2:Number, bh2:Number, fit2:String, out2:int, lay2:String):void
                     {{
                        var u2:String = String(s3dCls.resolveFileUrl(baseDir + ""assets/"" + relF2) || """");
                        if (!u2) return;
                        var lCls2:Class = flash.utils.getDefinitionByName(""flash.display.Loader"") as Class;
                        var rCls2:Class = flash.utils.getDefinitionByName(""flash.net.URLRequest"") as Class;
                        var eCls2:Class = flash.utils.getDefinitionByName(""flash.events.Event"") as Class;
                        var mCls2:Class = flash.utils.getDefinitionByName(""flash.geom.Matrix"") as Class;
                        var l2:* = new lCls2();
                        l2.contentLoaderInfo.addEventListener(eCls2.COMPLETE, function(ev:*):void
                        {{
                           try
                           {{
                              var bmp2:Bitmap = l2.content as Bitmap;
                              if (bmp2 && bmp2.bitmapData && dstSpr)
                              {{
                                 var bmd2:BitmapData = bmp2.bitmapData;
                                 var mtx:* = new mCls2();
                                 var isTile:Boolean = (fit2 == ""tile"");
                                 if (!isTile)
                                 {{
                                    mtx.scale(Math.max(1, bw2) / Math.max(1, bmd2.width), Math.max(1, bh2) / Math.max(1, bmd2.height));
                                    mtx.translate(xMin, yMin);
                                 }}
                                 dstSpr.graphics.clear();
                                 dstSpr.graphics.beginBitmapFill(bmd2, mtx, isTile, true);
                                 if (out2) dstSpr.graphics.lineStyle(2.5, 0x0A0A0E, 1.0);
                                 else dstSpr.graphics.lineStyle();
                                 dstSpr.graphics.moveTo(Number(pArr[0].x), Number(pArr[0].y));
                                 for (var k2:int = 1; k2 < pArr.length; k2++) dstSpr.graphics.lineTo(Number(pArr[k2].x), Number(pArr[k2].y));
                                 dstSpr.graphics.lineTo(Number(pArr[0].x), Number(pArr[0].y));
                                 dstSpr.graphics.endFill();
                                 if (lay2 == ""bg"") dstSpr.alpha = 0.78;
                              }}
                           }}
                           catch (e2d:*) {{}}
                        }});
                        l2.load(new rCls2(u2));
                     }})(String(sh.texFile), shSpr, pts, minX, minY, maxX - minX, maxY - minY, String(sh.texFit || ""stretch""), effOutline, layer);
                  }}
               }}
            }}

            if (is3D && (""createBlankScene"" in s3dCls) && (""setCustomScene"" in s3dCls))
            {{
               var sbCharsN:int = safeGetCharacters().length;
               var rtW:int = (sbCharsN >= 4) ? 640 : 800;
               var rtH:int = (sbCharsN >= 4) ? 360 : 450;
               m_glbHandle = int(s3dCls.createBlankScene(rtW, rtH));
               if (m_glbHandle > 0)
               {{
                  s3dCls.setCustomScene(m_glbHandle, lines3d.join(""\n""), 0, 62, 469);
                  m_glbBmd = new BitmapData(rtW, rtH, true, 0);
                  m_glbBmp = new Bitmap(m_glbBmd, ""auto"", false);
                  root.background.addChild(m_glbBmp);
                  m_lastGlbCamX = NaN;
                  renderGlb3D();
               }}
            }}
            else if (!is3D)
            {{
               if (doc.mgImg) loadImgInto(String(doc.mgImg), root.background, -320, -220, 1, 1);
               if (doc.fgImg) loadImgInto(String(doc.fgImg), root.foreground, -320, -220, 1, 1);
               if (doc.terrainImg)
               {{
                  loadImgInto(String(doc.terrainImg), root.background, -320, -220, 1, 1, function(tbmp:BitmapData):void
                  {{
                     if (root.hasOwnProperty(""__mesh3dSetPolyCollision"") && root[""__mesh3dSetPolyCollision""] is Function)
                     {{
                        root[""__mesh3dSetPolyCollision""](solids, plats, doc.ledges as Array, tbmp, -320, -220);
                     }}
                  }});
               }}
            }}

            if (root.hasOwnProperty(""__mesh3dSetPolyCollision"") && root[""__mesh3dSetPolyCollision""] is Function)
            {{
               root[""__mesh3dSetPolyCollision""](solids, plats, doc.ledges as Array, null, 0, 0, {{
                  camBounds: doc.camBounds,
                  deathBounds: doc.deathBounds,
                  smashBallBounds: doc.smashBallBounds,
                  itemBounds: doc.itemBounds
               }});
            }}
            if (""rebuildFloorMasks"" in root) root.rebuildFloorMasks(maskRects);
            initStageBuilderTargets(doc, root, id);

            var spArr:Array = doc.spawns as Array;
            if (spArr && spArr.length > 0)
            {{
               var chars:Array = safeGetCharacters();
               for (var ci:int = 0; ci < chars.length; ci++)
               {{
                  var ch:* = chars[ci];
                  var sp:Object = spArr[ci % spArr.length];
                  if (ch && sp)
                  {{
                     try
                     {{
                        ch.setX(Number(sp.x)); ch.setY(Number(sp.y));
                        ch.setStartPosition(new Point(Number(sp.x), Number(sp.y)));
                        ch.setSpawnPosition(new Point(Number(sp.x), Number(sp.y) - 90));
                     }}
                     catch (eSp2:*) {{}}
                  }}
               }}
            }}
         }}
         catch (eSb:*)
         {{
            log3d(""stageBuilder err: "" + eSb);
         }}
      }}

      private function initStageBuilderTargets(doc:Object, root:*, stageId:String) : void
      {{
         disposeStageBuilderTargets();
         try
         {{
            if (!doc || doc.targetTest !== true) return;
            var tList:Array = doc.targets as Array;
            if (!tList || tList.length == 0) return;
            var sprCls:Class = flash.utils.getDefinitionByName(""flash.display.Sprite"") as Class;
            var tfCls:Class = flash.utils.getDefinitionByName(""flash.text.TextField"") as Class;
            var fmtCls:Class = flash.utils.getDefinitionByName(""flash.text.TextFormat"") as Class;
            m_sbTargetMode = true;
            m_sbTargetVanilla = false;
            m_sbTargetVanillaHud = false;
            m_sbTargetStageId = stageId;
            m_sbTargets = [];
            m_sbTargetBursts = [];
            m_sbTargetTotal = tList.length;
            m_sbTargetBroken = 0;
            m_sbTargetFrames = 0;
            m_sbTargetDone = false;
            m_sbTargetDoneTicks = 0;

            // 1. Prefer real vanilla SSF2 TargetTestTarget instances + real vanilla target_hud_display on HudForegroundRef!
            if (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dSpawnVanillaTargets"") && m_glbRoot[""__mesh3dSpawnVanillaTargets""] is Function)
            {{
               var vRes:Object = m_glbRoot[""__mesh3dSpawnVanillaTargets""](tList, String(doc.targetStyle || ""targettest""), stageId);
               if (vRes && vRes.vanillaTargets && vRes.targets && vRes.targets.length > 0)
               {{
                  m_sbTargetVanilla = true;
                  m_sbTargets = vRes.targets as Array;
                  m_sbTargetTotal = m_sbTargets.length;
                  for (var vti:int = 0; vti < m_sbTargets.length && vti < tList.length; vti++)
                  {{
                     var vtd:Object = tList[vti];
                     var vrec:Object = m_sbTargets[vti];
                     if (vtd && vrec)
                     {{
                        var vtAx:Number = Number(vtd.moveAmp || 65);
                        vrec.ampY = (vtd.moveAmpY !== undefined && Number(vtd.moveAmpY) > 0) ? Number(vtd.moveAmpY) : ((String(vtd.moveMode) == ""circle"") ? (vtAx * 0.7) : vtAx);
                        if (vtd.movePhase !== undefined) vrec.phase = Number(vtd.movePhase) * Math.PI / 180.0;
                        vrec.reverse = Boolean(vtd.moveReverse);
                        vrec.ease = String(vtd.moveEase || ""sine"");
                     }}
                  }}
               }}
               if (vRes && vRes.vanillaHud && vRes.hud)
               {{
                  m_sbTargetVanillaHud = true;
                  m_sbTargetHud = vRes.hud;
               }}
            }}

            // Fallback custom targets only if vanilla TargetTestTarget MC was unavailable
            if (!m_sbTargetVanilla)
            {{
               var mid:* = this.getMidground();
               m_sbTargetLayer = new sprCls();
               if (mid) mid.addChild(m_sbTargetLayer);
               else if (root && root.foreground) root.foreground.addChild(m_sbTargetLayer);
               for (var i:int = 0; i < tList.length; i++)
               {{
                  var td:Object = tList[i];
                  var r:Number = Math.max(12, Number(td.r || 18));
                  var sp:* = new sprCls();
                  sp.graphics.lineStyle(2, 0x1E293B, 0.95);
                  sp.graphics.beginFill(0xEF4444, 1.0); sp.graphics.drawCircle(0, 0, r); sp.graphics.endFill();
                  sp.graphics.lineStyle();
                  sp.graphics.beginFill(0xFFFFFF, 1.0); sp.graphics.drawCircle(0, 0, r * 0.68); sp.graphics.endFill();
                  sp.graphics.beginFill(0xEF4444, 1.0); sp.graphics.drawCircle(0, 0, r * 0.36); sp.graphics.endFill();
                  sp.graphics.beginFill(0xFFFFFF, 0.75); sp.graphics.drawCircle(-r * 0.25, -r * 0.25, r * 0.16); sp.graphics.endFill();
                  sp.x = Number(td.x || 0);
                  sp.y = Number(td.y || 0);
                  m_sbTargetLayer.addChild(sp);
                  var tAx:Number = Number(td.moveAmp || 65);
                  var tAy:Number = (td.moveAmpY !== undefined && Number(td.moveAmpY) > 0) ? Number(td.moveAmpY) : ((String(td.moveMode) == ""circle"") ? (tAx * 0.7) : tAx);
                  var tPh:Number = (td.movePhase !== undefined) ? (Number(td.movePhase) * Math.PI / 180.0) : Number(td.phase || (i * 0.8));
                  m_sbTargets.push({{
                     sp: sp, bx: Number(td.x || 0), by: Number(td.y || 0),
                     x: Number(td.x || 0), y: Number(td.y || 0), r: r,
                     mode: String(td.moveMode || ""off""), amp: tAx, ampY: tAy,
                     speed: Number(td.moveSpeed || 1.2), phase: tPh,
                     reverse: Boolean(td.moveReverse), ease: String(td.moveEase || ""sine""),
                     broken: false
                  }});
               }}
            }}

            // Fallback HUD only if vanilla target_hud_display was unavailable — ALWAYS attached to HudForegroundRef (NEVER Main.Root!)
            if (!m_sbTargetVanillaHud)
            {{
               var hudRoot:* = (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dHudRoot"")) ? m_glbRoot[""__mesh3dHudRoot""] : null;
               if (hudRoot)
               {{
                  m_sbTargetHud = new sprCls();
                  m_sbTargetHud.x = -308; m_sbTargetHud.y = -170;
                  m_sbTargetHud.graphics.beginFill(0x0B1120, 0.84);
                  m_sbTargetHud.graphics.lineStyle(1.5, 0xEF4444, 0.95);
                  m_sbTargetHud.graphics.drawRoundRect(0, 0, 152, 28, 7, 7);
                  m_sbTargetHud.graphics.endFill();
                  m_sbTargetTf = new tfCls();
                  m_sbTargetTf.defaultTextFormat = new fmtCls(""_sans"", 12, 0xF8FAFC, true);
                  m_sbTargetTf.selectable = false; m_sbTargetTf.mouseEnabled = false;
                  m_sbTargetTf.x = 8; m_sbTargetTf.y = 5; m_sbTargetTf.width = 140; m_sbTargetTf.height = 20;
                  m_sbTargetTf.text = ""TARGETS: "" + m_sbTargetTotal + ""   0:00'00"";
                  m_sbTargetHud.addChild(m_sbTargetTf);
                  hudRoot.addChild(m_sbTargetHud);
               }}
            }}
         }}
         catch (eTt:*) {{ log3d(""targetTest init err: "" + eTt); }}
      }}

      private function formatTargetTime(frames:int) : String
      {{
         var totalMs:int = int(Math.round((frames * 1000.0) / 30.0));
         var mins:int = int(totalMs / 60000);
         var secs:int = int((totalMs % 60000) / 1000);
         var cs:int = int((totalMs % 1000) / 10);
         return mins + "":"" + (secs < 10 ? ""0"" : """") + secs + ""'"" + (cs < 10 ? ""0"" : """") + cs;
      }}

      private function sbMotionWave(ang:Number, ease:String) : Number
      {{
         if (ease == ""linear"")
         {{
            var u:Number = ((ang / (Math.PI * 2)) % 1 + 1) % 1;
            if (u < 0.25) return u * 4.0;
            if (u < 0.75) return 2.0 - u * 4.0;
            return u * 4.0 - 4.0;
         }}
         if (ease == ""pause"")
         {{
            var s:Number = Math.sin(ang) * 1.45;
            return s > 1.0 ? 1.0 : (s < -1.0 ? -1.0 : s);
         }}
         return Math.sin(ang);
      }}

      private function stepStageBuilderTargets() : void
      {{
         if (m_disposed || !m_sbTargetMode) return;
         try
         {{
            var sd:* = (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dStageData"")) ? m_glbRoot[""__mesh3dStageData""] : null;
            if (sd && sd.Paused) return;
            var bi:int = 0;
            for (bi = m_sbTargetBursts.length - 1; bi >= 0; bi--)
            {{
               var bObj:Object = m_sbTargetBursts[bi];
               bObj.t++;
               if (bObj.sp)
               {{
                  bObj.sp.scaleX = 1.0 + bObj.t * 0.14;
                  bObj.sp.scaleY = 1.0 + bObj.t * 0.14;
                  bObj.sp.alpha = Math.max(0, 1.0 - bObj.t / 12.0);
               }}
               if (bObj.t >= 12)
               {{
                  if (bObj.sp && bObj.sp.parent) bObj.sp.parent.removeChild(bObj.sp);
                  m_sbTargetBursts.splice(bi, 1);
               }}
            }}

            if (m_sbTargetDone)
            {{
               return;
            }}

            // Wait for vanilla READY? GO! countdown before advancing Target Test elapsed frames
            var elapsedPlay:int = 1;
            try {{ if (sd && sd.hasOwnProperty(""ElapsedPlayableFrames"")) elapsedPlay = int(sd.ElapsedPlayableFrames); }} catch (eEl:*) {{}}
            if (elapsedPlay > 0) m_sbTargetFrames++;
            var tSec:Number = m_sbTargetFrames / 30.0;
            var sprCls:Class = flash.utils.getDefinitionByName(""flash.display.Sprite"") as Class;
            var remaining:int = 0;

            if (m_sbTargetVanilla)
            {{
               for (var vi:int = 0; vi < m_sbTargets.length; vi++)
               {{
                  var vt:Object = m_sbTargets[vi];
                  if (!vt || !vt.tgt) continue;
                  var isIdle:Boolean = false;
                  try {{ isIdle = Boolean(vt.tgt.inState(0)); }} catch (eId:*) {{}}
                  if (!isIdle) continue;
                  remaining++;
                  if (vt.mode != ""off"" && vt.mc)
                  {{
                     var vdir:Number = vt.reverse ? -1.0 : 1.0;
                     var vang:Number = tSec * Number(vt.speed) * vdir + Number(vt.phase || 0);
                     var vease:String = String(vt.ease || ""sine"");
                     var vampX:Number = Number(vt.amp || 65);
                     var vampY:Number = Number(vt.ampY || vampX);
                     var vtx:Number = Number(vt.bx);
                     var vty:Number = Number(vt.by);
                     if (vt.mode == ""horiz"") vtx += sbMotionWave(vang, vease) * vampX;
                     else if (vt.mode == ""vert"") vty += sbMotionWave(vang, vease) * vampY;
                     else if (vt.mode == ""diag"") {{ var vdw:Number = sbMotionWave(vang, vease); vtx += vdw * vampX; vty += vdw * vampY; }}
                     else if (vt.mode == ""circle"") {{ vtx += Math.cos(vang) * vampX; vty += Math.sin(vang) * (vt.ampY ? vampY : (vampX * 0.7)); }}
                     vt.mc.x = vtx;
                     vt.mc.y = vty;
                  }}
               }}
               m_sbTargetBroken = Math.max(0, m_sbTargetTotal - remaining);
            }}
            else
            {{
               var chars:Array = safeGetCharacters();
               var projs:Array = [];
               try {{ if (sd && sd.Projectiles) projs = sd.Projectiles; }} catch (eP:*) {{}}
               var mid:* = this.getMidground();
               for (var i:int = 0; i < m_sbTargets.length; i++)
               {{
                  var tg:Object = m_sbTargets[i];
                  if (!tg || tg.broken) continue;
                  var tdir:Number = tg.reverse ? -1.0 : 1.0;
                  var ang:Number = tSec * Number(tg.speed) * tdir + Number(tg.phase || 0);
                  var tease:String = String(tg.ease || ""sine"");
                  var tampX:Number = Number(tg.amp || 65);
                  var tampY:Number = Number(tg.ampY || tampX);
                  var tx:Number = Number(tg.bx);
                  var ty:Number = Number(tg.by);
                  if (tg.mode == ""horiz"") tx += sbMotionWave(ang, tease) * tampX;
                  else if (tg.mode == ""vert"") ty += sbMotionWave(ang, tease) * tampY;
                  else if (tg.mode == ""diag"") {{ var tdw:Number = sbMotionWave(ang, tease); tx += tdw * tampX; ty += tdw * tampY; }}
                  else if (tg.mode == ""circle"") {{ tx += Math.cos(ang) * tampX; ty += Math.sin(ang) * (tg.ampY ? tampY : (tampX * 0.7)); }}
                  tg.x = tx; tg.y = ty;
                  if (tg.sp)
                  {{
                     tg.sp.x = tx; tg.sp.y = ty;
                     tg.sp.rotation = (tSec * 90 + i * 25) % 360;
                  }}
                  var hit:Boolean = false;
                  var rad:Number = Number(tg.r);
                  for (var ci:int = 0; ci < chars.length && !hit; ci++)
                  {{
                     var ch:* = chars[ci];
                     if (!ch) continue;
                     var isAtk:Boolean = false;
                     try {{ isAtk = Boolean(ch.isAttacking && ch.isAttacking()) || (int(ch.getState()) >= 20); }} catch (eSt:*) {{}}
                     var cx:Number = Number(ch.getX());
                     var cy:Number = Number(ch.getY()) - 20;
                     var reach:Number = isAtk ? (rad + 44) : (rad + 14);
                     var dx:Number = cx - tx;
                     var dy:Number = cy - ty;
                     if (isAtk && (dx * dx + dy * dy) <= reach * reach) hit = true;
                  }}
                  for (var pi:int = 0; pi < projs.length && !hit; pi++)
                  {{
                     var pr:* = projs[pi];
                     if (!pr || !pr.MC) continue;
                     var pdx:Number = Number(pr.MC.x) - tx;
                     var pdy:Number = Number(pr.MC.y) - ty;
                     if (pdx * pdx + pdy * pdy <= (rad + 26) * (rad + 26)) hit = true;
                  }}
                  if (hit)
                  {{
                     tg.broken = true;
                     m_sbTargetBroken++;
                     if (tg.sp && tg.sp.parent) tg.sp.parent.removeChild(tg.sp);
                     try {{ if (sd && sd.playSpecificSound is Function) sd.playSpecificSound(""targetbreak""); }} catch (eSfx:*) {{}}
                     if (m_sbTargetLayer)
                     {{
                        var ring:* = new sprCls();
                        ring.x = tx; ring.y = ty;
                        ring.graphics.lineStyle(3, 0xFEF08A, 1); ring.graphics.drawCircle(0, 0, rad * 0.9);
                        m_sbTargetLayer.addChild(ring);
                        m_sbTargetBursts.push({{ sp: ring, t: 0 }});
                     }}
                  }}
                  else
                  {{
                     remaining++;
                  }}
               }}
            }}

            if (m_sbTargetVanillaHud && m_sbTargetHud)
            {{
               try {{ if (m_sbTargetHud.hasOwnProperty(""target_txt"") && m_sbTargetHud.target_txt) m_sbTargetHud.target_txt.text = String(remaining); }} catch (eTxt:*) {{}}
            }}
            else if (m_sbTargetTf)
            {{
               m_sbTargetTf.text = ""TARGETS: "" + remaining + ""   "" + formatTargetTime(m_sbTargetFrames);
            }}

            // Check for player KO / SD failure in Mode.TARGET_TEST (mode 6)
            var isTtMode:Boolean = false;
            try {{ isTtMode = Boolean(sd && sd.GameRef && int(sd.GameRef.GameMode) == 6); }} catch (eGm:*) {{}}
            if (isTtMode && !m_sbTargetDone && elapsedPlay > 10)
            {{
               var charsKo:Array = safeGetCharacters();
               if (charsKo && charsKo.length > 0 && charsKo[0])
               {{
                  var p0:* = charsKo[0];
                  var pDead:Boolean = false;
                  try {{ if (p0.getLives is Function && int(p0.getLives()) <= 0) pDead = true; }} catch (eLv:*) {{}}
                  if (!pDead) {{ try {{ if (p0.inState is Function && (Boolean(p0.inState(42)) || Boolean(p0.inState(37)) || Boolean(p0.inState(38)))) pDead = true; }} catch (eStD:*) {{}} }}
                  if (pDead)
                  {{
                     m_sbTargetDone = true;
                     if (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dFinishTargetTest"") && m_glbRoot[""__mesh3dFinishTargetTest""] is Function)
                     {{
                        m_glbRoot[""__mesh3dFinishTargetTest""](false, m_sbTargetStageId, m_sbTargetFrames);
                     }}
                     return;
                  }}
               }}
            }}

            if (m_sbTargetTotal > 0 && remaining <= 0 && !m_sbTargetDone)
            {{
               m_sbTargetDone = true;
               m_sbTargetDoneTicks = 0;
               if (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dFinishTargetTest"") && m_glbRoot[""__mesh3dFinishTargetTest""] is Function)
               {{
                  m_glbRoot[""__mesh3dFinishTargetTest""](true, m_sbTargetStageId, m_sbTargetFrames);
               }}
            }}
         }}
         catch (eStep:*) {{}}
      }}

      private function disposeStageBuilderTargets() : void
      {{
         try {{ if (m_sbTargetLayer && m_sbTargetLayer.parent) m_sbTargetLayer.parent.removeChild(m_sbTargetLayer); }} catch (e1:*) {{}}
         try {{ if (m_sbTargetHud && m_sbTargetHud.parent) m_sbTargetHud.parent.removeChild(m_sbTargetHud); }} catch (e2:*) {{}}
         try {{ if (m_sbTargetBanner && m_sbTargetBanner.parent) m_sbTargetBanner.parent.removeChild(m_sbTargetBanner); }} catch (e3:*) {{}}
         m_sbTargetLayer = null;
         m_sbTargetHud = null;
         m_sbTargetTf = null;
         m_sbTargetBanner = null;
         m_sbTargets = [];
         m_sbTargetBursts = [];
         m_sbTargetMode = false;
         m_sbTargetVanilla = false;
         m_sbTargetVanillaHud = false;
      }}

      private function disposeGlb3D() : void
      {{
         m_disposed = true;
         disposeStageBuilderTargets();
         disposeSquiggleStudio();
         m_orbitYaw = 0;
         m_orbitPitch = 0;
         try
         {{
            if (m_glbRoot)
            {{
               m_glbRoot.onPostCameraSync = null;
               if (m_glbRoot.disposeStageListeners is Function) m_glbRoot.disposeStageListeners();
            }}
         }}
         catch (eR:*) {{}}
         try
         {{
            if (m_s3dCls && m_glbHandle > 0) m_s3dCls.unload(m_glbHandle);
         }}
         catch (e:*) {{}}
         try {{ if (m_vidNs) {{ m_vidNs.close(); }} }} catch (ev1:*) {{}}
         try {{ if (m_vidNc) {{ m_vidNc.close(); }} }} catch (ev2:*) {{}}
         try {{ if (m_vidObj && m_vidObj.parent) m_vidObj.parent.removeChild(m_vidObj); }} catch (ev3:*) {{}}
         try {{ if (m_vidFreezeBmp && m_vidFreezeBmp.parent) m_vidFreezeBmp.parent.removeChild(m_vidFreezeBmp); }} catch (ev4:*) {{}}
         try {{ if (m_vidFreezeBmd) m_vidFreezeBmd.dispose(); }} catch (ev5:*) {{}}
         try {{ if (m_glbBmp && m_glbBmp.parent) m_glbBmp.parent.removeChild(m_glbBmp); }} catch (e3:*) {{}}
         try {{ if (m_glbBmd) m_glbBmd.dispose(); }} catch (e4:*) {{}}
         try
         {{
            for (var rsi:int = 0; rsi < m_sbReplaceSprites.length; rsi++)
            {{
               if (m_sbReplaceSprites[rsi] && m_sbReplaceSprites[rsi].parent) m_sbReplaceSprites[rsi].parent.removeChild(m_sbReplaceSprites[rsi]);
            }}
         }}
         catch (e5:*) {{}}
         m_sbReplaceSprites = [];
         m_vidNs = null;
         m_vidNc = null;
         m_vidObj = null;
         m_vidFreezeBmp = null;
         m_vidFreezeBmd = null;
         m_vidDuration = 0;
         m_vidLoopGuard = 0;
         m_glbCtx = null;
         m_s3dCls = null;
         m_glbHandle = -1;
         m_glbBmp = null;
         m_glbBmd = null;
         m_glbRoot = null;
      }}

      // =========================================================================
      // Squiggle Studio: Auto-Show Pause Menu + Hue Shift + Glass Reflection +
      //                  Live Layout Switcher + Draw-Your-Own-3D-Stage Editor
      // =========================================================================
      private static const STUDIO_LAYOUTS:Array = [""Battlefield"", ""Final Dest."", ""Smashville"", ""Tower of Salv."", ""Custom""];
      private static const STUDIO_STAGE_NAMES:Array = [""Royal Blue"", ""Crimson"", ""Emerald"", ""Gold"", ""Violet"", ""Cyan"", ""Snow"", ""Charcoal""];
      private static const STUDIO_STAGE_HEX:Array = [0x0D1CE0, 0xD91E36, 0x16A34A, 0xEAB308, 0x7C3AED, 0x06B6D4, 0xF1F5F9, 0x27272A];
      private static const STUDIO_BG_NAMES:Array = [""Sky Blue"", ""Midnight"", ""Sunset"", ""Mint"", ""Cream"", ""Slate"", ""Void"", ""Lavender""];
      private static const STUDIO_BG_HEX:Array = [0x55A8DC, 0x0F172A, 0xF97316, 0x5EEAD4, 0xFEF3C7, 0x334155, 0x050509, 0xC4B5FD];
      private static const STUDIO_HUE_NAMES:Array = [""Off"", ""Stage"", ""BG"", ""Both""];
      private static const STUDIO_FX_NAMES:Array = [""Shadow"", ""Glass Refl."", ""Both"", ""Off""];
      private static const DRAW_TOOLS:Array = [""Solid"", ""Plat"", ""Ledge L"", ""Ledge R"", ""Spawn""];

      private function studioSettingsPath() : String
      {{
         var cfg:Object = StagePackRuntime.config;
         var id:String = (cfg && cfg.id) ? String(cfg.id) : ""Squiggle_Battlefield"";
         return ""expansions/stages/"" + id + ""/settings.json"";
      }}

      private function initSquiggleStudio() : void
      {{
         if (m_studioInited) return;
         m_studioInited = true;
         resetDefaultDrawStage();
         loadSquiggleSettings();
         applySquiggleSettings(false);
      }}

      private function resetDefaultDrawStage() : void
      {{
         m_drawSolids = [{{ x0:-232, y0:62, x1:232, y1:146 }}];
         m_drawPlats = [
            {{ x0:-186, y0:-14, x1:-68, y1:2 }},
            {{ x0:68, y0:-14, x1:186, y1:2 }},
            {{ x0:-58, y0:-104, x1:58, y1:-88 }}
         ];
         m_drawLedges = [{{ x:-232, y:62, right:false }}, {{ x:232, y:62, right:true }}];
         m_drawSpawns = [{{ x:-120, y:58 }}, {{ x:120, y:58 }}, {{ x:-48, y:58 }}, {{ x:48, y:58 }}];
      }}

      private function loadSquiggleSettings() : void
      {{
         try
         {{
            if (!m_s3dCls || !(""readStageFile"" in m_s3dCls)) return;
            var raw:String = String(m_s3dCls.readStageFile(studioSettingsPath()) || """");
            if (!raw || raw.length < 2) return;
            var d:Object = JSON.parse(raw);
            if (!d) return;
            if (d.layout !== undefined) m_studioLayout = Math.max(0, Math.min(STUDIO_LAYOUTS.length - 1, int(d.layout)));
            if (d.stageCol !== undefined) m_studioStageCol = Math.max(0, Math.min(STUDIO_STAGE_HEX.length - 1, int(d.stageCol)));
            if (d.bgCol !== undefined) m_studioBgCol = Math.max(0, Math.min(STUDIO_BG_HEX.length - 1, int(d.bgCol)));
            if (d.hueMode !== undefined) m_studioHueMode = Math.max(0, Math.min(STUDIO_HUE_NAMES.length - 1, int(d.hueMode)));
            if (d.fxMode !== undefined) m_studioFxMode = Math.max(0, Math.min(STUDIO_FX_NAMES.length - 1, int(d.fxMode)));
            if (d.solids is Array && (d.solids as Array).length > 0) m_drawSolids = d.solids as Array;
            if (d.plats is Array) m_drawPlats = d.plats as Array;
            if (d.ledges is Array) m_drawLedges = d.ledges as Array;
            if (d.spawns is Array) m_drawSpawns = d.spawns as Array;
         }}
         catch (eL:*) {{}}
      }}

      private function saveSquiggleSettings() : void
      {{
         try
         {{
            if (!m_s3dCls || !(""writeStageFile"" in m_s3dCls)) return;
            var obj:Object = {{
               layout: m_studioLayout,
               stageCol: m_studioStageCol,
               bgCol: m_studioBgCol,
               hueMode: m_studioHueMode,
               fxMode: m_studioFxMode,
               solids: m_drawSolids,
               plats: m_drawPlats,
               ledges: m_drawLedges,
               spawns: m_drawSpawns
            }};
            m_s3dCls.writeStageFile(studioSettingsPath(), JSON.stringify(obj));
         }}
         catch (eS:*) {{}}
      }}

      private function hsvToRgbHex(hDeg:Number, s:Number, v:Number) : uint
      {{
         var h:Number = ((hDeg % 360) + 360) % 360;
         var c:Number = v * s;
         var x:Number = c * (1 - Math.abs(((h / 60) % 2) - 1));
         var m:Number = v - c;
         var r:Number = 0; var g:Number = 0; var b:Number = 0;
         if (h < 60) {{ r = c; g = x; }}
         else if (h < 120) {{ r = x; g = c; }}
         else if (h < 180) {{ g = c; b = x; }}
         else if (h < 240) {{ g = x; b = c; }}
         else if (h < 300) {{ r = x; b = c; }}
         else {{ r = c; b = x; }}
         var ri:int = Math.max(0, Math.min(255, int(Math.round((r + m) * 255))));
         var gi:int = Math.max(0, Math.min(255, int(Math.round((g + m) * 255))));
         var bi:int = Math.max(0, Math.min(255, int(Math.round((b + m) * 255))));
         return uint((ri << 16) | (gi << 8) | bi);
      }}

      private function setBackdropColor(rgb:uint) : void
      {{
         try
         {{
            if (!m_glbRoot || !m_glbRoot.basicBackdrop) return;
            var cfg:Object = StagePackRuntime.config;
            var dbRect:Object = cfg && cfg.deathBounds ? cfg.deathBounds : null;
            var bdX:Number = dbRect ? (Number(dbRect.x) - 400) : -2400;
            var bdY:Number = dbRect ? (Number(dbRect.y) - 400) : -1800;
            var bdW:Number = dbRect ? (Number(dbRect.w) + 800) : 4800;
            var bdH:Number = dbRect ? (Number(dbRect.h) + 800) : 3600;
            var sh:* = m_glbRoot.basicBackdrop;
            sh.graphics.clear();
            sh.graphics.beginFill(rgb, 1);
            sh.graphics.drawRect(bdX, bdY, bdW, bdH);
            sh.graphics.endFill();
         }}
         catch (eB:*) {{}}
      }}

      private function setStageTintHex(rgb:uint) : void
      {{
         try
         {{
            if (!m_s3dCls || m_glbHandle <= 0 || !(""setTint"" in m_s3dCls)) return;
            var r:Number = ((rgb >> 16) & 0xFF) / 255.0;
            var g:Number = ((rgb >> 8) & 0xFF) / 255.0;
            var b:Number = (rgb & 0xFF) / 255.0;
            m_s3dCls.setTint(m_glbHandle, r, g, b);
            m_glbAnimDirty = true;
         }}
         catch (eT:*) {{}}
      }}

      private function applyStudioFloorFx() : void
      {{
         try
         {{
            var sd:* = (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dStageData"")) ? m_glbRoot[""__mesh3dStageData""] : null;
            if (!sd) return;
            var showShadow:Boolean = (m_studioFxMode == 0 || m_studioFxMode == 2);
            var showRefl:Boolean = (m_studioFxMode == 1 || m_studioFxMode == 2);
            if (sd.ShadowsRef) sd.ShadowsRef.visible = showShadow;
            if (sd.ReflectionsRef)
            {{
               sd.ReflectionsRef.visible = showRefl;
               sd.ReflectionsRef.alpha = 0.42;
               if (showRefl)
               {{
                  for (var ri:int = 0; ri < sd.ReflectionsRef.numChildren; ri++)
                  {{
                     sd.ReflectionsRef.getChildAt(ri).visible = true;
                  }}
               }}
            }}
         }}
         catch (eFx:*) {{}}
      }}

      private function ensureStudioPlatBases() : Array
      {{
         var plats:Array = safeGetPlatforms();
         if (!m_studioPlatBaseX && plats && plats.length > 0)
         {{
            m_studioPlatBaseX = [];
            m_studioPlatBaseY = [];
            for (var i:int = 0; i < plats.length; i++)
            {{
               m_studioPlatBaseX.push(plats[i] ? Number(plats[i].getX()) : 0);
               m_studioPlatBaseY.push(plats[i] ? Number(plats[i].getY()) : 0);
            }}
         }}
         return plats;
      }}

      private function applyStudioLayout() : void
      {{
         var cfg:Object = StagePackRuntime.config;
         var gm:Object = cfg ? cfg.glbModel : null;
         if (!m_s3dCls || m_glbHandle <= 0 || !gm) return;
         var plats:Array = ensureStudioPlatBases();
         var maskRects:Array = [];

         if (m_studioLayout == 4 && (m_drawSolids.length > 0 || m_drawPlats.length > 0))
         {{
            // Custom Drawn 3D Stage -> extrude all drawn solid & platform boxes in Mesh3DANE!
            var parts:Array = [];
            var si:int = 0;
            for (si = 0; si < m_drawSolids.length; si++)
            {{
               var sb:Object = m_drawSolids[si];
               parts.push(Number(sb.x0) + "","" + Number(sb.y0) + "","" + Number(sb.x1) + "","" + Number(sb.y1) + "",140"");
               maskRects.push({{ x:Math.min(sb.x0, sb.x1), y:Math.min(sb.y0, sb.y1), w:Math.abs(sb.x1 - sb.x0), h:Math.max(40, Math.abs(sb.y1 - sb.y0)) }});
            }}
            for (si = 0; si < m_drawPlats.length; si++)
            {{
               var pb:Object = m_drawPlats[si];
               var py0:Number = Math.min(pb.y0, pb.y1);
               var py1:Number = Math.max(py0 + 14, Math.max(pb.y0, pb.y1));
               parts.push(Number(pb.x0) + "","" + py0 + "","" + Number(pb.x1) + "","" + py1 + "",85"");
               maskRects.push({{ x:Math.min(pb.x0, pb.x1), y:py0, w:Math.abs(pb.x1 - pb.x0), h:28 }});
            }}
            if (""setCustomBoxes"" in m_s3dCls)
            {{
               m_s3dCls.setCustomBoxes(m_glbHandle, parts.join("";""), Number(gm.platCenterX || 0), Number(gm.floorY || 62), Number(gm.platWidth || 469));
            }}
            if (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dSetStudioCollision"") && m_glbRoot[""__mesh3dSetStudioCollision""] is Function)
            {{
               m_glbRoot[""__mesh3dSetStudioCollision""](true, m_drawSolids, m_drawPlats, m_drawLedges, []);
            }}
            if (m_drawSpawns && m_drawSpawns.length > 0)
            {{
               var charsC:Array = safeGetCharacters();
               for (var ciC:int = 0; ciC < charsC.length; ciC++)
               {{
                  var chC:* = charsC[ciC];
                  var spC:Object = m_drawSpawns[ciC % m_drawSpawns.length];
                  if (chC && spC)
                  {{
                     try
                     {{
                        chC.setStartPosition(new Point(Number(spC.x), Number(spC.y)));
                        chC.setSpawnPosition(new Point(Number(spC.x), Number(spC.y) - 90));
                     }}
                     catch (eSp:*) {{}}
                  }}
               }}
            }}
         }}
         else
         {{
            if (""setCustomBoxes"" in m_s3dCls)
            {{
               m_s3dCls.setCustomBoxes(m_glbHandle, """", 0, 62, 469);
            }}
            // Built-in 3D GLB nodes: 0=MainDeck, 1=PlatLeft, 2=PlatRight, 3=PlatTop, 4=PlatSmashville
            var showL:Boolean = (m_studioLayout == 0 || m_studioLayout == 3);
            var showR:Boolean = (m_studioLayout == 0 || m_studioLayout == 3);
            var showT:Boolean = (m_studioLayout == 0);
            var showSV:Boolean = (m_studioLayout == 2);
            if (""setNodeOffset"" in m_s3dCls)
            {{
               m_s3dCls.setNodeOffset(m_glbHandle, 1, 0, showL ? 0 : -999, 0);
               m_s3dCls.setNodeOffset(m_glbHandle, 2, 0, showR ? 0 : -999, 0);
               m_s3dCls.setNodeOffset(m_glbHandle, 3, 0, showT ? 0 : -999, 0);
               m_s3dCls.setNodeOffset(m_glbHandle, 4, 0, showSV ? 0 : -999, 0);
            }}
            maskRects.push({{ x:-232, y:62, w:464, h:88 }});
            var activeIds:Array = [];
            if (showL) {{ maskRects.push({{ x:-186, y:-14, w:118, h:28 }}); activeIds.push(0); }}
            if (showR) {{ maskRects.push({{ x:68, y:-14, w:118, h:28 }}); activeIds.push(1); }}
            if (showT) {{ maskRects.push({{ x:-58, y:-104, w:116, h:28 }}); activeIds.push(2); }}
            if (showSV) {{ maskRects.push({{ x:-175, y:-22, w:350, h:28 }}); activeIds.push(3); }}

            if (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dSetStudioCollision"") && m_glbRoot[""__mesh3dSetStudioCollision""] is Function)
            {{
               m_glbRoot[""__mesh3dSetStudioCollision""](false, null, null, null, activeIds);
            }}
         }}

         if (m_glbRoot && (""rebuildFloorMasks"" in m_glbRoot))
         {{
            m_glbRoot.rebuildFloorMasks(maskRects);
         }}
         m_glbAnimDirty = true;
      }}

      private function applySquiggleSettings(doSave:Boolean) : void
      {{
         applyStudioLayout();
         if (m_studioHueMode != 1 && m_studioHueMode != 3)
         {{
            setStageTintHex(uint(STUDIO_STAGE_HEX[m_studioStageCol]));
         }}
         if (m_studioHueMode != 2 && m_studioHueMode != 3)
         {{
            setBackdropColor(uint(STUDIO_BG_HEX[m_studioBgCol]));
         }}
         applyStudioFloorFx();
         refreshStudioMenuText();
         if (doSave) saveSquiggleSettings();
      }}

      private function stepSquiggleStudioAnim() : void
      {{
         if (m_disposed) return;
         if (!m_studioInited) initSquiggleStudio();
         // Smooth Hue Shifting (gentle drift)
         if (m_studioHueMode > 0)
         {{
            m_studioHueDeg = (m_studioHueDeg + 0.28) % 360;
            if (m_studioHueMode == 1 || m_studioHueMode == 3)
            {{
               setStageTintHex(hsvToRgbHex(m_studioHueDeg, 0.88, 0.92));
            }}
            if (m_studioHueMode == 2 || m_studioHueMode == 3)
            {{
               setBackdropColor(hsvToRgbHex((m_studioHueDeg + 180) % 360, 0.58, 0.86));
            }}
         }}
         // Smashville moving center 3D platform
         if (m_studioLayout == 2 && m_s3dCls && m_glbHandle > 0 && (""setNodeOffset"" in m_s3dCls))
         {{
            var svDxSsf2:Number = Math.sin(m_glbAnimTime * 0.9) * 115.0;
            var svDx3d:Number = svDxSsf2 / 38.6667;
            m_s3dCls.setNodeOffset(m_glbHandle, 4, svDx3d, 0, 0);
            var plats:Array = ensureStudioPlatBases();
            if (plats && m_studioPlatBaseX)
            {{
               for (var i:int = 0; i < plats.length; i++)
               {{
                  var pl:* = plats[i];
                  var pmc:* = pl ? pl.getMC() : null;
                  if (pmc && pmc.hasOwnProperty(""glbPlatIdx"") && int(pmc.glbPlatIdx) == 3)
                  {{
                     pl.setX(Number(m_studioPlatBaseX[i]) + svDxSsf2);
                     break;
                  }}
               }}
            }}
            m_glbAnimDirty = true;
         }}
      }}

      private function makeStudioLabel(txt:String, sz:int, col:uint, w:Number, h:Number, bold:Boolean = true, align:String = ""left"") : *
      {{
         var tfCls:Class = flash.utils.getDefinitionByName(""flash.text.TextField"") as Class;
         var fmtCls:Class = flash.utils.getDefinitionByName(""flash.text.TextFormat"") as Class;
         var tf:* = new tfCls();
         var fmt:* = new fmtCls(""_sans"", sz, col, bold);
         fmt.align = align;
         tf.defaultTextFormat = fmt;
         tf.selectable = false;
         tf.mouseEnabled = false;
         tf.width = w;
         tf.height = h;
         tf.text = txt;
         return tf;
      }}

      private function buildStudioPausePanel() : void
      {{
         if (m_studioPanel) return;
         var ovRoot:* = (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dOverlayRoot"")) ? m_glbRoot[""__mesh3dOverlayRoot""] : null;
         if (!ovRoot) return;
         var sprCls:Class = flash.utils.getDefinitionByName(""flash.display.Sprite"") as Class;
         var meCls:Class = flash.utils.getDefinitionByName(""flash.events.MouseEvent"") as Class;

         var panel:* = new sprCls();
         panel.x = 12;
         panel.y = 46;
         panel.scaleX = 0.72;
         panel.scaleY = 0.72;
         panel.graphics.beginFill(0x0B1020, 0.90);
         panel.graphics.lineStyle(2, 0x3B82F6, 0.95);
         panel.graphics.drawRoundRect(0, 0, 276, 268, 12, 12);
         panel.graphics.endFill();

         var title:* = makeStudioLabel(""SQUIGGLE 3D STUDIO"", 13, 0x93C5FD, 256, 22, true, ""center"");
         title.x = 10; title.y = 8;
         panel.addChild(title);

         m_studioRowLabels = [];
         m_studioRowBgs = [];
         for (var r:int = 0; r < 7; r++)
         {{
            var rowSpr:* = new sprCls();
            rowSpr.name = ""r"" + r;
            rowSpr.x = 10;
            rowSpr.y = 34 + r * 31;
            rowSpr.buttonMode = true;
            rowSpr.addEventListener(meCls.CLICK, onStudioRowClick);
            var lbl:* = makeStudioLabel("""", 12, 0xF8FAFC, 248, 22, true, ""left"");
            lbl.x = 8; lbl.y = 4;
            rowSpr.addChild(lbl);
            panel.addChild(rowSpr);
            m_studioRowBgs.push(rowSpr);
            m_studioRowLabels.push(lbl);
         }}

         var hint:* = makeStudioLabel(""Click or D-Pad/Attack | C-Stick: 3D Cam"", 10, 0x94A3B8, 256, 18, false, ""center"");
         hint.x = 10; hint.y = 248;
         panel.addChild(hint);

         ovRoot.addChild(panel);
         m_studioPanel = panel;
         refreshStudioMenuText();
      }}

      private function refreshStudioMenuText() : void
      {{
         if (!m_studioRowLabels || m_studioRowLabels.length < 7) return;
         var texts:Array = [
            ""Layout:  < "" + STUDIO_LAYOUTS[m_studioLayout] + "" >"",
            ""Stage:   < "" + STUDIO_STAGE_NAMES[m_studioStageCol] + "" >"",
            ""BG:      < "" + STUDIO_BG_NAMES[m_studioBgCol] + "" >"",
            ""Hue:     < "" + STUDIO_HUE_NAMES[m_studioHueMode] + "" >"",
            ""Floor:   < "" + STUDIO_FX_NAMES[m_studioFxMode] + "" >"",
            ""[ Draw Custom 3D Stage ]"",
            ""[ Hide Menu (Taunt) ]""
         ];
         for (var i:int = 0; i < 7; i++)
         {{
            m_studioRowLabels[i].text = texts[i];
            var bg:* = m_studioRowBgs[i];
            var sel:Boolean = (i == m_studioSelRow);
            bg.graphics.clear();
            bg.graphics.beginFill(i == 5 ? (sel ? 0x2563EB : 0x1D4ED8) : (sel ? 0x1E3A8A : 0x151D33), sel ? 0.95 : 0.72);
            bg.graphics.lineStyle(1, sel ? 0x60A5FA : 0x293548, 0.9);
            bg.graphics.drawRoundRect(0, 0, 256, 26, 6, 6);
            bg.graphics.endFill();
         }}
      }}

      private function onStudioRowClick(e:*) : void
      {{
         try
         {{
            var nm:String = String(e.currentTarget.name || """");
            var idx:int = int(nm.substr(1));
            m_studioSelRow = idx;
            activateStudioRow(idx, 1);
         }}
         catch (err:*) {{}}
      }}

      private function onDrawToolClick(e:*) : void
      {{
         try
         {{
            var nm:String = String(e.currentTarget.name || """");
            m_drawTool = int(nm.substr(1));
            redrawBlueprint();
         }}
         catch (err:*) {{}}
      }}

      private function onDrawActionClick(e:*) : void
      {{
         try
         {{
            var nm:String = String(e.currentTarget.name || """");
            if (nm == ""undo"")
            {{
               if (m_drawTool == 0 && m_drawSolids.length > 0) m_drawSolids.pop();
               else if (m_drawTool == 1 && m_drawPlats.length > 0) m_drawPlats.pop();
               else if ((m_drawTool == 2 || m_drawTool == 3) && m_drawLedges.length > 0) m_drawLedges.pop();
               else if (m_drawTool == 4 && m_drawSpawns.length > 0) m_drawSpawns.pop();
               redrawBlueprint();
            }}
            else if (nm == ""clear"")
            {{
               m_drawSolids = []; m_drawPlats = []; m_drawLedges = []; m_drawSpawns = [];
               redrawBlueprint();
            }}
            else if (nm == ""reset"")
            {{
               resetDefaultDrawStage();
               redrawBlueprint();
            }}
            else if (nm == ""apply"")
            {{
               m_studioLayout = 4;
               closeDraw3DEditor(true);
            }}
            else if (nm == ""cancel"")
            {{
               closeDraw3DEditor(false);
            }}
         }}
         catch (err:*) {{}}
      }}

      private function activateStudioRow(row:int, dir:int) : void
      {{
         if (row == 0) m_studioLayout = (m_studioLayout + dir + STUDIO_LAYOUTS.length) % STUDIO_LAYOUTS.length;
         else if (row == 1) m_studioStageCol = (m_studioStageCol + dir + STUDIO_STAGE_HEX.length) % STUDIO_STAGE_HEX.length;
         else if (row == 2) m_studioBgCol = (m_studioBgCol + dir + STUDIO_BG_HEX.length) % STUDIO_BG_HEX.length;
         else if (row == 3) m_studioHueMode = (m_studioHueMode + dir + STUDIO_HUE_NAMES.length) % STUDIO_HUE_NAMES.length;
         else if (row == 4) m_studioFxMode = (m_studioFxMode + dir + STUDIO_FX_NAMES.length) % STUDIO_FX_NAMES.length;
         else if (row == 5) {{ openDraw3DEditor(); return; }}
         else if (row == 6) {{ m_studioHidden = true; if (m_studioPanel) m_studioPanel.visible = false; return; }}
         applySquiggleSettings(true);
      }}

      private function stepSquigglePauseUi(pi:Object) : void
      {{
         if (!m_studioInited) initSquiggleStudio();
         var isPaused:Boolean = Boolean(pi && pi.paused);
         if (!isPaused)
         {{
            m_studioHidden = false;
            if (m_studioPanel) m_studioPanel.visible = false;
            if (m_drawOpen) closeDraw3DEditor(false);
            return;
         }}

         var tog:Boolean = Boolean(pi.toggle);
         if (tog && !m_studioPrevToggle && !m_drawOpen)
         {{
            m_studioHidden = !m_studioHidden;
         }}
         m_studioPrevToggle = tog;

         if (m_drawOpen)
         {{
            if (m_studioPanel) m_studioPanel.visible = false;
            return;
         }}

         if (!m_studioPanel) buildStudioPausePanel();
         if (m_studioPanel)
         {{
            m_studioPanel.visible = !m_studioHidden;
            if (m_studioPanel.parent) m_studioPanel.parent.setChildIndex(m_studioPanel, m_studioPanel.parent.numChildren - 1);
         }}
         if (m_studioHidden) return;

         var dx:int = int(pi.dx || 0);
         var dy:int = int(pi.dy || 0);
         var ok:Boolean = Boolean(pi.ok);
         if (dy != 0 && dy != m_studioPrevDy)
         {{
            m_studioSelRow = (m_studioSelRow + (dy > 0 ? 1 : -1) + 7) % 7;
            refreshStudioMenuText();
         }}
         if (dx != 0 && dx != m_studioPrevDx && m_studioSelRow < 5)
         {{
            activateStudioRow(m_studioSelRow, dx > 0 ? 1 : -1);
         }}
         if (ok && !m_studioPrevOk)
         {{
            activateStudioRow(m_studioSelRow, 1);
         }}
         m_studioPrevDx = dx;
         m_studioPrevDy = dy;
         m_studioPrevOk = ok;
      }}

      // --- Interactive 2D -> Live 3D Stage Draw Editor ---
      private function openDraw3DEditor() : void
      {{
         var ovRoot:* = (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dOverlayRoot"")) ? m_glbRoot[""__mesh3dOverlayRoot""] : null;
         if (!ovRoot) return;
         m_drawOpen = true;
         if (m_studioPanel) m_studioPanel.visible = false;
         if (m_drawOverlay)
         {{
            m_drawOverlay.visible = true;
            ovRoot.setChildIndex(m_drawOverlay, ovRoot.numChildren - 1);
            redrawBlueprint();
            return;
         }}

         var sprCls:Class = flash.utils.getDefinitionByName(""flash.display.Sprite"") as Class;
         var meCls:Class = flash.utils.getDefinitionByName(""flash.events.MouseEvent"") as Class;

         var ov:* = new sprCls();
         ov.scaleX = 640.0 / 960.0;
         ov.scaleY = 360.0 / 540.0;
         ov.graphics.beginFill(0x070B16, 0.94);
         ov.graphics.drawRect(0, 0, 960, 540);
         ov.graphics.endFill();

         var barTitle:* = makeStudioLabel(""DRAW 3D STAGE EDITOR  (Drag boxes | Click ledges/spawns)"", 13, 0x93C5FD, 480, 22, true, ""left"");
         barTitle.x = 16; barTitle.y = 10;
         ov.addChild(barTitle);

         m_drawToolBtns = [];
         for (var ti:int = 0; ti < DRAW_TOOLS.length; ti++)
         {{
            var tb:* = new sprCls();
            tb.name = ""t"" + ti;
            tb.x = 16 + ti * 86;
            tb.y = 38;
            tb.buttonMode = true;
            tb.addEventListener(meCls.CLICK, onDrawToolClick);
            var tLbl:* = makeStudioLabel(DRAW_TOOLS[ti], 11, 0xF8FAFC, 78, 20, true, ""center"");
            tLbl.y = 4;
            tb.addChild(tLbl);
            ov.addChild(tb);
            m_drawToolBtns.push(tb);
         }}

         var actions:Array = [
            {{ id:""undo"", label:""Undo"", col:0x475569, x:468, w:68 }},
            {{ id:""clear"", label:""Clear"", col:0x991B1B, x:544, w:68 }},
            {{ id:""reset"", label:""Reset BF"", col:0x334155, x:620, w:84 }},
            {{ id:""apply"", label:""Apply 3D & Save"", col:0x16A34A, x:712, w:136 }},
            {{ id:""cancel"", label:""Cancel"", col:0x64748B, x:858, w:78 }}
         ];
         for (var ai:int = 0; ai < actions.length; ai++)
         {{
            var act:Object = actions[ai];
            var bw:Number = Number(act.w);
            var ab:* = new sprCls();
            ab.name = String(act.id);
            ab.x = act.x; ab.y = 38; ab.buttonMode = true;
            ab.graphics.beginFill(act.col, 0.95);
            ab.graphics.drawRoundRect(0, 0, bw, 24, 6, 6);
            ab.graphics.endFill();
            var aLbl:* = makeStudioLabel(act.label, 11, 0xFFFFFF, bw, 20, true, ""center"");
            aLbl.y = 4;
            ab.addChild(aLbl);
            ab.addEventListener(meCls.CLICK, onDrawActionClick);
            ov.addChild(ab);
         }}

         var canvas:* = new sprCls();
         canvas.x = 30;
         canvas.y = 74;
         canvas.addEventListener(meCls.MOUSE_DOWN, onDrawMouseDown);
         canvas.addEventListener(meCls.MOUSE_MOVE, onDrawMouseMove);
         canvas.addEventListener(meCls.MOUSE_UP, onDrawMouseUp);
         ov.addChild(canvas);
         m_drawCanvas = canvas;

         ovRoot.addChild(ov);
         m_drawOverlay = ov;
         redrawBlueprint();
      }}

      private function closeDraw3DEditor(apply:Boolean) : void
      {{
         m_drawOpen = false;
         m_drawDrag = false;
         if (m_drawOverlay) m_drawOverlay.visible = false;
         if (apply)
         {{
            applySquiggleSettings(true);
         }}
      }}

      private function screenToSsf2X(cx:Number) : Number {{ return (cx - 450) * (640.0 / 900.0); }}
      private function screenToSsf2Y(cy:Number) : Number {{ return (cy - 245) * (380.0 / 440.0); }}
      private function ssf2ToScreenX(sx:Number) : Number {{ return 450 + sx * (900.0 / 640.0); }}
      private function ssf2ToScreenY(sy:Number) : Number {{ return 245 + sy * (440.0 / 380.0); }}

      private function onDrawMouseDown(e:*) : void
      {{
         var sx:Number = Math.round(screenToSsf2X(m_drawCanvas.mouseX) / 4) * 4;
         var sy:Number = Math.round(screenToSsf2Y(m_drawCanvas.mouseY) / 4) * 4;
         if (m_drawTool == 0 || m_drawTool == 1)
         {{
            m_drawDrag = true;
            m_drawX0 = m_drawX1 = sx;
            m_drawY0 = m_drawY1 = sy;
         }}
         else if (m_drawTool == 2 || m_drawTool == 3)
         {{
            m_drawLedges.push({{ x:sx, y:sy, right:(m_drawTool == 3) }});
            redrawBlueprint();
         }}
         else if (m_drawTool == 4)
         {{
            if (m_drawSpawns.length >= 4) m_drawSpawns.shift();
            m_drawSpawns.push({{ x:sx, y:sy }});
            redrawBlueprint();
         }}
      }}

      private function onDrawMouseMove(e:*) : void
      {{
         if (!m_drawDrag) return;
         m_drawX1 = Math.round(screenToSsf2X(m_drawCanvas.mouseX) / 4) * 4;
         m_drawY1 = Math.round(screenToSsf2Y(m_drawCanvas.mouseY) / 4) * 4;
         redrawBlueprint();
      }}

      private function onDrawMouseUp(e:*) : void
      {{
         if (!m_drawDrag) return;
         m_drawDrag = false;
         var x0:Number = Math.min(m_drawX0, m_drawX1);
         var x1:Number = Math.max(m_drawX0, m_drawX1);
         var y0:Number = Math.min(m_drawY0, m_drawY1);
         var y1:Number = Math.max(m_drawY0, m_drawY1);
         if (x1 - x0 >= 16)
         {{
            if (m_drawTool == 0)
            {{
               m_drawSolids.push({{ x0:x0, y0:y0, x1:x1, y1:Math.max(y0 + 20, y1) }});
            }}
            else if (m_drawTool == 1 && m_drawPlats.length < 8)
            {{
               m_drawPlats.push({{ x0:x0, y0:y0, x1:x1, y1:Math.max(y0 + 14, y1) }});
            }}
         }}
         redrawBlueprint();
      }}

      private function redrawBlueprint() : void
      {{
         if (!m_drawCanvas) return;
         var ti:int = 0;
         for (ti = 0; ti < m_drawToolBtns.length; ti++)
         {{
            var tb:* = m_drawToolBtns[ti];
            var on:Boolean = (ti == m_drawTool);
            tb.graphics.clear();
            tb.graphics.beginFill(on ? 0x2563EB : 0x1E293B, 0.95);
            tb.graphics.lineStyle(1, on ? 0x93C5FD : 0x334155, 1);
            tb.graphics.drawRoundRect(0, 0, 78, 24, 6, 6);
            tb.graphics.endFill();
         }}

         var g:* = m_drawCanvas.graphics;
         g.clear();
         g.beginFill(0x0F172A, 0.96);
         g.lineStyle(2, 0x334155, 1);
         g.drawRect(0, 0, 900, 440);
         g.endFill();

         // Grid lines
         g.lineStyle(1, 0x1E293B, 0.8);
         for (var gx:int = 45; gx < 900; gx += 45) {{ g.moveTo(gx, 0); g.lineTo(gx, 440); }}
         for (var gy:int = 44; gy < 440; gy += 44) {{ g.moveTo(0, gy); g.lineTo(900, gy); }}
         // Center axes
         g.lineStyle(1, 0x3B82F6, 0.35);
         g.moveTo(450, 0); g.lineTo(450, 440);
         g.moveTo(0, ssf2ToScreenY(62)); g.lineTo(900, ssf2ToScreenY(62));

         // Solid blocks (royal blue)
         var i:int = 0;
         for (i = 0; i < m_drawSolids.length; i++)
         {{
            var sb:Object = m_drawSolids[i];
            g.beginFill(0x1D4ED8, 0.85);
            g.lineStyle(2, 0x000000, 1);
            g.drawRect(ssf2ToScreenX(sb.x0), ssf2ToScreenY(sb.y0), ssf2ToScreenX(sb.x1) - ssf2ToScreenX(sb.x0), ssf2ToScreenY(sb.y1) - ssf2ToScreenY(sb.y0));
            g.endFill();
         }}
         // Soft platforms (cyan)
         for (i = 0; i < m_drawPlats.length; i++)
         {{
            var pb:Object = m_drawPlats[i];
            g.beginFill(0x06B6D4, 0.85);
            g.lineStyle(2, 0x000000, 1);
            g.drawRect(ssf2ToScreenX(pb.x0), ssf2ToScreenY(pb.y0), ssf2ToScreenX(pb.x1) - ssf2ToScreenX(pb.x0), Math.max(10, ssf2ToScreenY(pb.y1) - ssf2ToScreenY(pb.y0)));
            g.endFill();
         }}
         // Ledges (orange triangles)
         for (i = 0; i < m_drawLedges.length; i++)
         {{
            var lg:Object = m_drawLedges[i];
            var lx:Number = ssf2ToScreenX(lg.x);
            var ly:Number = ssf2ToScreenY(lg.y);
            g.beginFill(0xF97316, 1);
            g.lineStyle(1, 0xFFFFFF, 1);
            g.drawCircle(lx, ly, 6);
            g.endFill();
         }}
         // Spawns (green circles)
         for (i = 0; i < m_drawSpawns.length; i++)
         {{
            var sp:Object = m_drawSpawns[i];
            g.beginFill(0x22C55E, 1);
            g.lineStyle(2, 0xFFFFFF, 1);
            g.drawCircle(ssf2ToScreenX(sp.x), ssf2ToScreenY(sp.y), 8);
            g.endFill();
         }}
         // Active drag preview
         if (m_drawDrag)
         {{
            var px0:Number = ssf2ToScreenX(Math.min(m_drawX0, m_drawX1));
            var py0:Number = ssf2ToScreenY(Math.min(m_drawY0, m_drawY1));
            var px1:Number = ssf2ToScreenX(Math.max(m_drawX0, m_drawX1));
            var py1:Number = ssf2ToScreenY(Math.max(m_drawY0, m_drawY1));
            g.beginFill(m_drawTool == 0 ? 0x3B82F6 : 0x22D3EE, 0.45);
            g.lineStyle(2, 0xFFFFFF, 0.9);
            g.drawRect(px0, py0, px1 - px0, Math.max(10, py1 - py0));
            g.endFill();
         }}
      }}

      private function disposeSquiggleStudio() : void
      {{
         try {{ if (m_studioPanel && m_studioPanel.parent) m_studioPanel.parent.removeChild(m_studioPanel); }} catch (e1:*) {{}}
         try {{ if (m_drawOverlay && m_drawOverlay.parent) m_drawOverlay.parent.removeChild(m_drawOverlay); }} catch (e2:*) {{}}
         m_studioPanel = null;
         m_drawOverlay = null;
         m_drawCanvas = null;
         m_drawOpen = false;
         m_studioInited = false;
      }}

      private function postCameraSync() : void
      {{
         if (m_disposed) return;
         updateMugenCamera(false);
         var cam:* = safeGetCamera();
         if (!cam) return;
         var camMC:* = cam.getMC();
         var camX:Number = camMC ? camMC.x : 0;
         var camY:Number = camMC ? camMC.y : 0;
         var mid:* = this.getMidground();
         var root:* = mid && mid.parent ? mid.parent : mid;
         if (root && root.hasParallaxLayers && (camX != m_lastSyncCamX || camY != m_lastSyncCamY))
         {{
            m_lastSyncCamX = camX;
            m_lastSyncCamY = camY;
            syncWorldLayers(false);
         }}
         if (m_gml)
         {{
            m_gml.reRenderParallax(camX, camY);
         }}
         renderGlb3D();
      }}

      private function updateMugenCamera(snap:Boolean) : void
      {{
         // Handled natively by Vcam via minZoomHeight, width/height, lockZoom, and camBounds so we never fight Vcam.followTargets().
      }}

      private function updateMugenCornerWalls() : void
      {{
         if (m_useAether) return;
         var cfg:Object = StagePackRuntime.config;
         if (!cfg || !cfg.mugenCamera) return;
         var mc:Object = cfg.mugenCamera;
         var wallL:Number = Number(mc.wallLeft);
         var wallR:Number = Number(mc.wallRight);
         if (isNaN(wallL) || isNaN(wallR) || wallL >= wallR) return;

         var chars:Array = safeGetCharacters();
         var i:int = 0;
         for (i = 0; i < chars.length; i++)
         {{
            var ch:* = chars[i];
            if (!ch) continue;
            var cx:Number = 0;
            var vx:Number = 0;
            var dmg:Number = 0;
            try
            {{
               cx = Number(ch.getX());
               vx = Number(ch.getXSpeed());
               dmg = Number(ch.getDamage());
            }}
            catch (e:*)
            {{
               continue;
            }}
            if (isNaN(cx) || isNaN(vx)) continue;

            // Left invisible MUGEN corner barrier (KoF Stadium style: normal hits bounce, huge KO hits break through)
            if (cx < wallL && cx > wallL - 55)
            {{
               var breakL:Boolean = (vx <= -17.5) || (vx <= -13.0 && dmg >= 90);
               if (breakL)
               {{
                  try
                  {{
                     var camL:* = safeGetCamera();
                     if (camL && camL.shake is Function) camL.shake(4);
                  }}
                  catch (e2:*) {{}}
                  ch.setX(wallL - 60);
               }}
               else
               {{
                  ch.setX(wallL);
                  if (vx < -4.5) ch.setXSpeed(-vx * 0.55, true);
                  else if (vx < 0) ch.setXSpeed(0, true);
               }}
            }}
            // Right invisible MUGEN corner barrier
            else if (cx > wallR && cx < wallR + 55)
            {{
               var breakR:Boolean = (vx >= 17.5) || (vx >= 13.0 && dmg >= 90);
               if (breakR)
               {{
                  try
                  {{
                     var camR:* = safeGetCamera();
                     if (camR && camR.shake is Function) camR.shake(4);
                  }}
                  catch (e3:*) {{}}
                  ch.setX(wallR + 60);
               }}
               else
               {{
                  ch.setX(wallR);
                  if (vx > 4.5) ch.setXSpeed(-vx * 0.55, true);
                  else if (vx > 0) ch.setXSpeed(0, true);
               }}
            }}
         }}
      }}

      private function enforceLockedCameraZoom() : void
      {{
         var cfg:Object = StagePackRuntime.config;
         if (!cfg || !cfg.camera || !cfg.camera.lockZoom) return;
         var cam:* = safeGetCamera();
         if (!cam || cam.getMode() != 0) return;
         var camMC:* = cam.getMC();
         if (camMC && camMC.width > Number(cfg.camera.width) + 0.5)
         {{
            camMC.width = Number(cfg.camera.width);
            camMC.height = Number(cfg.camera.height);
         }}
      }}

      private function syncWorldLayers(advanceTick:Boolean) : void
      {{
         var mid:* = this.getMidground();
         var root:* = mid && mid.parent ? mid.parent : mid;
         if (!root || !root.worldLayers)
         {{
            return;
         }}
         var camX:Number = 0;
         var camY:Number = 0;
         var cam:* = safeGetCamera();
         var camMC:* = cam ? cam.getMC() : null;
         if (camMC)
         {{
            camX = camMC.x;
            camY = camMC.y;
         }}
         var i:int = 0;
         for (i = 0; i < root.worldLayers.length; i++)
         {{
            var s:Object = root.worldLayers[i];
            if (!s) continue;
            var isDynamic:Boolean = (s.total > 1) || (s.parX != 0) || (s.parY != 0) || (s.autoX != 0) || (s.autoY != 0) || (s.sinAx != 0) || (s.sinAy != 0) || s.tileX || s.tileY;
            if (!isDynamic) continue;
            if (advanceTick)
            {{
               s.scrollX += s.autoX;
               s.scrollY += s.autoY;
               s.sinTick++;
               if (s.total > 1 && s.ticks < 900000)
               {{
                  s.tick++;
                  var effTicks:int = m_lowQuality ? (int(s.ticks) * 2) : int(s.ticks);
                  if (s.tick >= effTicks)
                  {{
                     s.tick = 0;
                     s.frame = (s.frame + 1) % s.total;
                     if (s.tileShape != null)
                     {{
                        root.redrawTiledLayer(s);
                     }}
                     else if (s.bmp)
                     {{
                        var nextBmd:* = root.getWorldFrame(s, s.frame);
                        if (nextBmd && s.bmp.bitmapData != nextBmd)
                        {{
                           s.bmp.bitmapData = nextBmd;
                        }}
                     }}
                  }}
               }}
            }}
            var sinOffX:Number = (s.sinAx != 0 && s.sinPx != 0) ? (s.sinAx * Math.sin(((s.sinTick * 2.0 + s.sinPhx) / s.sinPx) * Math.PI * 2.0)) : 0;
            var sinOffY:Number = (s.sinAy != 0 && s.sinPy != 0) ? (s.sinAy * Math.sin(((s.sinTick * 2.0 + s.sinPhy) / s.sinPy) * Math.PI * 2.0)) : 0;
            var ax:Number = s.baseX + camX * s.parX + s.scrollX + sinOffX;
            var ay:Number = s.baseY + camY * s.parY + s.scrollY + sinOffY;
            var nx:Number = ax;
            if (s.tileX)
            {{
               var spanW:Number = s.fw * s.sx;
               if (spanW > 0)
               {{
                  var remX:Number = ((ax - camX) % spanW + spanW) % spanW;
                  nx = camX + remX - spanW;
               }}
            }}
            if (Math.abs(s.holder.x - nx) > 0.01) s.holder.x = nx;
            var ny:Number = ay;
            if (s.tileY)
            {{
               var spanH:Number = s.fh * s.sy;
               if (spanH > 0)
               {{
                  var remY:Number = ((ay - camY) % spanH + spanH) % spanH;
                  ny = camY + remY - spanH;
               }}
            }}
            if (Math.abs(s.holder.y - ny) > 0.01) s.holder.y = ny;
         }}
      }}

      private function stepGlbAnim() : void
      {{
         var cfg:Object = StagePackRuntime.config;
         if (!cfg || !cfg.glbModel || !cfg.glbModel.animated) return;
         m_glbAnimTime += 1.0 / 30.0;
         m_glbAnimTick++;
         try
         {{
            var hasGlb3d:Boolean = Boolean(m_s3dCls && m_glbHandle > 0);
            if (hasGlb3d && cfg.glbModel.relPath && (""setAnimTime"" in m_s3dCls))
            {{
               m_s3dCls.setAnimTime(m_glbHandle, m_glbAnimTime);
               // Full 30 FPS whenever camera moves (renderGlb3D checks camX/Y/W/H); steady-camera water/shimmer at 15 FPS halves GPU readbacks!
               if ((m_glbAnimTick & 1) == 0) m_glbAnimDirty = true;
            }}
            if (hasGlb3d && cfg.glbModel.studioMode)
            {{
               stepSquiggleStudioAnim();
               if (m_studioHueMode > 0 || m_studioLayout == 2) m_glbAnimDirty = true;
            }}
            if (cfg.glbModel.stageBuilder)
            {{
               if (m_lastStudioFxMode != m_studioFxMode)
               {{
                  applyStudioFloorFx();
                  m_lastStudioFxMode = m_studioFxMode;
               }}
               if (m_studioHueMode > 0)
               {{
                  m_studioHueDeg = (m_studioHueDeg + 0.28) % 360;
                  if (m_studioHueMode == 1 || m_studioHueMode == 3) setStageTintHex(hsvToRgbHex(m_studioHueDeg, 0.88, 0.92));
                  if (m_studioHueMode == 2 || m_studioHueMode == 3) setBackdropColor(hsvToRgbHex((m_studioHueDeg + 180) % 360, 0.58, 0.86));
                  if (hasGlb3d) m_glbAnimDirty = true;
               }}
               if (m_sbMovers && m_sbMovers.length > 0)
               {{
                  for (var mvi:int = 0; mvi < m_sbMovers.length; mvi++)
                  {{
                     var mv:Object = m_sbMovers[mvi];
                     var mdir:Number = mv.reverse ? -1.0 : 1.0;
                     var ang:Number = m_glbAnimTime * Number(mv.speed || 0.9) * mdir + Number(mv.phase || 0);
                     var amp:Number = Number(mv.amp || 90);
                     var ampY:Number = Number(mv.ampY || amp);
                     var mease:String = String(mv.ease || ""sine"");
                     var dxSsf2:Number = 0; var dySsf2:Number = 0;
                     if (mv.mode == ""horiz"") dxSsf2 = sbMotionWave(ang, mease) * amp;
                     else if (mv.mode == ""vert"") dySsf2 = sbMotionWave(ang, mease) * ampY;
                     else if (mv.mode == ""diag"") {{ var mdw:Number = sbMotionWave(ang, mease); dxSsf2 = mdw * amp; dySsf2 = mdw * ampY; }}
                     else if (mv.mode == ""circle"") {{ dxSsf2 = Math.cos(ang) * amp; dySsf2 = Math.sin(ang) * (mv.ampY ? ampY : (amp * 0.65)); }}
                     if (hasGlb3d && (""setCustomBatchOffset"" in m_s3dCls))
                     {{
                        m_s3dCls.setCustomBatchOffset(m_glbHandle, int(mv.shapeId), dxSsf2 / 38.6667, -dySsf2 / 38.6667, 0);
                     }}
                     if (mv.sprite)
                     {{
                        mv.sprite.x = Number(mv.baseX || 0) + dxSsf2;
                        mv.sprite.y = Number(mv.baseY || 0) + dySsf2;
                     }}
                     if (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dMoveCustomShape"") && m_glbRoot[""__mesh3dMoveCustomShape""] is Function)
                     {{
                        m_glbRoot[""__mesh3dMoveCustomShape""](int(mv.shapeId), dxSsf2, dySsf2);
                     }}
                  }}
                  if (hasGlb3d) m_glbAnimDirty = true;
               }}
            }}
            var mps:Array = cfg.glbModel.movingPlats as Array;
            if (hasGlb3d && mps && mps.length > 0 && (""setNodeOffset"" in m_s3dCls))
            {{
               var hazardsOn:Boolean = safeIsHazardsOn();
               var plats:Array = safeGetPlatforms();
               if (!m_glbPlatBaseYs && plats && plats.length > 0)
               {{
                  m_glbPlatBaseYs = [];
                  var bi:int = 0;
                  for (bi = 0; bi < plats.length; bi++)
                  {{
                     m_glbPlatBaseYs.push(plats[bi] ? Number(plats[bi].getY()) : 0);
                  }}
               }}
               var mi:int = 0;
               for (mi = 0; mi < mps.length; mi++)
               {{
                  var mp:Object = mps[mi];
                  var dySsf2:Number = hazardsOn ? (Math.sin(m_glbAnimTime * Number(mp.speed || 0.65) + Number(mp.phase || 0)) * Number(mp.amp || 0)) : 0.0;
                  var dy3d:Number = -dySsf2 * Number(mp.uPerPx || 0.031895);
                  m_s3dCls.setNodeOffset(m_glbHandle, int(mp.nodeIdx), 0.0, dy3d, 0.0);
                  var wantIdx:int = int(mp.platIdx);
                  if (plats && m_glbPlatBaseYs)
                  {{
                     var pi:int = 0;
                     for (pi = 0; pi < plats.length; pi++)
                     {{
                        var pl:* = plats[pi];
                        var pmc:* = pl ? pl.getMC() : null;
                        if (pmc && pmc.hasOwnProperty(""glbPlatIdx"") && int(pmc.glbPlatIdx) == wantIdx)
                        {{
                           pl.setY(Number(m_glbPlatBaseYs[pi]) + dySsf2);
                           break;
                        }}
                     }}
                  }}
               }}
               if (hazardsOn && ((m_glbAnimTick & 1) == 0)) m_glbAnimDirty = true;
            }}
         }}
         catch (ea:*) {{}}
      }}

      private function stepPictoHazards() : void
      {{
         var cfg:Object = StagePackRuntime.config;
         if (!cfg || !cfg.pictoHazards) return;
         var ph:Object = cfg.pictoHazards;
         var modes:Array = ph.modes as Array;
         if (!modes || modes.length == 0) return;

         var mid:* = this.getMidground();
         var root:* = mid && mid.parent ? mid.parent : mid;
         var wls:Array = root ? (root.worldLayers as Array) : null;
         var plats:Array = safeGetPlatforms();

         if (!m_glbPlatBaseYs && plats && plats.length > 0)
         {{
            m_glbPlatBaseYs = [];
            var bi:int = 0;
            for (bi = 0; bi < plats.length; bi++)
            {{
               m_glbPlatBaseYs.push(plats[bi] ? Number(plats[bi].getY()) : 0);
            }}
         }}

         if (!m_pictoInitDone)
         {{
            m_pictoInitDone = true;
            m_pictoCooldowns = [0, 0, 0, 0, 0, 0, 0, 0];
            // Hide all hazard sketches & platforms initially
            if (wls)
            {{
               for (var wi:int = 0; wi < wls.length; wi++)
               {{
                  if (wls[wi] && wls[wi].holder) {{ wls[wi].holder.alpha = 0; wls[wi].holder.visible = false; }}
               }}
            }}
         }}

         var hazardsOn:Boolean = safeIsHazardsOn();
         if (!hazardsOn)
         {{
            m_pictoActiveIdx = -1;
            if (wls)
            {{
               for (var hwi:int = 0; hwi < wls.length; hwi++)
               {{
                  if (wls[hwi] && wls[hwi].holder) {{ wls[hwi].holder.alpha = 0; wls[hwi].holder.visible = false; }}
               }}
            }}
            if (plats)
            {{
               for (var hpi:int = 0; hpi < plats.length; hpi++)
               {{
                  var hpl:* = plats[hpi];
                  var hmc:* = hpl ? hpl.getMC() : null;
                  if (hmc && hmc.hasOwnProperty(""glbPlatIdx"")) hpl.setY(30000);
               }}
            }}
            return;
         }}

         // Cycle: 10s (300 ticks) active -> 3.5s (105 ticks) blank rest -> next non-repeating random sketch
         var activeTicks:int = int(ph.activeTicks || 300);
         var restTicks:int = int(ph.restTicks || 105);
         m_pictoTick++;
         if (m_pictoActiveIdx < 0)
         {{
            // Start first hazard quickly (after 2s = 60 ticks)
            var waitNeed:int = (m_pictoDeck == null) ? 60 : restTicks;
            if (m_pictoTick >= waitNeed)
            {{
               m_pictoTick = 0;
               if (!m_pictoDeck || m_pictoDeck.length == 0)
               {{
                  m_pictoDeck = [];
                  for (var di:int = 0; di < modes.length; di++) m_pictoDeck.push(di);
                  for (var si:int = m_pictoDeck.length - 1; si > 0; si--)
                  {{
                     var rj:int = int(Math.floor(Math.random() * (si + 1)));
                     var tmp:* = m_pictoDeck[si]; m_pictoDeck[si] = m_pictoDeck[rj]; m_pictoDeck[rj] = tmp;
                  }}
               }}
               m_pictoActiveIdx = int(m_pictoDeck.pop());
            }}
         }}
         else if (m_pictoTick >= activeTicks)
         {{
            m_pictoTick = 0;
            m_pictoActiveIdx = -1;
         }}

         var activeMode:Object = (m_pictoActiveIdx >= 0 && m_pictoActiveIdx < modes.length) ? modes[m_pictoActiveIdx] : null;
         var activeLayerIdx:int = activeMode ? int(activeMode.worldLayerIdx) : -1;
         var activePlatIds:Array = activeMode ? (activeMode.platIndices as Array) : null;

         // Smooth fade in/out of active black-ink sketch layer
         if (wls)
         {{
            for (var li:int = 0; li < wls.length; li++)
            {{
               var entry:Object = wls[li];
               if (!entry || !entry.holder) continue;
               var wantVis:Boolean = (li == activeLayerIdx);
               var a:Number = Number(entry.holder.alpha);
               if (wantVis)
               {{
                  entry.holder.visible = true;
                  if (a < 1.0) entry.holder.alpha = Math.min(1.0, a + 0.08);
               }}
               else if (a > 0.01)
               {{
                  a = Math.max(0.0, a - 0.08);
                  entry.holder.alpha = a;
                  if (a <= 0.01) entry.holder.visible = false;
               }}
               else
               {{
                  entry.holder.visible = false;
               }}
            }}
         }}

         // Activate/deactivate matching SSF2Platforms
         if (plats && m_glbPlatBaseYs)
         {{
            for (var pi:int = 0; pi < plats.length; pi++)
            {{
               var pl:* = plats[pi];
               var pmc:* = pl ? pl.getMC() : null;
               if (!pmc || !pmc.hasOwnProperty(""glbPlatIdx"")) continue;
               var gIdx:int = int(pmc.glbPlatIdx);
               var isOn:Boolean = false;
               if (activePlatIds)
               {{
                  for (var ki:int = 0; ki < activePlatIds.length; ki++)
                  {{
                     if (int(activePlatIds[ki]) == gIdx) {{ isOn = true; break; }}
                  }}
               }}
               pl.setY(isOn ? Number(m_glbPlatBaseYs[pi]) : 30000);
            }}
         }}

         // Apply active hazard physics (wind, spring, fire)
         if (!activeMode) return;
         var chars:Array = safeGetCharacters();
         if (!chars || chars.length == 0) return;
         var ci:int = 0;
         for (ci = 0; ci < m_pictoCooldowns.length; ci++)
         {{
            if (m_pictoCooldowns[ci] > 0) m_pictoCooldowns[ci]--;
         }}

         var windX:Number = Number(activeMode.windX || 0);
         var springs:Array = activeMode.springs as Array;
         var fires:Array = activeMode.fires as Array;

         for (ci = 0; ci < chars.length; ci++)
         {{
            var ch:* = chars[ci];
            if (!ch) continue;
            var cx:Number = 0;
            var cy:Number = 0;
            try {{ cx = Number(ch.getX()); cy = Number(ch.getY()); }} catch (ec:*) {{ continue; }}

            if (windX != 0)
            {{
               try {{ ch.setX(cx + windX); }} catch (ew:*) {{}}
            }}

            if (springs && (ci >= m_pictoCooldowns.length || m_pictoCooldowns[ci] <= 0))
            {{
               for (var spi:int = 0; spi < springs.length; spi++)
               {{
                  var sp:Object = springs[spi];
                  if (cx >= Number(sp.x0) && cx <= Number(sp.x1) && cy >= Number(sp.y0) && cy <= Number(sp.y1))
                  {{
                     try {{ ch.setYSpeed(Number(sp.vy || -13.5)); }} catch (esp:*) {{}}
                     if (ci < m_pictoCooldowns.length) m_pictoCooldowns[ci] = 14;
                     break;
                  }}
               }}
            }}

            if (fires && (ci >= m_pictoCooldowns.length || m_pictoCooldowns[ci] <= 0))
            {{
               for (var fi:int = 0; fi < fires.length; fi++)
               {{
                  var fr:Object = fires[fi];
                  if (cx >= Number(fr.x0) && cx <= Number(fr.x1) && cy >= Number(fr.y0) && cy <= Number(fr.y1))
                  {{
                     try
                     {{
                        ch.setYSpeed(Number(fr.vy || -9.5));
                        ch.addDamage(Number(fr.dmg || 5));
                     }}
                     catch (efr:*) {{}}
                     if (ci < m_pictoCooldowns.length) m_pictoCooldowns[ci] = 22;
                     break;
                  }}
               }}
            }}
         }}
      }}

      override public function update() : void
      {{
         if (m_disposed) return;
         m_qualityTick++;
         if (m_qualityTick % 30 == 0) refreshQualitySetting();
         updateMugenCamera(false);
         updateMugenCornerWalls();
         enforceLockedCameraZoom();
         syncWorldLayers(true);
         stepGlbAnim();
         stepStageBuilderTargets();
         stepPictoHazards();
         if (m_gml)
         {{
            var camX:Number = 0;
            var camY:Number = 0;
            var cam:* = safeGetCamera();
            var camMC:* = cam ? cam.getMC() : null;
            if (camMC)
            {{
               camX = camMC.x;
               camY = camMC.y;
            }}
            m_gml.stepAndDraw(camX, camY);
         }}
         var bgs:Array = this.getCameraBackgrounds();
         if (bgs)
         {{
            var i:int = 0;
            for (i = 0; i < bgs.length; i++)
            {{
               var entry:* = bgs[i];
               var mc:* = entry ? entry.mc : null;
               if (mc && mc.stepAnim is Function)
               {{
                  mc.stepAnim();
               }}
            }}
         }}
      }}
   }}
}}
";

        private static string BuildMainClass(
            string linkageId,
            string guid,
            string embedDecls,
            IReadOnlyList<string> linkages,
            IReadOnlyList<string> musicIds,
            string scriptClassName,
            PortedStageSpec spec,
            IReadOnlyList<string> camBgEntries)
        {
            var musicJson = string.Join(", ", musicIds.Select(id => $"{{id: \"{EscapeAs(id)}\"}}"));
            var movieClipsJson = string.Join(", ", linkages.Select(l => $"\"{EscapeAs(l)}\""));
            var linkageRefs = string.Join(", ", linkages);
            var bgArr = string.Join(",\n            ", camBgEntries);

            return $@"package
{{
   public dynamic class Main extends SSF2Asset
   {{
{embedDecls}
      public static const linkages:Array = [{linkageRefs}];

      public function Main()
      {{
         register(""id"", ""{EscapeAs(linkageId)}"");
         register(""guid"", ""{EscapeAs(guid)}"");
         register(""resources"", {{
            movieclips: [{movieClipsJson}],
            sounds: []
         }});
         register(""music"", [{musicJson}]);
         register(""stage"", {scriptClassName});
         register(""camera"", {{
            x_start: 0,
            y_start: 0,
            x_zoom: 0,
            y_zoom: 0,
            width: 640,
            height: 360,
            minZoomHeight: {spec.MinZoomHeight.ToString("0.##", CultureInfo.InvariantCulture)},
            backgrounds: [
            {bgArr}
            ]
         }});
      }}
   }}
}}
";
        }

        private static string BuildCameraBgClass(string clsName, string stripArrayExpr, PortedCameraLayer layer)
        {
            return string.Format(CultureInfo.InvariantCulture, @"package
{{
   import flash.display.Bitmap;
   import flash.display.BitmapData;
   import flash.display.BlendMode;
   import flash.display.MovieClip;
   import flash.display.Sprite;
   import flash.display.Bitmap;
   import flash.display.BitmapData;
   import flash.geom.Point;
   import flash.geom.Rectangle;
   import flash.utils.getDefinitionByName;

   public dynamic class {0} extends MovieClip
   {{
      private var m_strips:Array = [];
      private var m_holder:Sprite;
      private var m_bmp:Bitmap;
      private var m_bmpLeft:Bitmap;
      private var m_bmpRight:Bitmap;
      private var m_frame:int = 0;
      private var m_tick:int = 0;
      private var m_scrollX:Number = 0;
      private var m_baseX:Number = 0;
      private const m_totalFrames:int = {1};
      private const m_frameW:int = {2};
      private const m_frameH:int = {3};
      private const m_framesPerChunk:int = {4};
      private const m_ticksPerFrame:int = {5};
      private const m_hTile:Boolean = {15};
      public var autoScrollX:Number = {6:0.####};
      public var autoScrollY:Number = {7:0.####};

      public function {0}()
      {{
         super();
         var classes:Array = {8};
         var i:int = 0;
         var inst:*;
         for (i = 0; i < classes.length; i++)
         {{
            inst = new classes[i]();
            if (inst is Bitmap)
            {{
               m_strips.push((inst as Bitmap).bitmapData);
            }}
            else if (inst is BitmapData)
            {{
               m_strips.push(inst as BitmapData);
            }}
         }}
         m_holder = new Sprite();
         m_holder.mouseEnabled = false;
         m_holder.mouseChildren = false;
         if (m_strips.length > 0)
         {{
            var bmd0:BitmapData = m_strips[0] as BitmapData;
            m_bmp = new Bitmap(bmd0, StagePackRuntime.snapMode(), StagePackRuntime.isSmooth());
            m_holder.addChild(m_bmp);
            if ((m_hTile || Math.abs(autoScrollX) > 0.0001) && m_totalFrames <= 1)
            {{
               m_bmpLeft = new Bitmap(bmd0, StagePackRuntime.snapMode(), StagePackRuntime.isSmooth());
               m_bmpLeft.x = -m_frameW;
               m_holder.addChild(m_bmpLeft);
               m_bmpRight = new Bitmap(bmd0, StagePackRuntime.snapMode(), StagePackRuntime.isSmooth());
               m_bmpRight.x = m_frameW;
               m_holder.addChild(m_bmpRight);
            }}
         }}
         if (m_totalFrames > 1)
         {{
            m_holder.scrollRect = new Rectangle(0, 0, m_frameW, m_frameH);
         }}
         m_holder.scaleX = {9:0.####};
         m_holder.scaleY = {10:0.####};
         m_baseX = -{11:0.##} * 0.5 + ({12:0.##});
         m_holder.x = m_baseX;
         m_holder.y = -{13:0.##} * 0.5 + ({14:0.##});
         addChild(m_holder);
      }}

      public function stepAnim() : void
      {{
         if (Math.abs(autoScrollX) > 0.0001)
         {{
            var span:Number = m_frameW * m_holder.scaleX;
            m_scrollX += autoScrollX;
            if (span > 0)
            {{
               m_scrollX = m_scrollX % span;
            }}
            m_holder.x = m_baseX + m_scrollX;
         }}
         if (m_totalFrames <= 1 || !m_bmp)
         {{
            return;
         }}
         m_tick++;
         if (m_tick < m_ticksPerFrame)
         {{
            return;
         }}
         m_tick = 0;
         m_frame = (m_frame + 1) % m_totalFrames;
         var chunkIdx:int = int(m_frame / m_framesPerChunk);
         var localIdx:int = m_frame % m_framesPerChunk;
         if (chunkIdx < m_strips.length && m_bmp.bitmapData != m_strips[chunkIdx])
         {{
            m_bmp.bitmapData = m_strips[chunkIdx] as BitmapData;
         }}
         m_scrollRect.x = localIdx * m_frameW;
         m_scrollRect.y = 0;
         m_scrollRect.width = m_frameW;
         m_scrollRect.height = m_frameH;
         m_holder.scrollRect = m_scrollRect;
      }}
   }}
}}
",
                clsName,
                Math.Max(1, layer.FrameCount),
                Math.Max(1, layer.FrameWidth),
                Math.Max(1, layer.FrameHeight),
                Math.Max(1, layer.FramesPerChunk),
                Math.Max(1, layer.TicksPerFrame),
                layer.AutoScrollX,
                layer.AutoScrollY,
                stripArrayExpr,
                layer.ScaleX,
                layer.ScaleY,
                layer.Width,
                layer.OffsetX,
                layer.Height,
                layer.OffsetY,
                (layer.HorizontalTile || Math.Abs(layer.AutoScrollX) > 0.0001) ? "true" : "false");
        }

        private static string BuildStageClipClass(
            string stageClipName,
            PortedStageSpec spec,
            string? solidEmbed,
            IReadOnlyList<string> platEmbeds,
            IReadOnlyList<string> worldSpriteEmbeds)
        {
            var sb = new StringBuilder();
            sb.AppendLine("package");
            sb.AppendLine("{");
            sb.AppendLine("   import flash.display.Bitmap;");
            sb.AppendLine("   import flash.display.BitmapData;");
            sb.AppendLine("   import flash.display.MovieClip;");
            sb.AppendLine("   import flash.display.Shape;");
            sb.AppendLine("   import flash.display.Sprite;");
            sb.AppendLine("   import flash.events.Event;");
            sb.AppendLine("   import flash.geom.Matrix;");
            sb.AppendLine("   import flash.geom.Point;");
            sb.AppendLine("   import flash.geom.Rectangle;");
            sb.AppendLine();
            sb.AppendLine($"   public dynamic class {stageClipName} extends MovieClip");
            sb.AppendLine("   {");
            sb.AppendLine("      public var background:MovieClip;");
            sb.AppendLine("      public var terrain:MovieClip;");
            sb.AppendLine("      public var foreground:MovieClip;");
            sb.AppendLine("      public var worldLayers:Array = [];");
            sb.AppendLine("      private var m_maskClips:Array = [];");
            sb.AppendLine("      private var m_hideTicks:int = 0;");
            sb.AppendLine();
            sb.AppendLine($"      public function {stageClipName}()");
            sb.AppendLine("      {");
            sb.AppendLine("         super();");
            sb.AppendLine("         this.background = new MovieClip();");
            sb.AppendLine("         this.background.name = \"background\";");
            sb.AppendLine("         this.background.mouseEnabled = false;");
            sb.AppendLine("         this.background.mouseChildren = false;");
            sb.AppendLine("         this.addChild(this.background);");
            if (spec.BackdropColorRgb.HasValue)
            {
                sb.AppendLine("         var bd:Shape = new Shape();");
                sb.AppendLine($"         bd.graphics.beginFill(0x{spec.BackdropColorRgb.Value:X6}, 1);");
                sb.AppendLine("         bd.graphics.drawRect(-6000, -6000, 12000, 12000);");
                sb.AppendLine("         bd.graphics.endFill();");
                sb.AppendLine("         this.background.addChild(bd);");
            }
            sb.AppendLine();
            sb.AppendLine("         this.terrain = new MovieClip();");
            sb.AppendLine("         this.terrain.name = \"terrain\";");
            sb.AppendLine("         this.addChild(this.terrain);");
            sb.AppendLine();
            sb.AppendLine("         this.foreground = new MovieClip();");
            sb.AppendLine("         this.foreground.name = \"foreground\";");
            sb.AppendLine("         this.foreground.mouseEnabled = false;");
            sb.AppendLine("         this.foreground.mouseChildren = false;");
            sb.AppendLine("         this.addChild(this.foreground);");
            sb.AppendLine();

            // World sprites (bg + fg)
            for (var i = 0; i < spec.WorldSprites.Count; i++)
            {
                var ws = spec.WorldSprites[i];
                var parent = ws.Foreground ? "this.foreground" : "this.background";
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "         addWorldSprite({0}, {1}, {2:0.##}, {3:0.##}, {4:0.####}, {5:0.####}, {6:0.###}, {7}, {8}, {9}, {10}, {11}, {12:0.####}, {13:0.####}, {14:0.####}, {15:0.####}, {16}, {17});",
                    parent,
                    worldSpriteEmbeds[i],
                    ws.X, ws.Y, ws.ScaleX, ws.ScaleY, ws.Alpha,
                    ws.FrameCount, ws.FrameWidth, ws.FrameHeight, ws.FramesPerChunk, ws.TicksPerFrame,
                    ws.ParallaxX, ws.ParallaxY, ws.AutoScrollX, ws.AutoScrollY,
                    ws.TileX ? "true" : "false", ws.TileY ? "true" : "false"));
            }

            // Camera / Death / SmashBall boundaries on terrain
            AppendBoundBox(sb, "camBoundary", spec.CameraBounds);
            AppendBoundBox(sb, "smashBallBoundary", spec.CameraBounds);
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "         addItemGen({0:0.##}, {1:0.##}, {2:0.##});",
                spec.CameraBounds.X + spec.CameraBounds.Width * 0.22,
                spec.CameraBounds.Y + spec.CameraBounds.Height * 0.22,
                Math.Max(80.0, spec.CameraBounds.Width * 0.56)));
            AppendBoundBox(sb, "deathBoundary", spec.DeathBounds);

            // Solid terrain
            if (solidEmbed != null && spec.SolidTerrainMask != null)
            {
                var m = spec.SolidTerrainMask;
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "         addMaskClip(\"terrain\", Main.{0}, {1:0.##}, {2:0.##}, {3:0.####}, {4:0.####});",
                    solidEmbed, m.X, m.Y, m.ScaleX, m.ScaleY));
            }
            else
            {
                sb.AppendLine("         addFallbackFloor();");
            }

            // Soft platforms
            for (var i = 0; i < spec.SoftPlatformMasks.Count; i++)
            {
                var m = spec.SoftPlatformMasks[i];
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "         addMaskClip(\"platform\", Main.{0}, {1:0.##}, {2:0.##}, {3:0.####}, {4:0.####});",
                    platEmbeds[i], m.X, m.Y, m.ScaleX, m.ScaleY));
            }

            // Ledges
            foreach (var ledge in spec.Ledges)
            {
                var lType = ledge.IsRight ? "r_ledge" : "l_ledge";
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "         addLedge(\"{0}\", {1:0.##}, {2:0.##});",
                    lType, ledge.X, ledge.Y));
            }

            // Spawns
            for (var i = 0; i < spec.Spawns.Count && i < 4; i++)
            {
                var sp = spec.Spawns[i];
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "         addPoint(\"p{0}_start\", {1:0.##}, {2:0.##}, {3});",
                    i + 1, sp.X, sp.Y, sp.FaceLeft ? -1 : 1));
            }

            // Respawns
            for (var i = 0; i < spec.Respawns.Count && i < 4; i++)
            {
                var sp = spec.Respawns[i];
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "         addPoint(\"p{0}_spawn\", {1:0.##}, {2:0.##}, 1);",
                    i + 1, sp.X, sp.Y));
            }

            sb.AppendLine("         this.addEventListener(Event.ENTER_FRAME, onSafetyHide);");
            sb.AppendLine("      }");
            sb.AppendLine();
            sb.AppendLine(@"      private function onSafetyHide(e:Event) : void
      {
         m_hideTicks++;
         if (m_hideTicks >= 2)
         {
            hideCollisionMasks();
            this.removeEventListener(Event.ENTER_FRAME, onSafetyHide);
         }
      }

      public function hideCollisionMasks() : void
      {
         var i:int = 0;
         for (i = 0; i < m_maskClips.length; i++)
         {
            m_maskClips[i].visible = false;
         }
      }

      private function addMaskClip(typeName:String, imgCls:Class, px:Number, py:Number, sx:Number, sy:Number) : void
      {
         var container:MovieClip = new MovieClip();
         container.type = typeName;
         var ground:MovieClip = new MovieClip();
         var bmp:Bitmap = new imgCls() as Bitmap;
         if (bmp)
         {
            bmp.smoothing = false;
            ground.addChild(bmp);
         }
         ground.x = px;
         ground.y = py;
         ground.scaleX = sx;
         ground.scaleY = sy;
         container.ground = ground;
         container.addChild(ground);
         this.terrain.addChild(container);
         m_maskClips.push(ground);
      }

      private function addItemGen(px:Number, py:Number, pw:Number) : void
      {
         var ig:MovieClip = new MovieClip();
         ig.type = ""itemGen"";
         ig.x = px;
         ig.y = py;
         ig.graphics.beginFill(0x00FF00, 1);
         ig.graphics.drawRect(0, 0, pw, 8);
         ig.graphics.endFill();
         ig.visible = false;
         this.terrain.addChild(ig);
      }

      private function addFallbackFloor() : void
      {
         var container:MovieClip = new MovieClip();
         container.type = ""terrain"";
         var ground:MovieClip = new MovieClip();
         ground.graphics.beginFill(0xFFFFFF, 1);
         ground.graphics.drawRect(-180, 60, 360, 24);
         ground.graphics.endFill();
         container.ground = ground;
         container.addChild(ground);
         this.terrain.addChild(container);
         m_maskClips.push(ground);
      }

      private function addLedge(typeName:String, px:Number, py:Number) : void
      {
         var box:MovieClip = new MovieClip();
         box.type = typeName;
         box.x = px;
         box.y = py + 4;
         box.graphics.beginFill(0xFFFFFF, 1);
         box.graphics.drawRect(-14, -10, 28, 28);
         box.graphics.endFill();
         this.terrain.addChild(box);
         m_maskClips.push(box);
      }

      private function addPoint(typeName:String, px:Number, py:Number, dir:int) : void
      {
         var pt:MovieClip = new MovieClip();
         pt.type = typeName;
         pt.name = typeName;
         pt.x = px;
         pt.y = py;
         pt.scaleX = dir;
         this.terrain.addChild(pt);
      }

      private function addWorldSprite(host:MovieClip, classes:Array, px:Number, py:Number, sx:Number, sy:Number, alphaVal:Number, totalFrames:int, fw:int, fh:int, perChunk:int, ticksPerFrame:int, parX:Number, parY:Number, autoX:Number, autoY:Number, tileX:Boolean, tileY:Boolean) : void
      {
         var strips:Array = [];
         var i:int = 0;
         var inst:*;
         for (i = 0; i < classes.length; i++)
         {
            inst = new classes[i]();
            if (inst is Bitmap)
            {
               strips.push((inst as Bitmap).bitmapData);
            }
            else if (inst is BitmapData)
            {
               strips.push(inst as BitmapData);
            }
         }
         if (strips.length == 0)
         {
            return;
         }
         var holder:MovieClip = new MovieClip();
         holder.roaDepth = Number(ws.roaDepth || 0);
         holder.x = px;
         holder.y = py;
         holder.scaleX = sx;
         holder.scaleY = sy;
         holder.alpha = alphaVal;
         holder.mouseEnabled = false;
         holder.mouseChildren = false;
         var entry:Object = {
            holder: holder,
            bmp: null,
            tileShape: null,
            strips: strips,
            frames: null,
            frame: 0,
            tick: 0,
            total: totalFrames,
            fw: fw,
            fh: fh,
            perChunk: perChunk,
            ticks: ticksPerFrame,
            baseX: px,
            baseY: py,
            sx: sx,
            sy: sy,
            parX: parX,
            parY: parY,
            autoX: autoX,
            autoY: autoY,
            scrollX: 0,
            scrollY: 0,
            tileX: tileX,
            tileY: tileY
         };
         if (!tileX && !tileY)
         {
            var bmp:Bitmap = new Bitmap(strips[0] as BitmapData, StagePackRuntime.snapMode(), StagePackRuntime.isSmooth());
            holder.addChild(bmp);
            entry.bmp = bmp;
            if (totalFrames > 1)
            {
               holder.scrollRect = new Rectangle(0, 0, fw, fh);
            }
         }
         else
         {
            var frames:Array = [];
            var bmd0:BitmapData = strips[0] as BitmapData;
            if (totalFrames <= 1 && bmd0 && bmd0.width == fw && bmd0.height == fh)
            {
               frames.push(bmd0);
            }
            else
            {
               var f:int = 0;
               for (f = 0; f < totalFrames; f++)
               {
                  var cIdx:int = int(f / perChunk);
                  var lIdx:int = f % perChunk;
                  if (cIdx < strips.length)
                  {
                     var fb:BitmapData = new BitmapData(fw, fh, true, 0);
                     fb.copyPixels(strips[cIdx] as BitmapData, new Rectangle(lIdx * fw, 0, fw, fh), new Point(0, 0));
                     frames.push(fb);
                  }
               }
            }
            var ts:Shape = new Shape();
            holder.addChild(ts);
            entry.tileShape = ts;
            entry.frames = frames;
            redrawTiledLayer(entry);
         }
         worldLayers.push(entry);
         host.addChild(holder);
      }

      public function getWorldFrame(s:Object, frameIdx:int) : BitmapData
      {{
         if (!s || !s.frames) return null;
         var total:int = Math.max(1, int(s.total || 1));
         var f:int = ((frameIdx % total) + total) % total;
         var cached:BitmapData = s.frames[f] as BitmapData;
         if (cached) return cached;
         var ci:int = int(f / Math.max(1, int(s.perChunk || 1)));
         var li:int = f % Math.max(1, int(s.perChunk || 1));
         if (!s.strips || ci >= s.strips.length) return null;
         var sheet:BitmapData = s.strips[ci] as BitmapData;
         if (!sheet) return null;
         var fw:int = Math.max(1, int(s.fw || 1));
         var fh:int = Math.max(1, int(s.fh || 1));
         var fb:BitmapData = new BitmapData(fw, fh, true, 0);
         fb.copyPixels(sheet, new Rectangle(li * fw, 0, fw, fh), new Point(0, 0));
         s.frames[f] = fb;
         return fb;
      }}

      public function redrawTiledLayer(entry:Object) : void
      {
         if (!entry || !entry.tileShape || !entry.frames || entry.frames.length == 0)
         {
            return;
         }
         var idx:int = entry.frame % entry.frames.length;
         if (!entry.tileShapes)
         {
            var padX:Number = entry.tileX ? (Math.ceil(960.0 / Math.max(1, entry.fw)) * entry.fw) : 0;
            var padY:Number = entry.tileY ? (Math.ceil(640.0 / Math.max(1, entry.fh)) * entry.fh) : 0;
            var rx:Number = entry.tileX ? -padX : 0;
            var ry:Number = entry.tileY ? -padY : 0;
            var rw:Number = entry.tileX ? (padX * 2 + entry.fw) : entry.fw;
            var rh:Number = entry.tileY ? (padY * 2 + entry.fh) : entry.fh;
            var shapes:Array = [];
            var k:int = 0;
            for (k = 0; k < entry.frames.length; k++)
            {
               var bmd:BitmapData = entry.frames[k] as BitmapData;
               var sh:Shape = (k == 0) ? (entry.tileShape as Shape) : new Shape();
               if (k > 0 && entry.tileShape.parent) entry.tileShape.parent.addChild(sh);
               if (bmd)
               {
                  var fillBmd:BitmapData = bmd;
                  var fillMat:Matrix = null;
                  if (entry.tileX && !entry.tileY)
                  {
                     // Pad 1px transparent top/bottom so beginBitmapFill(repeat=true) never wraps bottom pixels into top edge at fractional zoom
                     var padY_bmd:BitmapData = new BitmapData(bmd.width, bmd.height + 2, true, 0);
                     padY_bmd.copyPixels(bmd, bmd.rect, new Point(0, 1));
                     fillBmd = padY_bmd;
                     fillMat = new Matrix(1, 0, 0, 1, 0, -1);
                  }
                  else if (!entry.tileX && entry.tileY)
                  {
                     var padX_bmd:BitmapData = new BitmapData(bmd.width + 2, bmd.height, true, 0);
                     padX_bmd.copyPixels(bmd, bmd.rect, new Point(1, 0));
                     fillBmd = padX_bmd;
                     fillMat = new Matrix(1, 0, 0, 1, -1, 0);
                  }
                  var g:* = sh.graphics;
                  g.clear();
                  g.beginBitmapFill(fillBmd, fillMat, true, false);
                  g.drawRect(rx, ry, rw, rh);
                  g.endFill();
               }
               sh.visible = (k == idx);
               shapes.push(sh);
            }
            entry.tileShapes = shapes;
            return;
         }
         for (var si:int = 0; si < entry.tileShapes.length; si++)
         {
            entry.tileShapes[si].visible = (si == idx);
         }
      }");
            sb.AppendLine("   }");
            sb.AppendLine("}");
            return sb.ToString();
        }

        private static void AppendBoundBox(StringBuilder sb, string name, RectD rect)
        {
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "         var {0}:MovieClip = new MovieClip(); {0}.name = \"{0}\"; {0}.x = {1:0.##}; {0}.y = {2:0.##}; " +
                "{0}.graphics.beginFill(0, 0); {0}.graphics.drawRect(0, 0, {3:0.##}, {4:0.##}); {0}.graphics.endFill(); " +
                "this.terrain.addChild({0}); this.terrain.{0} = {0};",
                name, rect.X, rect.Y, rect.Width, rect.Height));
        }

        private static string BuildStageScriptClass(string scriptClassName, PortedStageSpec spec)
        {
            return $@"package
{{
   public class {scriptClassName} extends SSF2Stage
   {{
      private var m_gml:RoaGmlVm = null;
      private var m_lastSyncCamX:Number = NaN;
      private var m_lastSyncCamY:Number = NaN;
      private var m_mugenCamInit:Boolean = false;
      private var m_mugenCamX:Number = 0;
      private var m_mugenCamY:Number = 0;
      private var m_mugenCamW:Number = 640;
      private var m_mugenCamH:Number = 360;
      private var m_lowQuality:Boolean = false;
      private var m_qualityTick:int = 0;
      private var m_useAether:Boolean = false;
      private var m_glbCtx:* = null;
      private var m_s3dCls:Class = null;
      private var m_glbHandle:int = -1;
      private var m_glbBmd:BitmapData = null;
      private var m_glbBmp:Bitmap = null;
      private var m_vidNc:* = null;
      private var m_vidNs:* = null;
      private var m_vidObj:* = null;
      private var m_vidFreezeBmd:BitmapData = null;
      private var m_vidFreezeBmp:Bitmap = null;
      private var m_vidDuration:Number = 0;
      private var m_vidLoopGuard:int = 0;
      private var m_vidSnapshotTick:int = 0;
      private var m_vidFrozenLowQ:Boolean = false;
      private var m_vidSeeking:Boolean = false;
      private var m_vidLowGpu:Boolean = false;
      private var m_glbAnimTick:int = 0;
      private var m_studioInited:Boolean = false;
      private var m_studioLayout:int = 0;
      private var m_studioStageCol:int = 0;
      private var m_studioBgCol:int = 0;
      private var m_studioHueMode:int = 0;
      private var m_studioFxMode:int = 0;
      private var m_lastStudioFxMode:int = -1;
      private var m_sbReplaceSprites:Array = [];
      private var m_studioHueDeg:Number = 0;
      private var m_studioHidden:Boolean = false;
      private var m_studioSelRow:int = 0;
      private var m_studioPrevDx:int = 0;
      private var m_studioPrevDy:int = 0;
      private var m_studioPrevOk:Boolean = false;
      private var m_studioPrevToggle:Boolean = false;
      private var m_studioPanel:* = null;
      private var m_studioRowLabels:Array = [];
      private var m_studioRowBgs:Array = [];
      private var m_drawOpen:Boolean = false;
      private var m_drawOverlay:* = null;
      private var m_drawCanvas:* = null;
      private var m_drawTool:int = 0;
      private var m_drawToolBtns:Array = [];
      private var m_drawSolids:Array = [];
      private var m_drawPlats:Array = [];
      private var m_drawLedges:Array = [];
      private var m_drawSpawns:Array = [];
      private var m_drawDrag:Boolean = false;
      private var m_drawX0:Number = 0;
      private var m_drawY0:Number = 0;
      private var m_drawX1:Number = 0;
      private var m_drawY1:Number = 0;
      private var m_studioPlatBaseX:Array = null;
      private var m_studioPlatBaseY:Array = null;
      private var m_sbMovers:Array = [];

      public function {scriptClassName}(api:*) : void
      {{
         super(api);
      }}

      private function safeGetCamera() : *
      {{
         try {{ return SSF2API.getCamera(); }}
         catch (e:*) {{ return null; }}
      }}

      private function safeIsHazardsOn() : Boolean
      {{
         try {{ return SSF2API.isHazardsOn(); }}
         catch (e:*) {{ return false; }}
      }}

      private function safeGetPlatforms() : Array
      {{
         try {{ return SSF2API.getPlatforms() || []; }}
         catch (e:*) {{ return []; }}
      }}

      private function safeGetCharacters() : Array
      {{
         try {{ return SSF2API.getCharacters() || []; }}
         catch (e:*) {{ return []; }}
      }}

      private function refreshQualitySetting() : void
      {{
         try
         {{
            var qs:Object = SSF2API.getQualitySettings();
            if (qs && (qs.stage_effects == ""disabled"" || qs.stage_effects === false))
            {{
               m_lowQuality = true;
               return;
            }}
         }}
         catch (e:*) {{}}
         m_lowQuality = false;
      }}

      override public function dispose() : void
      {{
         __dispose();
         try {{ super.dispose(); }} catch (e:*) {{}}
      }}

      override public function __dispose() : void
      {{
         m_disposed = true;
         m_gml = null;
         try
         {{
            if (m_glbRoot)
            {{
               m_glbRoot.onPostCameraSync = null;
               if (m_glbRoot.disposeStageListeners is Function) m_glbRoot.disposeStageListeners();
            }}
         }}
         catch (eR0:*) {{}}
         disposeGlb3D();
         try
         {{
            var mid:* = this.getMidground();
            var root:* = mid && mid.parent ? mid.parent : mid;
            if (root && root.disposeStageListeners is Function)
            {{
               root.disposeStageListeners();
            }}
         }}
         catch (e:*) {{}}
         try {{ super.__dispose(); }} catch (e:*) {{}}
      }}

      override public function initialize() : void
      {{
         var mid:* = this.getMidground();
         var root:* = mid && mid.parent ? mid.parent : mid;
         if (root && root.hideCollisionMasks is Function)
         {{
            root.hideCollisionMasks();
         }}
         refreshQualitySetting();
         var cfg:Object = StagePackRuntime.config;
         var useAether:Boolean = Boolean(cfg && cfg.forceAether) || safeIsHazardsOn();
         m_useAether = useAether;
         if (root && root.activateLayout is Function && cfg && cfg.aetherLayout)
         {{
            root.activateLayout(useAether);
            var plats:Array = safeGetPlatforms();
            var inactiveTag:String = useAether ? ""basic"" : ""aether"";
            var i:int = 0;
            for (i = 0; i < plats.length; i++)
            {{
               var pl:* = plats[i];
               var pmc:* = pl ? pl.getMC() : null;
               if (pmc && pmc.layoutTag == inactiveTag)
               {{
                  pl.setY(30000);
               }}
            }}
            if (useAether && cfg.aetherLayout.spawns && cfg.aetherLayout.spawns.length > 0)
            {{
               var chars:Array = safeGetCharacters();
               var asp:Array = cfg.aetherLayout.spawns as Array;
               for (i = 0; i < chars.length; i++)
               {{
                  var ch:* = chars[i];
                  var sp:Object = asp[i % asp.length];
                  if (ch && sp)
                  {{
                     ch.setX(sp.x);
                     ch.setY(sp.y);
                     ch.setStartPosition(new Point(sp.x, sp.y));
                  }}
               }}
               var arp:Array = cfg.aetherLayout.respawns as Array;
               if (arp && arp.length > 0)
               {{
                  for (i = 0; i < chars.length; i++)
                  {{
                     var ch2:* = chars[i];
                     var rp:Object = arp[i % arp.length];
                     if (ch2 && rp)
                     {{
                        ch2.setSpawnPosition(new Point(rp.x, rp.y));
                     }}
                  }}
               }}
            }}
         }}
         if (cfg && cfg.roaGml && root && safeGetCamera() != null)
         {{
            m_gml = new RoaGmlVm(root, cfg, useAether);
            m_gml.init();
         }}
         if (root && m_lowQuality && root.worldLayers)
         {{
            var qi:int = 0;
            for (qi = 0; qi < root.worldLayers.length; qi++)
            {{
               var qws:Object = root.worldLayers[qi];
               if (qws && qws.fg && Number(qws.holder ? qws.holder.alpha : 1) < 0.99 && qws.holder)
               {{
                  qws.holder.visible = false;
               }}
            }}
         }}
         if (root)
         {{
            root.onPostCameraSync = this.postCameraSync;
         }}
         initGlb3D(root);
         updateMugenCamera(true);
         syncWorldLayers(false);
         renderGlb3D();
         enforceLockedCameraZoom();
      }}

      private var m_glbInited:Boolean = false;
      private var m_disposed:Boolean = false;
      private var m_glbRoot:* = null;
      private var m_sbTargetMode:Boolean = false;
      private var m_sbTargetVanilla:Boolean = false;
      private var m_sbTargetVanillaHud:Boolean = false;
      private var m_sbTargetStageId:String = """";
      private var m_sbTargets:Array = [];
      private var m_sbTargetBursts:Array = [];
      private var m_sbTargetLayer:* = null;
      private var m_sbTargetHud:* = null;
      private var m_sbTargetTf:* = null;
      private var m_sbTargetBanner:* = null;
      private var m_sbTargetTotal:int = 0;
      private var m_sbTargetBroken:int = 0;
      private var m_sbTargetFrames:int = 0;
      private var m_sbTargetDone:Boolean = false;
      private var m_sbTargetDoneTicks:int = 0;
      private var m_lastGlbCamX:Number = NaN;
      private var m_lastGlbCamY:Number = NaN;
      private var m_lastGlbCamW:Number = NaN;
      private var m_lastGlbCamH:Number = NaN;
      private var m_orbitYaw:Number = 0;
      private var m_orbitPitch:Number = 0;
      private var m_orbitDirty:Boolean = false;
      private var m_glbFlushFrames:int = 0;
      private var m_midOrbitActive:Boolean = false;
      private var m_glbAnimTime:Number = 0;
      private var m_glbAnimDirty:Boolean = false;
      private var m_glbPlatBaseYs:Array = null;
      private var m_pictoTick:int = 0;
      private var m_pictoActiveIdx:int = -1;
      private var m_pictoDeck:Array = null;
      private var m_pictoCooldowns:Array = null;
      private var m_pictoInitDone:Boolean = false;

      private function log3d(msg:String) : void
      {{
         try
         {{
            if (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dLog"") && m_glbRoot[""__mesh3dLog""] is Function)
            {{
               m_glbRoot[""__mesh3dLog""](""[Mesh3D/stage] "" + msg);
            }}
            else if (m_glbRoot && m_glbRoot.hasOwnProperty(""__stage3dLog"") && m_glbRoot[""__stage3dLog""] is Function)
            {{
               m_glbRoot[""__stage3dLog""](""[Mesh3D/stage] "" + msg);
            }}
         }}
         catch (e:*) {{}}
      }}

      private function initGlb3D(root:*) : void
      {{
         var cfg:Object = StagePackRuntime.config;
         if (!cfg || !root || !root.background) return;
         if (!cfg.glbModel && !cfg.bgVideo) return;
         m_glbRoot = root;
         var readyCb:Function = function(cls:*):void
         {{
            attachStage3D(cls, root);
         }};
         root.onMesh3DReady = readyCb;
         root.onStage3DReady = readyCb;
         if (root.hasOwnProperty(""__mesh3d"") && root[""__mesh3d""])
         {{
            attachStage3D(root[""__mesh3d""], root);
         }}
         else if (root.hasOwnProperty(""__stage3d"") && root[""__stage3d""])
         {{
            attachStage3D(root[""__stage3d""], root);
         }}
      }}

      private function attachStage3D(s3dCls:*, root:*) : void
      {{
         if (m_glbInited || !s3dCls || !root || !root.background) return;
         m_glbInited = true;
         try {{ root[""__mesh3dDispose""] = disposeGlb3D; }} catch (eDp:*) {{}}
         var cfg:Object = StagePackRuntime.config;
         if (!cfg) return;
         m_s3dCls = s3dCls as Class;
         log3d(""attachMesh3D cls="" + s3dCls);

         // 1. Native full-framerate looping background video (NetStream + Video)
         if (cfg.bgVideo && cfg.bgVideo.relPath)
         {{
            try
            {{
               var vidUrl:String = String(s3dCls.resolveFileUrl(String(cfg.bgVideo.relPath)) || """");
               log3d(""bgVideo rel="" + cfg.bgVideo.relPath + "" url="" + vidUrl);
               if (vidUrl)
               {{
                  var ncCls:Class = flash.utils.getDefinitionByName(""flash.net.NetConnection"") as Class;
                  var nsCls:Class = flash.utils.getDefinitionByName(""flash.net.NetStream"") as Class;
                  var vidCls:Class = flash.utils.getDefinitionByName(""flash.media.Video"") as Class;
                  var nseCls:Class = flash.utils.getDefinitionByName(""flash.events.NetStatusEvent"") as Class;
                  m_vidNc = new ncCls();
                  m_vidNc.connect(null);
                  m_vidNs = new nsCls(m_vidNc);
                  m_vidDuration = 0;
                  m_vidLoopGuard = 0;
                  m_vidSnapshotTick = 0;
                  m_vidSeeking = false;
                  m_vidLowGpu = false;
                  try
                  {{
                     var dcCls:* = flash.utils.getDefinitionByName(""com.masterwex.ane.dxgicomp.DxgiCompositor"");
                     if (dcCls && dcCls.isLowPowerGpu()) m_vidLowGpu = true;
                  }}
                  catch (eLg:*) {{}}
                  m_vidNs.client = {{ onMetaData: function(info:Object):void {{
                     if (info && info.duration && Number(info.duration) > 0) m_vidDuration = Number(info.duration);
                  }} }};
                  m_vidNs.addEventListener(nseCls.NET_STATUS, onBgVideoNetStatus);
                  m_vidFreezeBmd = new BitmapData(640, 360, false, 0x050814);
                  m_vidFreezeBmp = new Bitmap(m_vidFreezeBmd, ""auto"", false);
                  m_vidFreezeBmp.visible = false;
                  root.background.addChild(m_vidFreezeBmp);
                  m_vidObj = new vidCls(640, 360);
                  m_vidObj.smoothing = false;
                  m_vidObj.attachNetStream(m_vidNs);
                  root.background.addChild(m_vidObj);
                  m_vidNs.play(vidUrl);
                  log3d(""bgVideo play started"");
               }}
            }}
            catch (ev:*)
            {{
               log3d(""bgVideo err: "" + ev);
            }}
         }}

         // 2. Live 3D glTF/GLB terrain OR Stage Builder Runtime (2D / 3D from stage.json)
         if (cfg.glbModel && cfg.glbModel.stageBuilder)
         {{
            initStageBuilderRuntime(root, s3dCls, cfg);
         }}
         else if (cfg.glbModel && cfg.glbModel.relPath)
         {{
            try
            {{
               // Render GLB at native 640x360 (2.25x fewer pixels than 960x540 -> 56% less MSAA/readback/Flash CPU blend!)
               var glbW:int = 640;
               var glbH:int = 360;
               m_glbHandle = int(s3dCls.loadGlbRelative(String(cfg.glbModel.relPath), glbW, glbH));
               log3d(""loadGlbRelative rel="" + cfg.glbModel.relPath + "" "" + glbW + ""x"" + glbH + "" handle="" + m_glbHandle + (m_glbHandle <= 0 ? ("" err="" + s3dCls.getLastError()) : """"));
               if (m_glbHandle > 0)
               {{
                  m_glbBmd = new BitmapData(glbW, glbH, true, 0);
                  m_glbBmp = new Bitmap(m_glbBmd, ""auto"", false);
                  if (cfg.pictoHazards && root.background.numChildren > 0)
                  {{
                     // Place 3D DS below PictoChat sketch WorldSprites so black-ink doodles draw ON the 3D screen!
                     var insertAt:int = (m_vidObj && m_vidObj.parent == root.background) ? (root.background.getChildIndex(m_vidObj) + 1) : 1;
                     if (insertAt > root.background.numChildren) insertAt = root.background.numChildren;
                     root.background.addChildAt(m_glbBmp, insertAt);
                  }}
                  else
                  {{
                     root.background.addChild(m_glbBmp);
                  }}
                  m_lastGlbCamX = NaN;
                  if (cfg.glbModel && cfg.glbModel.studioMode)
                  {{
                     initSquiggleStudio();
                  }}
                  renderGlb3D();
               }}
            }}
            catch (e:*)
            {{
               log3d(""glb err: "" + e);
               m_glbHandle = -1;
            }}
         }}
      }}

      private function snapshotBgVideoFrame() : void
      {{
         try
         {{
            if (m_vidFreezeBmd && m_vidObj && m_vidObj.videoWidth > 0)
            {{
               m_vidFreezeBmd.draw(m_vidObj);
            }}
         }}
         catch (sfErr:*) {{}}
      }}

      private function onBgVideoNetStatus(e:*) : void
      {{
         try
         {{
            var code:String = (e && e.info && e.info.code) ? String(e.info.code) : """";
            if (code == ""NetStream.Seek.Notify"" || code == ""NetStream.Seek.Complete"" || code == ""NetStream.Play.Start"")
            {{
               m_vidSeeking = false;
               if (m_vidLoopGuard > 4) m_vidLoopGuard = 4;
            }}
            else if (code == ""NetStream.Seek.Failed"")
            {{
               m_vidSeeking = false;
               m_vidLoopGuard = 45;
            }}
            else if (code == ""NetStream.Play.Stop"" && m_vidNs && !m_vidFrozenLowQ)
            {{
               if (!m_vidSeeking && m_vidLoopGuard <= 0)
               {{
                  snapshotBgVideoFrame();
                  if (m_vidFreezeBmp) m_vidFreezeBmp.visible = true;
                  m_vidSeeking = true;
                  m_vidLoopGuard = 90;
                  m_vidNs.seek(0);
               }}
            }}
         }}
         catch (err:*) {{}}
      }}

      private function renderGlb3D() : void
      {{
         if (m_disposed) return;
         var cfg:Object = StagePackRuntime.config;
         if (!cfg) return;
         var camX:Number = 0;
         var camY:Number = 0;
         var baseW:Number = Number((cfg.glbModel ? cfg.glbModel.baseW : (cfg.bgVideo ? cfg.bgVideo.baseW : 346.67)) || 346.67);
         var baseH:Number = Number((cfg.glbModel ? cfg.glbModel.baseH : (cfg.bgVideo ? cfg.bgVideo.baseH : 195.0)) || 195.0);
         var camW:Number = baseW;
         var camH:Number = baseH;
         var cam:* = safeGetCamera();
         var camMC:* = cam ? cam.getMC() : null;
         if (camMC)
         {{
            camX = camMC.x;
            camY = camMC.y;
            if (camMC.width > 10) camW = camMC.width;
            if (camMC.height > 10) camH = camMC.height;
         }}

         if (m_vidFreezeBmp && m_vidFreezeBmp.visible)
         {{
            m_vidFreezeBmp.x = camX - camW * 0.5;
            m_vidFreezeBmp.y = camY - camH * 0.5;
            m_vidFreezeBmp.width = camW;
            m_vidFreezeBmp.height = camH;
         }}
         if (m_vidObj)
         {{
            m_vidObj.x = camX - camW * 0.5;
            m_vidObj.y = camY - camH * 0.5;
            m_vidObj.width = camW;
            m_vidObj.height = camH;
            if (m_vidLoopGuard > 0)
            {{
               m_vidLoopGuard--;
               if (m_vidLoopGuard == 0)
               {{
                  m_vidSeeking = false;
                  if (!m_vidFrozenLowQ && m_vidFreezeBmp) m_vidFreezeBmp.visible = false;
               }}
            }}
            m_vidSnapshotTick++;
            if (m_vidNs && !m_vidFrozenLowQ)
            {{
               // On Low quality, low-power iGPU, or 4+ players, capture a decoded frame and pause H.264 decode to save Flash CPU!
               if (m_vidSnapshotTick >= 12 && m_vidObj.videoWidth > 0 && (m_lowQuality || m_vidLowGpu || safeGetCharacters().length >= 4))
               {{
                  snapshotBgVideoFrame();
                  if (m_vidFreezeBmp)
                  {{
                     m_vidFreezeBmp.x = camX - camW * 0.5;
                     m_vidFreezeBmp.y = camY - camH * 0.5;
                     m_vidFreezeBmp.width = camW;
                     m_vidFreezeBmp.height = camH;
                     m_vidFreezeBmp.visible = true;
                  }}
                  m_vidObj.visible = false;
                  try {{ m_vidNs.pause(); }} catch (ePv:*) {{}}
                  m_vidFrozenLowQ = true;
               }}
               else
               {{
                  var vt:Number = Number(m_vidNs.time || 0);
                  if (m_vidSeeking && m_vidDuration > 0.8 && vt < m_vidDuration * 0.5)
                  {{
                     m_vidSeeking = false;
                     if (m_vidLoopGuard > 3) m_vidLoopGuard = 3;
                  }}
                  if (!m_vidSeeking && m_vidDuration > 0.8 && vt >= m_vidDuration - 0.15 && m_vidLoopGuard <= 0)
                  {{
                     snapshotBgVideoFrame();
                     if (m_vidFreezeBmp)
                     {{
                        m_vidFreezeBmp.x = camX - camW * 0.5;
                        m_vidFreezeBmp.y = camY - camH * 0.5;
                        m_vidFreezeBmp.width = camW;
                        m_vidFreezeBmp.height = camH;
                        m_vidFreezeBmp.visible = true;
                     }}
                     m_vidSeeking = true;
                     m_vidLoopGuard = 90;
                     m_vidNs.seek(0);
                  }}
               }}
            }}
         }}

         if (!m_s3dCls || m_glbHandle <= 0 || !m_glbBmd || !m_glbBmp || !cfg.glbModel) return;
         var gm:Object = cfg.glbModel;

         // Pause 3D C-stick camera orbit (smoothly resets to 0,0 on unpause)
         if (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dPauseInput"") && m_glbRoot[""__mesh3dPauseInput""] is Function)
         {{
            try
            {{
               var pi:Object = m_glbRoot[""__mesh3dPauseInput""]();
               if (pi && pi.paused)
               {{
                  var cxIn:Number = Number(pi.cx || 0);
                  var cyIn:Number = Number(pi.cy || 0);
                  if (cxIn != 0 || cyIn != 0)
                  {{
                     m_orbitYaw = Math.max(-70, Math.min(70, m_orbitYaw + cxIn * 1.0));
                     m_orbitPitch = Math.max(-35, Math.min(50, m_orbitPitch + cyIn * 0.8));
                     m_orbitDirty = true;
                  }}
               }}
               else if (m_orbitYaw != 0 || m_orbitPitch != 0)
               {{
                  m_orbitYaw = 0;
                  m_orbitPitch = 0;
                  m_orbitDirty = true;
               }}
               if (m_orbitDirty && (""setOrbit"" in m_s3dCls))
               {{
                  m_s3dCls.setOrbit(m_glbHandle, m_orbitYaw, m_orbitPitch);
               }}
               syncPauseMidground3D(Number(gm.platCenterX || 0), Number(gm.floorY || 0), Number(gm.platWidth || 350));
               if (gm.studioMode)
               {{
                  stepSquigglePauseUi(pi);
               }}
            }}
            catch (eOrb:*) {{}}
         }}

         var camMoved:Boolean = m_orbitDirty
            || m_glbAnimDirty
            || isNaN(m_lastGlbCamX)
            || Math.abs(camX - m_lastGlbCamX) > 0.05
            || Math.abs(camY - m_lastGlbCamY) > 0.05
            || Math.abs(camW - m_lastGlbCamW) > 0.05
            || Math.abs(camH - m_lastGlbCamH) > 0.05;
         if (camMoved)
         {{
            m_glbFlushFrames = 1;
         }}
         else if (m_glbFlushFrames > 0)
         {{
            m_glbFlushFrames--;
            camMoved = true;
         }}
         if (camMoved)
         {{
            m_orbitDirty = false;
            m_glbAnimDirty = false;
            m_lastGlbCamX = camX;
            m_lastGlbCamY = camY;
            m_lastGlbCamW = camW;
            m_lastGlbCamH = camH;
            var platW:Number = Number(gm.platWidth || 0);
            try
            {{
               if (platW > 1.0)
               {{
                  // 1:1 world-space terrain lock mode (camZ = -platWidth)
                  var relX:Number = camX - Number(gm.platCenterX || 0);
                  var relY:Number = camY - Number(gm.floorY || 0);
                  var eyeLift:Number = Number(gm.eyeLift || 0.65);
                  m_s3dCls.render(m_glbHandle, m_glbBmd,
                     relX, relY, -platW,
                     camW, camH, eyeLift,
                     Number(gm.fov || 45.0),
                     Number(gm.offX || 0.0), Number(gm.offY || 0.0), Number(gm.offZ || 0.0),
                     Number(gm.scX || 1.0), Number(gm.scY || 1.0), Number(gm.scZ || 1.0));
               }}
               else
               {{
                  var zoomFactor:Number = camH / Math.max(1.0, baseH);
                  var normPanX:Number = camX / Math.max(1.0, baseW * 0.5);
                  var normPanY:Number = -camY / Math.max(1.0, baseH * 0.5);
                  m_s3dCls.render(m_glbHandle, m_glbBmd,
                     normPanX, normPanY, 0.0,
                     0.0, 0.0, zoomFactor,
                     Number(gm.fov || 45.0),
                     Number(gm.offX || 0.0), Number(gm.offY || 0.0), Number(gm.offZ || 0.0),
                     Number(gm.scX || 1.0), Number(gm.scY || 1.0), Number(gm.scZ || 1.0));
               }}
            }}
            catch (e:*) {{}}
         }}
         m_glbBmp.x = camX - camW * 0.5;
         m_glbBmp.y = camY - camH * 0.5;
         m_glbBmp.width = camW;
         m_glbBmp.height = camH;
      }}

      private function syncPauseMidground3D(platCenterX:Number, floorY:Number, platWidth:Number) : void
      {{
         try
         {{
            var mid:* = this.getMidground();
            if (!mid) return;
            var active:Boolean = (Math.abs(m_orbitYaw) > 0.01 || Math.abs(m_orbitPitch) > 0.01);
            if (!active)
            {{
               if (m_midOrbitActive)
               {{
                  mid.visible = true;
                  if (m_s3dCls && m_glbHandle > 0 && (""clearSpritePlane"" in m_s3dCls))
                  {{
                     m_s3dCls.clearSpritePlane(m_glbHandle);
                  }}
                  m_midOrbitActive = false;
                  m_orbitDirty = true;
               }}
               return;
            }}
            if (!m_midOrbitActive && m_s3dCls && m_glbHandle > 0 && (""setSpritePlane"" in m_s3dCls))
            {{
               var refSpace:* = m_glbRoot ? m_glbRoot : (mid.parent ? mid.parent : mid);
               var b:Rectangle = mid.getBounds(refSpace);
               var cfgCb:Object = StagePackRuntime.config ? StagePackRuntime.config.camBounds : null;
               if (b && cfgCb)
               {{
                  var clL:Number = Number(cfgCb.x) - 160;
                  var clT:Number = Number(cfgCb.y) - 160;
                  var clR:Number = Number(cfgCb.x) + Number(cfgCb.w) + 160;
                  var clB:Number = Number(cfgCb.y) + Number(cfgCb.h) + 160;
                  var ix0:Number = Math.max(b.x, clL);
                  var iy0:Number = Math.max(b.y, clT);
                  var ix1:Number = Math.min(b.x + b.width, clR);
                  var iy1:Number = Math.min(b.y + b.height, clB);
                  if (ix1 > ix0 + 8 && iy1 > iy0 + 8)
                  {{
                     b = new Rectangle(ix0, iy0, ix1 - ix0, iy1 - iy0);
                  }}
               }}
               if (b && b.width > 1 && b.height > 1)
               {{
                  var pad:Number = 8;
                  var bx:Number = b.x - pad;
                  var by:Number = b.y - pad;
                  var bw:Number = b.width + pad * 2;
                  var bh:Number = b.height + pad * 2;
                  var scale:Number = Math.min(3.0, Math.min(1536.0 / Math.max(1.0, bw), 1024.0 / Math.max(1.0, bh)));
                  scale = Math.max(1.0, scale);
                  var tw:int = Math.max(16, Math.min(2048, int(Math.ceil(bw * scale))));
                  var th:int = Math.max(16, Math.min(2048, int(Math.ceil(bh * scale))));
                  var exactBw:Number = tw / scale;
                  var exactBh:Number = th / scale;
                  var snap:BitmapData = new BitmapData(tw, th, true, 0);
                  var matCls:Class = flash.utils.getDefinitionByName(""flash.geom.Matrix"") as Class;
                  var mat:* = (mid != refSpace && mid.transform && mid.transform.matrix) ? mid.transform.matrix.clone() : new matCls();
                  mat.translate(-bx, -by);
                  mat.scale(scale, scale);
                  var prevVis:Boolean = mid.visible;
                  mid.visible = true;
                  snap.draw(mid, mat, null, null, null, false);
                  log3d(""spritePlane refBounds="" + bx.toFixed(1) + "","" + by.toFixed(1) + "" "" + exactBw.toFixed(1) + ""x"" + exactBh.toFixed(1) + "" midXY="" + mid.x + "","" + mid.y);
                  var ok:Boolean = Boolean(m_s3dCls.setSpritePlane(m_glbHandle, snap, bx, by, bx + exactBw, by + exactBh, platCenterX, floorY, platWidth));
                  snap.dispose();
                  if (ok)
                  {{
                     mid.visible = false;
                     m_midOrbitActive = true;
                     m_orbitDirty = true;
                  }}
                  else
                  {{
                     mid.visible = prevVis;
                  }}
               }}
            }}
         }}
         catch (eMid:*) {{}}
      }}

      private function initStageBuilderRuntime(root:*, s3dCls:Class, cfg:Object) : void
      {{
         try
         {{
            var id:String = (cfg && cfg.id) ? String(cfg.id) : ""Custom_Stage"";
            var baseDir:String = ""expansions/stages/"" + id + ""/"";
            var raw:String = (""readStageFile"" in s3dCls) ? String(s3dCls.readStageFile(baseDir + ""stage.json"") || """") : """";
            if (!raw || raw.length < 2) return;
            var doc:Object = JSON.parse(raw);
            if (!doc) return;

            var is3D:Boolean = (String(doc.mode || ""3d"").toLowerCase() == ""3d"");
            var hasStockBg:Boolean = Boolean(doc.stockBg && String(doc.stockBg) != ""None"" && String(doc.stockBg).length > 0);
            if (hasStockBg && m_glbRoot && m_glbRoot.basicBackdrop)
            {{
               m_glbRoot.basicBackdrop.visible = false;
            }}
            else
            {{
               if (m_glbRoot && m_glbRoot.basicBackdrop) m_glbRoot.basicBackdrop.visible = true;
               var bgHex:uint = (doc.bgColor !== undefined) ? uint(doc.bgColor) : 0x55A8DC;
               setBackdropColor(bgHex);
            }}
            if (doc.hueMode !== undefined) m_studioHueMode = int(doc.hueMode);
            if (doc.fxMode !== undefined) m_studioFxMode = int(doc.fxMode);
            m_lastStudioFxMode = -1;
            applyStudioFloorFx();
            m_lastStudioFxMode = m_studioFxMode;

            // Load uploaded BG / MG / Terrain / FG PNGs (2D or 3D)
            var loadImgInto:Function = function(relFile:String, parentMc:*, dx:Number, dy:Number, sx:Number, sy:Number, onBmp:Function = null):void
            {{
               if (!relFile || !(""resolveFileUrl"" in s3dCls)) return;
               var u:String = String(s3dCls.resolveFileUrl(baseDir + ""assets/"" + relFile) || """");
               if (!u) return;
               var ldrCls:Class = flash.utils.getDefinitionByName(""flash.display.Loader"") as Class;
               var reqCls:Class = flash.utils.getDefinitionByName(""flash.net.URLRequest"") as Class;
               var evCls:Class = flash.utils.getDefinitionByName(""flash.events.Event"") as Class;
               var ldr:* = new ldrCls();
               ldr.contentLoaderInfo.addEventListener(evCls.COMPLETE, function(ev:*):void
               {{
                  try
                  {{
                     var content:* = ldr.content;
                     if (content && parentMc)
                     {{
                        content.x = dx; content.y = dy;
                        content.scaleX = sx; content.scaleY = sy;
                        parentMc.addChild(content);
                        if (onBmp != null && content is Bitmap && (content as Bitmap).bitmapData)
                        {{
                           onBmp((content as Bitmap).bitmapData);
                        }}
                     }}
                  }}
                  catch (eImg:*) {{}}
               }});
               ldr.load(new reqCls(u));
            }};

            // Optional uploaded BG video
            if (doc.bgVideoFile && (""resolveFileUrl"" in s3dCls))
            {{
               try
               {{
                  var vUrl:String = String(s3dCls.resolveFileUrl(baseDir + ""assets/"" + String(doc.bgVideoFile)) || """");
                  if (vUrl)
                  {{
                     var ncCls2:Class = flash.utils.getDefinitionByName(""flash.net.NetConnection"") as Class;
                     var nsCls2:Class = flash.utils.getDefinitionByName(""flash.net.NetStream"") as Class;
                     var vidCls2:Class = flash.utils.getDefinitionByName(""flash.media.Video"") as Class;
                     var nseCls2:Class = flash.utils.getDefinitionByName(""flash.events.NetStatusEvent"") as Class;
                     m_vidNc = new ncCls2(); m_vidNc.connect(null);
                     m_vidNs = new nsCls2(m_vidNc);
                     m_vidNs.client = {{ onMetaData: function(info:Object):void {{}} }};
                     m_vidNs.addEventListener(nseCls2.NET_STATUS, onBgVideoNetStatus);
                     m_vidObj = new vidCls2(640, 360);
                     m_vidObj.smoothing = false;
                     m_vidObj.attachNetStream(m_vidNs);
                     root.background.addChild(m_vidObj);
                     m_vidNs.play(vUrl);
                  }}
               }}
               catch (eVid:*) {{}}
            }}
            else if (doc.bgImg)
            {{
               loadImgInto(String(doc.bgImg), root.background, -450, -290, 1, 1);
            }}

            var shapes:Array = doc.shapes is Array ? (doc.shapes as Array) : [];
            var solids:Array = [];
            var plats:Array = [];
            var maskRects:Array = [];
            var lines3d:Array = [];
            m_sbMovers = [];
            var nextShapeId:int = 0;

            var sprCls:Class = flash.utils.getDefinitionByName(""flash.display.Sprite"") as Class;
            var layer2dBg:* = !is3D ? new sprCls() : null;
            var layer2dPlay:* = !is3D ? new sprCls() : null;
            var layer2dFg:* = !is3D ? new sprCls() : null;
            if (!is3D)
            {{
               root.background.addChild(layer2dBg);
               root.background.addChild(layer2dPlay);
               root.foreground.addChild(layer2dFg);
            }}

            for (var i:int = 0; i < shapes.length; i++)
            {{
               var sh:Object = shapes[i];
               var pts:Array = sh.pts as Array;
               if (!pts || pts.length < 3) continue;
               var layer:String = String(sh.layer || ""play"");
               var kind:String = String(sh.kind || ""solid"");
               var mat:String = String(sh.mat || ""squiggle"");
               var col:uint = (sh.color !== undefined) ? uint(sh.color) : 0x0D1CE0;
               var outline:int = (sh.outline === false) ? 0 : 1;

               var minX:Number = 1e9; var maxX:Number = -1e9;
               var minY:Number = 1e9; var maxY:Number = -1e9;
               var ptTokens:Array = [];
               for (var pi:int = 0; pi < pts.length; pi++)
               {{
                  var px:Number = Number(pts[pi].x);
                  var py:Number = Number(pts[pi].y);
                  if (px < minX) minX = px; if (px > maxX) maxX = px;
                  if (py < minY) minY = py; if (py > maxY) maxY = py;
                  ptTokens.push(px.toFixed(1) + "","" + py.toFixed(1));
               }}

               var curSid:int = nextShapeId++;
               var isMoving:Boolean = Boolean(sh.moveMode && String(sh.moveMode) != ""off"");
               var moverRec:Object = null;
               if (layer == ""play"")
               {{
                  if (kind == ""plat"")
                  {{
                     plats.push({{ pts:pts, shapeId:curSid, moving:isMoving }});
                     maskRects.push({{ x:minX, y:minY, w:maxX - minX, h:28, isPlat:true }});
                  }}
                  else
                  {{
                     solids.push({{ pts:pts, shapeId:curSid, moving:isMoving }});
                     maskRects.push({{ x:minX, y:minY, w:maxX - minX, h:Math.max(40, maxY - minY), isPlat:false }});
                  }}
               }}
               if (isMoving)
               {{
                  var shAmpX:Number = Number(sh.moveAmp || 90);
                  var shAmpY:Number = (sh.moveAmpY !== undefined && Number(sh.moveAmpY) > 0) ? Number(sh.moveAmpY) : ((String(sh.moveMode) == ""circle"") ? (shAmpX * 0.65) : shAmpX);
                  var shPhaseRad:Number = Number(sh.movePhase || 0) * Math.PI / 180.0;
                  moverRec = {{
                     shapeId:curSid, mode:String(sh.moveMode),
                     amp:shAmpX, ampY:shAmpY,
                     speed:Number(sh.moveSpeed || 0.9),
                     phase:shPhaseRad,
                     reverse:Boolean(sh.moveReverse),
                     ease:String(sh.moveEase || ""sine""),
                     sprite:null, baseX:0, baseY:0
                  }};
                  m_sbMovers.push(moverRec);
               }}

               var hasTexFile:Boolean = Boolean(sh.texFile && String(sh.texFile).length > 0);
               var texMode:String = hasTexFile ? String(sh.texMode || (is3D ? ""faces3d"" : ""flat2d"")) : """";
               var effOutline:int = (layer == ""bg"" || layer == ""fg"") ? 0 : outline;

               if (hasTexFile && texMode == ""replace"")
               {{
                  // Replace Shape Mode: render uploaded transparent PNG/JPG fitted to shape bounds while keeping exact polygon hitbox!
                  var repParent:* = (layer == ""fg"") ? root.foreground : root.background;
                  var repWrap:* = new sprCls();
                  repWrap.x = minX;
                  repWrap.y = minY;
                  if (layer == ""bg"") repWrap.alpha = 0.78;
                  repParent.addChild(repWrap);
                  m_sbReplaceSprites.push(repWrap);
                  if (moverRec) {{ moverRec.sprite = repWrap; moverRec.baseX = minX; moverRec.baseY = minY; }}
                  (function(relF:String, wrap:*, bw:Number, bh:Number):void
                  {{
                     if (!(""resolveFileUrl"" in s3dCls)) return;
                     var uRep:String = String(s3dCls.resolveFileUrl(baseDir + ""assets/"" + relF) || """");
                     if (!uRep) return;
                     var lCls:Class = flash.utils.getDefinitionByName(""flash.display.Loader"") as Class;
                     var rCls:Class = flash.utils.getDefinitionByName(""flash.net.URLRequest"") as Class;
                     var eCls:Class = flash.utils.getDefinitionByName(""flash.events.Event"") as Class;
                     var lRep:* = new lCls();
                     lRep.contentLoaderInfo.addEventListener(eCls.COMPLETE, function(ev:*):void
                     {{
                        try
                        {{
                           var cRep:* = lRep.content;
                           if (cRep && wrap)
                           {{
                              if (cRep is Bitmap) (cRep as Bitmap).smoothing = true;
                              cRep.width = Math.max(4, bw);
                              cRep.height = Math.max(4, bh);
                              wrap.addChild(cRep);
                           }}
                        }}
                        catch (eRr:*) {{}}
                     }});
                     lRep.load(new rCls(uRep));
                  }})(String(sh.texFile), repWrap, maxX - minX, maxY - minY);
               }}
               else if (is3D)
               {{
                  // Push decorative BG shapes deeper and remove ink outlines on BG/FG so standable play blocks pop!
                  var z0:Number = (layer == ""bg"") ? -300 : ((layer == ""fg"") ? 90 : (kind == ""plat"" ? -42 : -70));
                  var z1:Number = (layer == ""bg"") ? -185 : ((layer == ""fg"") ? 170 : (kind == ""plat"" ? 42 : 70));
                  var matSpec:String = mat;
                  var resolvedTex:Boolean = false;
                  if (hasTexFile && (""resolveNativePath"" in s3dCls))
                  {{
                     var np:String = String(s3dCls.resolveNativePath(baseDir + ""assets/"" + String(sh.texFile)) || """");
                     if (np) {{ matSpec = ""file:"" + np; resolvedTex = true; }}
                  }}
                  var cr:Number = ((col >> 16) & 0xFF) / 255.0;
                  var cg:Number = ((col >> 8) & 0xFF) / 255.0;
                  var cb:Number = (col & 0xFF) / 255.0;
                  if (resolvedTex)
                  {{
                     if (sh.texTint !== true) {{ cr = 1; cg = 1; cb = 1; }}
                  }}
                  else if (mat != ""squiggle"" && mat != ""solid"" && mat != ""glass"" && mat != ""ice"" && mat != ""neon"" && mat != ""crystal"")
                  {{
                     cr = 1; cg = 1; cb = 1;
                  }}
                  if (layer == ""bg"")
                  {{
                     var bgLum:Number = cr * 0.299 + cg * 0.587 + cb * 0.114;
                     cr = (cr * 0.65 + bgLum * 0.35) * 0.64;
                     cg = (cg * 0.65 + bgLum * 0.35) * 0.68;
                     cb = (cb * 0.65 + bgLum * 0.35) * 0.78;
                  }}
                  var texFaces:String = resolvedTex ? ((texMode == ""flat2d"") ? ""front"" : String(sh.texFaces || ""all"")) : ""all"";
                  var texFit:String = resolvedTex ? String(sh.texFit || ""stretch"") : ""tile"";
                  lines3d.push(matSpec + ""|"" + z0 + ""|"" + z1 + ""|"" + effOutline + ""|"" + cr.toFixed(3) + "","" + cg.toFixed(3) + "","" + cb.toFixed(3) + ""|"" + ptTokens.join("";"") + ""|"" + texFaces + ""|"" + texFit + ""|"" + mat);
               }}
               else
               {{
                  var tgt:* = (layer == ""bg"") ? layer2dBg : ((layer == ""fg"") ? layer2dFg : layer2dPlay);
                  var shSpr:* = new sprCls();
                  tgt.addChild(shSpr);
                  if (moverRec) {{ moverRec.sprite = shSpr; moverRec.baseX = 0; moverRec.baseY = 0; }}
                  shSpr.graphics.beginFill(col, layer == ""bg"" ? 0.78 : 1.0);
                  if (effOutline) shSpr.graphics.lineStyle(2.5, 0x0A0A0E, 1.0);
                  else shSpr.graphics.lineStyle();
                  shSpr.graphics.moveTo(Number(pts[0].x), Number(pts[0].y));
                  for (var di:int = 1; di < pts.length; di++) shSpr.graphics.lineTo(Number(pts[di].x), Number(pts[di].y));
                  shSpr.graphics.lineTo(Number(pts[0].x), Number(pts[0].y));
                  shSpr.graphics.endFill();
                  if (hasTexFile && (""resolveFileUrl"" in s3dCls))
                  {{
                     (function(relF2:String, dstSpr:*, pArr:Array, xMin:Number, yMin:Number, bw2:Number, bh2:Number, fit2:String, out2:int, lay2:String):void
                     {{
                        var u2:String = String(s3dCls.resolveFileUrl(baseDir + ""assets/"" + relF2) || """");
                        if (!u2) return;
                        var lCls2:Class = flash.utils.getDefinitionByName(""flash.display.Loader"") as Class;
                        var rCls2:Class = flash.utils.getDefinitionByName(""flash.net.URLRequest"") as Class;
                        var eCls2:Class = flash.utils.getDefinitionByName(""flash.events.Event"") as Class;
                        var mCls2:Class = flash.utils.getDefinitionByName(""flash.geom.Matrix"") as Class;
                        var l2:* = new lCls2();
                        l2.contentLoaderInfo.addEventListener(eCls2.COMPLETE, function(ev:*):void
                        {{
                           try
                           {{
                              var bmp2:Bitmap = l2.content as Bitmap;
                              if (bmp2 && bmp2.bitmapData && dstSpr)
                              {{
                                 var bmd2:BitmapData = bmp2.bitmapData;
                                 var mtx:* = new mCls2();
                                 var isTile:Boolean = (fit2 == ""tile"");
                                 if (!isTile)
                                 {{
                                    mtx.scale(Math.max(1, bw2) / Math.max(1, bmd2.width), Math.max(1, bh2) / Math.max(1, bmd2.height));
                                    mtx.translate(xMin, yMin);
                                 }}
                                 dstSpr.graphics.clear();
                                 dstSpr.graphics.beginBitmapFill(bmd2, mtx, isTile, true);
                                 if (out2) dstSpr.graphics.lineStyle(2.5, 0x0A0A0E, 1.0);
                                 else dstSpr.graphics.lineStyle();
                                 dstSpr.graphics.moveTo(Number(pArr[0].x), Number(pArr[0].y));
                                 for (var k2:int = 1; k2 < pArr.length; k2++) dstSpr.graphics.lineTo(Number(pArr[k2].x), Number(pArr[k2].y));
                                 dstSpr.graphics.lineTo(Number(pArr[0].x), Number(pArr[0].y));
                                 dstSpr.graphics.endFill();
                                 if (lay2 == ""bg"") dstSpr.alpha = 0.78;
                              }}
                           }}
                           catch (e2d:*) {{}}
                        }});
                        l2.load(new rCls2(u2));
                     }})(String(sh.texFile), shSpr, pts, minX, minY, maxX - minX, maxY - minY, String(sh.texFit || ""stretch""), effOutline, layer);
                  }}
               }}
            }}

            if (is3D && (""createBlankScene"" in s3dCls) && (""setCustomScene"" in s3dCls))
            {{
               var sbCharsN:int = safeGetCharacters().length;
               var rtW:int = (sbCharsN >= 4) ? 640 : 800;
               var rtH:int = (sbCharsN >= 4) ? 360 : 450;
               m_glbHandle = int(s3dCls.createBlankScene(rtW, rtH));
               if (m_glbHandle > 0)
               {{
                  s3dCls.setCustomScene(m_glbHandle, lines3d.join(""\n""), 0, 62, 469);
                  m_glbBmd = new BitmapData(rtW, rtH, true, 0);
                  m_glbBmp = new Bitmap(m_glbBmd, ""auto"", false);
                  root.background.addChild(m_glbBmp);
                  m_lastGlbCamX = NaN;
                  renderGlb3D();
               }}
            }}
            else if (!is3D)
            {{
               if (doc.mgImg) loadImgInto(String(doc.mgImg), root.background, -320, -220, 1, 1);
               if (doc.fgImg) loadImgInto(String(doc.fgImg), root.foreground, -320, -220, 1, 1);
               if (doc.terrainImg)
               {{
                  loadImgInto(String(doc.terrainImg), root.background, -320, -220, 1, 1, function(tbmp:BitmapData):void
                  {{
                     if (root.hasOwnProperty(""__mesh3dSetPolyCollision"") && root[""__mesh3dSetPolyCollision""] is Function)
                     {{
                        root[""__mesh3dSetPolyCollision""](solids, plats, doc.ledges as Array, tbmp, -320, -220);
                     }}
                  }});
               }}
            }}

            if (root.hasOwnProperty(""__mesh3dSetPolyCollision"") && root[""__mesh3dSetPolyCollision""] is Function)
            {{
               root[""__mesh3dSetPolyCollision""](solids, plats, doc.ledges as Array, null, 0, 0, {{
                  camBounds: doc.camBounds,
                  deathBounds: doc.deathBounds,
                  smashBallBounds: doc.smashBallBounds,
                  itemBounds: doc.itemBounds
               }});
            }}
            if (""rebuildFloorMasks"" in root) root.rebuildFloorMasks(maskRects);
            initStageBuilderTargets(doc, root, id);

            var spArr:Array = doc.spawns as Array;
            if (spArr && spArr.length > 0)
            {{
               var chars:Array = safeGetCharacters();
               for (var ci:int = 0; ci < chars.length; ci++)
               {{
                  var ch:* = chars[ci];
                  var sp:Object = spArr[ci % spArr.length];
                  if (ch && sp)
                  {{
                     try
                     {{
                        ch.setX(Number(sp.x)); ch.setY(Number(sp.y));
                        ch.setStartPosition(new Point(Number(sp.x), Number(sp.y)));
                        ch.setSpawnPosition(new Point(Number(sp.x), Number(sp.y) - 90));
                     }}
                     catch (eSp2:*) {{}}
                  }}
               }}
            }}
         }}
         catch (eSb:*)
         {{
            log3d(""stageBuilder err: "" + eSb);
         }}
      }}

      private function initStageBuilderTargets(doc:Object, root:*, stageId:String) : void
      {{
         disposeStageBuilderTargets();
         try
         {{
            if (!doc || doc.targetTest !== true) return;
            var tList:Array = doc.targets as Array;
            if (!tList || tList.length == 0) return;
            var sprCls:Class = flash.utils.getDefinitionByName(""flash.display.Sprite"") as Class;
            var tfCls:Class = flash.utils.getDefinitionByName(""flash.text.TextField"") as Class;
            var fmtCls:Class = flash.utils.getDefinitionByName(""flash.text.TextFormat"") as Class;
            m_sbTargetMode = true;
            m_sbTargetVanilla = false;
            m_sbTargetVanillaHud = false;
            m_sbTargetStageId = stageId;
            m_sbTargets = [];
            m_sbTargetBursts = [];
            m_sbTargetTotal = tList.length;
            m_sbTargetBroken = 0;
            m_sbTargetFrames = 0;
            m_sbTargetDone = false;
            m_sbTargetDoneTicks = 0;

            // 1. Prefer real vanilla SSF2 TargetTestTarget instances + real vanilla target_hud_display on HudForegroundRef!
            if (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dSpawnVanillaTargets"") && m_glbRoot[""__mesh3dSpawnVanillaTargets""] is Function)
            {{
               var vRes:Object = m_glbRoot[""__mesh3dSpawnVanillaTargets""](tList, String(doc.targetStyle || ""targettest""), stageId);
               if (vRes && vRes.vanillaTargets && vRes.targets && vRes.targets.length > 0)
               {{
                  m_sbTargetVanilla = true;
                  m_sbTargets = vRes.targets as Array;
                  m_sbTargetTotal = m_sbTargets.length;
                  for (var vti:int = 0; vti < m_sbTargets.length && vti < tList.length; vti++)
                  {{
                     var vtd:Object = tList[vti];
                     var vrec:Object = m_sbTargets[vti];
                     if (vtd && vrec)
                     {{
                        var vtAx:Number = Number(vtd.moveAmp || 65);
                        vrec.ampY = (vtd.moveAmpY !== undefined && Number(vtd.moveAmpY) > 0) ? Number(vtd.moveAmpY) : ((String(vtd.moveMode) == ""circle"") ? (vtAx * 0.7) : vtAx);
                        if (vtd.movePhase !== undefined) vrec.phase = Number(vtd.movePhase) * Math.PI / 180.0;
                        vrec.reverse = Boolean(vtd.moveReverse);
                        vrec.ease = String(vtd.moveEase || ""sine"");
                     }}
                  }}
               }}
               if (vRes && vRes.vanillaHud && vRes.hud)
               {{
                  m_sbTargetVanillaHud = true;
                  m_sbTargetHud = vRes.hud;
               }}
            }}

            // Fallback custom targets only if vanilla TargetTestTarget MC was unavailable
            if (!m_sbTargetVanilla)
            {{
               var mid:* = this.getMidground();
               m_sbTargetLayer = new sprCls();
               if (mid) mid.addChild(m_sbTargetLayer);
               else if (root && root.foreground) root.foreground.addChild(m_sbTargetLayer);
               for (var i:int = 0; i < tList.length; i++)
               {{
                  var td:Object = tList[i];
                  var r:Number = Math.max(12, Number(td.r || 18));
                  var sp:* = new sprCls();
                  sp.graphics.lineStyle(2, 0x1E293B, 0.95);
                  sp.graphics.beginFill(0xEF4444, 1.0); sp.graphics.drawCircle(0, 0, r); sp.graphics.endFill();
                  sp.graphics.lineStyle();
                  sp.graphics.beginFill(0xFFFFFF, 1.0); sp.graphics.drawCircle(0, 0, r * 0.68); sp.graphics.endFill();
                  sp.graphics.beginFill(0xEF4444, 1.0); sp.graphics.drawCircle(0, 0, r * 0.36); sp.graphics.endFill();
                  sp.graphics.beginFill(0xFFFFFF, 0.75); sp.graphics.drawCircle(-r * 0.25, -r * 0.25, r * 0.16); sp.graphics.endFill();
                  sp.x = Number(td.x || 0);
                  sp.y = Number(td.y || 0);
                  m_sbTargetLayer.addChild(sp);
                  var tAx:Number = Number(td.moveAmp || 65);
                  var tAy:Number = (td.moveAmpY !== undefined && Number(td.moveAmpY) > 0) ? Number(td.moveAmpY) : ((String(td.moveMode) == ""circle"") ? (tAx * 0.7) : tAx);
                  var tPh:Number = (td.movePhase !== undefined) ? (Number(td.movePhase) * Math.PI / 180.0) : Number(td.phase || (i * 0.8));
                  m_sbTargets.push({{
                     sp: sp, bx: Number(td.x || 0), by: Number(td.y || 0),
                     x: Number(td.x || 0), y: Number(td.y || 0), r: r,
                     mode: String(td.moveMode || ""off""), amp: tAx, ampY: tAy,
                     speed: Number(td.moveSpeed || 1.2), phase: tPh,
                     reverse: Boolean(td.moveReverse), ease: String(td.moveEase || ""sine""),
                     broken: false
                  }});
               }}
            }}

            // Fallback HUD only if vanilla target_hud_display was unavailable — ALWAYS attached to HudForegroundRef (NEVER Main.Root!)
            if (!m_sbTargetVanillaHud)
            {{
               var hudRoot:* = (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dHudRoot"")) ? m_glbRoot[""__mesh3dHudRoot""] : null;
               if (hudRoot)
               {{
                  m_sbTargetHud = new sprCls();
                  m_sbTargetHud.x = -308; m_sbTargetHud.y = -170;
                  m_sbTargetHud.graphics.beginFill(0x0B1120, 0.84);
                  m_sbTargetHud.graphics.lineStyle(1.5, 0xEF4444, 0.95);
                  m_sbTargetHud.graphics.drawRoundRect(0, 0, 152, 28, 7, 7);
                  m_sbTargetHud.graphics.endFill();
                  m_sbTargetTf = new tfCls();
                  m_sbTargetTf.defaultTextFormat = new fmtCls(""_sans"", 12, 0xF8FAFC, true);
                  m_sbTargetTf.selectable = false; m_sbTargetTf.mouseEnabled = false;
                  m_sbTargetTf.x = 8; m_sbTargetTf.y = 5; m_sbTargetTf.width = 140; m_sbTargetTf.height = 20;
                  m_sbTargetTf.text = ""TARGETS: "" + m_sbTargetTotal + ""   0:00'00"";
                  m_sbTargetHud.addChild(m_sbTargetTf);
                  hudRoot.addChild(m_sbTargetHud);
               }}
            }}
         }}
         catch (eTt:*) {{ log3d(""targetTest init err: "" + eTt); }}
      }}

      private function formatTargetTime(frames:int) : String
      {{
         var totalMs:int = int(Math.round((frames * 1000.0) / 30.0));
         var mins:int = int(totalMs / 60000);
         var secs:int = int((totalMs % 60000) / 1000);
         var cs:int = int((totalMs % 1000) / 10);
         return mins + "":"" + (secs < 10 ? ""0"" : """") + secs + ""'"" + (cs < 10 ? ""0"" : """") + cs;
      }}

      private function sbMotionWave(ang:Number, ease:String) : Number
      {{
         if (ease == ""linear"")
         {{
            var u:Number = ((ang / (Math.PI * 2)) % 1 + 1) % 1;
            if (u < 0.25) return u * 4.0;
            if (u < 0.75) return 2.0 - u * 4.0;
            return u * 4.0 - 4.0;
         }}
         if (ease == ""pause"")
         {{
            var s:Number = Math.sin(ang) * 1.45;
            return s > 1.0 ? 1.0 : (s < -1.0 ? -1.0 : s);
         }}
         return Math.sin(ang);
      }}

      private function stepStageBuilderTargets() : void
      {{
         if (m_disposed || !m_sbTargetMode) return;
         try
         {{
            var sd:* = (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dStageData"")) ? m_glbRoot[""__mesh3dStageData""] : null;
            if (sd && sd.Paused) return;
            var bi:int = 0;
            for (bi = m_sbTargetBursts.length - 1; bi >= 0; bi--)
            {{
               var bObj:Object = m_sbTargetBursts[bi];
               bObj.t++;
               if (bObj.sp)
               {{
                  bObj.sp.scaleX = 1.0 + bObj.t * 0.14;
                  bObj.sp.scaleY = 1.0 + bObj.t * 0.14;
                  bObj.sp.alpha = Math.max(0, 1.0 - bObj.t / 12.0);
               }}
               if (bObj.t >= 12)
               {{
                  if (bObj.sp && bObj.sp.parent) bObj.sp.parent.removeChild(bObj.sp);
                  m_sbTargetBursts.splice(bi, 1);
               }}
            }}

            if (m_sbTargetDone)
            {{
               return;
            }}

            // Wait for vanilla READY? GO! countdown before advancing Target Test elapsed frames
            var elapsedPlay:int = 1;
            try {{ if (sd && sd.hasOwnProperty(""ElapsedPlayableFrames"")) elapsedPlay = int(sd.ElapsedPlayableFrames); }} catch (eEl:*) {{}}
            if (elapsedPlay > 0) m_sbTargetFrames++;
            var tSec:Number = m_sbTargetFrames / 30.0;
            var sprCls:Class = flash.utils.getDefinitionByName(""flash.display.Sprite"") as Class;
            var remaining:int = 0;

            if (m_sbTargetVanilla)
            {{
               for (var vi:int = 0; vi < m_sbTargets.length; vi++)
               {{
                  var vt:Object = m_sbTargets[vi];
                  if (!vt || !vt.tgt) continue;
                  var isIdle:Boolean = false;
                  try {{ isIdle = Boolean(vt.tgt.inState(0)); }} catch (eId:*) {{}}
                  if (!isIdle) continue;
                  remaining++;
                  if (vt.mode != ""off"" && vt.mc)
                  {{
                     var vdir:Number = vt.reverse ? -1.0 : 1.0;
                     var vang:Number = tSec * Number(vt.speed) * vdir + Number(vt.phase || 0);
                     var vease:String = String(vt.ease || ""sine"");
                     var vampX:Number = Number(vt.amp || 65);
                     var vampY:Number = Number(vt.ampY || vampX);
                     var vtx:Number = Number(vt.bx);
                     var vty:Number = Number(vt.by);
                     if (vt.mode == ""horiz"") vtx += sbMotionWave(vang, vease) * vampX;
                     else if (vt.mode == ""vert"") vty += sbMotionWave(vang, vease) * vampY;
                     else if (vt.mode == ""diag"") {{ var vdw:Number = sbMotionWave(vang, vease); vtx += vdw * vampX; vty += vdw * vampY; }}
                     else if (vt.mode == ""circle"") {{ vtx += Math.cos(vang) * vampX; vty += Math.sin(vang) * (vt.ampY ? vampY : (vampX * 0.7)); }}
                     vt.mc.x = vtx;
                     vt.mc.y = vty;
                  }}
               }}
               m_sbTargetBroken = Math.max(0, m_sbTargetTotal - remaining);
            }}
            else
            {{
               var chars:Array = safeGetCharacters();
               var projs:Array = [];
               try {{ if (sd && sd.Projectiles) projs = sd.Projectiles; }} catch (eP:*) {{}}
               var mid:* = this.getMidground();
               for (var i:int = 0; i < m_sbTargets.length; i++)
               {{
                  var tg:Object = m_sbTargets[i];
                  if (!tg || tg.broken) continue;
                  var tdir:Number = tg.reverse ? -1.0 : 1.0;
                  var ang:Number = tSec * Number(tg.speed) * tdir + Number(tg.phase || 0);
                  var tease:String = String(tg.ease || ""sine"");
                  var tampX:Number = Number(tg.amp || 65);
                  var tampY:Number = Number(tg.ampY || tampX);
                  var tx:Number = Number(tg.bx);
                  var ty:Number = Number(tg.by);
                  if (tg.mode == ""horiz"") tx += sbMotionWave(ang, tease) * tampX;
                  else if (tg.mode == ""vert"") ty += sbMotionWave(ang, tease) * tampY;
                  else if (tg.mode == ""diag"") {{ var tdw:Number = sbMotionWave(ang, tease); tx += tdw * tampX; ty += tdw * tampY; }}
                  else if (tg.mode == ""circle"") {{ tx += Math.cos(ang) * tampX; ty += Math.sin(ang) * (tg.ampY ? tampY : (tampX * 0.7)); }}
                  tg.x = tx; tg.y = ty;
                  if (tg.sp)
                  {{
                     tg.sp.x = tx; tg.sp.y = ty;
                     tg.sp.rotation = (tSec * 90 + i * 25) % 360;
                  }}
                  var hit:Boolean = false;
                  var rad:Number = Number(tg.r);
                  for (var ci:int = 0; ci < chars.length && !hit; ci++)
                  {{
                     var ch:* = chars[ci];
                     if (!ch) continue;
                     var isAtk:Boolean = false;
                     try {{ isAtk = Boolean(ch.isAttacking && ch.isAttacking()) || (int(ch.getState()) >= 20); }} catch (eSt:*) {{}}
                     var cx:Number = Number(ch.getX());
                     var cy:Number = Number(ch.getY()) - 20;
                     var reach:Number = isAtk ? (rad + 44) : (rad + 14);
                     var dx:Number = cx - tx;
                     var dy:Number = cy - ty;
                     if (isAtk && (dx * dx + dy * dy) <= reach * reach) hit = true;
                  }}
                  for (var pi:int = 0; pi < projs.length && !hit; pi++)
                  {{
                     var pr:* = projs[pi];
                     if (!pr || !pr.MC) continue;
                     var pdx:Number = Number(pr.MC.x) - tx;
                     var pdy:Number = Number(pr.MC.y) - ty;
                     if (pdx * pdx + pdy * pdy <= (rad + 26) * (rad + 26)) hit = true;
                  }}
                  if (hit)
                  {{
                     tg.broken = true;
                     m_sbTargetBroken++;
                     if (tg.sp && tg.sp.parent) tg.sp.parent.removeChild(tg.sp);
                     try {{ if (sd && sd.playSpecificSound is Function) sd.playSpecificSound(""targetbreak""); }} catch (eSfx:*) {{}}
                     if (m_sbTargetLayer)
                     {{
                        var ring:* = new sprCls();
                        ring.x = tx; ring.y = ty;
                        ring.graphics.lineStyle(3, 0xFEF08A, 1); ring.graphics.drawCircle(0, 0, rad * 0.9);
                        m_sbTargetLayer.addChild(ring);
                        m_sbTargetBursts.push({{ sp: ring, t: 0 }});
                     }}
                  }}
                  else
                  {{
                     remaining++;
                  }}
               }}
            }}

            if (m_sbTargetVanillaHud && m_sbTargetHud)
            {{
               try {{ if (m_sbTargetHud.hasOwnProperty(""target_txt"") && m_sbTargetHud.target_txt) m_sbTargetHud.target_txt.text = String(remaining); }} catch (eTxt:*) {{}}
            }}
            else if (m_sbTargetTf)
            {{
               m_sbTargetTf.text = ""TARGETS: "" + remaining + ""   "" + formatTargetTime(m_sbTargetFrames);
            }}

            // Check for player KO / SD failure in Mode.TARGET_TEST (mode 6)
            var isTtMode:Boolean = false;
            try {{ isTtMode = Boolean(sd && sd.GameRef && int(sd.GameRef.GameMode) == 6); }} catch (eGm:*) {{}}
            if (isTtMode && !m_sbTargetDone && elapsedPlay > 10)
            {{
               var charsKo:Array = safeGetCharacters();
               if (charsKo && charsKo.length > 0 && charsKo[0])
               {{
                  var p0:* = charsKo[0];
                  var pDead:Boolean = false;
                  try {{ if (p0.getLives is Function && int(p0.getLives()) <= 0) pDead = true; }} catch (eLv:*) {{}}
                  if (!pDead) {{ try {{ if (p0.inState is Function && (Boolean(p0.inState(42)) || Boolean(p0.inState(37)) || Boolean(p0.inState(38)))) pDead = true; }} catch (eStD:*) {{}} }}
                  if (pDead)
                  {{
                     m_sbTargetDone = true;
                     if (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dFinishTargetTest"") && m_glbRoot[""__mesh3dFinishTargetTest""] is Function)
                     {{
                        m_glbRoot[""__mesh3dFinishTargetTest""](false, m_sbTargetStageId, m_sbTargetFrames);
                     }}
                     return;
                  }}
               }}
            }}

            if (m_sbTargetTotal > 0 && remaining <= 0 && !m_sbTargetDone)
            {{
               m_sbTargetDone = true;
               m_sbTargetDoneTicks = 0;
               if (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dFinishTargetTest"") && m_glbRoot[""__mesh3dFinishTargetTest""] is Function)
               {{
                  m_glbRoot[""__mesh3dFinishTargetTest""](true, m_sbTargetStageId, m_sbTargetFrames);
               }}
            }}
         }}
         catch (eStep:*) {{}}
      }}

      private function disposeStageBuilderTargets() : void
      {{
         try {{ if (m_sbTargetLayer && m_sbTargetLayer.parent) m_sbTargetLayer.parent.removeChild(m_sbTargetLayer); }} catch (e1:*) {{}}
         try {{ if (m_sbTargetHud && m_sbTargetHud.parent) m_sbTargetHud.parent.removeChild(m_sbTargetHud); }} catch (e2:*) {{}}
         try {{ if (m_sbTargetBanner && m_sbTargetBanner.parent) m_sbTargetBanner.parent.removeChild(m_sbTargetBanner); }} catch (e3:*) {{}}
         m_sbTargetLayer = null;
         m_sbTargetHud = null;
         m_sbTargetTf = null;
         m_sbTargetBanner = null;
         m_sbTargets = [];
         m_sbTargetBursts = [];
         m_sbTargetMode = false;
         m_sbTargetVanilla = false;
         m_sbTargetVanillaHud = false;
      }}

      private function disposeGlb3D() : void
      {{
         m_disposed = true;
         disposeStageBuilderTargets();
         disposeSquiggleStudio();
         m_orbitYaw = 0;
         m_orbitPitch = 0;
         try
         {{
            if (m_glbRoot)
            {{
               m_glbRoot.onPostCameraSync = null;
               if (m_glbRoot.disposeStageListeners is Function) m_glbRoot.disposeStageListeners();
            }}
         }}
         catch (eR:*) {{}}
         try
         {{
            if (m_s3dCls && m_glbHandle > 0) m_s3dCls.unload(m_glbHandle);
         }}
         catch (e:*) {{}}
         try {{ if (m_vidNs) {{ m_vidNs.close(); }} }} catch (ev1:*) {{}}
         try {{ if (m_vidNc) {{ m_vidNc.close(); }} }} catch (ev2:*) {{}}
         try {{ if (m_vidObj && m_vidObj.parent) m_vidObj.parent.removeChild(m_vidObj); }} catch (ev3:*) {{}}
         try {{ if (m_vidFreezeBmp && m_vidFreezeBmp.parent) m_vidFreezeBmp.parent.removeChild(m_vidFreezeBmp); }} catch (ev4:*) {{}}
         try {{ if (m_vidFreezeBmd) m_vidFreezeBmd.dispose(); }} catch (ev5:*) {{}}
         try {{ if (m_glbBmp && m_glbBmp.parent) m_glbBmp.parent.removeChild(m_glbBmp); }} catch (e3:*) {{}}
         try {{ if (m_glbBmd) m_glbBmd.dispose(); }} catch (e4:*) {{}}
         try
         {{
            for (var rsi:int = 0; rsi < m_sbReplaceSprites.length; rsi++)
            {{
               if (m_sbReplaceSprites[rsi] && m_sbReplaceSprites[rsi].parent) m_sbReplaceSprites[rsi].parent.removeChild(m_sbReplaceSprites[rsi]);
            }}
         }}
         catch (e5:*) {{}}
         m_sbReplaceSprites = [];
         m_vidNs = null;
         m_vidNc = null;
         m_vidObj = null;
         m_vidFreezeBmp = null;
         m_vidFreezeBmd = null;
         m_vidDuration = 0;
         m_vidLoopGuard = 0;
         m_glbCtx = null;
         m_s3dCls = null;
         m_glbHandle = -1;
         m_glbBmp = null;
         m_glbBmd = null;
         m_glbRoot = null;
      }}

      // =========================================================================
      // Squiggle Studio: Auto-Show Pause Menu + Hue Shift + Glass Reflection +
      //                  Live Layout Switcher + Draw-Your-Own-3D-Stage Editor
      // =========================================================================
      private static const STUDIO_LAYOUTS:Array = [""Battlefield"", ""Final Dest."", ""Smashville"", ""Tower of Salv."", ""Custom""];
      private static const STUDIO_STAGE_NAMES:Array = [""Royal Blue"", ""Crimson"", ""Emerald"", ""Gold"", ""Violet"", ""Cyan"", ""Snow"", ""Charcoal""];
      private static const STUDIO_STAGE_HEX:Array = [0x0D1CE0, 0xD91E36, 0x16A34A, 0xEAB308, 0x7C3AED, 0x06B6D4, 0xF1F5F9, 0x27272A];
      private static const STUDIO_BG_NAMES:Array = [""Sky Blue"", ""Midnight"", ""Sunset"", ""Mint"", ""Cream"", ""Slate"", ""Void"", ""Lavender""];
      private static const STUDIO_BG_HEX:Array = [0x55A8DC, 0x0F172A, 0xF97316, 0x5EEAD4, 0xFEF3C7, 0x334155, 0x050509, 0xC4B5FD];
      private static const STUDIO_HUE_NAMES:Array = [""Off"", ""Stage"", ""BG"", ""Both""];
      private static const STUDIO_FX_NAMES:Array = [""Shadow"", ""Glass Refl."", ""Both"", ""Off""];
      private static const DRAW_TOOLS:Array = [""Solid"", ""Plat"", ""Ledge L"", ""Ledge R"", ""Spawn""];

      private function studioSettingsPath() : String
      {{
         var cfg:Object = StagePackRuntime.config;
         var id:String = (cfg && cfg.id) ? String(cfg.id) : ""Squiggle_Battlefield"";
         return ""expansions/stages/"" + id + ""/settings.json"";
      }}

      private function initSquiggleStudio() : void
      {{
         if (m_studioInited) return;
         m_studioInited = true;
         resetDefaultDrawStage();
         loadSquiggleSettings();
         applySquiggleSettings(false);
      }}

      private function resetDefaultDrawStage() : void
      {{
         m_drawSolids = [{{ x0:-232, y0:62, x1:232, y1:146 }}];
         m_drawPlats = [
            {{ x0:-186, y0:-14, x1:-68, y1:2 }},
            {{ x0:68, y0:-14, x1:186, y1:2 }},
            {{ x0:-58, y0:-104, x1:58, y1:-88 }}
         ];
         m_drawLedges = [{{ x:-232, y:62, right:false }}, {{ x:232, y:62, right:true }}];
         m_drawSpawns = [{{ x:-120, y:58 }}, {{ x:120, y:58 }}, {{ x:-48, y:58 }}, {{ x:48, y:58 }}];
      }}

      private function loadSquiggleSettings() : void
      {{
         try
         {{
            if (!m_s3dCls || !(""readStageFile"" in m_s3dCls)) return;
            var raw:String = String(m_s3dCls.readStageFile(studioSettingsPath()) || """");
            if (!raw || raw.length < 2) return;
            var d:Object = JSON.parse(raw);
            if (!d) return;
            if (d.layout !== undefined) m_studioLayout = Math.max(0, Math.min(STUDIO_LAYOUTS.length - 1, int(d.layout)));
            if (d.stageCol !== undefined) m_studioStageCol = Math.max(0, Math.min(STUDIO_STAGE_HEX.length - 1, int(d.stageCol)));
            if (d.bgCol !== undefined) m_studioBgCol = Math.max(0, Math.min(STUDIO_BG_HEX.length - 1, int(d.bgCol)));
            if (d.hueMode !== undefined) m_studioHueMode = Math.max(0, Math.min(STUDIO_HUE_NAMES.length - 1, int(d.hueMode)));
            if (d.fxMode !== undefined) m_studioFxMode = Math.max(0, Math.min(STUDIO_FX_NAMES.length - 1, int(d.fxMode)));
            if (d.solids is Array && (d.solids as Array).length > 0) m_drawSolids = d.solids as Array;
            if (d.plats is Array) m_drawPlats = d.plats as Array;
            if (d.ledges is Array) m_drawLedges = d.ledges as Array;
            if (d.spawns is Array) m_drawSpawns = d.spawns as Array;
         }}
         catch (eL:*) {{}}
      }}

      private function saveSquiggleSettings() : void
      {{
         try
         {{
            if (!m_s3dCls || !(""writeStageFile"" in m_s3dCls)) return;
            var obj:Object = {{
               layout: m_studioLayout,
               stageCol: m_studioStageCol,
               bgCol: m_studioBgCol,
               hueMode: m_studioHueMode,
               fxMode: m_studioFxMode,
               solids: m_drawSolids,
               plats: m_drawPlats,
               ledges: m_drawLedges,
               spawns: m_drawSpawns
            }};
            m_s3dCls.writeStageFile(studioSettingsPath(), JSON.stringify(obj));
         }}
         catch (eS:*) {{}}
      }}

      private function hsvToRgbHex(hDeg:Number, s:Number, v:Number) : uint
      {{
         var h:Number = ((hDeg % 360) + 360) % 360;
         var c:Number = v * s;
         var x:Number = c * (1 - Math.abs(((h / 60) % 2) - 1));
         var m:Number = v - c;
         var r:Number = 0; var g:Number = 0; var b:Number = 0;
         if (h < 60) {{ r = c; g = x; }}
         else if (h < 120) {{ r = x; g = c; }}
         else if (h < 180) {{ g = c; b = x; }}
         else if (h < 240) {{ g = x; b = c; }}
         else if (h < 300) {{ r = x; b = c; }}
         else {{ r = c; b = x; }}
         var ri:int = Math.max(0, Math.min(255, int(Math.round((r + m) * 255))));
         var gi:int = Math.max(0, Math.min(255, int(Math.round((g + m) * 255))));
         var bi:int = Math.max(0, Math.min(255, int(Math.round((b + m) * 255))));
         return uint((ri << 16) | (gi << 8) | bi);
      }}

      private function setBackdropColor(rgb:uint) : void
      {{
         try
         {{
            if (!m_glbRoot || !m_glbRoot.basicBackdrop) return;
            var cfg:Object = StagePackRuntime.config;
            var dbRect:Object = cfg && cfg.deathBounds ? cfg.deathBounds : null;
            var bdX:Number = dbRect ? (Number(dbRect.x) - 400) : -2400;
            var bdY:Number = dbRect ? (Number(dbRect.y) - 400) : -1800;
            var bdW:Number = dbRect ? (Number(dbRect.w) + 800) : 4800;
            var bdH:Number = dbRect ? (Number(dbRect.h) + 800) : 3600;
            var sh:* = m_glbRoot.basicBackdrop;
            sh.graphics.clear();
            sh.graphics.beginFill(rgb, 1);
            sh.graphics.drawRect(bdX, bdY, bdW, bdH);
            sh.graphics.endFill();
         }}
         catch (eB:*) {{}}
      }}

      private function setStageTintHex(rgb:uint) : void
      {{
         try
         {{
            if (!m_s3dCls || m_glbHandle <= 0 || !(""setTint"" in m_s3dCls)) return;
            var r:Number = ((rgb >> 16) & 0xFF) / 255.0;
            var g:Number = ((rgb >> 8) & 0xFF) / 255.0;
            var b:Number = (rgb & 0xFF) / 255.0;
            m_s3dCls.setTint(m_glbHandle, r, g, b);
            m_glbAnimDirty = true;
         }}
         catch (eT:*) {{}}
      }}

      private function applyStudioFloorFx() : void
      {{
         try
         {{
            var sd:* = (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dStageData"")) ? m_glbRoot[""__mesh3dStageData""] : null;
            if (!sd) return;
            var showShadow:Boolean = (m_studioFxMode == 0 || m_studioFxMode == 2);
            var showRefl:Boolean = (m_studioFxMode == 1 || m_studioFxMode == 2);
            if (sd.ShadowsRef) sd.ShadowsRef.visible = showShadow;
            if (sd.ReflectionsRef)
            {{
               sd.ReflectionsRef.visible = showRefl;
               sd.ReflectionsRef.alpha = 0.42;
               if (showRefl)
               {{
                  for (var ri:int = 0; ri < sd.ReflectionsRef.numChildren; ri++)
                  {{
                     sd.ReflectionsRef.getChildAt(ri).visible = true;
                  }}
               }}
            }}
         }}
         catch (eFx:*) {{}}
      }}

      private function ensureStudioPlatBases() : Array
      {{
         var plats:Array = safeGetPlatforms();
         if (!m_studioPlatBaseX && plats && plats.length > 0)
         {{
            m_studioPlatBaseX = [];
            m_studioPlatBaseY = [];
            for (var i:int = 0; i < plats.length; i++)
            {{
               m_studioPlatBaseX.push(plats[i] ? Number(plats[i].getX()) : 0);
               m_studioPlatBaseY.push(plats[i] ? Number(plats[i].getY()) : 0);
            }}
         }}
         return plats;
      }}

      private function applyStudioLayout() : void
      {{
         var cfg:Object = StagePackRuntime.config;
         var gm:Object = cfg ? cfg.glbModel : null;
         if (!m_s3dCls || m_glbHandle <= 0 || !gm) return;
         var plats:Array = ensureStudioPlatBases();
         var maskRects:Array = [];

         if (m_studioLayout == 4 && (m_drawSolids.length > 0 || m_drawPlats.length > 0))
         {{
            // Custom Drawn 3D Stage -> extrude all drawn solid & platform boxes in Mesh3DANE!
            var parts:Array = [];
            var si:int = 0;
            for (si = 0; si < m_drawSolids.length; si++)
            {{
               var sb:Object = m_drawSolids[si];
               parts.push(Number(sb.x0) + "","" + Number(sb.y0) + "","" + Number(sb.x1) + "","" + Number(sb.y1) + "",140"");
               maskRects.push({{ x:Math.min(sb.x0, sb.x1), y:Math.min(sb.y0, sb.y1), w:Math.abs(sb.x1 - sb.x0), h:Math.max(40, Math.abs(sb.y1 - sb.y0)) }});
            }}
            for (si = 0; si < m_drawPlats.length; si++)
            {{
               var pb:Object = m_drawPlats[si];
               var py0:Number = Math.min(pb.y0, pb.y1);
               var py1:Number = Math.max(py0 + 14, Math.max(pb.y0, pb.y1));
               parts.push(Number(pb.x0) + "","" + py0 + "","" + Number(pb.x1) + "","" + py1 + "",85"");
               maskRects.push({{ x:Math.min(pb.x0, pb.x1), y:py0, w:Math.abs(pb.x1 - pb.x0), h:28 }});
            }}
            if (""setCustomBoxes"" in m_s3dCls)
            {{
               m_s3dCls.setCustomBoxes(m_glbHandle, parts.join("";""), Number(gm.platCenterX || 0), Number(gm.floorY || 62), Number(gm.platWidth || 469));
            }}
            if (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dSetStudioCollision"") && m_glbRoot[""__mesh3dSetStudioCollision""] is Function)
            {{
               m_glbRoot[""__mesh3dSetStudioCollision""](true, m_drawSolids, m_drawPlats, m_drawLedges, []);
            }}
            if (m_drawSpawns && m_drawSpawns.length > 0)
            {{
               var charsC:Array = safeGetCharacters();
               for (var ciC:int = 0; ciC < charsC.length; ciC++)
               {{
                  var chC:* = charsC[ciC];
                  var spC:Object = m_drawSpawns[ciC % m_drawSpawns.length];
                  if (chC && spC)
                  {{
                     try
                     {{
                        chC.setStartPosition(new Point(Number(spC.x), Number(spC.y)));
                        chC.setSpawnPosition(new Point(Number(spC.x), Number(spC.y) - 90));
                     }}
                     catch (eSp:*) {{}}
                  }}
               }}
            }}
         }}
         else
         {{
            if (""setCustomBoxes"" in m_s3dCls)
            {{
               m_s3dCls.setCustomBoxes(m_glbHandle, """", 0, 62, 469);
            }}
            // Built-in 3D GLB nodes: 0=MainDeck, 1=PlatLeft, 2=PlatRight, 3=PlatTop, 4=PlatSmashville
            var showL:Boolean = (m_studioLayout == 0 || m_studioLayout == 3);
            var showR:Boolean = (m_studioLayout == 0 || m_studioLayout == 3);
            var showT:Boolean = (m_studioLayout == 0);
            var showSV:Boolean = (m_studioLayout == 2);
            if (""setNodeOffset"" in m_s3dCls)
            {{
               m_s3dCls.setNodeOffset(m_glbHandle, 1, 0, showL ? 0 : -999, 0);
               m_s3dCls.setNodeOffset(m_glbHandle, 2, 0, showR ? 0 : -999, 0);
               m_s3dCls.setNodeOffset(m_glbHandle, 3, 0, showT ? 0 : -999, 0);
               m_s3dCls.setNodeOffset(m_glbHandle, 4, 0, showSV ? 0 : -999, 0);
            }}
            maskRects.push({{ x:-232, y:62, w:464, h:88 }});
            var activeIds:Array = [];
            if (showL) {{ maskRects.push({{ x:-186, y:-14, w:118, h:28 }}); activeIds.push(0); }}
            if (showR) {{ maskRects.push({{ x:68, y:-14, w:118, h:28 }}); activeIds.push(1); }}
            if (showT) {{ maskRects.push({{ x:-58, y:-104, w:116, h:28 }}); activeIds.push(2); }}
            if (showSV) {{ maskRects.push({{ x:-175, y:-22, w:350, h:28 }}); activeIds.push(3); }}

            if (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dSetStudioCollision"") && m_glbRoot[""__mesh3dSetStudioCollision""] is Function)
            {{
               m_glbRoot[""__mesh3dSetStudioCollision""](false, null, null, null, activeIds);
            }}
         }}

         if (m_glbRoot && (""rebuildFloorMasks"" in m_glbRoot))
         {{
            m_glbRoot.rebuildFloorMasks(maskRects);
         }}
         m_glbAnimDirty = true;
      }}

      private function applySquiggleSettings(doSave:Boolean) : void
      {{
         applyStudioLayout();
         if (m_studioHueMode != 1 && m_studioHueMode != 3)
         {{
            setStageTintHex(uint(STUDIO_STAGE_HEX[m_studioStageCol]));
         }}
         if (m_studioHueMode != 2 && m_studioHueMode != 3)
         {{
            setBackdropColor(uint(STUDIO_BG_HEX[m_studioBgCol]));
         }}
         applyStudioFloorFx();
         refreshStudioMenuText();
         if (doSave) saveSquiggleSettings();
      }}

      private function stepSquiggleStudioAnim() : void
      {{
         if (m_disposed) return;
         if (!m_studioInited) initSquiggleStudio();
         // Smooth Hue Shifting (gentle drift)
         if (m_studioHueMode > 0)
         {{
            m_studioHueDeg = (m_studioHueDeg + 0.28) % 360;
            if (m_studioHueMode == 1 || m_studioHueMode == 3)
            {{
               setStageTintHex(hsvToRgbHex(m_studioHueDeg, 0.88, 0.92));
            }}
            if (m_studioHueMode == 2 || m_studioHueMode == 3)
            {{
               setBackdropColor(hsvToRgbHex((m_studioHueDeg + 180) % 360, 0.58, 0.86));
            }}
         }}
         // Smashville moving center 3D platform
         if (m_studioLayout == 2 && m_s3dCls && m_glbHandle > 0 && (""setNodeOffset"" in m_s3dCls))
         {{
            var svDxSsf2:Number = Math.sin(m_glbAnimTime * 0.9) * 115.0;
            var svDx3d:Number = svDxSsf2 / 38.6667;
            m_s3dCls.setNodeOffset(m_glbHandle, 4, svDx3d, 0, 0);
            var plats:Array = ensureStudioPlatBases();
            if (plats && m_studioPlatBaseX)
            {{
               for (var i:int = 0; i < plats.length; i++)
               {{
                  var pl:* = plats[i];
                  var pmc:* = pl ? pl.getMC() : null;
                  if (pmc && pmc.hasOwnProperty(""glbPlatIdx"") && int(pmc.glbPlatIdx) == 3)
                  {{
                     pl.setX(Number(m_studioPlatBaseX[i]) + svDxSsf2);
                     break;
                  }}
               }}
            }}
            m_glbAnimDirty = true;
         }}
      }}

      private function makeStudioLabel(txt:String, sz:int, col:uint, w:Number, h:Number, bold:Boolean = true, align:String = ""left"") : *
      {{
         var tfCls:Class = flash.utils.getDefinitionByName(""flash.text.TextField"") as Class;
         var fmtCls:Class = flash.utils.getDefinitionByName(""flash.text.TextFormat"") as Class;
         var tf:* = new tfCls();
         var fmt:* = new fmtCls(""_sans"", sz, col, bold);
         fmt.align = align;
         tf.defaultTextFormat = fmt;
         tf.selectable = false;
         tf.mouseEnabled = false;
         tf.width = w;
         tf.height = h;
         tf.text = txt;
         return tf;
      }}

      private function buildStudioPausePanel() : void
      {{
         if (m_studioPanel) return;
         var ovRoot:* = (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dOverlayRoot"")) ? m_glbRoot[""__mesh3dOverlayRoot""] : null;
         if (!ovRoot) return;
         var sprCls:Class = flash.utils.getDefinitionByName(""flash.display.Sprite"") as Class;
         var meCls:Class = flash.utils.getDefinitionByName(""flash.events.MouseEvent"") as Class;

         var panel:* = new sprCls();
         panel.x = 12;
         panel.y = 46;
         panel.scaleX = 0.72;
         panel.scaleY = 0.72;
         panel.graphics.beginFill(0x0B1020, 0.90);
         panel.graphics.lineStyle(2, 0x3B82F6, 0.95);
         panel.graphics.drawRoundRect(0, 0, 276, 268, 12, 12);
         panel.graphics.endFill();

         var title:* = makeStudioLabel(""SQUIGGLE 3D STUDIO"", 13, 0x93C5FD, 256, 22, true, ""center"");
         title.x = 10; title.y = 8;
         panel.addChild(title);

         m_studioRowLabels = [];
         m_studioRowBgs = [];
         for (var r:int = 0; r < 7; r++)
         {{
            var rowSpr:* = new sprCls();
            rowSpr.name = ""r"" + r;
            rowSpr.x = 10;
            rowSpr.y = 34 + r * 31;
            rowSpr.buttonMode = true;
            rowSpr.addEventListener(meCls.CLICK, onStudioRowClick);
            var lbl:* = makeStudioLabel("""", 12, 0xF8FAFC, 248, 22, true, ""left"");
            lbl.x = 8; lbl.y = 4;
            rowSpr.addChild(lbl);
            panel.addChild(rowSpr);
            m_studioRowBgs.push(rowSpr);
            m_studioRowLabels.push(lbl);
         }}

         var hint:* = makeStudioLabel(""Click or D-Pad/Attack | C-Stick: 3D Cam"", 10, 0x94A3B8, 256, 18, false, ""center"");
         hint.x = 10; hint.y = 248;
         panel.addChild(hint);

         ovRoot.addChild(panel);
         m_studioPanel = panel;
         refreshStudioMenuText();
      }}

      private function refreshStudioMenuText() : void
      {{
         if (!m_studioRowLabels || m_studioRowLabels.length < 7) return;
         var texts:Array = [
            ""Layout:  < "" + STUDIO_LAYOUTS[m_studioLayout] + "" >"",
            ""Stage:   < "" + STUDIO_STAGE_NAMES[m_studioStageCol] + "" >"",
            ""BG:      < "" + STUDIO_BG_NAMES[m_studioBgCol] + "" >"",
            ""Hue:     < "" + STUDIO_HUE_NAMES[m_studioHueMode] + "" >"",
            ""Floor:   < "" + STUDIO_FX_NAMES[m_studioFxMode] + "" >"",
            ""[ Draw Custom 3D Stage ]"",
            ""[ Hide Menu (Taunt) ]""
         ];
         for (var i:int = 0; i < 7; i++)
         {{
            m_studioRowLabels[i].text = texts[i];
            var bg:* = m_studioRowBgs[i];
            var sel:Boolean = (i == m_studioSelRow);
            bg.graphics.clear();
            bg.graphics.beginFill(i == 5 ? (sel ? 0x2563EB : 0x1D4ED8) : (sel ? 0x1E3A8A : 0x151D33), sel ? 0.95 : 0.72);
            bg.graphics.lineStyle(1, sel ? 0x60A5FA : 0x293548, 0.9);
            bg.graphics.drawRoundRect(0, 0, 256, 26, 6, 6);
            bg.graphics.endFill();
         }}
      }}

      private function onStudioRowClick(e:*) : void
      {{
         try
         {{
            var nm:String = String(e.currentTarget.name || """");
            var idx:int = int(nm.substr(1));
            m_studioSelRow = idx;
            activateStudioRow(idx, 1);
         }}
         catch (err:*) {{}}
      }}

      private function onDrawToolClick(e:*) : void
      {{
         try
         {{
            var nm:String = String(e.currentTarget.name || """");
            m_drawTool = int(nm.substr(1));
            redrawBlueprint();
         }}
         catch (err:*) {{}}
      }}

      private function onDrawActionClick(e:*) : void
      {{
         try
         {{
            var nm:String = String(e.currentTarget.name || """");
            if (nm == ""undo"")
            {{
               if (m_drawTool == 0 && m_drawSolids.length > 0) m_drawSolids.pop();
               else if (m_drawTool == 1 && m_drawPlats.length > 0) m_drawPlats.pop();
               else if ((m_drawTool == 2 || m_drawTool == 3) && m_drawLedges.length > 0) m_drawLedges.pop();
               else if (m_drawTool == 4 && m_drawSpawns.length > 0) m_drawSpawns.pop();
               redrawBlueprint();
            }}
            else if (nm == ""clear"")
            {{
               m_drawSolids = []; m_drawPlats = []; m_drawLedges = []; m_drawSpawns = [];
               redrawBlueprint();
            }}
            else if (nm == ""reset"")
            {{
               resetDefaultDrawStage();
               redrawBlueprint();
            }}
            else if (nm == ""apply"")
            {{
               m_studioLayout = 4;
               closeDraw3DEditor(true);
            }}
            else if (nm == ""cancel"")
            {{
               closeDraw3DEditor(false);
            }}
         }}
         catch (err:*) {{}}
      }}

      private function activateStudioRow(row:int, dir:int) : void
      {{
         if (row == 0) m_studioLayout = (m_studioLayout + dir + STUDIO_LAYOUTS.length) % STUDIO_LAYOUTS.length;
         else if (row == 1) m_studioStageCol = (m_studioStageCol + dir + STUDIO_STAGE_HEX.length) % STUDIO_STAGE_HEX.length;
         else if (row == 2) m_studioBgCol = (m_studioBgCol + dir + STUDIO_BG_HEX.length) % STUDIO_BG_HEX.length;
         else if (row == 3) m_studioHueMode = (m_studioHueMode + dir + STUDIO_HUE_NAMES.length) % STUDIO_HUE_NAMES.length;
         else if (row == 4) m_studioFxMode = (m_studioFxMode + dir + STUDIO_FX_NAMES.length) % STUDIO_FX_NAMES.length;
         else if (row == 5) {{ openDraw3DEditor(); return; }}
         else if (row == 6) {{ m_studioHidden = true; if (m_studioPanel) m_studioPanel.visible = false; return; }}
         applySquiggleSettings(true);
      }}

      private function stepSquigglePauseUi(pi:Object) : void
      {{
         if (!m_studioInited) initSquiggleStudio();
         var isPaused:Boolean = Boolean(pi && pi.paused);
         if (!isPaused)
         {{
            m_studioHidden = false;
            if (m_studioPanel) m_studioPanel.visible = false;
            if (m_drawOpen) closeDraw3DEditor(false);
            return;
         }}

         var tog:Boolean = Boolean(pi.toggle);
         if (tog && !m_studioPrevToggle && !m_drawOpen)
         {{
            m_studioHidden = !m_studioHidden;
         }}
         m_studioPrevToggle = tog;

         if (m_drawOpen)
         {{
            if (m_studioPanel) m_studioPanel.visible = false;
            return;
         }}

         if (!m_studioPanel) buildStudioPausePanel();
         if (m_studioPanel)
         {{
            m_studioPanel.visible = !m_studioHidden;
            if (m_studioPanel.parent) m_studioPanel.parent.setChildIndex(m_studioPanel, m_studioPanel.parent.numChildren - 1);
         }}
         if (m_studioHidden) return;

         var dx:int = int(pi.dx || 0);
         var dy:int = int(pi.dy || 0);
         var ok:Boolean = Boolean(pi.ok);
         if (dy != 0 && dy != m_studioPrevDy)
         {{
            m_studioSelRow = (m_studioSelRow + (dy > 0 ? 1 : -1) + 7) % 7;
            refreshStudioMenuText();
         }}
         if (dx != 0 && dx != m_studioPrevDx && m_studioSelRow < 5)
         {{
            activateStudioRow(m_studioSelRow, dx > 0 ? 1 : -1);
         }}
         if (ok && !m_studioPrevOk)
         {{
            activateStudioRow(m_studioSelRow, 1);
         }}
         m_studioPrevDx = dx;
         m_studioPrevDy = dy;
         m_studioPrevOk = ok;
      }}

      // --- Interactive 2D -> Live 3D Stage Draw Editor ---
      private function openDraw3DEditor() : void
      {{
         var ovRoot:* = (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dOverlayRoot"")) ? m_glbRoot[""__mesh3dOverlayRoot""] : null;
         if (!ovRoot) return;
         m_drawOpen = true;
         if (m_studioPanel) m_studioPanel.visible = false;
         if (m_drawOverlay)
         {{
            m_drawOverlay.visible = true;
            ovRoot.setChildIndex(m_drawOverlay, ovRoot.numChildren - 1);
            redrawBlueprint();
            return;
         }}

         var sprCls:Class = flash.utils.getDefinitionByName(""flash.display.Sprite"") as Class;
         var meCls:Class = flash.utils.getDefinitionByName(""flash.events.MouseEvent"") as Class;

         var ov:* = new sprCls();
         ov.scaleX = 640.0 / 960.0;
         ov.scaleY = 360.0 / 540.0;
         ov.graphics.beginFill(0x070B16, 0.94);
         ov.graphics.drawRect(0, 0, 960, 540);
         ov.graphics.endFill();

         var barTitle:* = makeStudioLabel(""DRAW 3D STAGE EDITOR  (Drag boxes | Click ledges/spawns)"", 13, 0x93C5FD, 480, 22, true, ""left"");
         barTitle.x = 16; barTitle.y = 10;
         ov.addChild(barTitle);

         m_drawToolBtns = [];
         for (var ti:int = 0; ti < DRAW_TOOLS.length; ti++)
         {{
            var tb:* = new sprCls();
            tb.name = ""t"" + ti;
            tb.x = 16 + ti * 86;
            tb.y = 38;
            tb.buttonMode = true;
            tb.addEventListener(meCls.CLICK, onDrawToolClick);
            var tLbl:* = makeStudioLabel(DRAW_TOOLS[ti], 11, 0xF8FAFC, 78, 20, true, ""center"");
            tLbl.y = 4;
            tb.addChild(tLbl);
            ov.addChild(tb);
            m_drawToolBtns.push(tb);
         }}

         var actions:Array = [
            {{ id:""undo"", label:""Undo"", col:0x475569, x:468, w:68 }},
            {{ id:""clear"", label:""Clear"", col:0x991B1B, x:544, w:68 }},
            {{ id:""reset"", label:""Reset BF"", col:0x334155, x:620, w:84 }},
            {{ id:""apply"", label:""Apply 3D & Save"", col:0x16A34A, x:712, w:136 }},
            {{ id:""cancel"", label:""Cancel"", col:0x64748B, x:858, w:78 }}
         ];
         for (var ai:int = 0; ai < actions.length; ai++)
         {{
            var act:Object = actions[ai];
            var bw:Number = Number(act.w);
            var ab:* = new sprCls();
            ab.name = String(act.id);
            ab.x = act.x; ab.y = 38; ab.buttonMode = true;
            ab.graphics.beginFill(act.col, 0.95);
            ab.graphics.drawRoundRect(0, 0, bw, 24, 6, 6);
            ab.graphics.endFill();
            var aLbl:* = makeStudioLabel(act.label, 11, 0xFFFFFF, bw, 20, true, ""center"");
            aLbl.y = 4;
            ab.addChild(aLbl);
            ab.addEventListener(meCls.CLICK, onDrawActionClick);
            ov.addChild(ab);
         }}

         var canvas:* = new sprCls();
         canvas.x = 30;
         canvas.y = 74;
         canvas.addEventListener(meCls.MOUSE_DOWN, onDrawMouseDown);
         canvas.addEventListener(meCls.MOUSE_MOVE, onDrawMouseMove);
         canvas.addEventListener(meCls.MOUSE_UP, onDrawMouseUp);
         ov.addChild(canvas);
         m_drawCanvas = canvas;

         ovRoot.addChild(ov);
         m_drawOverlay = ov;
         redrawBlueprint();
      }}

      private function closeDraw3DEditor(apply:Boolean) : void
      {{
         m_drawOpen = false;
         m_drawDrag = false;
         if (m_drawOverlay) m_drawOverlay.visible = false;
         if (apply)
         {{
            applySquiggleSettings(true);
         }}
      }}

      private function screenToSsf2X(cx:Number) : Number {{ return (cx - 450) * (640.0 / 900.0); }}
      private function screenToSsf2Y(cy:Number) : Number {{ return (cy - 245) * (380.0 / 440.0); }}
      private function ssf2ToScreenX(sx:Number) : Number {{ return 450 + sx * (900.0 / 640.0); }}
      private function ssf2ToScreenY(sy:Number) : Number {{ return 245 + sy * (440.0 / 380.0); }}

      private function onDrawMouseDown(e:*) : void
      {{
         var sx:Number = Math.round(screenToSsf2X(m_drawCanvas.mouseX) / 4) * 4;
         var sy:Number = Math.round(screenToSsf2Y(m_drawCanvas.mouseY) / 4) * 4;
         if (m_drawTool == 0 || m_drawTool == 1)
         {{
            m_drawDrag = true;
            m_drawX0 = m_drawX1 = sx;
            m_drawY0 = m_drawY1 = sy;
         }}
         else if (m_drawTool == 2 || m_drawTool == 3)
         {{
            m_drawLedges.push({{ x:sx, y:sy, right:(m_drawTool == 3) }});
            redrawBlueprint();
         }}
         else if (m_drawTool == 4)
         {{
            if (m_drawSpawns.length >= 4) m_drawSpawns.shift();
            m_drawSpawns.push({{ x:sx, y:sy }});
            redrawBlueprint();
         }}
      }}

      private function onDrawMouseMove(e:*) : void
      {{
         if (!m_drawDrag) return;
         m_drawX1 = Math.round(screenToSsf2X(m_drawCanvas.mouseX) / 4) * 4;
         m_drawY1 = Math.round(screenToSsf2Y(m_drawCanvas.mouseY) / 4) * 4;
         redrawBlueprint();
      }}

      private function onDrawMouseUp(e:*) : void
      {{
         if (!m_drawDrag) return;
         m_drawDrag = false;
         var x0:Number = Math.min(m_drawX0, m_drawX1);
         var x1:Number = Math.max(m_drawX0, m_drawX1);
         var y0:Number = Math.min(m_drawY0, m_drawY1);
         var y1:Number = Math.max(m_drawY0, m_drawY1);
         if (x1 - x0 >= 16)
         {{
            if (m_drawTool == 0)
            {{
               m_drawSolids.push({{ x0:x0, y0:y0, x1:x1, y1:Math.max(y0 + 20, y1) }});
            }}
            else if (m_drawTool == 1 && m_drawPlats.length < 8)
            {{
               m_drawPlats.push({{ x0:x0, y0:y0, x1:x1, y1:Math.max(y0 + 14, y1) }});
            }}
         }}
         redrawBlueprint();
      }}

      private function redrawBlueprint() : void
      {{
         if (!m_drawCanvas) return;
         var ti:int = 0;
         for (ti = 0; ti < m_drawToolBtns.length; ti++)
         {{
            var tb:* = m_drawToolBtns[ti];
            var on:Boolean = (ti == m_drawTool);
            tb.graphics.clear();
            tb.graphics.beginFill(on ? 0x2563EB : 0x1E293B, 0.95);
            tb.graphics.lineStyle(1, on ? 0x93C5FD : 0x334155, 1);
            tb.graphics.drawRoundRect(0, 0, 78, 24, 6, 6);
            tb.graphics.endFill();
         }}

         var g:* = m_drawCanvas.graphics;
         g.clear();
         g.beginFill(0x0F172A, 0.96);
         g.lineStyle(2, 0x334155, 1);
         g.drawRect(0, 0, 900, 440);
         g.endFill();

         // Grid lines
         g.lineStyle(1, 0x1E293B, 0.8);
         for (var gx:int = 45; gx < 900; gx += 45) {{ g.moveTo(gx, 0); g.lineTo(gx, 440); }}
         for (var gy:int = 44; gy < 440; gy += 44) {{ g.moveTo(0, gy); g.lineTo(900, gy); }}
         // Center axes
         g.lineStyle(1, 0x3B82F6, 0.35);
         g.moveTo(450, 0); g.lineTo(450, 440);
         g.moveTo(0, ssf2ToScreenY(62)); g.lineTo(900, ssf2ToScreenY(62));

         // Solid blocks (royal blue)
         var i:int = 0;
         for (i = 0; i < m_drawSolids.length; i++)
         {{
            var sb:Object = m_drawSolids[i];
            g.beginFill(0x1D4ED8, 0.85);
            g.lineStyle(2, 0x000000, 1);
            g.drawRect(ssf2ToScreenX(sb.x0), ssf2ToScreenY(sb.y0), ssf2ToScreenX(sb.x1) - ssf2ToScreenX(sb.x0), ssf2ToScreenY(sb.y1) - ssf2ToScreenY(sb.y0));
            g.endFill();
         }}
         // Soft platforms (cyan)
         for (i = 0; i < m_drawPlats.length; i++)
         {{
            var pb:Object = m_drawPlats[i];
            g.beginFill(0x06B6D4, 0.85);
            g.lineStyle(2, 0x000000, 1);
            g.drawRect(ssf2ToScreenX(pb.x0), ssf2ToScreenY(pb.y0), ssf2ToScreenX(pb.x1) - ssf2ToScreenX(pb.x0), Math.max(10, ssf2ToScreenY(pb.y1) - ssf2ToScreenY(pb.y0)));
            g.endFill();
         }}
         // Ledges (orange triangles)
         for (i = 0; i < m_drawLedges.length; i++)
         {{
            var lg:Object = m_drawLedges[i];
            var lx:Number = ssf2ToScreenX(lg.x);
            var ly:Number = ssf2ToScreenY(lg.y);
            g.beginFill(0xF97316, 1);
            g.lineStyle(1, 0xFFFFFF, 1);
            g.drawCircle(lx, ly, 6);
            g.endFill();
         }}
         // Spawns (green circles)
         for (i = 0; i < m_drawSpawns.length; i++)
         {{
            var sp:Object = m_drawSpawns[i];
            g.beginFill(0x22C55E, 1);
            g.lineStyle(2, 0xFFFFFF, 1);
            g.drawCircle(ssf2ToScreenX(sp.x), ssf2ToScreenY(sp.y), 8);
            g.endFill();
         }}
         // Active drag preview
         if (m_drawDrag)
         {{
            var px0:Number = ssf2ToScreenX(Math.min(m_drawX0, m_drawX1));
            var py0:Number = ssf2ToScreenY(Math.min(m_drawY0, m_drawY1));
            var px1:Number = ssf2ToScreenX(Math.max(m_drawX0, m_drawX1));
            var py1:Number = ssf2ToScreenY(Math.max(m_drawY0, m_drawY1));
            g.beginFill(m_drawTool == 0 ? 0x3B82F6 : 0x22D3EE, 0.45);
            g.lineStyle(2, 0xFFFFFF, 0.9);
            g.drawRect(px0, py0, px1 - px0, Math.max(10, py1 - py0));
            g.endFill();
         }}
      }}

      private function disposeSquiggleStudio() : void
      {{
         try {{ if (m_studioPanel && m_studioPanel.parent) m_studioPanel.parent.removeChild(m_studioPanel); }} catch (e1:*) {{}}
         try {{ if (m_drawOverlay && m_drawOverlay.parent) m_drawOverlay.parent.removeChild(m_drawOverlay); }} catch (e2:*) {{}}
         m_studioPanel = null;
         m_drawOverlay = null;
         m_drawCanvas = null;
         m_drawOpen = false;
         m_studioInited = false;
      }}

      private function postCameraSync() : void
      {{
         if (m_disposed) return;
         updateMugenCamera(false);
         var cam:* = safeGetCamera();
         if (!cam) return;
         var camMC:* = cam.getMC();
         var camX:Number = camMC ? camMC.x : 0;
         var camY:Number = camMC ? camMC.y : 0;
         var mid:* = this.getMidground();
         var root:* = mid && mid.parent ? mid.parent : mid;
         if (root && root.hasParallaxLayers && (camX != m_lastSyncCamX || camY != m_lastSyncCamY))
         {{
            m_lastSyncCamX = camX;
            m_lastSyncCamY = camY;
            syncWorldLayers(false);
         }}
         if (m_gml)
         {{
            m_gml.reRenderParallax(camX, camY);
         }}
         renderGlb3D();
      }}

      private function updateMugenCamera(snap:Boolean) : void
      {{
         // Handled natively by Vcam via minZoomHeight, width/height, lockZoom, and camBounds so we never fight Vcam.followTargets().
      }}

      private function updateMugenCornerWalls() : void
      {{
         if (m_useAether) return;
         var cfg:Object = StagePackRuntime.config;
         if (!cfg || !cfg.mugenCamera) return;
         var mc:Object = cfg.mugenCamera;
         var wallL:Number = Number(mc.wallLeft);
         var wallR:Number = Number(mc.wallRight);
         if (isNaN(wallL) || isNaN(wallR) || wallL >= wallR) return;

         var chars:Array = safeGetCharacters();
         var i:int = 0;
         for (i = 0; i < chars.length; i++)
         {{
            var ch:* = chars[i];
            if (!ch) continue;
            var cx:Number = 0;
            var vx:Number = 0;
            var dmg:Number = 0;
            try
            {{
               cx = Number(ch.getX());
               vx = Number(ch.getXSpeed());
               dmg = Number(ch.getDamage());
            }}
            catch (e:*)
            {{
               continue;
            }}
            if (isNaN(cx) || isNaN(vx)) continue;

            // Left invisible MUGEN corner barrier (KoF Stadium style: normal hits bounce, huge KO hits break through)
            if (cx < wallL && cx > wallL - 55)
            {{
               var breakL:Boolean = (vx <= -17.5) || (vx <= -13.0 && dmg >= 90);
               if (breakL)
               {{
                  try
                  {{
                     var camL:* = safeGetCamera();
                     if (camL && camL.shake is Function) camL.shake(4);
                  }}
                  catch (e2:*) {{}}
                  ch.setX(wallL - 60);
               }}
               else
               {{
                  ch.setX(wallL);
                  if (vx < -4.5) ch.setXSpeed(-vx * 0.55, true);
                  else if (vx < 0) ch.setXSpeed(0, true);
               }}
            }}
            // Right invisible MUGEN corner barrier
            else if (cx > wallR && cx < wallR + 55)
            {{
               var breakR:Boolean = (vx >= 17.5) || (vx >= 13.0 && dmg >= 90);
               if (breakR)
               {{
                  try
                  {{
                     var camR:* = safeGetCamera();
                     if (camR && camR.shake is Function) camR.shake(4);
                  }}
                  catch (e3:*) {{}}
                  ch.setX(wallR + 60);
               }}
               else
               {{
                  ch.setX(wallR);
                  if (vx > 4.5) ch.setXSpeed(-vx * 0.55, true);
                  else if (vx > 0) ch.setXSpeed(0, true);
               }}
            }}
         }}
      }}

      private function enforceLockedCameraZoom() : void
      {{
         var cfg:Object = StagePackRuntime.config;
         if (!cfg || !cfg.camera || !cfg.camera.lockZoom) return;
         var cam:* = safeGetCamera();
         if (!cam || cam.getMode() != 0) return;
         var camMC:* = cam.getMC();
         if (camMC && camMC.width > Number(cfg.camera.width) + 0.5)
         {{
            camMC.width = Number(cfg.camera.width);
            camMC.height = Number(cfg.camera.height);
         }}
      }}

      private function syncWorldLayers(advanceTick:Boolean) : void
      {{
         var mid:* = this.getMidground();
         var root:* = mid && mid.parent ? mid.parent : mid;
         if (!root || !root.worldLayers)
         {{
            return;
         }}
         var camX:Number = 0;
         var camY:Number = 0;
         var cam:* = safeGetCamera();
         var camMC:* = cam ? cam.getMC() : null;
         if (camMC)
         {{
            camX = camMC.x;
            camY = camMC.y;
         }}
         var i:int = 0;
         for (i = 0; i < root.worldLayers.length; i++)
         {{
            var s:Object = root.worldLayers[i];
            if (!s) continue;
            var isDynamic:Boolean = (s.total > 1) || (s.parX != 0) || (s.parY != 0) || (s.autoX != 0) || (s.autoY != 0) || (s.sinAx != 0) || (s.sinAy != 0) || s.tileX || s.tileY;
            if (!isDynamic) continue;
            if (advanceTick)
            {{
               s.scrollX += s.autoX;
               s.scrollY += s.autoY;
               s.sinTick++;
               if (s.total > 1 && s.ticks < 900000)
               {{
                  s.tick++;
                  var effTicks:int = m_lowQuality ? (int(s.ticks) * 2) : int(s.ticks);
                  if (s.tick >= effTicks)
                  {{
                     s.tick = 0;
                     s.frame = (s.frame + 1) % s.total;
                     if (s.tileShape != null)
                     {{
                        root.redrawTiledLayer(s);
                     }}
                     else if (s.bmp)
                     {{
                        var nextBmd:* = root.getWorldFrame(s, s.frame);
                        if (nextBmd && s.bmp.bitmapData != nextBmd)
                        {{
                           s.bmp.bitmapData = nextBmd;
                        }}
                     }}
                  }}
               }}
            }}
            var sinOffX:Number = (s.sinAx != 0 && s.sinPx != 0) ? (s.sinAx * Math.sin(((s.sinTick * 2.0 + s.sinPhx) / s.sinPx) * Math.PI * 2.0)) : 0;
            var sinOffY:Number = (s.sinAy != 0 && s.sinPy != 0) ? (s.sinAy * Math.sin(((s.sinTick * 2.0 + s.sinPhy) / s.sinPy) * Math.PI * 2.0)) : 0;
            var ax:Number = s.baseX + camX * s.parX + s.scrollX + sinOffX;
            var ay:Number = s.baseY + camY * s.parY + s.scrollY + sinOffY;
            var nx:Number = ax;
            if (s.tileX)
            {{
               var spanW:Number = s.fw * s.sx;
               if (spanW > 0)
               {{
                  var remX:Number = ((ax - camX) % spanW + spanW) % spanW;
                  nx = camX + remX - spanW;
               }}
            }}
            if (Math.abs(s.holder.x - nx) > 0.01) s.holder.x = nx;
            var ny:Number = ay;
            if (s.tileY)
            {{
               var spanH:Number = s.fh * s.sy;
               if (spanH > 0)
               {{
                  var remY:Number = ((ay - camY) % spanH + spanH) % spanH;
                  ny = camY + remY - spanH;
               }}
            }}
            if (Math.abs(s.holder.y - ny) > 0.01) s.holder.y = ny;
         }}
      }}

      private function stepGlbAnim() : void
      {{
         var cfg:Object = StagePackRuntime.config;
         if (!cfg || !cfg.glbModel || !cfg.glbModel.animated) return;
         m_glbAnimTime += 1.0 / 30.0;
         m_glbAnimTick++;
         try
         {{
            var hasGlb3d:Boolean = Boolean(m_s3dCls && m_glbHandle > 0);
            if (hasGlb3d && cfg.glbModel.relPath && (""setAnimTime"" in m_s3dCls))
            {{
               m_s3dCls.setAnimTime(m_glbHandle, m_glbAnimTime);
               // Full 30 FPS whenever camera moves (renderGlb3D checks camX/Y/W/H); steady-camera water/shimmer at 15 FPS halves GPU readbacks!
               if ((m_glbAnimTick & 1) == 0) m_glbAnimDirty = true;
            }}
            if (hasGlb3d && cfg.glbModel.studioMode)
            {{
               stepSquiggleStudioAnim();
               if (m_studioHueMode > 0 || m_studioLayout == 2) m_glbAnimDirty = true;
            }}
            if (cfg.glbModel.stageBuilder)
            {{
               if (m_lastStudioFxMode != m_studioFxMode)
               {{
                  applyStudioFloorFx();
                  m_lastStudioFxMode = m_studioFxMode;
               }}
               if (m_studioHueMode > 0)
               {{
                  m_studioHueDeg = (m_studioHueDeg + 0.28) % 360;
                  if (m_studioHueMode == 1 || m_studioHueMode == 3) setStageTintHex(hsvToRgbHex(m_studioHueDeg, 0.88, 0.92));
                  if (m_studioHueMode == 2 || m_studioHueMode == 3) setBackdropColor(hsvToRgbHex((m_studioHueDeg + 180) % 360, 0.58, 0.86));
                  if (hasGlb3d) m_glbAnimDirty = true;
               }}
               if (m_sbMovers && m_sbMovers.length > 0)
               {{
                  for (var mvi:int = 0; mvi < m_sbMovers.length; mvi++)
                  {{
                     var mv:Object = m_sbMovers[mvi];
                     var mdir:Number = mv.reverse ? -1.0 : 1.0;
                     var ang:Number = m_glbAnimTime * Number(mv.speed || 0.9) * mdir + Number(mv.phase || 0);
                     var amp:Number = Number(mv.amp || 90);
                     var ampY:Number = Number(mv.ampY || amp);
                     var mease:String = String(mv.ease || ""sine"");
                     var dxSsf2:Number = 0; var dySsf2:Number = 0;
                     if (mv.mode == ""horiz"") dxSsf2 = sbMotionWave(ang, mease) * amp;
                     else if (mv.mode == ""vert"") dySsf2 = sbMotionWave(ang, mease) * ampY;
                     else if (mv.mode == ""diag"") {{ var mdw:Number = sbMotionWave(ang, mease); dxSsf2 = mdw * amp; dySsf2 = mdw * ampY; }}
                     else if (mv.mode == ""circle"") {{ dxSsf2 = Math.cos(ang) * amp; dySsf2 = Math.sin(ang) * (mv.ampY ? ampY : (amp * 0.65)); }}
                     if (hasGlb3d && (""setCustomBatchOffset"" in m_s3dCls))
                     {{
                        m_s3dCls.setCustomBatchOffset(m_glbHandle, int(mv.shapeId), dxSsf2 / 38.6667, -dySsf2 / 38.6667, 0);
                     }}
                     if (mv.sprite)
                     {{
                        mv.sprite.x = Number(mv.baseX || 0) + dxSsf2;
                        mv.sprite.y = Number(mv.baseY || 0) + dySsf2;
                     }}
                     if (m_glbRoot && m_glbRoot.hasOwnProperty(""__mesh3dMoveCustomShape"") && m_glbRoot[""__mesh3dMoveCustomShape""] is Function)
                     {{
                        m_glbRoot[""__mesh3dMoveCustomShape""](int(mv.shapeId), dxSsf2, dySsf2);
                     }}
                  }}
                  if (hasGlb3d) m_glbAnimDirty = true;
               }}
            }}
            var mps:Array = cfg.glbModel.movingPlats as Array;
            if (hasGlb3d && mps && mps.length > 0 && (""setNodeOffset"" in m_s3dCls))
            {{
               var hazardsOn:Boolean = safeIsHazardsOn();
               var plats:Array = safeGetPlatforms();
               if (!m_glbPlatBaseYs && plats && plats.length > 0)
               {{
                  m_glbPlatBaseYs = [];
                  var bi:int = 0;
                  for (bi = 0; bi < plats.length; bi++)
                  {{
                     m_glbPlatBaseYs.push(plats[bi] ? Number(plats[bi].getY()) : 0);
                  }}
               }}
               var mi:int = 0;
               for (mi = 0; mi < mps.length; mi++)
               {{
                  var mp:Object = mps[mi];
                  var dySsf2:Number = hazardsOn ? (Math.sin(m_glbAnimTime * Number(mp.speed || 0.65) + Number(mp.phase || 0)) * Number(mp.amp || 0)) : 0.0;
                  var dy3d:Number = -dySsf2 * Number(mp.uPerPx || 0.031895);
                  m_s3dCls.setNodeOffset(m_glbHandle, int(mp.nodeIdx), 0.0, dy3d, 0.0);
                  var wantIdx:int = int(mp.platIdx);
                  if (plats && m_glbPlatBaseYs)
                  {{
                     var pi:int = 0;
                     for (pi = 0; pi < plats.length; pi++)
                     {{
                        var pl:* = plats[pi];
                        var pmc:* = pl ? pl.getMC() : null;
                        if (pmc && pmc.hasOwnProperty(""glbPlatIdx"") && int(pmc.glbPlatIdx) == wantIdx)
                        {{
                           pl.setY(Number(m_glbPlatBaseYs[pi]) + dySsf2);
                           break;
                        }}
                     }}
                  }}
               }}
               if (hazardsOn && ((m_glbAnimTick & 1) == 0)) m_glbAnimDirty = true;
            }}
         }}
         catch (ea:*) {{}}
      }}

      private function stepPictoHazards() : void
      {{
         var cfg:Object = StagePackRuntime.config;
         if (!cfg || !cfg.pictoHazards) return;
         var ph:Object = cfg.pictoHazards;
         var modes:Array = ph.modes as Array;
         if (!modes || modes.length == 0) return;

         var mid:* = this.getMidground();
         var root:* = mid && mid.parent ? mid.parent : mid;
         var wls:Array = root ? (root.worldLayers as Array) : null;
         var plats:Array = safeGetPlatforms();

         if (!m_glbPlatBaseYs && plats && plats.length > 0)
         {{
            m_glbPlatBaseYs = [];
            var bi:int = 0;
            for (bi = 0; bi < plats.length; bi++)
            {{
               m_glbPlatBaseYs.push(plats[bi] ? Number(plats[bi].getY()) : 0);
            }}
         }}

         if (!m_pictoInitDone)
         {{
            m_pictoInitDone = true;
            m_pictoCooldowns = [0, 0, 0, 0, 0, 0, 0, 0];
            // Hide all hazard sketches & platforms initially
            if (wls)
            {{
               for (var wi:int = 0; wi < wls.length; wi++)
               {{
                  if (wls[wi] && wls[wi].holder) {{ wls[wi].holder.alpha = 0; wls[wi].holder.visible = false; }}
               }}
            }}
         }}

         var hazardsOn:Boolean = safeIsHazardsOn();
         if (!hazardsOn)
         {{
            m_pictoActiveIdx = -1;
            if (wls)
            {{
               for (var hwi:int = 0; hwi < wls.length; hwi++)
               {{
                  if (wls[hwi] && wls[hwi].holder) {{ wls[hwi].holder.alpha = 0; wls[hwi].holder.visible = false; }}
               }}
            }}
            if (plats)
            {{
               for (var hpi:int = 0; hpi < plats.length; hpi++)
               {{
                  var hpl:* = plats[hpi];
                  var hmc:* = hpl ? hpl.getMC() : null;
                  if (hmc && hmc.hasOwnProperty(""glbPlatIdx"")) hpl.setY(30000);
               }}
            }}
            return;
         }}

         // Cycle: 10s (300 ticks) active -> 3.5s (105 ticks) blank rest -> next non-repeating random sketch
         var activeTicks:int = int(ph.activeTicks || 300);
         var restTicks:int = int(ph.restTicks || 105);
         m_pictoTick++;
         if (m_pictoActiveIdx < 0)
         {{
            // Start first hazard quickly (after 2s = 60 ticks)
            var waitNeed:int = (m_pictoDeck == null) ? 60 : restTicks;
            if (m_pictoTick >= waitNeed)
            {{
               m_pictoTick = 0;
               if (!m_pictoDeck || m_pictoDeck.length == 0)
               {{
                  m_pictoDeck = [];
                  for (var di:int = 0; di < modes.length; di++) m_pictoDeck.push(di);
                  for (var si:int = m_pictoDeck.length - 1; si > 0; si--)
                  {{
                     var rj:int = int(Math.floor(Math.random() * (si + 1)));
                     var tmp:* = m_pictoDeck[si]; m_pictoDeck[si] = m_pictoDeck[rj]; m_pictoDeck[rj] = tmp;
                  }}
               }}
               m_pictoActiveIdx = int(m_pictoDeck.pop());
            }}
         }}
         else if (m_pictoTick >= activeTicks)
         {{
            m_pictoTick = 0;
            m_pictoActiveIdx = -1;
         }}

         var activeMode:Object = (m_pictoActiveIdx >= 0 && m_pictoActiveIdx < modes.length) ? modes[m_pictoActiveIdx] : null;
         var activeLayerIdx:int = activeMode ? int(activeMode.worldLayerIdx) : -1;
         var activePlatIds:Array = activeMode ? (activeMode.platIndices as Array) : null;

         // Smooth fade in/out of active black-ink sketch layer
         if (wls)
         {{
            for (var li:int = 0; li < wls.length; li++)
            {{
               var entry:Object = wls[li];
               if (!entry || !entry.holder) continue;
               var wantVis:Boolean = (li == activeLayerIdx);
               var a:Number = Number(entry.holder.alpha);
               if (wantVis)
               {{
                  entry.holder.visible = true;
                  if (a < 1.0) entry.holder.alpha = Math.min(1.0, a + 0.08);
               }}
               else if (a > 0.01)
               {{
                  a = Math.max(0.0, a - 0.08);
                  entry.holder.alpha = a;
                  if (a <= 0.01) entry.holder.visible = false;
               }}
               else
               {{
                  entry.holder.visible = false;
               }}
            }}
         }}

         // Activate/deactivate matching SSF2Platforms
         if (plats && m_glbPlatBaseYs)
         {{
            for (var pi:int = 0; pi < plats.length; pi++)
            {{
               var pl:* = plats[pi];
               var pmc:* = pl ? pl.getMC() : null;
               if (!pmc || !pmc.hasOwnProperty(""glbPlatIdx"")) continue;
               var gIdx:int = int(pmc.glbPlatIdx);
               var isOn:Boolean = false;
               if (activePlatIds)
               {{
                  for (var ki:int = 0; ki < activePlatIds.length; ki++)
                  {{
                     if (int(activePlatIds[ki]) == gIdx) {{ isOn = true; break; }}
                  }}
               }}
               pl.setY(isOn ? Number(m_glbPlatBaseYs[pi]) : 30000);
            }}
         }}

         // Apply active hazard physics (wind, spring, fire)
         if (!activeMode) return;
         var chars:Array = safeGetCharacters();
         if (!chars || chars.length == 0) return;
         var ci:int = 0;
         for (ci = 0; ci < m_pictoCooldowns.length; ci++)
         {{
            if (m_pictoCooldowns[ci] > 0) m_pictoCooldowns[ci]--;
         }}

         var windX:Number = Number(activeMode.windX || 0);
         var springs:Array = activeMode.springs as Array;
         var fires:Array = activeMode.fires as Array;

         for (ci = 0; ci < chars.length; ci++)
         {{
            var ch:* = chars[ci];
            if (!ch) continue;
            var cx:Number = 0;
            var cy:Number = 0;
            try {{ cx = Number(ch.getX()); cy = Number(ch.getY()); }} catch (ec:*) {{ continue; }}

            if (windX != 0)
            {{
               try {{ ch.setX(cx + windX); }} catch (ew:*) {{}}
            }}

            if (springs && (ci >= m_pictoCooldowns.length || m_pictoCooldowns[ci] <= 0))
            {{
               for (var spi:int = 0; spi < springs.length; spi++)
               {{
                  var sp:Object = springs[spi];
                  if (cx >= Number(sp.x0) && cx <= Number(sp.x1) && cy >= Number(sp.y0) && cy <= Number(sp.y1))
                  {{
                     try {{ ch.setYSpeed(Number(sp.vy || -13.5)); }} catch (esp:*) {{}}
                     if (ci < m_pictoCooldowns.length) m_pictoCooldowns[ci] = 14;
                     break;
                  }}
               }}
            }}

            if (fires && (ci >= m_pictoCooldowns.length || m_pictoCooldowns[ci] <= 0))
            {{
               for (var fi:int = 0; fi < fires.length; fi++)
               {{
                  var fr:Object = fires[fi];
                  if (cx >= Number(fr.x0) && cx <= Number(fr.x1) && cy >= Number(fr.y0) && cy <= Number(fr.y1))
                  {{
                     try
                     {{
                        ch.setYSpeed(Number(fr.vy || -9.5));
                        ch.addDamage(Number(fr.dmg || 5));
                     }}
                     catch (efr:*) {{}}
                     if (ci < m_pictoCooldowns.length) m_pictoCooldowns[ci] = 22;
                     break;
                  }}
               }}
            }}
         }}
      }}

      override public function update() : void
      {{
         if (m_disposed) return;
         m_qualityTick++;
         if (m_qualityTick % 30 == 0) refreshQualitySetting();
         updateMugenCamera(false);
         updateMugenCornerWalls();
         enforceLockedCameraZoom();
         syncWorldLayers(true);
         stepGlbAnim();
         stepStageBuilderTargets();
         stepPictoHazards();
         if (m_gml)
         {{
            var camX:Number = 0;
            var camY:Number = 0;
            var cam:* = safeGetCamera();
            var camMC:* = cam ? cam.getMC() : null;
            if (camMC)
            {{
               camX = camMC.x;
               camY = camMC.y;
            }}
            m_gml.stepAndDraw(camX, camY);
         }}
         var bgs:Array = this.getCameraBackgrounds();
         if (bgs)
         {{
            var i:int = 0;
            for (i = 0; i < bgs.length; i++)
            {{
               var entry:* = bgs[i];
               var mc:* = entry ? entry.mc : null;
               if (mc && mc.stepAnim is Function)
               {{
                  mc.stepAnim();
               }}
            }}
         }}
      }}
   }}
}}
";
        }

        private static string? FindSmallDonorStageSwf(string shellRoot)
        {
            var dataStage = Path.Combine(shellRoot, "data", "stage");
            if (Directory.Exists(dataStage))
            {
                foreach (var preferred in new[] { "casinonightzone.swf", "casinonightzone.ssf", "butterbuilding.swf", "butterbuilding.ssf", "finaldestination.swf", "finaldestination.ssf", "battlefield.swf", "battlefield.ssf" })
                {
                    var p = Path.Combine(dataStage, preferred);
                    if (File.Exists(p)) return p;
                }
                var any = Directory.EnumerateFiles(dataStage, "*.swf")
                    .Concat(Directory.EnumerateFiles(dataStage, "*.ssf"))
                    .OrderBy(f => new FileInfo(f).Length)
                    .FirstOrDefault();
                if (any != null) return any;
            }
            var expStage = Path.Combine(shellRoot, "expansions", "stages");
            if (Directory.Exists(expStage))
            {
                var any = Directory.EnumerateFiles(expStage, "*.swf", SearchOption.AllDirectories)
                    .FirstOrDefault();
                if (any != null) return any;
            }
            return null;
        }

        internal static void PruneDonorClasses(string pulledRoot)
        {
            foreach (var file in Directory.EnumerateFiles(pulledRoot, "*.as", SearchOption.AllDirectories).ToList())
            {
                if (file.Contains($"{Path.DirectorySeparatorChar}externs{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase) ||
                    file.Contains("_fla" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(file);
                    continue;
                }
                var src = File.ReadAllText(file);
                var name = FrayStageExportService.FirstClassName(src);
                if (string.IsNullOrEmpty(name))
                {
                    File.Delete(file);
                    continue;
                }
                if (name == "Main" || name.StartsWith("Main_", StringComparison.Ordinal) ||
                    name.StartsWith("stage_", StringComparison.Ordinal) ||
                    name.EndsWith("_pack", StringComparison.Ordinal))
                {
                    File.Delete(file);
                    continue;
                }
                var pkg = Regex.Match(src, @"(?m)^\s*package\s+([A-Za-z_][\w.]*)");
                if (pkg.Success)
                {
                    var p = pkg.Groups[1].Value;
                    if (p == "mx" || p == "flash" || p == "adobe" ||
                        p.StartsWith("mx.", StringComparison.Ordinal) ||
                        p.StartsWith("flash.", StringComparison.Ordinal) ||
                        p.StartsWith("adobe.", StringComparison.Ordinal))
                    {
                        File.Delete(file);
                        continue;
                    }
                }
                // Drop donor-specific Main/Stage subclasses (keep SSF2Asset, SSF2Stage, SSF2API, etc.)
                if (!name.StartsWith("SSF2", StringComparison.Ordinal) &&
                    (Regex.IsMatch(src, @"\bextends\s+(?:SSF2Asset|SSF2Stage)\b") ||
                     src.Contains("register(\"id\"", StringComparison.Ordinal)))
                {
                    File.Delete(file);
                }
            }
        }

        private static string SourceRootFromPulled(string pulledRoot)
        {
            var sample = Directory.EnumerateFiles(pulledRoot, "SSF2Stage.as", SearchOption.AllDirectories).FirstOrDefault();
            return sample != null ? Path.GetDirectoryName(sample)! : pulledRoot;
        }

        internal static string? AirConfig(string n2fRoot)
        {
            foreach (var rel in new[]
                     {
                         Path.Combine("toolchain", "aflex_lite", "frameworks", "air-config.xml"),
                         Path.Combine("runtime", "resources", "toolchain", "aflex_lite", "frameworks", "air-config.xml")
                     })
            {
                var p = Path.Combine(n2fRoot, rel);
                if (File.Exists(p)) return p;
            }
            return null;
        }

        internal static async Task<(int Code, string Log)> RunN2fAsync(
            string n2fRoot, string[] args, CancellationToken cancellationToken)
        {
            var script = File.Exists(Path.Combine(n2fRoot, "app", "n2f.py"))
                ? Path.Combine(n2fRoot, "app", "n2f.py")
                : Path.Combine(n2fRoot, "runtime", "resources", "app", "n2f.py");
            if (!File.Exists(script))
                return (1, "n2f.py was not found under " + n2fRoot);

            var python = ResolvePython();
            if (python == null)
                return (1, "Python with msgpack was not found.");

            var psi = new ProcessStartInfo
            {
                FileName = python,
                WorkingDirectory = n2fRoot,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            psi.ArgumentList.Add(script);
            foreach (var a in args)
                psi.ArgumentList.Add(a);

            using var proc = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start Next2Flash.");
            var stdout = proc.StandardOutput.ReadToEndAsync(cancellationToken);
            var stderr = proc.StandardError.ReadToEndAsync(cancellationToken);
            await Task.WhenAll(stdout, stderr, proc.WaitForExitAsync(cancellationToken)).ConfigureAwait(false);
            return (proc.ExitCode, ((await stdout) + "\n" + (await stderr)).Trim());
        }

        private static string? ResolvePython()
        {
            var portable = PortableToolchain.ResolvePythonExe();
            if (!string.IsNullOrWhiteSpace(portable))
                return portable;
            foreach (var name in new[] { "python", "py" })
            {
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = name,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    };
                    psi.ArgumentList.Add("-c");
                    psi.ArgumentList.Add("import msgpack");
                    using var p = Process.Start(psi);
                    if (p != null && p.WaitForExit(15000) && p.ExitCode == 0)
                        return name;
                }
                catch { }
            }
            return null;
        }

        private static string EscapeAs(string s) =>
            (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}
