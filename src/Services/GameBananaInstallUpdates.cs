using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SSF2ModManager.Models;

namespace SSF2ModManager.Services
{
    public sealed class GameBananaInstallUpdate
    {
        public int ModId { get; init; }
        public string Name { get; init; } = "";
        public int InstalledFileId { get; init; }
        public int LatestFileId { get; init; }
        public string LatestFileName { get; init; } = "";
        public List<(OneClickKind Kind, string Id)> KeptItems { get; init; } = new();
        public string? CustomDownloadUrl { get; init; }
        public string ProfileUrl => $"https://gamebanana.com/mods/{ModId}";
        /// <summary>Queue / 1-Click URL for the newest GameBanana file (or Compact Drive folder for Voices Plus).</summary>
        public string OneClickUrl =>
            !string.IsNullOrWhiteSpace(CustomDownloadUrl)
                ? $"ssf2mm:{CustomDownloadUrl},Mod,{ModId}"
                : $"ssf2mm:https://gamebanana.com/mmdl/{LatestFileId},Mod,{ModId}";
    }

    /// <summary>
    /// Compares Shell <see cref="GameBananaInstalls"/> records to GameBanana file lists.
    /// </summary>
    public static class GameBananaInstallUpdates
    {
        public static async Task<List<GameBananaInstallUpdate>> FindAsync(
            string? shellRoot,
            GameBananaApiClient api,
            CancellationToken ct = default)
        {
            var hits = new ConcurrentBag<GameBananaInstallUpdate>();
            if (string.IsNullOrWhiteSpace(shellRoot) || api == null)
                return new List<GameBananaInstallUpdate>();

            var entries = GameBananaInstalls.List(shellRoot);
            if (entries.Count == 0)
                return new List<GameBananaInstallUpdate>();

            using var gate = new SemaphoreSlim(6);
            await Task.WhenAll(entries.Select(async entry =>
            {
                await gate.WaitAsync(ct).ConfigureAwait(false);
                try
                {
                    ct.ThrowIfCancellationRequested();
                    var files = await api.GetModFilesAsync(entry.ModId, ct).ConfigureAwait(false);
                    var orderedFiles = files?.OrderByDescending(f => f.DateAdded).ToList();
                    if (orderedFiles == null || orderedFiles.Count == 0)
                        return;
                    var isVoicesPlus = entry.ModId == AlternateVoicesPlus.GameBananaModId;
                    var recorded = entry.Files.Select(f => f.FileId).Where(id => id > 0).ToHashSet();
                    if (recorded.Count == 0 && entry.FileId > 0)
                        recorded.Add(entry.FileId);
                    // Legacy Voices Plus Compact installs recorded file=0; treat them as outdated so users get Ver. 2.2.1+.
                    if (recorded.Count == 0 && !isVoicesPlus)
                        return;
                    var kept = entry.Files.SelectMany(f => f.Items)
                        .Select(i => (i.Kind, i.Id))
                        .ToList();
                    var expectsStageOrChar = !isVoicesPlus
                        && kept.Any(k => k.Kind is OneClickKind.Stage or OneClickKind.Character);

                    GameBananaFile? latest = null;
                    foreach (var cand in orderedFiles)
                    {
                        if (recorded.Contains(cand.Id))
                            return; // newest eligible file is already installed
                        if (expectsStageOrChar)
                        {
                            try
                            {
                                var rawList = await api.GetRawFileListAsync(cand.Id, ct).ConfigureAwait(false);
                                if (rawList.Count > 0 && !OneClickReceive.RawListHasStageOrCharFiles(rawList))
                                    continue; // optional audio-only music pack, not a stage/character update
                            }
                            catch (OperationCanceledException)
                            {
                                throw;
                            }
                            catch
                            {
                                // if raw list fetch fails, fall back to filename heuristic
                            }
                        }
                        latest = cand;
                        break;
                    }
                    if (latest == null)
                        return;
                    string? customUrl = null;
                    if (isVoicesPlus)
                    {
                        try
                        {
                            var details = await api.GetModDetailsAsync(entry.ModId).ConfigureAwait(false);
                            customUrl = AlternateVoicesPlus.GetCompactDriveFolderUrl(details);
                        }
                        catch
                        {
                            customUrl = AlternateVoicesPlus.CompactFolderUrl;
                        }
                    }
                    hits.Add(new GameBananaInstallUpdate
                    {
                        ModId = entry.ModId,
                        Name = string.IsNullOrWhiteSpace(entry.Name) ? ("Mod " + entry.ModId) : entry.Name,
                        InstalledFileId = entry.FileId,
                        LatestFileId = latest.Id,
                        LatestFileName = latest.FileName ?? "",
                        CustomDownloadUrl = customUrl,
                        KeptItems = kept
                    });
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    DebugLogger.Log($"[gbinstalls] update check skip mod={entry.ModId} {ex.Message}");
                }
                finally
                {
                    gate.Release();
                }
            })).ConfigureAwait(false);

            var ordered = hits.OrderBy(h => h.ModId).ToList();
            DebugLogger.Log($"[gbinstalls] updates n={ordered.Count}");
            return ordered;
        }
    }
}
