using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services.StagePorting;

namespace SSF2ModManager.Services
{
    public sealed class PortedItemRef
    {
        public string Kind { get; init; } = "stage"; // "stage" | "buddy"
        public string Source { get; init; } = "";    // "roa_workshop" | "crusade"
        public string SourceId { get; init; } = "";  // Workshop ID or GameBanana mod/file id
        public string SourceUrl { get; init; } = "";
        public string Name { get; init; } = "";
        public string Author { get; init; } = "";
        public string FolderName { get; init; } = "";
        [JsonIgnore]
        public string FolderPath { get; init; } = "";
        [JsonIgnore]
        public string InstallToken { get; init; } = "";
        [JsonIgnore]
        public bool IsMismatched { get; init; }

        public string SourceDisplay => Source switch
        {
            "roa_workshop" => "Rivals of Aether Workshop",
            "crusade" => "SSB Crusade",
            "mugen" => "M.U.G.E.N",
            _ => Source
        };
    }

    /// <summary>
    /// Tracks provenance and a transparent local install token (<see cref="SettingsModel.LocalInstanceId"/>)
    /// for ported Rivals of Aether (stages/buddies) and SSB Crusade stages so they are not redistributed
    /// inside modpacks or shared builds, while letting recipients re-fetch them from original creators.
    /// </summary>
    public static class PortedContentService
    {
        public const string PortedManifestFileName = "ported-manifest.json";

        public static string SteamWorkshopUrl(string workshopId) =>
            string.IsNullOrWhiteSpace(workshopId)
                ? ""
                : $"https://steamcommunity.com/sharedfiles/filedetails/?id={workshopId.Trim()}";

        public static string NormalizeSource(string? portedFrom)
        {
            if (string.IsNullOrWhiteSpace(portedFrom))
                return "";
            if (portedFrom.Contains("Rivals", StringComparison.OrdinalIgnoreCase)
                || portedFrom.Contains("roa", StringComparison.OrdinalIgnoreCase))
                return "roa_workshop";
            if (portedFrom.Contains("Crusade", StringComparison.OrdinalIgnoreCase))
                return "crusade";
            if (portedFrom.Contains("Mugen", StringComparison.OrdinalIgnoreCase))
                return "mugen";
            return "";
        }

        public static bool IsProtectedPortSource(string? portedFrom) =>
            NormalizeSource(portedFrom) == "roa_workshop";

        public static string GetLocalToken() =>
            new SettingsService().GetOrCreateLocalInstanceId();

        public static void StampStagePort(
            JObject info,
            ExternalStageSourceKind kind,
            string? sourceId,
            string? sourceUrl,
            string? author,
            string? name)
        {
            if (kind != ExternalStageSourceKind.RivalsOfAether)
                return;

            info["downloaded"] = true;
            info["redistributable"] = false;
            info["portedFrom"] = kind.ToString();
            info["installToken"] = GetLocalToken();

            if (!string.IsNullOrWhiteSpace(name) && string.IsNullOrWhiteSpace(info["name"]?.ToString()))
                info["name"] = name.Trim();
            if (!string.IsNullOrWhiteSpace(author))
            {
                info["originalAuthor"] = author.Trim();
                if (string.IsNullOrWhiteSpace(info["creator"]?.ToString()))
                    info["creator"] = author.Trim();
            }

            if (kind == ExternalStageSourceKind.RivalsOfAether && !string.IsNullOrWhiteSpace(sourceId))
            {
                info["roaWorkshopId"] = sourceId.Trim();
                info["sourceId"] = sourceId.Trim();
                info["sourceUrl"] = !string.IsNullOrWhiteSpace(sourceUrl)
                    ? sourceUrl.Trim()
                    : SteamWorkshopUrl(sourceId);
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(sourceId))
                    info["sourceId"] = sourceId.Trim();
                if (!string.IsNullOrWhiteSpace(sourceUrl))
                    info["sourceUrl"] = sourceUrl.Trim();
            }
        }

