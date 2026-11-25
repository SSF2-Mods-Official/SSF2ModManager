using System.IO;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    /// <summary>Shared delete path for GameBanana / Archive install records and Keep-dialog soft installs.</summary>
    internal static class UninstallItems
    {
        public static int DeleteRecorded(string shellRoot, JArray? items)
        {
            if (items == null || string.IsNullOrWhiteSpace(shellRoot))
                return 0;
            var n = 0;
            foreach (var raw in items.OfType<JObject>())
            {
                var kind = (string?)raw["kind"];
                var id = (string?)raw["id"];
                if (string.IsNullOrWhiteSpace(id))
                    continue;
                try
                {
                    if (DeleteOne(shellRoot, kind, id!))
                        n++;
                }
                catch (Exception ex)
                {
                    DebugLogger.Log($"[uninstall] fail kind={kind} id={id} {ex.Message}");
                }
            }
            return n;
        }

        /// <summary>Removes one soft-installed item (Keep dialog unchecked / cancel undo).</summary>
        public static bool DeleteInstalled(string shellRoot, OneClickKind kind, string id) =>
            DeleteOne(shellRoot, kind.ToString(), id);

        private static bool DeleteOne(string shellRoot, string? kind, string id)
        {
            switch (kind)
            {
                case nameof(OneClickKind.Character):
                {
                    var path = ExpansionInfo.FindFolderById(
                        ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot), id);
                    if (path == null || !Directory.Exists(path))
                        return false;
                    var folderName = Path.GetFileName(path);
                    ExpansionModsService.Delete(new ExpansionModEntry
                    {
                        Section = "Characters",
                        FolderPath = path,
                        FolderName = folderName,
                        Name = folderName
                    });
                    return true;
                }
                case nameof(OneClickKind.Stage):
                {
                    var path = ExpansionInfo.FindFolderById(
                        ShellWorkspaceService.StageExpansionsDirectory(shellRoot), id);
                    if (path == null || !Directory.Exists(path))
                        return false;
                    var folderName = Path.GetFileName(path);
                    ExpansionModsService.Delete(new ExpansionModEntry
                    {
                        Section = "Stages",
                        FolderPath = path,
                        FolderName = folderName,
                        Name = folderName
                    });
                    return true;
                }
                case nameof(OneClickKind.Song):
                {
                    var swf = Path.Combine(shellRoot, "data", "sound", id + ".swf");
                    var had = File.Exists(swf);
                    if (had)
                        File.Delete(swf);
                    TryUnmap(shellRoot, id);
                    return had;
                }
                case nameof(OneClickKind.Alt):
                {
                    var path = Path.IsPathRooted(id)
                        ? id
                        : Path.Combine(ShellWorkspaceService.ExpansionsRoot(shellRoot), id.Replace('/', Path.DirectorySeparatorChar));
                    if (!Directory.Exists(path) && !File.Exists(path))
                        return false;
                    CharacterAltsService.Remove(shellRoot, path);
                    return true;
                }
                case nameof(OneClickKind.Costume):
                {
                    // Id is the character linkage — drop costumes.json only.
                    var root = ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot);
                    var folder = Path.Combine(root, id);
                    if (!Directory.Exists(folder) && Directory.Exists(root))
                    {
                        foreach (var dir in Directory.GetDirectories(root))
                        {
                            try
                            {
                                var infoId = ExpansionInfo.Load(dir)["id"]?.ToString();
                                if (infoId != null && infoId.Equals(id, StringComparison.OrdinalIgnoreCase))
                                {
                                    folder = dir;
                                    break;
                                }
                            }
                            catch { /* ignore */ }
                        }
                    }
                    if (!Directory.Exists(folder))
                        return false;
                    var json = Path.Combine(folder, "costumes.json");
                    if (!File.Exists(json))
                        return false;
                    File.Delete(json);
                    return true;
                }
                default:
                {
                    var path = Path.Combine(ShellWorkspaceService.ExpansionsRoot(shellRoot), id);
                    if (!Directory.Exists(path))
                        return false;
                    Directory.Delete(path, recursive: true);
                    return true;
                }
            }
        }

        private static void TryUnmap(string shellRoot, string id)
        {
            try
            {
                var path = MappingsEditService.GetPlaintextPath(shellRoot);
                if (!File.Exists(path))
                    return;
                var doc = JObject.Parse(File.ReadAllText(path));
                MappingsEditService.RemoveMappedIds(doc, new[] { id });
                File.Copy(path, path + ".bak", overwrite: true);
                File.WriteAllText(path, doc.ToString(Newtonsoft.Json.Formatting.Indented));
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[uninstall] unmap failed " + ex.Message);
            }
        }
    }
}
