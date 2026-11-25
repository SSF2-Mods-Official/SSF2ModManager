using System.Collections.Generic;
using System.IO;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Sandbox-style drop folder: <c>expansions/install</c>. Users drop SWF/SSF/archives, then
    /// Manage Mods <b>Check install folder</b> classifies them with the same 1-Click register() path.
    /// </summary>
    public static class InstallFolderService
    {
        public static string PathFor(string shellRoot) =>
            Path.Combine(ShellWorkspaceService.ExpansionsRoot(shellRoot), "install");

        public static string DonePathFor(string shellRoot) =>
            Path.Combine(PathFor(shellRoot), "_done");

        public static string Ensure(string shellRoot)
        {
            var path = PathFor(shellRoot);
            Directory.CreateDirectory(path);
            DebugLogger.Log("[install_folder] ensure path=" + path);
            return path;
        }

        /// <summary>
        /// Empty / unsupported drop-folder copy. Never uses download "temp deleted" wording.
        /// </summary>
        public static string NothingToInstallMessage(string folder, OneClickReceipt receipt)
        {
            var lines = new List<string>
            {
                "Nothing installable in:",
                folder,
                ""
            };
            if (receipt.LeftOutNineB > 0)
                lines.Add($"• {receipt.LeftOutNineB} file(s) are made for SSF2 0.9b and were left out.");
            if (receipt.LeftOutUnknown > 0)
                lines.Add($"• {receipt.LeftOutUnknown} file(s) aren't a character, stage or song the manager recognizes.");
            if (receipt.LeftOutNineB == 0 && receipt.LeftOutUnknown == 0)
                lines.Add("Drop .swf / .ssf / zip / rar files there, then check again.");
            DebugLogger.Log(
                $"[install_folder] empty nineb={receipt.LeftOutNineB} unknown={receipt.LeftOutUnknown}");
            return string.Join("\n", lines);
        }

        /// <summary>
        /// Classifies every loose file / archive under the drop folder (skips <c>_done</c>).
        /// </summary>
        public static OneClickReceipt Scan(string shellRoot)
        {
            var root = Ensure(shellRoot);
            var receipt = new OneClickReceipt
            {
                ExtractedRoot = root,
                DeleteExtractOnCleanup = false
            };

            var files = Directory.GetFiles(root, "*.*", SearchOption.TopDirectoryOnly)
                .Where(f => LooksLikeFlashName(f) || IsArchiveName(f))
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (var file in files)
            {
                try
                {
                    if (IsArchiveName(file))
                    {
                        // Archive extract stays in ManagerTemp until install; items point at those paths.
                        var part = OneClickReceive.ClassifyArchive(file);
                        Merge(receipt, part);
                    }
                    else
                    {
                        var item = ClassifyLooseFile(file, root);
                        if (item != null)
                            receipt.Items.Add(item);
                        else
                            receipt.LeftOutUnknown++;
                    }
                }
                catch (Exception ex)
                {
                    DebugLogger.Log("[install_folder] skip " + Path.GetFileName(file) + " " + ex.Message);
                    receipt.LeftOutUnknown++;
                }
            }

            foreach (var dir in Directory.GetDirectories(root))
            {
                if (Path.GetFileName(dir).Equals("_done", StringComparison.OrdinalIgnoreCase))
                    continue;
                try
                {
                    var part = OneClickReceive.ClassifyDirectory(dir);
                    Merge(receipt, part);
                }
                catch (Exception ex)
                {
                    DebugLogger.Log("[install_folder] skip dir " + Path.GetFileName(dir) + " " + ex.Message);
                }
            }

            DebugLogger.Log($"[install_folder] scan files={files.Count} items={receipt.Items.Count}");
            return receipt;
        }

        public static void MoveProcessed(string shellRoot, IEnumerable<string> sourcePaths)
        {
            var done = DonePathFor(shellRoot);
            Directory.CreateDirectory(done);
            var install = PathFor(shellRoot);
            foreach (var path in sourcePaths.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                    continue;
                if (!path.StartsWith(install, StringComparison.OrdinalIgnoreCase))
                    continue;
                try
                {
                    var dest = Path.Combine(done, Path.GetFileName(path));
                    if (File.Exists(dest))
                        dest = Path.Combine(done, Path.GetFileNameWithoutExtension(path)
                            + "_" + DateTime.UtcNow.ToString("yyyyMMddHHmmss")
                            + Path.GetExtension(path));
                    File.Move(path, dest);
                }
                catch (Exception ex)
                {
                    DebugLogger.Log("[install_folder] move skip " + Path.GetFileName(path) + " " + ex.Message);
                }
            }
        }

        private static void Merge(OneClickReceipt into, OneClickReceipt part)
        {
            foreach (var item in part.Items)
                into.Items.Add(item);
            into.LeftOutNineB += part.LeftOutNineB;
            into.LeftOutOtherVersions += part.LeftOutOtherVersions;
            into.LeftOutUnknown += part.LeftOutUnknown;
            into.LeftOutVanilla += part.LeftOutVanilla;
            into.LeftOutAnnouncer += part.LeftOutAnnouncer;
            if (part.IsPack)
            {
                into.IsPack = true;
                into.PackRoot = part.PackRoot;
            }
        }

        private static OneClickItem? ClassifyLooseFile(string path, string installRoot)
        {
            var temp = ManagerTemp.NewJob("install-one");
            try
            {
                var name = Path.GetFileName(path);
                File.Copy(path, Path.Combine(temp, name), overwrite: true);
                var receipt = OneClickReceive.ClassifyDirectory(temp);
                if (receipt.Items.Count == 0)
                    return null;
                var first = receipt.Items[0];
                return new OneClickItem
                {
                    Kind = first.Kind,
                    RelativePath = Path.GetRelativePath(installRoot, path),
                    FullPath = path,
                    Id = first.Id,
                    Note = first.Note,
                    Selected = first.Selected,
                    OriginalName = first.OriginalName,
                    Files = first.Files
                };
            }
            finally
            {
                try { Directory.Delete(temp, true); } catch { /* ignore */ }
            }
        }

        private static bool LooksLikeFlashName(string path)
        {
            var ext = Path.GetExtension(path);
            return ext.Equals(".swf", StringComparison.OrdinalIgnoreCase)
                || ext.Equals(".ssf", StringComparison.OrdinalIgnoreCase)
                || ext.Equals(".dat", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsArchiveName(string path)
        {
            var ext = Path.GetExtension(path);
            return ext.Equals(".zip", StringComparison.OrdinalIgnoreCase)
                || ext.Equals(".rar", StringComparison.OrdinalIgnoreCase)
                || ext.Equals(".7z", StringComparison.OrdinalIgnoreCase)
                || ext.Equals(".ssfe", StringComparison.OrdinalIgnoreCase);
        }
    }
}
