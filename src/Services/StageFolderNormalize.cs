using System.IO;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Renames existing stage expansion folders/SWFs to match display name.
    /// See Dev Wiki stage-import.
    /// </summary>
    public static class StageFolderNormalize
    {
        /// <summary>
        /// When <c>info.json</c> has a display <c>name</c>, move the folder and SWF to that name.
        /// Linkage stays in <c>info.json</c> <c>id</c>. Log: <c>[stagefolder] normalize id=</c>
        /// </summary>
        public static bool Apply(string stageFolder)
        {
            if (string.IsNullOrWhiteSpace(stageFolder) || !Directory.Exists(stageFolder))
                return false;
            var parent = Path.GetDirectoryName(stageFolder);
            if (string.IsNullOrWhiteSpace(parent))
                return false;
            var currentFolder = Path.GetFileName(stageFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            try
            {
                var info = ExpansionInfo.Load(stageFolder);
                var display = (info["name"] ?? info["displayName"])?.ToString()?.Trim();
                if (string.IsNullOrWhiteSpace(display))
                    return false;

                var linkage = info["id"]?.ToString()?.Trim();
                if (string.IsNullOrWhiteSpace(linkage) || !CharacterCloneService.IsPlainLinkage(linkage))
                {
                    linkage = ShellCharacterCloneService.PreferredLinkage(display, currentFolder);
                    info["id"] = linkage;
                }

                // Folder and SWF follow the display name; linkage stays the game id in info.json.
                var targetFolder = CharacterCloneService.SanitizeExpansionFolderName(display);
                var dirty = false;

                if (string.IsNullOrWhiteSpace(info["name"]?.ToString()))
                {
                    info["name"] = display;
                    dirty = true;
                }

                var destFolder = Path.Combine(parent, targetFolder);
                if (!currentFolder.Equals(targetFolder, StringComparison.OrdinalIgnoreCase))
                {
                    if (Directory.Exists(destFolder))
                        return false;
                    Directory.Move(stageFolder, destFolder);
                    stageFolder = destFolder;
                    dirty = true;
                }

                // SWF file name matches the folder (display name); linkage stays in info.json id.
                var folderLeaf = Path.GetFileName(stageFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                var preferredSwf = Path.Combine(stageFolder, folderLeaf + ".swf");
                if (!File.Exists(preferredSwf))
                {
                    var found = ExpansionInfo.FindPrimarySwf(stageFolder);
                    if (found != null && !found.Equals(preferredSwf, StringComparison.OrdinalIgnoreCase))
                    {
                        if (File.Exists(preferredSwf))
                            File.Delete(preferredSwf);
                        File.Move(found, preferredSwf);
                        dirty = true;
                    }
                }
                else
                {
                    // Drop leftover id-named SWFs when the display-named file already exists.
                    foreach (var extra in Directory.GetFiles(stageFolder, "*.swf"))
                    {
                        if (extra.Equals(preferredSwf, StringComparison.OrdinalIgnoreCase))
                            continue;
                        try { File.Delete(extra); dirty = true; } catch { /* locked */ }
                    }
                }

                if (dirty)
                    ExpansionInfo.Save(stageFolder, info);
                dirty |= ExpansionInfo.FillMissing(stageFolder);
                if (dirty)
                    DebugLogger.Log($"[stagefolder] normalize id={linkage} folder={Path.GetFileName(stageFolder)}");
                return dirty;
            }
            catch (Exception ex)
            {
                DebugLogger.Log($"[stagefolder] normalize fail id={currentFolder} {ex.Message}");
                return false;
            }
        }

        public static int ApplyAll(string shellRoot)
        {
            var root = ShellWorkspaceService.StageExpansionsDirectory(shellRoot);
            if (!Directory.Exists(root))
                return 0;
            var n = 0;
            foreach (var folder in Directory.GetDirectories(root).ToList())
            {
                var name = Path.GetFileName(folder);
                if (name.StartsWith('.') || name.StartsWith('_'))
                    continue;
                if (Apply(folder))
                    n++;
            }
            return n;
        }
    }
}
