using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Peel FMC CSS chips / PA / SSS tiles from <c>misc_fmc_*.ssf</c> into expansion folders
    /// so soft extract does not need to capture them in-game.
    /// </summary>
    public static class FmcMiscArt
    {
        /// <summary>
        /// Stamp select / charselect / stagepreview from the pack's misc SSFs.
        /// Returns how many character and stage folders received at least one file.
        /// </summary>
        public static (int Chars, int Stages) StampFromPack(
            string workRoot,
            string shellRoot,
            IReadOnlyList<string> placedCharFolders,
            IReadOnlyList<string> placedStageFolders,
            IProgress<string>? progress = null,
            IReadOnlyDictionary<string, string>? stageMappingIds = null,
            IReadOnlyDictionary<string, string>? charMappingIds = null)
        {
            if (string.IsNullOrWhiteSpace(workRoot) || string.IsNullOrWhiteSpace(shellRoot))
                return (0, 0);

            var charSelectMisc = FindFirstExisting(workRoot,
                Path.Combine("data", "misc", "misc_fmc_character.ssf"),
                Path.Combine("data", "menu", "menu_characters.ssf"),
                Path.Combine("data", "misc", "misc_fmc.ssf"));
            // SSF2 Beta modpacks store full CSS PAs (*_charselect) in data/misc/misc2.ssf,
            // while data/menu/menu_characters.ssf stores the small *_select head chips.
            var charPaMisc = FindFirstExisting(workRoot,
                Path.Combine("data", "misc", "misc2.ssf"),
                Path.Combine("data", "misc", "misc_fmc_character.ssf"),
                Path.Combine("data", "misc", "misc_fmc.ssf"));
            var stageMisc = FindFirstExisting(workRoot,
                Path.Combine("data", "misc", "misc_fmc_stage.ssf"),
                Path.Combine("data", "menu", "menu_stages.ssf"),
                Path.Combine("data", "misc", "misc_fmc.ssf"));

            byte[]? charSelectBytes = null;
            byte[]? charPaBytes = null;
            byte[]? stageBytes = null;
            if (!string.IsNullOrWhiteSpace(charSelectMisc) && File.Exists(charSelectMisc))
            {
                progress?.Report("Reading FMC character chips…");
                charSelectBytes = File.ReadAllBytes(charSelectMisc!);
            }
            if (!string.IsNullOrWhiteSpace(charPaMisc) && File.Exists(charPaMisc))
            {
                if (string.Equals(charPaMisc, charSelectMisc, StringComparison.OrdinalIgnoreCase))
                {
                    charPaBytes = charSelectBytes;
                }
                else
                {
                    progress?.Report("Reading character PAs…");
                    charPaBytes = File.ReadAllBytes(charPaMisc!);
                }
            }
            if (!string.IsNullOrWhiteSpace(stageMisc) && File.Exists(stageMisc))
            {
                progress?.Report("Reading FMC stage art…");
                stageBytes = File.ReadAllBytes(stageMisc!);
            }
            if (charSelectBytes == null && charPaBytes == null && stageBytes == null)
            {
                DebugLogger.Log("[pack_install] fmc_art miss misc");
                return (0, 0);
            }

            var charRoot = ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot);
            var stageRoot = ShellWorkspaceService.StageExpansionsDirectory(shellRoot);
            var charsHit = 0;
            var stagesHit = 0;

            if ((charSelectBytes != null || charPaBytes != null) && placedCharFolders != null)
            {
                foreach (var folder in placedCharFolders.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(folder))
                        continue;
                    var dest = Path.Combine(charRoot, folder);
                    if (!Directory.Exists(dest))
                        continue;
                    var ids = CandidateIds(dest, folder);
                    if (charMappingIds != null
                        && charMappingIds.TryGetValue(folder, out var mappedCharId)
                        && !string.IsNullOrWhiteSpace(mappedCharId)
                        && !ids.Contains(mappedCharId, StringComparer.OrdinalIgnoreCase))
                    {
                        ids.Insert(0, mappedCharId);
                    }
                    if (ids.Count == 0)
                        continue;
                    var wrote = 0;
                    var assets = Path.Combine(dest, "assets");
                    Directory.CreateDirectory(assets);
                    var selectPath = Path.Combine(assets, "select.png");
                    var charselectPath = Path.Combine(assets, "charselect.png");
                    var stampedPa = false;
                    foreach (var id in ids)
                    {
                        if (charSelectBytes != null && !SoftExtractService.IsCssSelectChip(selectPath))
                        {
                            if (File.Exists(selectPath))
                            {
                                try { File.Delete(selectPath); } catch { /* rewrite */ }
                            }
                            if (TryWriteSymbol(charSelectBytes, id + "_select", selectPath)
                                && !SoftExtractService.IsCssSelectChip(selectPath))
                            {
                                // Full-body FMC symbol — keep charselect, let soft extract bake the plate.
                                try { File.Delete(selectPath); } catch { /* ignore */ }
                                DebugLogger.Log($"[pack_install] fmc_art select skip portrait id={id}");
                            }
                            else if (SoftExtractService.IsCssSelectChip(selectPath))
                                wrote++;
                        }
                        if (!stampedPa && charPaBytes != null && TryWriteSymbol(charPaBytes, id + "_charselect", charselectPath))
                        {
                            stampedPa = true;
                            wrote++;
                        }
                        if (SoftExtractService.IsCssSelectChip(selectPath) && stampedPa)
                            break;
                    }
                    // Prefer assets PA; drop unused root leftover from sidecars.
                    var rootPa = Path.Combine(dest, "PA.png");
                    if (File.Exists(rootPa) && File.Exists(charselectPath))
                    {
                        try { File.Delete(rootPa); } catch { /* ignore */ }
                    }
                    if (SoftExtractService.IsCssSelectChip(selectPath))
                    {
                        if (CharacterFolderNormalize.EnsureSelectFromHeadStamp(dest, "fmc_art"))
                            wrote++;
                        charsHit++;
                        DebugLogger.Log($"[pack_install] fmc_art char id={ids[0]} n={wrote}");
                    }
                }
            }

            if (stageBytes != null && placedStageFolders != null)
            {
                foreach (var folder in placedStageFolders.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(folder))
                        continue;
                    var dest = Path.Combine(stageRoot, folder);
                    if (!Directory.Exists(dest))
                        continue;
                    var outPng = Path.Combine(dest, "stagepreview.png");
                    var stamped = false;
                    var stageIds = CandidateIds(dest, folder);
                    if (stageMappingIds != null
                        && stageMappingIds.TryGetValue(folder, out var mappedId)
                        && !string.IsNullOrWhiteSpace(mappedId)
                        && !stageIds.Contains(mappedId, StringComparer.OrdinalIgnoreCase))
                    {
                        stageIds.Insert(0, mappedId);
                    }
                    foreach (var id in stageIds)
                    {
                        if (TryWriteSymbol(stageBytes, id + "_stage_select", outPng)
                            || TryWriteSymbol(stageBytes, id + "_select", outPng)
                            || TryWriteSymbol(stageBytes, id + "_preview", outPng))
                        {
                            stagesHit++;
                            stamped = true;
                            var skip = Path.Combine(dest, SoftExtractService.StagePreviewSkipFileName);
                            if (File.Exists(skip))
                            {
                                try { File.Delete(skip); } catch { /* ignore */ }
                            }
                            DebugLogger.Log($"[pack_install] fmc_art stage id={id}");
                            break;
                        }
                    }
                    if (!stamped && File.Exists(outPng) && new FileInfo(outPng).Length >= 1000)
                        stagesHit++;
                    else if (!stamped)
                        DebugLogger.Log($"[pack_install] fmc_art stage miss folder={folder}");
                }
            }

            DebugLogger.Log($"[pack_install] fmc_art chars={charsHit} stages={stagesHit}");
            if (charsHit + stagesHit > 0)
                progress?.Report($"Stamped FMC art — {charsHit} chars, {stagesHit} stages.");
            return (charsHit, stagesHit);
        }

        private static string? FindFirstExisting(string root, params string[] relative)
        {
            foreach (var rel in relative)
            {
                var path = Path.Combine(root, rel);
                if (File.Exists(path))
                    return path;
            }
            return null;
        }

        private static string? ReadInfoId(string folder)
        {
            try
            {
                var info = Path.Combine(folder, "info.json");
                if (!File.Exists(info))
                    return null;
                return JObject.Parse(File.ReadAllText(info))["id"]?.ToString()?.Trim();
            }
            catch
            {
                return null;
            }
        }

        private static List<string> CandidateIds(string destFolder, string folderName)
        {
            var list = new List<string>();
            void Add(string? id)
            {
                if (string.IsNullOrWhiteSpace(id))
                    return;
                id = id.Trim();
                if (list.Any(x => x.Equals(id, StringComparison.OrdinalIgnoreCase)))
                    return;
                list.Add(id);
                var lower = id.ToLowerInvariant();
                if (!list.Any(x => x.Equals(lower, StringComparison.Ordinal)))
                    list.Add(lower);
            }
            Add(ReadInfoId(destFolder));
            Add(ExpansionGameId(folderName));
            Add(System.Text.RegularExpressions.Regex.Replace(folderName.Trim(), @"[^a-zA-Z0-9_]", "_"));
            return list;
        }

        private static string ExpansionGameId(string folderName)
        {
            var s = folderName.Trim();
            if (string.IsNullOrEmpty(s))
                return "";
            return System.Text.RegularExpressions.Regex.Replace(s, @"[^a-zA-Z0-9_]", "").ToLowerInvariant();
        }

        private static bool TryWriteSymbol(byte[] swfBytes, string symbol, string destPng)
        {
            try
            {
                var bmp = StageBackdrop.ComposeSymbol(swfBytes, symbol);
                if (bmp == null || bmp.Value.Width < 4 || bmp.Value.Height < 4)
                    return false;
                SavePng(bmp.Value, destPng);
                return new FileInfo(destPng).Length > 100;
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[pack_install] fmc_art fail symbol=" + symbol + " " + ex.Message);
                return false;
            }
        }

        private static void SavePng(StageBitmap bitmap, string destPng)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(destPng)!);
            using var bmp = new Bitmap(bitmap.Width, bitmap.Height, PixelFormat.Format32bppArgb);
            var data = bmp.LockBits(
                new Rectangle(0, 0, bitmap.Width, bitmap.Height),
                ImageLockMode.WriteOnly,
                PixelFormat.Format32bppArgb);
            try
            {
                var stride = data.Stride;
                if (stride == bitmap.Width * 4)
                    Marshal.Copy(bitmap.Bgra, 0, data.Scan0, bitmap.Bgra.Length);
                else
                {
                    for (var y = 0; y < bitmap.Height; y++)
                        Marshal.Copy(
                            bitmap.Bgra, y * bitmap.Width * 4,
                            IntPtr.Add(data.Scan0, y * stride), bitmap.Width * 4);
                }
            }
            finally
            {
                bmp.UnlockBits(data);
            }
            bmp.Save(destPng, ImageFormat.Png);
        }
    }
}