        public static void StampBuddyPort(
            JObject buddyJson,
            string workshopId,
            string? author,
            string? name)
        {
            buddyJson["portedFrom"] = "RivalsOfAether";
            buddyJson["redistributable"] = false;
            buddyJson["installToken"] = GetLocalToken();
            if (!string.IsNullOrWhiteSpace(workshopId))
            {
                buddyJson["roaWorkshopId"] = workshopId.Trim();
                buddyJson["sourceId"] = workshopId.Trim();
                buddyJson["sourceUrl"] = SteamWorkshopUrl(workshopId);
            }
            if (!string.IsNullOrWhiteSpace(author))
                buddyJson["originalAuthor"] = author.Trim();
            if (!string.IsNullOrWhiteSpace(name) && string.IsNullOrWhiteSpace(buddyJson["name"]?.ToString()))
                buddyJson["name"] = name.Trim();
        }

        /// <summary>
        /// Returns true if the given expansion folder is a non-redistributable RoA or Crusade port.
        /// </summary>
        public static bool IsPortedFolder(string folderPath)
        {
            if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
                return false;

            var infoPath = Path.Combine(folderPath, "info.json");
            if (File.Exists(infoPath))
            {
                try
                {
                    var obj = JObject.Parse(File.ReadAllText(infoPath));
                    if (IsProtectedPortSource(obj["portedFrom"]?.ToString())
                        || !string.IsNullOrWhiteSpace(obj["roaWorkshopId"]?.ToString()))
                        return true;
                }
                catch { }
            }

            var buddyPath = Path.Combine(folderPath, "buddy.json");
            if (File.Exists(buddyPath))
            {
                try
                {
                    var obj = JObject.Parse(File.ReadAllText(buddyPath));
                    if (IsProtectedPortSource(obj["portedFrom"]?.ToString())
                        || !string.IsNullOrWhiteSpace(obj["roaWorkshopId"]?.ToString()))
                        return true;
                }
                catch { }
            }

            return false;
        }

        /// <summary>
        /// One-time migration per build so users upgrading from an older Mod Manager version
        /// keep their already-ported RoA/Crusade stages and buddies working on their own machine.
        /// Any build that already contains another machine's <c>installToken</c> is NOT migrated.
        /// </summary>
        public static void MigrateLegacyPortsOnce(string shellRoot)
        {
            if (string.IsNullOrWhiteSpace(shellRoot) || !Directory.Exists(shellRoot))
                return;

            var settings = new SettingsService();
            if (settings.HasMigratedPortTokens(shellRoot))
                return;

            var localToken = settings.GetOrCreateLocalInstanceId();

            // If a ported-manifest.json exists, this build was exported for sharing; don't auto-claim legacy files.
            if (File.Exists(Path.Combine(shellRoot, PortedManifestFileName)))
            {
                settings.MarkPortTokensMigrated(shellRoot);
                return;
            }

            // Stamp untokened ported stages
            var stagesDir = ShellWorkspaceService.StageExpansionsDirectory(shellRoot);
            if (Directory.Exists(stagesDir))
            {
                foreach (var dir in Directory.GetDirectories(stagesDir))
                {
                    var infoPath = Path.Combine(dir, "info.json");
                    if (!File.Exists(infoPath))
                        continue;
                    try
                    {
                        var obj = JObject.Parse(File.ReadAllText(infoPath));
                        var src = NormalizeSource(obj["portedFrom"]?.ToString());
                        if (string.IsNullOrEmpty(src) && !string.IsNullOrWhiteSpace(obj["roaWorkshopId"]?.ToString()))
                            src = "roa_workshop";
                        if (src != "roa_workshop")
                            continue;
                        if (!string.IsNullOrWhiteSpace(obj["installToken"]?.ToString()))
                            continue;

                        obj["installToken"] = localToken;
                        obj["downloaded"] = true;
                        obj["redistributable"] = false;
                        if (src == "roa_workshop")
                        {
                            var wid = obj["roaWorkshopId"]?.ToString()?.Trim() ?? "";
                            if (!string.IsNullOrWhiteSpace(wid))
                            {
                                obj["sourceId"] ??= wid;
                                obj["sourceUrl"] ??= SteamWorkshopUrl(wid);
                            }
                        }
                        File.WriteAllText(infoPath, obj.ToString(Formatting.Indented));
                    }
                    catch { }
                }
            }

            // Stamp untokened RoA buddies
            var buddiesDir = Path.Combine(shellRoot, "expansions", "buddies");
            if (Directory.Exists(buddiesDir))
            {
                foreach (var dir in Directory.GetDirectories(buddiesDir))
                {
                    var buddyPath = Path.Combine(dir, "buddy.json");
                    if (!File.Exists(buddyPath))
                        continue;
                    try
                    {
                        var obj = JObject.Parse(File.ReadAllText(buddyPath));
                        if (!string.IsNullOrWhiteSpace(obj["installToken"]?.ToString()))
                            continue;
                        // Only stamp if it looks like an RoA buddy (has portedFrom or roaWorkshopId or came from legacy RoaBuddyImporter)
                        var src = NormalizeSource(obj["portedFrom"]?.ToString());
                        var hasWid = !string.IsNullOrWhiteSpace(obj["roaWorkshopId"]?.ToString())
                            || !string.IsNullOrWhiteSpace(obj["workshopId"]?.ToString());
                        if (string.IsNullOrEmpty(src) && hasWid)
                        {
                            obj["portedFrom"] = "RivalsOfAether";
                            src = "roa_workshop";
                        }
                        if (src != "roa_workshop")
                            continue;
                        obj["installToken"] = localToken;
                        obj["redistributable"] = false;
                        File.WriteAllText(buddyPath, obj.ToString(Formatting.Indented));
                    }
                    catch { }
                }
            }

            settings.MarkPortTokensMigrated(shellRoot);
        }

