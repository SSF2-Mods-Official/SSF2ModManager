using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services.BuddyPorting
{
    public static class RoaBuddyImporter
    {
        private static readonly Regex StripRegex = new(@"_strip(\d+)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex OffsetRegex = new(
            @"sprite_change_offset\s*\(\s*[""']([^""']+)[""']\s*,\s*(-?\d+(?:\.\d+)?)\s*,\s*(-?\d+(?:\.\d+)?)\s*\)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private sealed record StripInfo(string FilePath, string FileName, string BaseName, int Frames, int FrameWidth, int FrameHeight);

        public static async Task<string> ImportAsync(
            string shellRoot,
            RoaWorkshopBuddyInfo buddy,
            CancellationToken cancellationToken = default)
        {
            var safeId = string.IsNullOrWhiteSpace(buddy.SuggestedId) ? "buddy_" + buddy.WorkshopId : buddy.SuggestedId;
            var buddyDir = Path.Combine(shellRoot, "expansions", "buddies", safeId);
            var spritesOutDir = Path.Combine(buddyDir, "sprites");
            var soundsOutDir = Path.Combine(buddyDir, "sounds");
            Directory.CreateDirectory(spritesOutDir);

            var srcSpritesDir = Path.Combine(buddy.FolderPath, "sprites");
            if (!Directory.Exists(srcSpritesDir))
                throw new DirectoryNotFoundException("Buddy sprites directory not found: " + srcSpritesDir);

            var strips = new List<StripInfo>();
            foreach (var file in Directory.GetFiles(srcSpritesDir, "*.png").OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
            {
                var stem = Path.GetFileNameWithoutExtension(file);
                if (stem.StartsWith("template", StringComparison.OrdinalIgnoreCase))
                    continue;

                var frames = 1;
                var baseName = stem;
                var m = StripRegex.Match(stem);
                if (m.Success && int.TryParse(m.Groups[1].Value, out var parsed) && parsed > 0)
                {
                    frames = parsed;
                    baseName = stem[..m.Index];
                }

                using var bmp = new Bitmap(file);
                var fw = Math.Max(1, bmp.Width / frames);
                var fh = Math.Max(1, bmp.Height);
                strips.Add(new StripInfo(file, Path.GetFileName(file), baseName, frames, fw, fh));
            }

            if (strips.Count == 0)
                throw new InvalidDataException($"Buddy '{buddy.Name}' has no usable sprite PNGs.");

            // Parse sprite_change_offset("name", ox, oy) from scripts/load.gml
            var offsetsBySprite = new Dictionary<string, (int Ox, int Oy)>(StringComparer.OrdinalIgnoreCase);
            var scriptsDir = Path.Combine(buddy.FolderPath, "scripts");
            var allScriptText = "";
            if (Directory.Exists(scriptsDir))
            {
                var gmlFiles = Directory.GetFiles(scriptsDir, "*.gml");
                allScriptText = string.Join("\n", gmlFiles.Select(File.ReadAllText));
                var loadGml = Path.Combine(scriptsDir, "load.gml");
                var offsetSource = File.Exists(loadGml) ? File.ReadAllText(loadGml) : allScriptText;
                foreach (Match om in OffsetRegex.Matches(offsetSource))
                {
                    var spName = om.Groups[1].Value.Trim();
                    if (double.TryParse(om.Groups[2].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ox) &&
                        double.TryParse(om.Groups[3].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var oy))
                    {
                        offsetsBySprite[spName] = ((int)Math.Round(ox), (int)Math.Round(oy));
                    }
                }
            }

            // Reject genuinely unsupported script-driven / HUD-only buddies (no standard buddy sprite rendering).
            var unsupportedReason = DetectUnsupportedBuddyReason(buddy.FolderPath, scriptsDir, allScriptText, strips);
            if (!string.IsNullOrEmpty(unsupportedReason))
                throw new InvalidOperationException($"Buddy '{buddy.Name}' is not supported: {unsupportedReason}");

            StripInfo? FindStrip(params string[] keywords)
            {
                // 1) Exact BaseName match first (so "taunt_strip21" beats "taunt2_strip21").
                foreach (var kw in keywords)
                {
                    var exact = strips.FirstOrDefault(s =>
                        s.BaseName.Equals(kw, StringComparison.OrdinalIgnoreCase));
                    if (exact != null)
                        return exact;
                }
                // 2) Prefix with separator (e.g. "idle_right", "taunt_loop") before generic substring.
                foreach (var kw in keywords)
                {
                    var pref = strips.FirstOrDefault(s =>
                        s.BaseName.StartsWith(kw + "_", StringComparison.OrdinalIgnoreCase)
                        || s.BaseName.EndsWith("_" + kw, StringComparison.OrdinalIgnoreCase));
                    if (pref != null)
                        return pref;
                }
                // 3) Fallback substring match.
                foreach (var kw in keywords)
                {
                    var match = strips.FirstOrDefault(s =>
                        Path.GetFileNameWithoutExtension(s.FileName).Contains(kw, StringComparison.OrdinalIgnoreCase));
                    if (match != null)
                        return match;
                }
                return null;
            }

            var nameWords = Regex.Split(buddy.Name ?? "", @"[^A-Za-z0-9]+")
                .Where(w => w.Length >= 3)
                .ToArray();
            var idleStrip = FindStrip("idle", "neutral", "wait")
                ?? (nameWords.Length > 0 ? FindStrip(nameWords) : null)
                ?? strips.FirstOrDefault(s => StripRegex.IsMatch(Path.GetFileNameWithoutExtension(s.FileName)))
                ?? strips[0];
            var runStrip = FindStrip("run", "walk", "move", "fly");
            var waitStrip = FindStrip("wait");
            var turnStrip = FindStrip("turn");
            var tauntStrip = FindStrip("taunt", "happy", "win");
            var ledgeStrip = FindStrip("ledge");
            var happyStrip = FindStrip("happy", "taunt", "win", "kill");
            var sadStrip = FindStrip("sad", "hurt", "death", "ledge");

            // Measure visible non-transparent height of idle first frame for proportional scaling
            var visH = idleStrip.FrameHeight;
            try
            {
                using var idleBmp = new Bitmap(idleStrip.FilePath);
                var minY = idleStrip.FrameHeight;
                var maxY = -1;
                var scanW = Math.Min(idleStrip.FrameWidth, idleBmp.Width);
                var scanH = Math.Min(idleStrip.FrameHeight, idleBmp.Height);
                for (var y = 0; y < scanH; y++)
                {
                    for (var x = 0; x < scanW; x++)
                    {
                        if (idleBmp.GetPixel(x, y).A > 20)
                        {
                            if (y < minY) minY = y;
                            if (y > maxY) maxY = y;
                        }
                    }
                }
                if (maxY >= minY)
                    visH = maxY - minY + 1;
            }
            catch { }

            // Detect placement mode: background, float, or ground
            var mode = "ground";
            if (allScriptText.Contains("draw_background", StringComparison.OrdinalIgnoreCase) ||
                allScriptText.Contains("dramatic_background", StringComparison.OrdinalIgnoreCase) ||
                idleStrip.FileName.Contains("nova", StringComparison.OrdinalIgnoreCase) ||
                visH >= 150)
            {
                mode = "background";
            }
            else if (Regex.IsMatch(allScriptText, @"pet_type\s*=\s*1|\b(hover|float|fly)\b", RegexOptions.IgnoreCase) ||
                     runStrip == null)
            {
                mode = "float";
            }

            var smallSprites = Regex.IsMatch(allScriptText, @"small_sprites\s*=\s*1", RegexOptions.IgnoreCase);
            var normalizedScale = mode == "background"
                ? Math.Clamp(95.0 / Math.Max(1, visH), 0.25, 0.90)
                : Math.Clamp(Math.Min((smallSprites || idleStrip.FrameHeight <= 36) ? 1.0 : 0.62, 44.0 / Math.Max(1, visH)), 0.35, 1.0);

            var animations = new JObject();
            var copiedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void CopyStrip(StripInfo s)
            {
                if (!copiedFiles.Add(s.FileName))
                    return;
                File.Copy(s.FilePath, Path.Combine(spritesOutDir, s.FileName), overwrite: true);
            }

            var waitDisabledInScript = Regex.IsMatch(allScriptText, @"\bwaiting\s*=\s*false\b", RegexOptions.IgnoreCase);
            if (waitDisabledInScript)
                waitStrip = null;

            JObject AnimObj(StripInfo s, int start, int end, int ticks)
            {
                CopyStrip(s);
                var ox = s.FrameWidth / 2;
                var oy = s.FrameHeight;
                if (offsetsBySprite.TryGetValue(s.BaseName, out var off))
                {
                    ox = off.Ox;
                    oy = off.Oy;
                }
                var clampedStart = Math.Clamp(start, 0, Math.Max(0, s.Frames - 1));
                var clampedEnd = Math.Clamp(end, 1, s.Frames);
                clampedEnd = TrimTrailingEmptyFrames(s, clampedStart, clampedEnd);
                return new JObject
                {
                    ["file"] = "sprites/" + s.FileName,
                    ["frames"] = s.Frames,
                    ["fw"] = s.FrameWidth,
                    ["fh"] = s.FrameHeight,
                    ["ox"] = ox,
                    ["oy"] = oy,
                    ["start"] = clampedStart,
                    ["end"] = clampedEnd,
                    ["ticks"] = Math.Max(1, ticks)
                };
            }

            var singleCombined = runStrip == null && waitStrip == null && turnStrip == null && tauntStrip == null && ledgeStrip == null && happyStrip == null && sadStrip == null && idleStrip.Frames >= 12;
            if (singleCombined)
            {
                var f = idleStrip.Frames;
                var idleEnd = Math.Min(6, f);
                var turnEnd = Math.Min(8, f);
                var sadEnd = Math.Min(14, f);
                animations["idle"] = AnimObj(idleStrip, 0, idleEnd, 5);
                animations["run"] = AnimObj(idleStrip, 0, idleEnd, 4);
                animations["wait"] = AnimObj(idleStrip, 0, idleEnd, 6);
                animations["turn"] = AnimObj(idleStrip, idleEnd, turnEnd, 4);
                animations["sad"] = AnimObj(idleStrip, turnEnd, sadEnd, 5);
                animations["ledge"] = AnimObj(idleStrip, turnEnd, sadEnd, 5);
                animations["happy"] = AnimObj(idleStrip, sadEnd, f, 5);
                animations["taunt"] = AnimObj(idleStrip, sadEnd, f, 5);
            }
            else
            {
                animations["idle"] = AnimObj(idleStrip, 0, idleStrip.Frames, 5);
                animations["run"] = runStrip != null
                    ? AnimObj(runStrip, 0, runStrip.Frames, 4)
                    : AnimObj(idleStrip, 0, idleStrip.Frames, 4);
                animations["wait"] = waitStrip != null
                    ? AnimObj(waitStrip, 0, waitStrip.Frames, 6)
                    : AnimObj(idleStrip, 0, idleStrip.Frames, 6);
                animations["turn"] = turnStrip != null
                    ? AnimObj(turnStrip, 0, turnStrip.Frames, 4)
                    : AnimObj(idleStrip, 0, Math.Min(2, idleStrip.Frames), 4);
                animations["taunt"] = tauntStrip != null
                    ? AnimObj(tauntStrip, 0, tauntStrip.Frames, 5)
                    : AnimObj(idleStrip, 0, idleStrip.Frames, 4);
                animations["ledge"] = ledgeStrip != null
                    ? AnimObj(ledgeStrip, 0, ledgeStrip.Frames, 5)
                    : AnimObj(idleStrip, 0, idleStrip.Frames, 5);
                animations["happy"] = happyStrip != null
                    ? AnimObj(happyStrip, 0, happyStrip.Frames, 5)
                    : AnimObj(idleStrip, 0, idleStrip.Frames, 4);
                animations["sad"] = sadStrip != null
                    ? AnimObj(sadStrip, 0, sadStrip.Frames, 5)
                    : AnimObj(idleStrip, 0, idleStrip.Frames, 6);
            }

            // Copy RoA icon.png (for CSS/in-game picker) and preview.png
            var srcIcon = Path.Combine(buddy.FolderPath, "icon.png");
            var srcPreview = Path.Combine(buddy.FolderPath, "preview.png");
            if (File.Exists(srcIcon))
            {
                try { File.Copy(srcIcon, Path.Combine(buddyDir, "icon.png"), overwrite: true); } catch { }
            }
            else if (!string.IsNullOrWhiteSpace(buddy.PreviewPath) && File.Exists(buddy.PreviewPath))
            {
                try { File.Copy(buddy.PreviewPath, Path.Combine(buddyDir, "icon.png"), overwrite: true); } catch { }
            }
            if (File.Exists(srcPreview))
            {
                try { File.Copy(srcPreview, Path.Combine(buddyDir, "preview.png"), overwrite: true); } catch { }
            }
            else if (!string.IsNullOrWhiteSpace(buddy.PreviewPath) && File.Exists(buddy.PreviewPath))
            {
                try { File.Copy(buddy.PreviewPath, Path.Combine(buddyDir, "preview.png"), overwrite: true); } catch { }
            }

            var soundsObj = new JObject();
            var srcSoundsDir = Path.Combine(buddy.FolderPath, "sounds");
            var ffmpeg = AppPaths.FfmpegExe;
            if (Directory.Exists(srcSoundsDir) && !string.IsNullOrWhiteSpace(ffmpeg) && File.Exists(ffmpeg))
            {
                var oggs = Directory.GetFiles(srcSoundsDir, "*.ogg").OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();
                async Task TryTranscodeAsync(string role, params string[] keywords)
                {
                    var match = oggs.FirstOrDefault(f =>
                        keywords.Any(kw => Path.GetFileNameWithoutExtension(f).Contains(kw, StringComparison.OrdinalIgnoreCase)));
                    if (match == null)
                        return;
                    Directory.CreateDirectory(soundsOutDir);
                    var outMp3 = Path.Combine(soundsOutDir, role + ".mp3");
                    if (await TranscodeOggToMp3Async(ffmpeg, match, outMp3, cancellationToken).ConfigureAwait(false))
                        soundsObj[role] = "sounds/" + role + ".mp3";
                }

                await TryTranscodeAsync("intro", "intro", "spawn").ConfigureAwait(false);
                await TryTranscodeAsync("happy", "kill", "happy", "taunt", "win").ConfigureAwait(false);
                await TryTranscodeAsync("sad", "death", "sad", "hurt").ConfigureAwait(false);
            }

            var buddyJson = new JObject
            {
                ["id"] = safeId,
                ["name"] = buddy.Name,
                ["author"] = buddy.Author,
                ["enabled"] = true,
                ["mode"] = mode,
                ["scale"] = Math.Round(normalizedScale, 3),
                ["animations"] = animations,
                ["sounds"] = soundsObj
            };
            PortedContentService.StampBuddyPort(buddyJson, buddy.WorkshopId, buddy.Author, buddy.Name);

            await File.WriteAllTextAsync(
                Path.Combine(buddyDir, "buddy.json"),
                buddyJson.ToString(Formatting.Indented),
                cancellationToken).ConfigureAwait(false);

            await SetActiveBuddyAsync(shellRoot, safeId, cancellationToken).ConfigureAwait(false);
            DebugLogger.Log($"[roa_buddy] imported id={safeId} dir={buddyDir}");
            return safeId;
        }

        public static async Task SetActiveBuddyAsync(string shellRoot, string buddyId, CancellationToken cancellationToken = default)
        {
            var userDir = Path.Combine(shellRoot, "expansions", "user");
            Directory.CreateDirectory(userDir);
            var path = Path.Combine(userDir, "buddies.json");
            var obj = new JObject { ["active"] = buddyId };
            await File.WriteAllTextAsync(path, obj.ToString(Formatting.Indented), cancellationToken).ConfigureAwait(false);
        }

        private static string? DetectUnsupportedBuddyReason(
            string buddyFolder,
            string scriptsDir,
            string allScriptText,
            List<StripInfo> strips)
        {
            if (string.IsNullOrWhiteSpace(allScriptText))
                return null;

            // Strip single-line comments so commented-out template lines don't trigger false positives.
            var activeCode = Regex.Replace(allScriptText, @"//[^\r\n]*", "");
            activeCode = Regex.Replace(activeCode, @"/\*[\s\S]*?\*/", "");

            // 1) Gameplay-altering / custom attack / hitbox buddies cannot run as cosmetic SSF2 buddies.
            if (Regex.IsMatch(activeCode, @"\b(create_hitbox|set_attack|instance_create\s*\([^)]*oPlayer)\b", RegexOptions.IgnoreCase))
                return "uses custom gameplay/hitbox GML scripting that cosmetic SSF2 buddies do not support.";

            // 2) Buddies that hide their own sprite and draw custom procedural/HUD/shader graphics.
            var hidesOwnSprite = Regex.IsMatch(activeCode, @"\bvisible\s*=\s*(false|0)\b", RegexOptions.IgnoreCase)
                || Regex.IsMatch(activeCode, @"\bsprite_index\s*=\s*(asset_get\s*\(\s*[""']empty_sprite[""']\s*\)|-1)\b", RegexOptions.IgnoreCase);
            var hasCustomDrawScript = Directory.Exists(scriptsDir)
                && (File.Exists(Path.Combine(scriptsDir, "draw.gml"))
                    || File.Exists(Path.Combine(scriptsDir, "post_draw.gml"))
                    || File.Exists(Path.Combine(scriptsDir, "draw_hud.gml"))
                    || File.Exists(Path.Combine(scriptsDir, "css_draw.gml")));
            var hasCustomDrawCalls = Regex.IsMatch(
                activeCode,
                @"\b(draw_sprite_ext|draw_sprite_part|draw_surface|surface_create|shader_set|draw_text|draw_rectangle)\b",
                RegexOptions.IgnoreCase);
            var hasStandardAnimStrip = strips.Any(s =>
                s.BaseName.Equals("idle", StringComparison.OrdinalIgnoreCase)
                || s.BaseName.Equals("run", StringComparison.OrdinalIgnoreCase)
                || s.BaseName.Equals("walk", StringComparison.OrdinalIgnoreCase)
                || s.BaseName.Equals("wait", StringComparison.OrdinalIgnoreCase)
                || s.BaseName.Equals("taunt", StringComparison.OrdinalIgnoreCase));

            if (hidesOwnSprite && (hasCustomDrawScript || hasCustomDrawCalls))
                return "hides its base sprite and relies on custom GML draw/HUD rendering.";

            if (hasCustomDrawScript && hasCustomDrawCalls && !hasStandardAnimStrip)
                return "relies on custom GML draw scripts without standard buddy animation strips.";

            return null;
        }

        private static int TrimTrailingEmptyFrames(StripInfo s, int start, int end)
        {
            if (end - start <= 1)
                return end;
            try
            {
                using var bmp = new Bitmap(s.FilePath);
                var lastNonEmpty = start;
                for (var f = end - 1; f >= start; f--)
                {
                    var x0 = f * s.FrameWidth;
                    var x1 = Math.Min(bmp.Width, x0 + s.FrameWidth);
                    var y1 = Math.Min(bmp.Height, s.FrameHeight);
                    var hasPixel = false;
                    for (var y = 0; y < y1 && !hasPixel; y += 2)
                    {
                        for (var x = x0; x < x1; x += 2)
                        {
                            if (bmp.GetPixel(x, y).A > 20)
                            {
                                hasPixel = true;
                                break;
                            }
                        }
                    }
                    if (hasPixel)
                    {
                        lastNonEmpty = f;
                        break;
                    }
                }
                return Math.Max(start + 1, lastNonEmpty + 1);
            }
            catch
            {
                return end;
            }
        }

        private static async Task<bool> TranscodeOggToMp3Async(
            string ffmpegExe,
            string srcOgg,
            string dstMp3,
            CancellationToken cancellationToken)
        {
            try
            {
                var psi = new ProcessStartInfo(ffmpegExe)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                psi.ArgumentList.Add("-y");
                psi.ArgumentList.Add("-i");
                psi.ArgumentList.Add(srcOgg);
                psi.ArgumentList.Add("-vn");
                psi.ArgumentList.Add("-ar");
                psi.ArgumentList.Add("44100");
                psi.ArgumentList.Add("-ac");
                psi.ArgumentList.Add("1");
                psi.ArgumentList.Add("-b:a");
                psi.ArgumentList.Add("128k");
                psi.ArgumentList.Add(dstMp3);

                using var proc = Process.Start(psi);
                if (proc == null) return false;
                await proc.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
                return proc.ExitCode == 0 && File.Exists(dstMp3);
            }
            catch
            {
                return false;
            }
        }
    }
}
