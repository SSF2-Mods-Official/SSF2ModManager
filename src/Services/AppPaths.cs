using System;
using System.Collections.Generic;
using System.IO;

namespace SSF2ModManager.Services
{
    public static class AppPaths
    {
        /// <summary>
        /// Directory containing SSF2ModManager.exe (works with PublishSingleFile extract dirs).
        /// Release layout: exe + README + SSF2 Shell + runtime\ (sidecars).
        /// </summary>
        public static string ExeDirectory
        {
            get
            {
                try
                {
                    var processPath = Environment.ProcessPath;
                    if (!string.IsNullOrWhiteSpace(processPath))
                    {
                        var dir = Path.GetDirectoryName(processPath);
                        if (!string.IsNullOrWhiteSpace(dir) && Directory.Exists(dir))
                            return dir;
                    }
                }
                catch { /* ignore */ }

                return AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }
        }

        /// <summary>Marker file next to the exe that turns on tester mode.</summary>
        public const string TesterFlagFileName = "tester-build.flag";

        /// <summary>Folder name under %AppData% for tester builds, kept apart from a normal install.</summary>
        public const string TesterAppDataName = "SSF2ModManager-Tester";

        private static bool? _isTesterBuild;

        /// <summary>Test seam. When set, overrides the marker-file check.</summary>
        public static bool? TesterBuildOverride { get; set; }

        /// <summary>
        /// True when <see cref="TesterFlagFileName"/> sits next to the exe. A tester build keeps its own
        /// AppData, uses only the tools bundled beside the exe, and owns the ssf2mm:// handler.
        /// </summary>
        public static bool IsTesterBuild
        {
            get
            {
                if (TesterBuildOverride is bool forced)
                    return forced;
                if (_isTesterBuild is bool cached)
                    return cached;
                bool value;
                try { value = File.Exists(Path.Combine(ExeDirectory, TesterFlagFileName)); }
                catch { value = false; }
                _isTesterBuild = value;
                return value;
            }
        }

        /// <summary>
        /// Full path for <paramref name="path"/>. A relative path is resolved against the exe folder,
        /// never the process working directory.
        /// </summary>
        public static string FullPath(string path)
        {
            var trimmed = path.Trim();
            return Path.GetFullPath(Path.IsPathRooted(trimmed) ? trimmed : Path.Combine(ExeDirectory, trimmed));
        }

        /// <summary>Preferred sidecars folder: <c>{ExeDirectory}\runtime</c>.</summary>
        public static string RuntimeDirectory => Path.Combine(ExeDirectory, "runtime");