        public static List<PortedItemRef> ListPortedItems(string shellRoot)
        {
            var results = new List<PortedItemRef>();
            if (string.IsNullOrWhiteSpace(shellRoot) || !Directory.Exists(shellRoot))
                return results;

            MigrateLegacyPortsOnce(shellRoot);
            var localToken = GetLocalToken();

            // Stages
            var stagesDir = ShellWorkspaceService.StageExpansionsDirectory(shellRoot);
            if (Directory.Exists(stagesDir))
            {
                foreach (var dir in Directory.GetDirectories(stagesDir).OrderBy(d => Path.GetFileName(d), StringComparer.OrdinalIgnoreCase))
                {
                    var infoPath = Path.Combine(dir, "info.json");
                    if (!File.Exists(infoPath))
                        continue;
                    try
                    {
                        var obj = JObject.Parse(File.ReadAllText(infoPath));
                        var src = NormalizeSource(obj["portedFrom"]?.ToString());
                        if (string.IsNullOrEmpty(src) && !string.IsNullOrWhiteSpace(obj["roaWorkshopId"]?.ToString()))
                            src = "roa_workshop";
                        if (src != "roa_workshop")
                            continue;

                        var token = obj["installToken"]?.ToString()?.Trim() ?? "";
                        var sourceId = obj["sourceId"]?.ToString()?.Trim()
                            ?? obj["roaWorkshopId"]?.ToString()?.Trim()
                            ?? "";
                        if (src == "roa_workshop"
                            && !string.IsNullOrWhiteSpace(sourceId)
                            && !string.Equals(token, localToken, StringComparison.Ordinal)
                            && !string.IsNullOrWhiteSpace(RoaWorkshopSearchService.FindLocalWorkshopItemDir(sourceId)))
                        {
                            try
                            {
                                obj["installToken"] = localToken;
                                obj["enabled"] = true;
                                File.WriteAllText(infoPath, obj.ToString(Formatting.Indented));
                                token = localToken;
                                DebugLogger.Log($"[ported] auto-claimed subscribed RoA stage id={sourceId}");
                            }
                            catch { }
                        }
                        var sourceUrl = obj["sourceUrl"]?.ToString()?.Trim()
                            ?? obj["source"]?.ToString()?.Trim()
                            ?? (src == "roa_workshop" ? SteamWorkshopUrl(sourceId) : "");
                        var name = obj["name"]?.ToString()?.Trim();
                        if (string.IsNullOrWhiteSpace(name))
                            name = Path.GetFileName(dir);
                        var author = obj["originalAuthor"]?.ToString()?.Trim()
                            ?? obj["creator"]?.ToString()?.Trim()
                            ?? "";

                        results.Add(new PortedItemRef
                        {
                            Kind = "stage",
                            Source = src,
                            SourceId = sourceId,
                            SourceUrl = sourceUrl,
                            Name = name,
                            Author = author,
                            FolderName = Path.GetFileName(dir),
                            FolderPath = dir,
                            InstallToken = token,
                            IsMismatched = !string.Equals(token, localToken, StringComparison.Ordinal)
                        });
                    }
                    catch { }
                }
            }

            // Buddies
            Dictionary<string, string>? localBuddyByKey = null;
            var buddiesDir = Path.Combine(shellRoot, "expansions", "buddies");
            if (Directory.Exists(buddiesDir))
            {
                foreach (var dir in Directory.GetDirectories(buddiesDir).OrderBy(d => Path.GetFileName(d), StringComparer.OrdinalIgnoreCase))
                {
                    var buddyPath = Path.Combine(dir, "buddy.json");
                    if (!File.Exists(buddyPath))
                        continue;
                    try
                    {
                        var obj = JObject.Parse(File.ReadAllText(buddyPath));
                        var src = NormalizeSource(obj["portedFrom"]?.ToString());
                        if (string.IsNullOrEmpty(src) && !string.IsNullOrWhiteSpace(obj["roaWorkshopId"]?.ToString()))
                            src = "roa_workshop";
                        if (src != "roa_workshop")
                            continue;

                        var token = obj["installToken"]?.ToString()?.Trim() ?? "";
                        var sourceId = obj["sourceId"]?.ToString()?.Trim()
                            ?? obj["roaWorkshopId"]?.ToString()?.Trim()
                            ?? obj["workshopId"]?.ToString()?.Trim()
                            ?? "";
                        var name = obj["name"]?.ToString()?.Trim();
                        if (string.IsNullOrWhiteSpace(name))
                            name = Path.GetFileName(dir);

                        if (!string.Equals(token, localToken, StringComparison.Ordinal))
                        {
                            string? matchedWid = null;
                            if (!string.IsNullOrWhiteSpace(sourceId)
                                && !string.IsNullOrWhiteSpace(RoaWorkshopSearchService.FindLocalWorkshopItemDir(sourceId)))
                            {
                                matchedWid = sourceId;
                            }
                            else
                            {
                                localBuddyByKey ??= BuildLocalRoaBuddyLookup(shellRoot);
                                var candidateKeys = new[]
                                {
                                    sourceId,
                                    name,
                                    obj["id"]?.ToString()?.Trim() ?? "",
                                    CrusadeStageParser.SanitizeId(name),
                                    Path.GetFileName(dir)
                                };
                                foreach (var key in candidateKeys)
                                {
                                    if (!string.IsNullOrWhiteSpace(key) && localBuddyByKey.TryGetValue(key, out var wid))
                                    {
                                        matchedWid = wid;
                                        break;
                                    }
                                }
                            }

                            if (!string.IsNullOrWhiteSpace(matchedWid))
                            {
                                try
                                {
                                    obj["installToken"] = localToken;
                                    obj["enabled"] = true;
                                    obj["roaWorkshopId"] = matchedWid;
                                    obj["sourceId"] = matchedWid;
                                    obj["sourceUrl"] = SteamWorkshopUrl(matchedWid);
                                    File.WriteAllText(buddyPath, obj.ToString(Formatting.Indented));
                                    sourceId = matchedWid;
                                    token = localToken;
                                    DebugLogger.Log($"[ported] auto-claimed subscribed RoA buddy id={matchedWid} name={name}");
                                }
                                catch { }
                            }
                        }

                        var sourceUrl = obj["sourceUrl"]?.ToString()?.Trim()
                            ?? SteamWorkshopUrl(sourceId);
                        var author = obj["originalAuthor"]?.ToString()?.Trim()
                            ?? obj["author"]?.ToString()?.Trim()
                            ?? "";

                        results.Add(new PortedItemRef
                        {
                            Kind = "buddy",
                            Source = src,
                            SourceId = sourceId,
                            SourceUrl = sourceUrl,
                            Name = name,
                            Author = author,
                            FolderName = Path.GetFileName(dir),
                            FolderPath = dir,
                            InstallToken = token,
                            IsMismatched = !string.Equals(token, localToken, StringComparison.Ordinal)
                        });
                    }
                    catch { }
                }
            }

            return results;
        }

