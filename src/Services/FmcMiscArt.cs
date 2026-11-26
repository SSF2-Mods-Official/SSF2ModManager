using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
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
            IProgress<string>? progress = null)
        {
            if (string.IsNullOrWhiteSpace(workRoot) || string.IsNullOrWhiteSpace(shellRoot))
                return (0, 0);

            var charMisc = FindFirstExisting(workRoot,
                Path.Combine("data", "misc", "misc_fmc_character.ssf"),
                Path.Combine("data", "misc", "misc_fmc.ssf"));
            var stageMisc = FindFirstExisting(workRoot,
                Path.Combine("data", "misc", "misc_fmc_stage.ssf"),
                Path.Combine("data", "menu", "menu_stages.ssf"),
                Path.Combine("data", "misc", "misc_fmc.ssf"));

            byte[]? charBytes = null;
            byte[]? stageBytes = null;
            if (!string.IsNullOrWhiteSpace(charMisc) && File.Exists(charMisc))
            {
                progress?.Report("Reading FMC character art…");
                charBytes = File.ReadAllBytes(charMisc!);
            }
            if (!string.IsNullOrWhiteSpace(stageMisc) && File.Exists(stageMisc))
            {
                progress?.Report("Reading FMC stage art…");
                stageBytes = File.ReadAllBytes(stageMisc!);
            }
            if (charBytes == null && stageBytes == null)
            {
                DebugLogger.Log("[pack_install] fmc_art miss misc");
                return (0, 0);
            }

            var charRoot = ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot);
            var stageRoot = ShellWorkspaceService.StageExpansionsDirectory(shellRoot);
            var charsHit = 0;
            var stagesHit = 0;

            if (charBytes != null && placedCharFolders != null)
            {
                foreach (var folder in placedCharFolders.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(folder))
                        continue;
                    var dest = Path.Combine(charRoot, folder);
                    if (!Directory.Exists(dest))
                        continue;
                    var id = ReadInfoId(dest) ?? ExpansionGameId(folder);
                    if (string.IsNullOrWhiteSpace(id))
                        continue;
                    var wrote = 0;
                    var assets = Path.Combine(dest, "assets");
                    Directory.CreateDirectory(assets);
                    if (TryWriteSymbol(charBytes, id + "_select", Path.Combine(assets, "select.png")))
                        wrote++;
                    if (TryWriteSymbol(charBytes, id + "_charselect", Path.Combine(assets, "charselect.png")))
                        wrote++;
                    // Prefer assets PA; drop unused root leftover from sidecars.
                    var rootPa = Path.Combine(dest, "PA.png");
                    if (wrote > 0 && File.Exists(rootPa) && File.Exists(Path.Combine(assets, "charselect.png")))
                    {
                        try { File.Delete(rootPa); } catch { /* ignore */ }
                    }
                    if (wrote > 0)
                    {
                        charsHit++;
                        DebugLogger.Log($"[pack_install] fmc_art char id={id} n={wrote}");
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
                    var id = ReadInfoId(dest) ?? ExpansionGameId(folder);
                    if (string.IsNullOrWhiteSpace(id))
                        continue;
                    var outPng = Path.Combine(dest, "stagepreview.png");
                    if (TryWriteSymbol(stageBytes, id + "_stage_select", outPng))
                    {
                        stagesHit++;
                        DebugLogger.Log($"[pack_install] fmc_art stage id={id}");
                    }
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