        /// <summary>
        /// Content / tool roots to search: <c>runtime\</c> first, then legacy release-root,
        /// then single-file extract dir (and its <c>runtime\</c>).
        /// </summary>
        public static IEnumerable<string> EnumerateSidecarRoots()
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var baseDir in new[] { ExeDirectory, AppContext.BaseDirectory })
            {
                if (string.IsNullOrWhiteSpace(baseDir)) continue;
                var trimmed = baseDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                var runtime = Path.Combine(trimmed, "runtime");
                if (seen.Add(runtime))
                    yield return runtime;
                if (seen.Add(trimmed))
                    yield return trimmed;
            }
        }

        /// <summary>
        /// First existing <paramref name="relativePath"/> under a sidecar root, or null.
        /// </summary>
        public static string? FindUnderSidecar(params string[] relativePathParts)
        {
            if (relativePathParts == null || relativePathParts.Length == 0)
                return null;
            var rel = Path.Combine(relativePathParts);
            foreach (var root in EnumerateSidecarRoots())
            {
                var full = Path.Combine(root, rel);
                if (File.Exists(full) || Directory.Exists(full))
                    return full;
            }
            return null;
        }

        /// <summary>Content base for Languages / News / Themes (runtime preferred).</summary>
        public static string ContentDirectory
        {
            get
            {
                foreach (var root in EnumerateSidecarRoots())
                {
                    if (Directory.Exists(Path.Combine(root, "Languages")) ||
                        Directory.Exists(Path.Combine(root, "News")) ||
                        Directory.Exists(Path.Combine(root, "Themes")))
                        return root;
                }

                var runtime = RuntimeDirectory;
                if (Directory.Exists(runtime))
                    return runtime;

                return ExeDirectory;
            }
        }

        private static volatile bool _appDataEnsured;
        private static volatile bool _tempEnsured;
        private static volatile bool _newsCacheEnsured;
        private static volatile bool _archiveCacheEnsured;
        private static volatile bool _browseCacheEnsured;

        private static readonly object ToolchainCacheLock = new();
        private static bool _toolchainCached;
        private static string? _cachedN2fRoot;
        private static string? _cachedFfdecDir;
        private static string? _cachedAflexDir;
        private static string? _cachedJreJavaExe;
        private static string? _cachedFfmpegExe;

        static AppPaths()
        {
            SettingsService.SettingChanged += key =>
            {
                if (key == null ||
                    key == nameof(SettingsModel.Next2FlashFolder) ||
                    key == nameof(SettingsModel.LauncherInstallFolder))
                    InvalidateCache();
            };
        }

        public static void InvalidateCache()
        {
            lock (ToolchainCacheLock)
            {
                _toolchainCached = false;
                _cachedN2fRoot = null;
                _cachedFfdecDir = null;
                _cachedAflexDir = null;
                _cachedJreJavaExe = null;
                _cachedFfmpegExe = null;
            }
        }

        private static void EnsureToolchainCache()
        {
            lock (ToolchainCacheLock)
            {
                if (_toolchainCached)
                    return;
                var n2f = ProbeNext2FlashRoot();
                _cachedN2fRoot = n2f;
                _cachedFfdecDir =
                    Next2FlashDirIfFile(n2f, Path.Combine("toolchain", "ffdec"), "ffdec.jar")
                    ?? Next2FlashDirIfFile(n2f, Path.Combine("runtime", "resources", "toolchain", "ffdec"), "ffdec.jar")
                    ?? FindUnderSidecar("ffdec");
                _cachedAflexDir =
                    Next2FlashDirIfFile(n2f, Path.Combine("toolchain", "aflex_lite"), Path.Combine("bin", "mxmlc.bat"))
                    ?? Next2FlashDirIfFile(n2f, Path.Combine("runtime", "resources", "toolchain", "aflex_lite"), Path.Combine("bin", "mxmlc.bat"))
                    ?? FindUnderSidecar("aflex_lite");
                _cachedJreJavaExe =
                    Next2FlashFile(n2f, "toolchain", "jre", "bin", "java.exe")
                    ?? Next2FlashFile(n2f, "runtime", "resources", "toolchain", "jre", "bin", "java.exe")
                    ?? FindUnderSidecar("jre", "bin", "java.exe");
                _cachedFfmpegExe = ProbeFfmpegExe();
                _toolchainCached = true;
            }
        }

        /// <summary>
        /// Next2Flash folder that owns FFDec, Flex lite, and the JRE.
        /// A saved folder and <c>NEXT2FLASH_HOME</c> win. Otherwise the folder
        /// named Next2Flash next to this exe wins over any parent checkout.
        /// </summary>
        public static string? Next2FlashRoot { get { EnsureToolchainCache(); return _cachedN2fRoot; } }

        public static string? FfdecDirectory { get { EnsureToolchainCache(); return _cachedFfdecDir; } }

        public static string? AflexLiteDirectory { get { EnsureToolchainCache(); return _cachedAflexDir; } }
        public static string? ExtensionsDirectory => FindUnderSidecar("extensions");
        public static string? ToolsDirectory => FindUnderSidecar("tools");
        public static string? JsflDirectory => FindUnderSidecar("jsfl");

        public static string? JreJavaExe { get { EnsureToolchainCache(); return _cachedJreJavaExe; } }

        public static string? FfmpegExe { get { EnsureToolchainCache(); return _cachedFfmpegExe; } }

        public static string AppDataDir
        {
            get
            {
                var dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    IsTesterBuild ? TesterAppDataName : "SSF2ModManager");
                if (!_appDataEnsured)
                {
                    Directory.CreateDirectory(dir);
                    _appDataEnsured = true;
                }
                return dir;
            }
        }

        public static string SettingsFile => Path.Combine(AppDataDir, "user-settings.json");
        public static string DebugLogFile => Path.Combine(AppDataDir, "ssf2mm-debug.log");
        public static string ModDatabaseFile => Path.Combine(AppDataDir, "mods.json");

        /// <summary>Downloads and extracts for 1-Click: <c>%AppData%\SSF2ModManager\temp</c>.</summary>
        public static string TempDir
        {
            get
            {
                var dir = Path.Combine(AppDataDir, "temp");
                if (!_tempEnsured)
                {
                    Directory.CreateDirectory(dir);
                    _tempEnsured = true;
                }
                return dir;
            }
        }

        /// <summary>Bundled news articles under runtime (or legacy root).</summary>
        public static bool IsNext2FlashRoot(string? path) => LooksLikeNext2Flash(path);

        public static string? SavedNext2FlashFolder() =>
            ResolveStored(SettingsService.ReadCached(s => s.Next2FlashFolder));

        /// <summary>Launcher install folder saved on this PC. Empty when unset or missing.</summary>
        public static string? SavedLauncherInstallFolder() =>
            ResolveStored(SettingsService.ReadCached(s => s.LauncherInstallFolder));

        /// <summary>A path inside the exe folder is stored relative, so moving that folder keeps it.</summary>
        public static string? StorePath(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;
            var full = Path.GetFullPath(path.Trim());
            var exe = Path.GetFullPath(ExeDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            if (full.StartsWith(exe, StringComparison.OrdinalIgnoreCase))
                return full.Substring(exe.Length);
            return full;
        }

        public static string? ResolveStored(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;
            var full = Path.IsPathRooted(path)
                ? path
                : Path.Combine(ExeDirectory, path);
            full = Path.GetFullPath(full);
            return Directory.Exists(full) || File.Exists(full) ? full : null;
        }

        private static string? ProbeNext2FlashRoot() =>
            IsTesterBuild
                ? SelectBundledNext2Flash(ExeDirectory)
                : SelectNext2Flash(
                    ExeDirectory,
                    SavedNext2FlashFolder(),
                    Environment.GetEnvironmentVariable("NEXT2FLASH_HOME"));

        /// <summary>
        /// Tester builds: only the Next2Flash folder next to the exe. Saved folders, NEXT2FLASH_HOME,
        /// parent checkouts and the old AppData download are ignored.
        /// </summary>
        public static string? SelectBundledNext2Flash(string exeDirectory)
        {
            if (string.IsNullOrWhiteSpace(exeDirectory))
                return null;
            var besideExe = Path.Combine(exeDirectory, "Next2Flash");
            return LooksLikeNext2Flash(besideExe) ? Path.GetFullPath(besideExe) : null;
        }

        /// <summary>
        /// Next2Flash for a plug-and-play folder. The copy next to the exe is used
        /// before any parent folder, so a tester clone does not bind to a developer checkout.
        /// </summary>
        public static string? SelectNext2Flash(string exeDirectory, string? saved, string? environmentHome)
        {
            if (LooksLikeNext2Flash(saved))
                return Path.GetFullPath(saved!);
            if (LooksLikeNext2Flash(environmentHome))
                return Path.GetFullPath(environmentHome!);

            if (!string.IsNullOrWhiteSpace(exeDirectory))
            {
                var besideExe = Path.Combine(exeDirectory, "Next2Flash");
                if (LooksLikeNext2Flash(besideExe))
                    return Path.GetFullPath(besideExe);

                var dir = exeDirectory;
                for (var i = 0; i < 10 && !string.IsNullOrWhiteSpace(dir); i++)
                {
                    if (LooksLikeNext2Flash(dir))
                        return Path.GetFullPath(dir);
                    var parent = Directory.GetParent(dir)?.FullName;
                    if (!string.IsNullOrWhiteSpace(parent))
                    {
                        var sibling = Path.Combine(parent, "Next2Flash");
                        if (LooksLikeNext2Flash(sibling))
                            return Path.GetFullPath(sibling);
                    }
                    if (string.IsNullOrWhiteSpace(parent) || parent == dir)
                        break;
                    dir = parent;
                }
            }

            var downloaded = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SSF2ModManager",
                "Next2Flash");
            if (LooksLikeNext2Flash(downloaded))
                return Path.GetFullPath(downloaded);
            return FindNestedInstall(downloaded);
        }

        private static string? ProbeFfmpegExe()
        {
            var direct = FindUnderSidecar("ffmpeg", "ffmpeg.exe")
                ?? FindUnderSidecar("ffmpeg", "bin", "ffmpeg.exe");
            if (direct != null)
                return direct;
            // Tester builds use the bundled runtime\ffmpeg only: no parent folders, no PATH.
            if (IsTesterBuild)
                return null;

            foreach (var startDir in new[] { ExeDirectory, AppContext.BaseDirectory })
            {
                var dir = startDir;
                for (var i = 0; i < 8 && !string.IsNullOrWhiteSpace(dir); i++)
                {
                    var relFfmpeg = Path.Combine(dir, "SSF2 Mod Manager Release", "runtime", "ffmpeg", "ffmpeg.exe");
                    if (File.Exists(relFfmpeg))
                        return Path.GetFullPath(relFfmpeg);

                    var rtFfmpeg = Path.Combine(dir, "runtime", "ffmpeg", "ffmpeg.exe");
                    if (File.Exists(rtFfmpeg))
                        return Path.GetFullPath(rtFfmpeg);

                    var parent = Directory.GetParent(dir)?.FullName;
                    if (string.IsNullOrWhiteSpace(parent) || parent == dir)
                        break;
                    dir = parent;
                }
            }

            var pathEnv = Environment.GetEnvironmentVariable("PATH");
            if (!string.IsNullOrWhiteSpace(pathEnv))
            {
                foreach (var entry in pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    try
                    {
                        var candidate = Path.Combine(entry.Trim('"'), "ffmpeg.exe");
                        if (File.Exists(candidate))
                            return Path.GetFullPath(candidate);
                    }
                    catch { /* ignore malformed PATH entries */ }
                }
            }

            return null;
        }

        private static string? FindNestedInstall(string downloaded)
        {
            if (!Directory.Exists(downloaded))
                return null;
            foreach (var dir in Directory.GetDirectories(downloaded))
            {
                if (LooksLikeNext2Flash(dir))
                    return Path.GetFullPath(dir);
            }
            return null;
        }

        private static bool LooksLikeNext2Flash(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return false;
            var dev = File.Exists(Path.Combine(path, "app", "n2f.py"))
                && File.Exists(Path.Combine(path, "toolchain", "ffdec", "ffdec.jar"));
            var release = File.Exists(Path.Combine(path, "runtime", "resources", "app", "n2f.py"))
                && File.Exists(Path.Combine(path, "runtime", "resources", "toolchain", "ffdec", "ffdec.jar"));
            return dev || release;
        }

        private static string? Next2FlashDirIfFile(string? root, string relativeDir, string markerFile)
        {
            if (root == null)
                return null;
            var dir = Path.Combine(root, relativeDir);
            return File.Exists(Path.Combine(dir, markerFile)) ? dir : null;
        }

        private static string? Next2FlashFile(string? root, params string[] relativeParts)
        {
            if (root == null || relativeParts == null || relativeParts.Length == 0)
                return null;
            var full = root;
            foreach (var part in relativeParts)
                full = Path.Combine(full, part);
            return File.Exists(full) ? full : null;
        }

        public static string NewsFolder => Path.Combine(ContentDirectory, "News");

        /// <summary>Remote news articles synced from GitHub and cached locally.</summary>
        public static string NewsCacheFolder
        {
            get
            {
                var dir = Path.Combine(AppDataDir, "News");
                if (!_newsCacheEnsured)
                {
                    Directory.CreateDirectory(dir);
                    _newsCacheEnsured = true;
                }
                return dir;
            }
        }

        /// <summary>Bundled YouTube archive catalog (shipped next to content).</summary>
        public static string ArchiveModsBundledIndex =>
            FindUnderSidecar("ArchiveMods", "archive-mods-index.json")
            ?? Path.Combine(ContentDirectory, "ArchiveMods", "archive-mods-index.json");

        /// <summary>Cached copy of the remote archive index.</summary>
        public static string ArchiveModsCacheFolder
        {
            get
            {
                var dir = Path.Combine(AppDataDir, "ArchiveMods");
                if (!_archiveCacheEnsured)
                {
                    Directory.CreateDirectory(dir);
                    _archiveCacheEnsured = true;
                }
                return dir;
            }
        }

        public static string ArchiveModsCacheIndex =>
            Path.Combine(ArchiveModsCacheFolder, "archive-mods-index.json");

        /// <summary>Cached GameBanana browse index + mod details for Download Mods.</summary>
        public static string BrowseModsCacheFolder
        {
            get
            {
                var dir = Path.Combine(AppDataDir, "BrowseMods");
                if (!_browseCacheEnsured)
                {
                    Directory.CreateDirectory(dir);
                    _browseCacheEnsured = true;
                }
                return dir;
            }
        }
    }
}