        private static Dictionary<string, string> BuildLocalRoaBuddyLookup(string shellRoot)
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                var scanned = SSF2ModManager.Services.BuddyPorting.RoaBuddyScanner.ScanBuddies(shellRoot);
                foreach (var b in scanned)
                {
                    if (string.IsNullOrWhiteSpace(b.WorkshopId))
                        continue;
                    map.TryAdd(b.WorkshopId, b.WorkshopId);
                    if (!string.IsNullOrWhiteSpace(b.Name))
                    {
                        map.TryAdd(b.Name.Trim(), b.WorkshopId);
                        map.TryAdd(CrusadeStageParser.SanitizeId(b.Name), b.WorkshopId);
                    }
                    var folder = Path.GetFileName(b.FolderPath);
                    if (!string.IsNullOrWhiteSpace(folder))
                        map.TryAdd(folder, b.WorkshopId);
                }
            }
            catch { }
            return map;
        }

        public static List<PortedItemRef> FindMismatchedPorts(string shellRoot) =>
            ListPortedItems(shellRoot).Where(i => i.IsMismatched).ToList();

        /// <summary>
        /// Disables any ported stages/buddies whose install token does not match this machine
        /// so they will not load in-game until re-imported from their original sources.
        /// </summary>
        public static List<PortedItemRef> DisableMismatchedPorts(string shellRoot)
        {
            var mismatched = FindMismatchedPorts(shellRoot);
            if (mismatched.Count == 0)
                return mismatched;

            var mismatchedStageFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var mismatchedStageIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var mismatchedBuddyIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in mismatched)
            {
                if (item.Kind == "stage")
                {
                    if (!string.IsNullOrWhiteSpace(item.FolderName))
                    {
                        mismatchedStageFolders.Add(item.FolderName);
                        mismatchedStageIds.Add(item.FolderName);
                    }
                    var infoPath = Path.Combine(item.FolderPath, "info.json");
                    if (File.Exists(infoPath))
                    {
                        try
                        {
                            var obj = JObject.Parse(File.ReadAllText(infoPath));
                            var id = obj["id"]?.ToString()?.Trim();
                            if (!string.IsNullOrWhiteSpace(id))
                                mismatchedStageIds.Add(id);
                            if (obj["enabled"]?.Type != JTokenType.Boolean || obj["enabled"]!.Value<bool>())
                            {
                                obj["enabled"] = false;
                                File.WriteAllText(infoPath, obj.ToString(Formatting.Indented));
                            }
                        }
                        catch { }
                    }
                }
                else if (item.Kind == "buddy")
                {
                    mismatchedBuddyIds.Add(item.FolderName);
                    var buddyPath = Path.Combine(item.FolderPath, "buddy.json");
                    if (File.Exists(buddyPath))
                    {
                        try
                        {
                            var obj = JObject.Parse(File.ReadAllText(buddyPath));
                            var id = obj["id"]?.ToString()?.Trim();
                            if (!string.IsNullOrWhiteSpace(id))
                                mismatchedBuddyIds.Add(id);
                            if (obj["enabled"]?.Type != JTokenType.Boolean || obj["enabled"]!.Value<bool>())
                            {
                                obj["enabled"] = false;
                                File.WriteAllText(buddyPath, obj.ToString(Formatting.Indented));
                            }
                        }
                        catch { }
                    }
                }
            }

            PruneStageIdsFromMappings(shellRoot, mismatchedStageIds, mismatchedStageFolders);

            if (mismatchedBuddyIds.Count > 0)
            {
                var activePath = Path.Combine(shellRoot, "expansions", "user", "buddies.json");
                if (File.Exists(activePath))
                {
                    try
                    {
                        var obj = JObject.Parse(File.ReadAllText(activePath));
                        var active = obj["active"]?.ToString()?.Trim();
                        if (!string.IsNullOrWhiteSpace(active) && mismatchedBuddyIds.Contains(active))
                        {
                            obj["active"] = "";
                            File.WriteAllText(activePath, obj.ToString(Formatting.Indented));
                        }
                    }
                    catch { }
                }
            }

            DebugLogger.Log($"[ported] disabled mismatched count={mismatched.Count}");
            return mismatched;
        }

        private static void PruneStageIdsFromMappings(
            string shellRoot,
            ISet<string> stageIds,
            ISet<string> stageFolders)
        {
            if (stageIds.Count == 0 && stageFolders.Count == 0)
                return;
            var mappingsPath = MappingsEditService.GetPlaintextPath(shellRoot);
            if (!File.Exists(mappingsPath))
                return;
            try
            {
                var before = File.ReadAllText(mappingsPath);
                var root = JObject.Parse(before);
                var toRemove = new HashSet<string>(stageIds, StringComparer.OrdinalIgnoreCase);
                if (root["stage"] is JObject stageMap && stageFolders.Count > 0)
                {
                    foreach (var prop in stageMap.Properties())
                    {
                        var fileVal = (prop.Value as JObject)?["file"]?.ToString()?.Replace('\\', '/');
                        if (!string.IsNullOrWhiteSpace(fileVal)
                            && stageFolders.Any(f =>
                                fileVal.StartsWith("expansions/stages/" + f + "/", StringComparison.OrdinalIgnoreCase)))
                        {
                            toRemove.Add(prop.Name);
                        }
                    }
                }
                if (toRemove.Count == 0)
                    return;

                MappingsEditService.RemoveMappedIds(root, toRemove);
                var after = root.ToString(Formatting.Indented);
                if (!string.Equals(before, after, StringComparison.Ordinal))
                {
                    File.WriteAllText(mappingsPath, after);
                    DebugLogger.Log($"[ported] pruned stages & cleaned SSS layout count={toRemove.Count}");
                }
            }
            catch { }
        }

        public static void RemovePortedItem(string shellRoot, PortedItemRef item)
        {
            var stageIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var stageFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (item.Kind == "stage" && !string.IsNullOrWhiteSpace(item.FolderName))
            {
                stageFolders.Add(item.FolderName);
                stageIds.Add(item.FolderName);
                var infoPath = Path.Combine(item.FolderPath, "info.json");
                if (File.Exists(infoPath))
                {
                    try
                    {
                        var obj = JObject.Parse(File.ReadAllText(infoPath));
                        var id = obj["id"]?.ToString()?.Trim();
                        if (!string.IsNullOrWhiteSpace(id))
                            stageIds.Add(id);
                    }
                    catch { }
                }
            }

            if (!string.IsNullOrWhiteSpace(item.FolderPath) && Directory.Exists(item.FolderPath))
            {
                try
                {
                    Directory.Delete(item.FolderPath, recursive: true);
                }
                catch { }
            }

            if (item.Kind == "stage")
            {
                PruneStageIdsFromMappings(shellRoot, stageIds, stageFolders);
            }

            if (item.Kind == "buddy")
            {
                var activePath = Path.Combine(shellRoot, "expansions", "user", "buddies.json");
                if (File.Exists(activePath))
                {
                    try
                    {
                        var obj = JObject.Parse(File.ReadAllText(activePath));
                        var active = obj["active"]?.ToString()?.Trim();
                        if (string.Equals(active, item.FolderName, StringComparison.OrdinalIgnoreCase))
                        {
                            obj["active"] = "";
                            File.WriteAllText(activePath, obj.ToString(Formatting.Indented));
                        }
                    }
                    catch { }
                }
            }
        }

        public static List<PortedItemRef> ReadPortedManifest(string shellRoot)
        {
            var results = new List<PortedItemRef>();
            if (string.IsNullOrWhiteSpace(shellRoot))
                return results;
            var path = Path.Combine(shellRoot, PortedManifestFileName);
            if (!File.Exists(path))
                return results;
            try
            {
                var root = JObject.Parse(File.ReadAllText(path));
                if (root["items"] is not JArray arr)
                    return results;
                foreach (var tok in arr.OfType<JObject>())
                {
                    var src = tok["source"]?.ToString()?.Trim() ?? "";
                    if (!string.Equals(src, "roa_workshop", StringComparison.OrdinalIgnoreCase))
                        continue;
                    results.Add(new PortedItemRef
                    {
                        Kind = tok["kind"]?.ToString()?.Trim() ?? "stage",
                        Source = src,
                        SourceId = tok["sourceId"]?.ToString()?.Trim() ?? "",
                        SourceUrl = tok["sourceUrl"]?.ToString()?.Trim() ?? "",
                        Name = tok["name"]?.ToString()?.Trim() ?? "",
                        Author = tok["author"]?.ToString()?.Trim() ?? "",
                        FolderName = tok["folderName"]?.ToString()?.Trim() ?? "",
                        IsMismatched = true
                    });
                }
            }
            catch { }
            return results;
        }

        public static void ClearPortedManifest(string shellRoot)
        {
            if (string.IsNullOrWhiteSpace(shellRoot))
                return;
            var path = Path.Combine(shellRoot, PortedManifestFileName);
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch { }
        }

        public static JArray SerializeReferences(IEnumerable<PortedItemRef> items)
        {
            var arr = new JArray();
            foreach (var item in items)
            {
                var o = new JObject
                {
                    ["kind"] = item.Kind,
                    ["source"] = item.Source,
                    ["name"] = item.Name
                };
                if (!string.IsNullOrWhiteSpace(item.SourceId))
                    o["sourceId"] = item.SourceId;
                if (!string.IsNullOrWhiteSpace(item.SourceUrl))
                    o["sourceUrl"] = item.SourceUrl;
                if (!string.IsNullOrWhiteSpace(item.Author))
                    o["author"] = item.Author;
                if (!string.IsNullOrWhiteSpace(item.FolderName))
                    o["folderName"] = item.FolderName;
                arr.Add(o);
            }
            return arr;
        }

        /// <summary>
        /// Exports a shareable zip of the build with all RoA/Crusade ported stage &amp; buddy asset folders
        /// stripped out (to save space and respect original creators), writing a lightweight
        /// <c>ported-manifest.json</c> so recipients' Mod Manager can re-fetch them from original sources.
        /// Never modifies the creator's local build.
        /// </summary>
        public static (int FilesWritten, int StrippedPorts) ExportShareableBuildZip(
            string shellRoot,
            string zipPath,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(shellRoot) || !Directory.Exists(shellRoot))
                throw new DirectoryNotFoundException("Build folder not found.");

            var portedItems = ListPortedItems(shellRoot);
            var excludedPrefixes = portedItems
                .Select(p => Path.GetRelativePath(shellRoot, p.FolderPath).Replace('\\', '/').TrimEnd('/') + "/")
                .ToList();

            var destDir = Path.GetDirectoryName(zipPath);
            if (!string.IsNullOrWhiteSpace(destDir))
                Directory.CreateDirectory(destDir);
            if (File.Exists(zipPath))
                File.Delete(zipPath);

            var allFiles = Directory.GetFiles(shellRoot, "*", SearchOption.AllDirectories);
            var written = 0;

            using var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create);
            foreach (var file in allFiles)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var rel = Path.GetRelativePath(shellRoot, file).Replace('\\', '/');

                // Skip ported RoA/Crusade folders
                if (excludedPrefixes.Any(prefix => rel.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
                    continue;
                // Skip transient state / logs / backups
                if (rel.StartsWith(".git/", StringComparison.OrdinalIgnoreCase)
                    || rel.EndsWith(".log", StringComparison.OrdinalIgnoreCase)
                    || rel.Equals(PortedManifestFileName, StringComparison.OrdinalIgnoreCase))
                    continue;

                zip.CreateEntryFromFile(file, rel, CompressionLevel.Optimal);
                written++;
                if (written % 50 == 0)
                    progress?.Report($"Packaging build... ({written} files)");
            }

            if (portedItems.Count > 0)
            {
                var manifestDoc = new JObject
                {
                    ["version"] = 1,
                    ["note"] = "Ported Rivals of Aether and SSB Crusade assets were omitted to save space and respect original creators. Open this build in SSF2 Mod Manager to re-fetch them from their original sources.",
                    ["items"] = SerializeReferences(portedItems)
                };
                var entry = zip.CreateEntry(PortedManifestFileName, CompressionLevel.Optimal);
                using var w = new StreamWriter(entry.Open());
                w.Write(manifestDoc.ToString(Formatting.Indented));
            }

            DebugLogger.Log($"[ported] export shareable build files={written} stripped={portedItems.Count} zip={zipPath}");
            return (written, portedItems.Count);
        }
    }
}
