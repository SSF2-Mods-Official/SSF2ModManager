using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace SSF2ModManager.Services
{
    public class SettingsModel
    {
        public string? Theme { get; set; }
        public string? Language { get; set; }
        public bool ProtocolRegistered { get; set; }
        public List<string> ReadNewsArticleIds { get; set; } = new();
        public string? LastNewsPromptVersion { get; set; }
        public DateTime? LastNewsSyncUtc { get; set; }
        public string? LastNewsSyncError { get; set; }
        public string? JpexsPath { get; set; }
        public string? CloneOutputDirectory { get; set; }
        public string? PressorLastDirectory { get; set; }
        /// <summary>Show Browse Mods / Installed Mods / Installed Builds for classic GameBanana installs.</summary>
        public bool LegacyModManager { get; set; }
        /// <summary>Install / game root used by the launcher hub.</summary>
        public string? LauncherInstallFolder { get; set; }
        [Newtonsoft.Json.JsonProperty(DefaultValueHandling = Newtonsoft.Json.DefaultValueHandling.Populate)]
        [System.ComponentModel.DefaultValue(true)]
        public bool UpdateAutomatically { get; set; } = true;
        /// <summary>When installed GameBanana mods have a newer file, download them without asking.</summary>
        public bool AutoUpdateInstalledMods { get; set; }
        /// <summary>Check Updates includes GitHub prereleases for Mod Manager, Shell, and Next2Flash.</summary>
        public bool ExperimentalBranch { get; set; }
        /// <summary>Per character id → update prefs (assets / SWF checkboxes).</summary>
        public Dictionary<string, CharacterUpdatePrefs> CharacterUpdatePrefs { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        /// <summary>Configure dialog launch prefs (written to data/ssf2mm on Launch).</summary>
        public LaunchConfigurePrefs LaunchConfigure { get; set; } = new();
        /// <summary>Open the log when SSF2 starts and close it when SSF2 exits.</summary>
        public bool OpenLogWithGame { get; set; }
        /// <summary>When true, keep META-INF/AIR/DEBUG in the Build folder; when false, delete it.</summary>
        public bool? AirDebugEnabled { get; set; }
        /// <summary>Blur the shell folder path so screenshots do not show the username.</summary>
        [Newtonsoft.Json.JsonProperty(DefaultValueHandling = Newtonsoft.Json.DefaultValueHandling.Populate)]
        [System.ComponentModel.DefaultValue(true)]
        public bool BlurFilePaths { get; set; } = true;
        /// <summary>Data folder SWFs are stored as the zlib package the game uncompresses, with a .ssf name.</summary>
        [Newtonsoft.Json.JsonProperty(DefaultValueHandling = Newtonsoft.Json.DefaultValueHandling.Populate)]
        [System.ComponentModel.DefaultValue(true)]
        public bool CompressData { get; set; } = true;
        /// <summary>Folder that contains Next2Flash. Empty uses the folder next to SSF2 Shell.</summary>
        public string? Next2FlashFolder { get; set; }
        public string? DevWorkspaceFolder { get; set; }
        public string? DevModManagerFolder { get; set; }
        public string? DevShellBaseFolder { get; set; }
        public string? DevNext2FlashFolder { get; set; }
        public string? VanillaSsf2Folder { get; set; }
        /// <summary>Vanilla folder whose hash miss the user chose to continue past. Asked once.</summary>
        public string? VanillaMismatchFolder { get; set; }
        /// <summary>Sorted BuildTrust vanilla paths the user continued past. A new set asks again.</summary>
        public string? PlayCautionKey { get; set; }
        /// <summary>vscode, cursor, or a path to the editor command.</summary>
        public string? DebugIde { get; set; }
        public bool IdeOfferShown { get; set; }
        /// <summary>Launcher banner uses the in-game menu background stage.</summary>
        [Newtonsoft.Json.JsonProperty(DefaultValueHandling = Newtonsoft.Json.DefaultValueHandling.Populate)]
        [System.ComponentModel.DefaultValue(false)]
        public bool ManagerBackgroundMatchesMenu { get; set; } = false;
        /// <summary>Stage id for the launcher banner when it does not follow the menu. Empty is the SSF2 logo.</summary>
        public string? ManagerBackgroundStageId { get; set; }
        /// <summary>Copied picture or video used instead of a stage. Empty uses the stage id.</summary>
        public string? ManagerBackgroundCustomPath { get; set; }
        /// <summary>Sidebar clock uses 12-hour time with AM/PM. Off is 24-hour.</summary>
        public bool ClockUseAmPm { get; set; }
        /// <summary>Name written as <c>creator</c> on events made in the wizard.</summary>
        public string? EventCreator { get; set; }
        /// <summary>One-click warns when the download is not an .ssfe package.</summary>
        [Newtonsoft.Json.JsonProperty(DefaultValueHandling = Newtonsoft.Json.DefaultValueHandling.Populate)]
        [System.ComponentModel.DefaultValue(true)]
        public bool WarnOnLooseMods { get; set; } = true;
        /// <summary>
        /// After soft install, show the full Keep list (uncheck to remove). Off = only prompt
        /// for packs that still need a display name; named packs stay automatically.
        /// </summary>
        public bool ChooseWhatModsToKeep { get; set; }
        /// <summary>Pause the launcher mini player when SSF2 starts.</summary>
        [Newtonsoft.Json.JsonProperty(DefaultValueHandling = Newtonsoft.Json.DefaultValueHandling.Populate)]
        [System.ComponentModel.DefaultValue(true)]
        public bool PauseMusicOnLaunch { get; set; } = true;
        /// <summary>While SSF2 is open, the mini player stays silent and the game plays the song.</summary>
        [Newtonsoft.Json.JsonProperty(DefaultValueHandling = Newtonsoft.Json.DefaultValueHandling.Populate)]
        [System.ComponentModel.DefaultValue(true)]
        public bool SyncMusicWithGame { get; set; } = true;
        /// <summary>Mini player volume, 0…1. Kept across tracks and restarts.</summary>
        [Newtonsoft.Json.JsonProperty(DefaultValueHandling = Newtonsoft.Json.DefaultValueHandling.Populate)]
        [System.ComponentModel.DefaultValue(0.85)]
        public double MiniPlayerVolume { get; set; } = 0.85;
        /// <summary>
        /// Random local UUID generated once per Mod Manager installation (stored only in local settings,
        /// never hardware-fingerprinted). Used to detect ported RoA/Crusade assets copied from another machine
        /// so recipients are prompted to re-fetch them from original creators.
        /// </summary>
        public string? LocalInstanceId { get; set; }
        /// <summary>Build paths whose legacy untokened ported items have already been migrated once.</summary>
        public List<string> MigratedPortTokenBuilds { get; set; } = new();
    }

    public class SettingsService
    {
        private static readonly object Gate = new();
        private static SettingsModel? _shared;
        private static string? _sharedPath;
        private static bool _migrated;
        private static System.Threading.Timer? _debounceTimer;
        private static string? _pendingPath;
        private static bool _hasPendingSave;

        private readonly string _path;

        public SettingsService()
            : this(AppPaths.SettingsFile)
        {
        }

        internal SettingsService(string settingsPath)
        {
            _path = settingsPath;
            lock (Gate)
            {
                if (_shared == null || !string.Equals(_sharedPath, _path, StringComparison.OrdinalIgnoreCase))
                {
                    LoadLocked(_path);
                    MigrateLegacySettingsLocked(_path);
                }
            }
        }

        private static SettingsModel ModelLocked(string path)
        {
            if (_shared == null || !string.Equals(_sharedPath, path, StringComparison.OrdinalIgnoreCase))
                LoadLocked(path);
            return _shared!;
        }

        private static void MigrateLegacySettingsLocked(string path)
        {
            if (_migrated) return;
            _migrated = true;
            try
            {
                var legacy = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "user-settings.json");
                if (!File.Exists(legacy) || File.Exists(path)) return;
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);
                File.Copy(legacy, path, overwrite: false);
                LoadLocked(path);
            }
            catch { }
        }

        private static void LoadLocked(string path)
        {
            try
            {
                if (!File.Exists(path))
                {
                    _shared = new SettingsModel();
                    _shared.LaunchConfigure.EnsureDefaults();
                    _sharedPath = path;
                    return;
                }
                var txt = File.ReadAllText(path);
                var model = JsonConvert.DeserializeObject<SettingsModel>(txt) ?? new SettingsModel();
                model.ReadNewsArticleIds ??= new List<string>();
                model.CharacterUpdatePrefs ??= new Dictionary<string, CharacterUpdatePrefs>(StringComparer.OrdinalIgnoreCase);
                model.LaunchConfigure ??= new LaunchConfigurePrefs();
                model.LaunchConfigure.EnsureDefaults();
                _shared = model;
                _sharedPath = path;
            }
            catch
            {
                _shared = new SettingsModel();
                _shared.LaunchConfigure.EnsureDefaults();
                _sharedPath = path;
            }
        }

        internal static T ReadCached<T>(Func<SettingsModel, T> selector)
        {
            var path = AppPaths.SettingsFile;
            lock (Gate)
                return selector(ModelLocked(path));
        }

        public string? GetTheme() { lock (Gate) return ModelLocked(_path).Theme; }

        public void SetTheme(string? theme)
        {
            lock (Gate) ModelLocked(_path).Theme = theme;
            Save(notify: true, key: nameof(SettingsModel.Theme));
        }

        public string? GetLanguage() { lock (Gate) return ModelLocked(_path).Language; }

        public void SetLanguage(string? language)
        {
            lock (Gate) ModelLocked(_path).Language = language;
            Save(notify: true, key: nameof(SettingsModel.Language));
        }

        public bool IsProtocolRegistered() { lock (Gate) return ModelLocked(_path).ProtocolRegistered; }

        public void SetProtocolRegistered(bool registered)
        {
            lock (Gate) ModelLocked(_path).ProtocolRegistered = registered;
            Save(notify: true, key: nameof(SettingsModel.ProtocolRegistered));
        }

        public IReadOnlyList<string> GetReadNewsArticleIds()
        {
            lock (Gate) return ModelLocked(_path).ReadNewsArticleIds.ToList();
        }

        public bool IsNewsArticleRead(string id)
        {
            lock (Gate) return ModelLocked(_path).ReadNewsArticleIds.Any(x => x.Equals(id, StringComparison.OrdinalIgnoreCase));
        }

        public void MarkNewsArticleRead(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return;
            lock (Gate)
            {
                var m = ModelLocked(_path);
                if (m.ReadNewsArticleIds.Any(x => x.Equals(id, StringComparison.OrdinalIgnoreCase)))
                    return;
                m.ReadNewsArticleIds.Add(id);
            }
            Save(notify: true, key: nameof(SettingsModel.ReadNewsArticleIds));
        }

        public void MarkAllNewsRead(IEnumerable<string> articleIds)
        {
            lock (Gate)
            {
                var m = ModelLocked(_path);
                var read = new HashSet<string>(m.ReadNewsArticleIds, StringComparer.OrdinalIgnoreCase);
                foreach (var id in articleIds)
                {
                    if (!string.IsNullOrWhiteSpace(id))
                        read.Add(id);
                }
                m.ReadNewsArticleIds = read.ToList();
            }
            Save(notify: true, key: nameof(SettingsModel.ReadNewsArticleIds));
        }

        public string? GetLastNewsPromptVersion() { lock (Gate) return ModelLocked(_path).LastNewsPromptVersion; }

        public void SetLastNewsPromptVersion(string? version)
        {
            lock (Gate) ModelLocked(_path).LastNewsPromptVersion = version;
            Save(notify: true, key: nameof(SettingsModel.LastNewsPromptVersion));
        }

        public DateTime? GetLastNewsSyncUtc() { lock (Gate) return ModelLocked(_path).LastNewsSyncUtc; }

        public string? GetLastNewsSyncError() { lock (Gate) return ModelLocked(_path).LastNewsSyncError; }

        public void SetLastNewsSync(DateTime? utc, string? error)
        {
            lock (Gate)
            {
                var m = ModelLocked(_path);
                if (utc.HasValue)
                    m.LastNewsSyncUtc = utc;
                m.LastNewsSyncError = error;
            }
            Save(notify: true, key: nameof(SettingsModel.LastNewsSyncUtc));
        }

        public string? GetJpexsPath() { lock (Gate) return ModelLocked(_path).JpexsPath; }

        public void SetJpexsPath(string? path)
        {
            lock (Gate) ModelLocked(_path).JpexsPath = path;
            Save(notify: true, key: nameof(SettingsModel.JpexsPath));
        }

        public string? GetCloneOutputDirectory() { lock (Gate) return ModelLocked(_path).CloneOutputDirectory; }

        public void SetCloneOutputDirectory(string? path)
        {
            lock (Gate) ModelLocked(_path).CloneOutputDirectory = path;
            Save(notify: true, key: nameof(SettingsModel.CloneOutputDirectory));
        }

        public string? GetPressorLastDirectory() { lock (Gate) return ModelLocked(_path).PressorLastDirectory; }

        public void SetPressorLastDirectory(string? path)
        {
            lock (Gate) ModelLocked(_path).PressorLastDirectory = path;
            Save(notify: true, key: nameof(SettingsModel.PressorLastDirectory));
        }

        public bool GetLegacyModManager() { lock (Gate) return ModelLocked(_path).LegacyModManager; }

        public void SetLegacyModManager(bool enabled)
        {
            lock (Gate) ModelLocked(_path).LegacyModManager = enabled;
            Save(notify: true, key: nameof(SettingsModel.LegacyModManager));
        }

        /// <summary>Saved install folder as a full path. A relative entry is resolved against the exe folder.</summary>
        public string? GetLauncherInstallFolder()
        {
            string? raw;
            lock (Gate) raw = ModelLocked(_path).LauncherInstallFolder;
            return AppPaths.ResolveStored(raw);
        }

        public void SetLauncherInstallFolder(string? path)
        {
            lock (Gate) ModelLocked(_path).LauncherInstallFolder = AppPaths.StorePath(path);
            Save(notify: true, key: nameof(SettingsModel.LauncherInstallFolder));
        }

        public bool GetUpdateAutomatically() { lock (Gate) return ModelLocked(_path).UpdateAutomatically; }

        public void SetUpdateAutomatically(bool enabled)
        {
            lock (Gate) ModelLocked(_path).UpdateAutomatically = enabled;
            Save(notify: true, key: nameof(SettingsModel.UpdateAutomatically));
        }

        public bool GetAutoUpdateInstalledMods() { lock (Gate) return ModelLocked(_path).AutoUpdateInstalledMods; }

        public void SetAutoUpdateInstalledMods(bool enabled)
        {
            lock (Gate) ModelLocked(_path).AutoUpdateInstalledMods = enabled;
            Save(notify: true, key: nameof(SettingsModel.AutoUpdateInstalledMods));
        }

        public bool GetExperimentalBranch() { lock (Gate) return ModelLocked(_path).ExperimentalBranch; }

        public void SetExperimentalBranch(bool enabled)
        {
            lock (Gate) ModelLocked(_path).ExperimentalBranch = enabled;
            Save(notify: true, key: nameof(SettingsModel.ExperimentalBranch));
        }

        public CharacterUpdatePrefs GetCharacterUpdatePrefs(string characterId)
        {
            var id = (characterId ?? "").Trim();
            if (string.IsNullOrEmpty(id))
                return new CharacterUpdatePrefs();
            lock (Gate)
            {
                var m = ModelLocked(_path);
                m.CharacterUpdatePrefs ??= new Dictionary<string, CharacterUpdatePrefs>(StringComparer.OrdinalIgnoreCase);
                if (m.CharacterUpdatePrefs.TryGetValue(id, out var prefs) && prefs != null)
                {
                    return new CharacterUpdatePrefs
                    {
                        UpdateAssets = prefs.UpdateAssets,
                        UpdateSwf = prefs.UpdateSwf
                    };
                }
                return new CharacterUpdatePrefs();
            }
        }

        public void SetCharacterUpdatePrefs(string characterId, bool updateAssets, bool updateSwf)
        {
            var id = (characterId ?? "").Trim();
            if (string.IsNullOrEmpty(id)) return;
            lock (Gate)
            {
                var m = ModelLocked(_path);
                m.CharacterUpdatePrefs ??= new Dictionary<string, CharacterUpdatePrefs>(StringComparer.OrdinalIgnoreCase);
                m.CharacterUpdatePrefs[id] = new CharacterUpdatePrefs
                {
                    UpdateAssets = updateAssets,
                    UpdateSwf = updateSwf
                };
            }
            Save(notify: true, key: nameof(SettingsModel.CharacterUpdatePrefs));
        }

        public LaunchConfigurePrefs GetLaunchConfigure()
        {
            lock (Gate)
            {
                var m = ModelLocked(_path);
                m.LaunchConfigure ??= new LaunchConfigurePrefs();
                m.LaunchConfigure.EnsureDefaults();
                return m.LaunchConfigure.Clone();
            }
        }

        public void SetLaunchConfigure(LaunchConfigurePrefs prefs)
        {
            prefs ??= new LaunchConfigurePrefs();
            prefs.EnsureDefaults();
            lock (Gate)
            {
                ModelLocked(_path).LaunchConfigure = prefs.Clone();
            }
            Save(notify: true, key: nameof(SettingsModel.LaunchConfigure));
        }

        public bool GetOpenLogWithGame() { lock (Gate) return ModelLocked(_path).OpenLogWithGame; }

        public void SetOpenLogWithGame(bool enabled)
        {
            lock (Gate) ModelLocked(_path).OpenLogWithGame = enabled;
            Save(notify: true, key: nameof(SettingsModel.OpenLogWithGame));
        }

        public bool? GetAirDebugEnabled() { lock (Gate) return ModelLocked(_path).AirDebugEnabled; }

        public void SetAirDebugEnabled(bool enabled)
        {
            lock (Gate) ModelLocked(_path).AirDebugEnabled = enabled;
            Save(notify: true, key: nameof(SettingsModel.AirDebugEnabled));
        }

        public bool GetBlurFilePaths() { lock (Gate) return ModelLocked(_path).BlurFilePaths; }

        public void SetBlurFilePaths(bool enabled)
        {
            lock (Gate) ModelLocked(_path).BlurFilePaths = enabled;
            Save(notify: true, key: nameof(SettingsModel.BlurFilePaths));
        }

        public bool GetCompressData() { lock (Gate) return ModelLocked(_path).CompressData; }

        public void SetCompressData(bool enabled)
        {
            lock (Gate) ModelLocked(_path).CompressData = enabled;
            Save(notify: true, key: nameof(SettingsModel.CompressData));
        }

        /// <summary>Saved Next2Flash folder as a full path. A relative entry is resolved against the exe folder.</summary>
        public string? GetNext2FlashFolder()
        {
            string? raw;
            lock (Gate) raw = ModelLocked(_path).Next2FlashFolder;
            return AppPaths.ResolveStored(raw);
        }

        public void SetNext2FlashFolder(string? path)
        {
            lock (Gate) ModelLocked(_path).Next2FlashFolder = AppPaths.StorePath(path);
            Save(notify: true, key: nameof(SettingsModel.Next2FlashFolder));
        }

        public string? GetDevWorkspaceFolder()
        {
            lock (Gate) return ModelLocked(_path).DevWorkspaceFolder;
        }

        public void SetDevWorkspaceFolder(string? path)
        {
            lock (Gate) ModelLocked(_path).DevWorkspaceFolder = string.IsNullOrWhiteSpace(path) ? null : path.Trim();
            Save(notify: true, key: nameof(SettingsModel.DevWorkspaceFolder));
        }

        public string? GetDevModManagerFolder() { lock (Gate) return ModelLocked(_path).DevModManagerFolder; }
        public void SetDevModManagerFolder(string? path)
        {
            lock (Gate) ModelLocked(_path).DevModManagerFolder = string.IsNullOrWhiteSpace(path) ? null : path.Trim();
            Save(notify: true, key: nameof(SettingsModel.DevModManagerFolder));
        }

        public string? GetDevShellBaseFolder() { lock (Gate) return ModelLocked(_path).DevShellBaseFolder; }
        public void SetDevShellBaseFolder(string? path)
        {
            lock (Gate) ModelLocked(_path).DevShellBaseFolder = string.IsNullOrWhiteSpace(path) ? null : path.Trim();
            Save(notify: true, key: nameof(SettingsModel.DevShellBaseFolder));
        }

        public string? GetDevNext2FlashFolder() { lock (Gate) return ModelLocked(_path).DevNext2FlashFolder; }
        public void SetDevNext2FlashFolder(string? path)
        {
            lock (Gate) ModelLocked(_path).DevNext2FlashFolder = string.IsNullOrWhiteSpace(path) ? null : path.Trim();
            Save(notify: true, key: nameof(SettingsModel.DevNext2FlashFolder));
        }

        public string? GetVanillaSsf2Folder() { lock (Gate) return ModelLocked(_path).VanillaSsf2Folder; }

        public void SetVanillaSsf2Folder(string? path)
        {
            lock (Gate) ModelLocked(_path).VanillaSsf2Folder = string.IsNullOrWhiteSpace(path) ? null : path.Trim();
            Save(notify: true, key: nameof(SettingsModel.VanillaSsf2Folder));
        }

        public string? GetVanillaMismatchFolder() { lock (Gate) return ModelLocked(_path).VanillaMismatchFolder; }

        public void SetVanillaMismatchFolder(string? path)
        {
            lock (Gate) ModelLocked(_path).VanillaMismatchFolder = string.IsNullOrWhiteSpace(path) ? null : path.Trim();
            Save(notify: true, key: nameof(SettingsModel.VanillaMismatchFolder));
        }

        public string? GetPlayCautionKey() { lock (Gate) return ModelLocked(_path).PlayCautionKey; }

        public void SetPlayCautionKey(string? key)
        {
            lock (Gate) ModelLocked(_path).PlayCautionKey = string.IsNullOrWhiteSpace(key) ? null : key;
            Save(notify: true, key: nameof(SettingsModel.PlayCautionKey));
        }

        public string? GetDebugIde() { lock (Gate) return ModelLocked(_path).DebugIde; }

        public void SetDebugIde(string? ide)
        {
            lock (Gate) ModelLocked(_path).DebugIde = string.IsNullOrWhiteSpace(ide) ? null : ide.Trim();
            Save(notify: true, key: nameof(SettingsModel.DebugIde));
        }

        public bool GetIdeOfferShown() { lock (Gate) return ModelLocked(_path).IdeOfferShown; }

        public void SetIdeOfferShown(bool shown)
        {
            lock (Gate) ModelLocked(_path).IdeOfferShown = shown;
            Save(notify: true, key: nameof(SettingsModel.IdeOfferShown));
        }

        public bool GetManagerBackgroundMatchesMenu() { lock (Gate) return ModelLocked(_path).ManagerBackgroundMatchesMenu; }

        public void SetManagerBackgroundMatchesMenu(bool match)
        {
            lock (Gate) ModelLocked(_path).ManagerBackgroundMatchesMenu = match;
            Save(notify: true, key: "ManagerBackground");
        }

        public string GetManagerBackgroundStageId() { lock (Gate) return ModelLocked(_path).ManagerBackgroundStageId ?? ""; }

        public void SetManagerBackgroundStageId(string? stageId)
        {
            lock (Gate) ModelLocked(_path).ManagerBackgroundStageId = string.IsNullOrWhiteSpace(stageId) ? "" : stageId.Trim();
            Save(notify: true, key: "ManagerBackground");
        }

        public string GetManagerBackgroundCustomPath() { lock (Gate) return ModelLocked(_path).ManagerBackgroundCustomPath ?? ""; }

        public void SetManagerBackgroundCustomPath(string? path)
        {
            lock (Gate) ModelLocked(_path).ManagerBackgroundCustomPath = string.IsNullOrWhiteSpace(path) ? "" : path.Trim();
            Save(notify: true, key: "ManagerBackground");
        }

        public bool GetClockUseAmPm() { lock (Gate) return ModelLocked(_path).ClockUseAmPm; }

        public void SetClockUseAmPm(bool useAmPm)
        {
            lock (Gate) ModelLocked(_path).ClockUseAmPm = useAmPm;
            Save(notify: true, key: nameof(SettingsModel.ClockUseAmPm));
        }

        public bool GetWarnOnLooseMods() { lock (Gate) return ModelLocked(_path).WarnOnLooseMods; }

        public void SetWarnOnLooseMods(bool warn)
        {
            lock (Gate) ModelLocked(_path).WarnOnLooseMods = warn;
            Save(notify: true, key: nameof(SettingsModel.WarnOnLooseMods));
        }

        public bool GetChooseWhatModsToKeep() { lock (Gate) return ModelLocked(_path).ChooseWhatModsToKeep; }

        public void SetChooseWhatModsToKeep(bool choose)
        {
            lock (Gate) ModelLocked(_path).ChooseWhatModsToKeep = choose;
            Save(notify: true, key: nameof(SettingsModel.ChooseWhatModsToKeep));
        }

        public string GetEventCreator() { lock (Gate) return ModelLocked(_path).EventCreator?.Trim() ?? ""; }

        public void SetEventCreator(string? name)
        {
            lock (Gate) ModelLocked(_path).EventCreator = string.IsNullOrWhiteSpace(name) ? "" : name.Trim();
            Save(notify: true, key: nameof(SettingsModel.EventCreator));
        }

        public bool GetPauseMusicOnLaunch() { lock (Gate) return ModelLocked(_path).PauseMusicOnLaunch; }

        public void SetPauseMusicOnLaunch(bool pause)
        {
            lock (Gate) ModelLocked(_path).PauseMusicOnLaunch = pause;
            Save(notify: true, key: nameof(SettingsModel.PauseMusicOnLaunch));
        }

        public bool GetSyncMusicWithGame() { lock (Gate) return ModelLocked(_path).SyncMusicWithGame; }

        public void SetSyncMusicWithGame(bool sync)
        {
            lock (Gate) ModelLocked(_path).SyncMusicWithGame = sync;
            Save(notify: true, key: nameof(SettingsModel.SyncMusicWithGame));
        }

        public double GetMiniPlayerVolume()
        {
            lock (Gate)
            {
                var v = ModelLocked(_path).MiniPlayerVolume;
                return double.IsNaN(v) ? 0.85 : Math.Clamp(v, 0, 1);
            }
        }

        public void SetMiniPlayerVolume(double volume)
        {
            var clamped = Math.Clamp(volume, 0, 1);
            lock (Gate)
            {
                ModelLocked(_path).MiniPlayerVolume = clamped;
                _pendingPath = _path;
                _hasPendingSave = true;
                _debounceTimer ??= new System.Threading.Timer(_ => FlushPendingSaves(), null, Timeout.Infinite, Timeout.Infinite);
                _debounceTimer.Change(300, Timeout.Infinite);
            }
        }

        public static void FlushPendingSaves()
        {
            string? pathToSave = null;
            string? json = null;
            lock (Gate)
            {
                if (!_hasPendingSave || _shared == null)
                    return;
                _hasPendingSave = false;
                pathToSave = _pendingPath ?? _sharedPath;
                if (!string.IsNullOrWhiteSpace(pathToSave))
                    json = JsonConvert.SerializeObject(_shared, Formatting.Indented);
            }
            if (!string.IsNullOrWhiteSpace(pathToSave) && json != null)
                WriteAtomic(pathToSave, json);
        }

        public void Reload()
        {
            lock (Gate)
            {
                _hasPendingSave = false;
                LoadLocked(_path);
            }
        }

        public string GetOrCreateLocalInstanceId()
        {
            string id;
            var changed = false;
            lock (Gate)
            {
                var model = ModelLocked(_path);
                if (string.IsNullOrWhiteSpace(model.LocalInstanceId))
                {
                    model.LocalInstanceId = Guid.NewGuid().ToString("N");
                    changed = true;
                }
                id = model.LocalInstanceId;
            }
            if (changed)
                Save(notify: false);
            return id;
        }

        public bool HasMigratedPortTokens(string shellRoot)
        {
            if (string.IsNullOrWhiteSpace(shellRoot))
                return false;
            var norm = Path.GetFullPath(shellRoot).TrimEnd('\\', '/');
            lock (Gate)
            {
                var list = ModelLocked(_path).MigratedPortTokenBuilds;
                return list != null && list.Any(p => string.Equals(p, norm, StringComparison.OrdinalIgnoreCase));
            }
        }

        public void MarkPortTokensMigrated(string shellRoot)
        {
            if (string.IsNullOrWhiteSpace(shellRoot))
                return;
            var norm = Path.GetFullPath(shellRoot).TrimEnd('\\', '/');
            var changed = false;
            lock (Gate)
            {
                var model = ModelLocked(_path);
                model.MigratedPortTokenBuilds ??= new List<string>();
                if (!model.MigratedPortTokenBuilds.Any(p => string.Equals(p, norm, StringComparison.OrdinalIgnoreCase)))
                {
                    model.MigratedPortTokenBuilds.Add(norm);
                    changed = true;
                }
            }
            if (changed)
                Save(notify: false);
        }

        public static event Action? Changed;
        public static event Action<string?>? SettingChanged;

        public static void NotifyChanged()
        {
            try { Changed?.Invoke(); }
            catch { /* listeners own their errors */ }
            try { SettingChanged?.Invoke(null); }
            catch { /* listeners own their errors */ }
        }

        private void Save() => Save(notify: true, key: null);

        private void Save(bool notify, string? key = null)
        {
            try
            {
                string txt;
                lock (Gate)
                {
                    _hasPendingSave = false;
                    txt = JsonConvert.SerializeObject(ModelLocked(_path), Formatting.Indented);
                }
                WriteAtomic(_path, txt);
                if (notify)
                {
                    Changed?.Invoke();
                    SettingChanged?.Invoke(key);
                }
            }
            catch { }
        }

        private static void WriteAtomic(string path, string content)
        {
            try
            {
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);
                var tmp = path + ".tmp." + Environment.CurrentManagedThreadId;
                File.WriteAllText(tmp, content);
                File.Move(tmp, path, overwrite: true);
            }
            catch { }
        }
    }
}
