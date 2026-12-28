using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MessageBox = System.Windows.MessageBox;
using Brushes = System.Windows.Media.Brushes;
using Point = System.Windows.Point;
using FlowDirection = System.Windows.FlowDirection;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services;

namespace SSF2ModManager.Views
{
    public partial class MakeModsWindow : Window
    {
        private readonly string _shell;
        private readonly ShellCharacterCloneService _characters = new();
        private readonly ShellStageCloneService _stages = new();
        private readonly MappingsEditService _mappings = new();
        private JObject? _doc;
        private List<ShellRosterCharacter>? _cachedChars;
        private List<ShellRosterCharacter>? _cachedStages;
        private Task? _rosterTask;
        private bool _charLinkageEdited;
        private bool _stageLinkageEdited;
        private string _lastCreatedCharFolder = "";
        private string _lastCreatedCharId = "";
        private string _lastCreatedCharDisplay = "";
        private string? _lastCreatedCharPeptideProject;
        private string _lastCreatedStageFolder = "";
        private string _lastCreatedStageId = "";
        private string _lastCreatedStageDisplay = "";
        private string? _lastCreatedStagePeptideProject;
        private readonly List<ImportCharPendingRow> _importCharPending = new();
        private readonly List<ImportStagePendingRow> _importStagePending = new();
        private string _decompileCustomFilePath = "";
        private bool _introsUpdating;
        private readonly List<System.Windows.Controls.CheckBox> _introPoolBoxes = new();
        private string _panel = "home";
        private string _currentWikiSlug = "make-mods.html";

        private const string WikiBaseUrl = "https://ssf2-mods-official.github.io/SSF2ModManager/";

        private static readonly Dictionary<string, (string Slug, string Title)> PanelWikiMap =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["home"] = ("make-mods.html", "Make Mods overview"),
                ["makeCharacter"] = ("add-character.html", "Create a character"),
                ["makeCharacterDone"] = ("add-character.html", "Create a character"),
                ["editCssIcon"] = ("edit-css-icon.html", "Edit CSS icon"),
                ["makeStage"] = ("add-stage.html", "Create a stage"),
                ["makeStageDone"] = ("add-stage.html", "Create a stage"),
                ["makeBuddy"] = ("create-a-buddy.html", "Create a buddy"),
                ["newEvent"] = ("add-event.html", "Make a new event"),
                ["compile"] = ("compile-event.html", "Compile an event"),
                ["intros"] = ("game-intros.html", "Manage game intros"),
                ["importCharacter"] = ("import-character.html", "Import a character"),
                ["importStage"] = ("import-stage.html", "Import a stage"),
                ["importPack"] = ("import-mod-pack.html", "Import a mod pack"),
                ["packageEdit"] = ("package-mods.html", "Edit mod info"),
                ["packageZip"] = ("package-mods.html", "Package a mod to share"),
                ["decompile"] = ("convert-to-fla.html", "Convert a SSF2 file to FLA"),
                ["compileFolder"] = ("compile-mod-folder.html", "Compile a mod folder"),
                ["pressor"] = ("pressor.html", "Use Pressor"),
            };
        private bool _eventFilling;
        private readonly List<EventSlot> _eventSlots = new();
        private readonly List<System.Windows.Controls.CheckBox> _eventNeedBoxes = new();
        private readonly HashSet<string> _loadedBans = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _itemTouched = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<(int Id, string Label)> _packageDeps = new();
        private int _depSearchGen;
        private string _eventPackDir = "";
        private string _eventPackId = "";
        private string _eventPreviewPath = "";
        private bool _eventPreviewCustom;
        private int _eventFighterShown = 1;
        private List<string> _eventExtras = new();
        private List<string> _eventCast = new();
        private string _eventStage = "";
        private string _eventMusic = "";
        private string _eventCloneSource = "";
        private EventRecipe? _eventCloneRecipe;

        private static readonly (string Id, string Label)[] WinRules =
        {
            ("KO_BASED", "KO clear"),
            ("TIMED", "Timed"),
            ("TIMED_KO_EVENT", "Timed KO"),
            ("SURVIVAL", "Survival")
        };

        private sealed class EventSlot
        {
            public System.Windows.Controls.ComboBox Character = null!;
            public System.Windows.Controls.ComboBox Stage = null!;
            public System.Windows.Controls.ComboBox Size = null!;
            public System.Windows.Controls.ComboBox Cpu = null!;
            public System.Windows.Controls.CheckBox Human = null!;
            public System.Windows.Controls.CheckBox Metal = null!;
            public System.Windows.Controls.CheckBox PlayerCostume = null!;
            public System.Windows.Controls.CheckBox Special = null!;
            public System.Windows.Controls.CheckBox Moves = null!;
            public System.Windows.Controls.TextBox Level = null!;
            public System.Windows.Controls.TextBox Lives = null!;
            public System.Windows.Controls.TextBox Costume = null!;
            public System.Windows.Controls.TextBox Team = null!;
            public System.Windows.Controls.TextBox Scale = null!;
            public System.Windows.Controls.TextBox Damage = null!;
            public System.Windows.Controls.TextBox Attack = null!;
            public StackPanel Dock = new();
            public StackPanel Row = new();
        }

        private static readonly (string Id, string Label)[] RankRules =
        {
            ("framesAtMost", "Clear time (frames or fewer)"),
            ("framesAtLeast", "Survive (frames or more)"),
            ("damageAtMost", "Least damage"),
            ("damageAtLeast", "Most damage"),
            ("countAtLeast", "Most KOs"),
            ("perMatch", "Frames per wave")
        };

        private static readonly (EventGoal Goal, string Label)[] GoalChoices =
        {
            (EventGoal.Stocks, "Stock clear"),
            (EventGoal.Tag, "Tag"),
            (EventGoal.Combo, "Combo"),
            (EventGoal.Bat, "Home-run bat"),
            (EventGoal.Bombs, "Bob-ombs"),
            (EventGoal.Bumpers, "Bumpers"),
            (EventGoal.Sheik, "Sheik"),
            (EventGoal.Saturns, "Mr. Saturns"),
            (EventGoal.Dirt, "Cleaning duty"),
            (EventGoal.Pokeball, "Poké Balls"),
            (EventGoal.Protoman, "Protoman"),
            (EventGoal.MotherBrain, "Mother Brain"),
            (EventGoal.MasterHand, "Master Hand"),
            (EventGoal.RandomItems, "Random items"),
            (EventGoal.LoopBackground, "Looping background")
        };
        public event Action? SectionChanged;

        private bool _compressReady;

        public MakeModsWindow(string shellRoot)
        {
            _shell = shellRoot;
            InitializeComponent();
            WineEnvironment.ApplyWineIconFallbacks(this);
            RefreshCompressState();
            RefreshHomeButtonStates();
        }

        private void RefreshCompressState()
        {
            if (ChkCompressData == null) return;
            _compressReady = false;
            var compressed = !string.IsNullOrWhiteSpace(_shell) && DataFolderCompression.IsCompressed(_shell);
            ChkCompressData.IsChecked = compressed;
            if (TxtCompress != null)
                TxtCompress.Text = compressed ? "Data files are .ssf (compressed)." : "Data files are .swf (uncompressed for editing).";
            _compressReady = true;
        }

        private async void ChkCompressData_Changed(object sender, RoutedEventArgs e)
        {
            if (!_compressReady) return;
            var compress = ChkCompressData.IsChecked == true;
            if (string.IsNullOrWhiteSpace(_shell))
            {
                if (TxtCompress != null) TxtCompress.Text = "SSF2 Shell was not found.";
                return;
            }
            ChkCompressData.IsEnabled = false;
            var launcher = System.Windows.Application.Current?.Windows.OfType<LauncherWindow>().FirstOrDefault();
            var busy = compress ? "Compressing data folder…" : "Uncompressing data folder…";
            if (TxtCompress != null) TxtCompress.Text = busy;
            launcher?.LockForWork(true, busy);
            try
            {
                var count = await Task.Run(() => DataFolderCompression.Apply(_shell, compress));
                new SettingsService().SetCompressData(compress);
                if (TxtCompress != null)
                {
                    TxtCompress.Text = compress
                        ? count + " file(s) are now .ssf (compressed)."
                        : count + " file(s) are now .swf (uncompressed for editing).";
                }
            }
            catch (Exception ex)
            {
                if (TxtCompress != null) TxtCompress.Text = ex.Message;
            }
            finally
            {
                launcher?.LockForWork(false, "");
                ChkCompressData.IsEnabled = true;
            }
        }

        public void RefreshHomeButtonStates()
        {
            if (BtnCompileEvent == null) return;
            var hasEvents = false;
            try
            {
                hasEvents = EventAuthorService.ListPacks(_shell).Count > 0;
            }
            catch
            {
                hasEvents = false;
            }
            BtnCompileEvent.IsEnabled = hasEvents;
            if (TxtCompileEventSubtext != null)
            {
                TxtCompileEventSubtext.Text = hasEvents
                    ? "Rebuild an existing event pack after editing its script."
                    : "No custom event packs found yet — create an event first.";
            }
        }

        private static void OpenWikiSlug(string? slug)
        {
            var clean = (slug ?? "make-mods.html").TrimStart('/');
            var url = WikiBaseUrl + clean;
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not open Wiki:\n" + ex.Message, "Wiki", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnPanelWiki_Click(object sender, RoutedEventArgs e) =>
            OpenWikiSlug(_currentWikiSlug);

        private void BtnRowWiki_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.Tag is string slug && !string.IsNullOrWhiteSpace(slug))
                OpenWikiSlug(slug);
            else
                OpenWikiSlug("make-mods.html");
        }

        private void UpdateWikiFooter(string panel)
        {
            if (!PanelWikiMap.TryGetValue(panel, out var info))
                info = ("make-mods.html", "Make Mods overview");
            _currentWikiSlug = info.Slug;
            if (TxtPanelWikiTitle != null)
                TxtPanelWikiTitle.Text = "Wiki guide: " + info.Title;
            if (TxtPanelWikiSub != null)
                TxtPanelWikiSub.Text = WikiBaseUrl + info.Slug;
            if (PanelWikiFooter != null)
                PanelWikiFooter.Visibility = panel == "home" ? Visibility.Collapsed : Visibility.Visible;
        }

        private void Show(string panel, string title)
        {
            _panel = panel;
            TxtTitle.Text = title;
            BtnBack.Visibility = Visibility.Collapsed;
            HideTrail = false;
            foreach (var name in new[]
                     {
                         "PanelHome", "PanelNewEvent", "PanelCompile",
                         "PanelMakeStage", "PanelMakeStageDone", "PanelMakeBuddy", "PanelImportStage",
                         "PanelMakeCharacter", "PanelMakeCharacterDone", "PanelImportCharacter",
                         "PanelImportPack", "PanelEditCssIcon", "PanelIntros",
                         "PanelPackageEdit", "PanelPackageZip",
                         "PanelDecompile", "PanelCompileFolder", "PanelPressor", "PanelPeptide"
                     })
            {
                if (FindName(name) is FrameworkElement el)
                    el.Visibility = Visibility.Collapsed;
            }
            if (FindName("Panel" + char.ToUpperInvariant(panel[0]) + panel[1..]) is FrameworkElement current)
                current.Visibility = Visibility.Visible;
            else if (panel == "home" && FindName("PanelHome") is FrameworkElement home)
                home.Visibility = Visibility.Visible;
            if (FindName("FormScroll") is FrameworkElement form)
                form.Visibility = panel == "home" ? Visibility.Collapsed : Visibility.Visible;
            UpdateWikiFooter(panel);
            if (panel == "home")
                RefreshHomeButtonStates();
            if (panel == "editCssIcon")
                EnsureCssIconCharacters();
            if (panel == "packageEdit")
                EnsurePackageForm();
            if (panel == "packageZip")
                EnsurePackageZip();
            if (panel == "intros")
                ReloadIntros();
            if (panel == "decompile")
                EnsureDecompileSwfs();
            if (panel == "compileFolder")
                EnsureCompileFolders();
            if (panel == "peptide")
                _ = RefreshPeptidePanelAsync();
            SectionChanged?.Invoke();
        }

        public void OpenPanel(string panel)
        {
            switch (panel)
            {
                case "makeCharacter":
                    _ = OpenCreateCharacterAsync();
                    return;
                case "makeStage":
                    _ = OpenCreateStageAsync();
                    return;
                case "newEvent":
                    _ = OpenNewEventAsync();
                    return;
                case "compile":
                    OpenCompileEvent();
                    return;
                case "stageBg":
                    OpenStageBackgroundFolder();
                    return;
                case "costumeRecolor":
                    BtnOpenPaletteMaker_Click(this, new RoutedEventArgs());
                    return;
                case "music":
                case "jukebox":
                    BtnOpenJukebox_Click(this, new RoutedEventArgs());
                    return;
                case "menuBg":
                    BtnOpenMenuBg_Click(this, new RoutedEventArgs());
                    return;
                case "intros":
                    BtnIntros_Click(this, new RoutedEventArgs());
                    return;
            }
            var title = panel switch
            {
                "home" => "Make Mods",
                "newEvent" => "Make a new event",
                "compile" => "Compile an event",
                "makeStage" => "Create a stage",
                "makeStageDone" => "Stage created",
                "makeBuddy" => "Create a buddy",
                "importStage" => "Import a stage",
                "makeCharacter" => "Create a character",
                "makeCharacterDone" => "Character created",
                "importCharacter" => "Import a character",
                "importPack" => "Import a mod pack",
                "editCssIcon" => "Edit CSS icon",
                "intros" => "Manage game intros",
                "packageEdit" => "Edit mod info",
                "packageZip" => "Package a mod to share",
                "decompile" => "Convert a SSF2 file to FLA",
                "compileFolder" => "Compile a mod folder",
                "pressor" => "Use Pressor",
                "peptide" => "Peptide (Experimental)",
                _ => "Make Mods"
            };
            Show(panel, title);
        }

        public bool HideTrail { get; private set; }

        public System.Collections.Generic.IReadOnlyList<(string Id, string Label)> GetTrail()
        {
            var trail = new System.Collections.Generic.List<(string Id, string Label)>
            {
                ("home", "Make Mods")
            };
            var label = _panel switch
            {
                "newEvent" => "Make a new event",
                "compile" => "Compile an event",
                "makeStage" => "Create a stage",
                "makeStageDone" => "Stage created",
                "makeBuddy" => "Create a buddy",
                "importStage" => "Import a stage",
                "makeCharacter" => "Create a character",
                "makeCharacterDone" => "Character created",
                "importCharacter" => "Import a character",
                "importPack" => "Import a mod pack",
                "editCssIcon" => "Edit CSS icon",
                "intros" => "Manage game intros",
                "packageEdit" => "Edit mod info",
                "packageZip" => "Package a mod to share",
                "decompile" => "Convert a SSF2 file to FLA",
                "compileFolder" => "Compile a mod folder",
                "pressor" => "Use Pressor",
                "peptide" => "Peptide (Experimental)",
                _ => ""
            };
            if (!string.IsNullOrEmpty(label))
                trail.Add((_panel, label));
            return trail;
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            Show("home", "Make Mods");
        }

        private void BtnEvents_Click(object sender, RoutedEventArgs e) => Show("events", "Events");

        private void BtnPackage_Click(object sender, RoutedEventArgs e) => Show("packageHome", "Package mods");
        private void BtnN2f_Click(object sender, RoutedEventArgs e) => Show("n2f", "Modding Tools");

        private void BtnDecompileSection_Click(object sender, RoutedEventArgs e) => Show("decompile", "Convert to FLA");

        private void BtnCompileFolder_Click(object sender, RoutedEventArgs e) => Show("compileFolder", "Compile folder");

        private void BtnPressor_Click(object sender, RoutedEventArgs e) => Show("pressor", "Pressor");

        private bool PressorGarbageHeader() => ChkPressorGarbage.IsChecked == true;

        private string PressorStartDirectory()
        {
            var data = Path.Combine(_shell, "data");
            if (Directory.Exists(data))
                return data;
            return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }

        private async void BtnPressorUncompressFiles_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Select files to uncompress",
                Filter = "SSF files|*.ssf;*.ssfrec|All files|*.*",
                Multiselect = true,
                InitialDirectory = PressorStartDirectory()
            };
            if (dlg.ShowDialog() != true || dlg.FileNames.Length == 0)
                return;
            var header = PressorGarbageHeader();
            await RunPressorAsync("Uncompress files", (svc, progress) =>
                svc.UncompressFilesAsync(dlg.FileNames, progress, useGarbageHeader: header));
        }

        private async void BtnPressorUncompressFolder_Click(object sender, RoutedEventArgs e)
        {
            using var dlg = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "Select a folder to uncompress",
                ShowNewFolderButton = false,
                SelectedPath = PressorStartDirectory()
            };
            if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK)
                return;
            var header = PressorGarbageHeader();
            await RunPressorAsync("Uncompress folder", (svc, progress) =>
                svc.UncompressFolderAsync(dlg.SelectedPath, progress, useGarbageHeader: header));
        }

        private async void BtnPressorCompressFiles_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Select files to compress",
                Filter = "SWF files|*.swf|All files|*.*",
                Multiselect = true,
                InitialDirectory = PressorStartDirectory()
            };
            if (dlg.ShowDialog() != true || dlg.FileNames.Length == 0)
                return;
            var header = PressorGarbageHeader();
            await RunPressorAsync("Compress files", (svc, progress) =>
                svc.CompressFilesAsync(dlg.FileNames, header, progress));
        }

        private async void BtnPressorCompressFolder_Click(object sender, RoutedEventArgs e)
        {
            using var dlg = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "Select a folder to compress",
                ShowNewFolderButton = false,
                SelectedPath = PressorStartDirectory()
            };
            if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK)
                return;
            var header = PressorGarbageHeader();
            await RunPressorAsync("Compress folder", (svc, progress) =>
                svc.CompressFolderAsync(dlg.SelectedPath, header, progress));
        }

        private async void BtnPressorModdable_Click(object sender, RoutedEventArgs e)
        {
            using var dlg = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "Select a Super Smash Flash 2 Beta folder",
                ShowNewFolderButton = false,
                SelectedPath = PressorStartDirectory()
            };
            if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK)
                return;
            var header = PressorGarbageHeader();
            var launcher = System.Windows.Application.Current?.Windows.OfType<LauncherWindow>().FirstOrDefault();
            launcher?.LockForWork(true, "Create moddable build…");
            try
            {
                Log("Create moddable build…");
                var jpexs = new SettingsService().GetJpexsPath();
                var result = await new PressorService().CreateModdableBuildAsync(
                    dlg.SelectedPath, header, LogProgress(), jpexsPath: jpexs);
                var line = "Moddable build " + result.OutputRoot
                    + $" — {result.Files.SuccessCount} ok, {result.Files.FailCount} failed.";
                if (!string.IsNullOrWhiteSpace(result.RunnableMessage))
                    line += " " + result.RunnableMessage;
                Log(line);
                foreach (var file in result.Files.Files.Where(f => !f.Success))
                    Log(Path.GetFileName(file.SourcePath) + ": " + file.Error);
                MessageBox.Show(line, "Create moddable build", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                Log(ex.Message);
                MessageBox.Show(ex.Message, "Create moddable build", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                launcher?.LockForWork(false, "");
            }
        }

        private async Task RunPressorAsync(string title, Func<PressorService, IProgress<string>, Task<PressorBatchResult>> action)
        {
            var launcher = System.Windows.Application.Current?.Windows.OfType<LauncherWindow>().FirstOrDefault();
            launcher?.LockForWork(true, title + "…");
            try
            {
                Log(title + "…");
                var result = await action(new PressorService(), LogProgress());
                var line = $"Finished in {result.ElapsedSeconds:0.00}s — {result.SuccessCount} ok, {result.FailCount} failed.";
                Log(line);
                foreach (var file in result.Files.Where(f => !f.Success))
                    Log(Path.GetFileName(file.SourcePath) + ": " + file.Error);
                MessageBox.Show(line, title, MessageBoxButton.OK,
                    result.FailCount > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                Log(ex.Message);
                MessageBox.Show(ex.Message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                launcher?.LockForWork(false, "");
            }
        }

        private sealed class DataSwfItem
        {
            public string Label { get; init; } = "";
            public string Relative { get; init; } = "";
            public string FullPath { get; init; } = "";
        }

        private void EnsureDecompileSwfs()
        {
            var folders = FolderCompileService.ListDataFolders(_shell)
                .Select(folder => folder == "." ? "data" : folder)
                .ToList();
            CmbDecompileFolder.ItemsSource = folders;
            if (folders.Count > 0 && CmbDecompileFolder.SelectedIndex < 0)
                CmbDecompileFolder.SelectedIndex = 0;
            else
                FillDecompileFiles();
            UpdateDecompileModeUi();
        }

        private void RadDecompileMode_Changed(object sender, RoutedEventArgs e) =>
            UpdateDecompileModeUi();

        private void UpdateDecompileModeUi()
        {
            if (PanelDecompileGameData == null || PanelDecompileCustomFile == null)
                return;
            var custom = RadDecompileCustomFile?.IsChecked == true;
            PanelDecompileGameData.Visibility = custom ? Visibility.Collapsed : Visibility.Visible;
            PanelDecompileCustomFile.Visibility = custom ? Visibility.Visible : Visibility.Collapsed;
        }

        private void CmbDecompileFolder_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
            FillDecompileFiles();

        private string SelectedDecompileFolder()
        {
            var label = CmbDecompileFolder.SelectedItem as string ?? "";
            return label == "data" ? "." : label;
        }

        private void FillDecompileFiles()
        {
            var folder = SelectedDecompileFolder();
            if (string.IsNullOrEmpty(folder))
            {
                CmbDecompileSwf.ItemsSource = null;
                return;
            }
            var items = FolderCompileService.ListSwfsInFolder(_shell, folder)
                .Select(x => new DataSwfItem
                {
                    Label = x.Relative,
                    Relative = x.Relative,
                    FullPath = x.FullPath
                })
                .ToList();
            CmbDecompileSwf.ItemsSource = items;
            if (items.Count > 0)
                CmbDecompileSwf.SelectedIndex = 0;
        }

        private void BtnChooseDecompileFile_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "SWF or SSF|*.swf;*.ssf",
                Title = "Choose a SSF2 .swf or .ssf file"
            };
            var owner = KeepCloneAssetsWindow.PickOwner(this, System.Windows.Application.Current?.Windows);
            var ok = owner != null ? dialog.ShowDialog(owner) : dialog.ShowDialog();
            if (ok != true)
                return;
            if (!DecompileFileChoice.TryFromPath(dialog.FileName, out var full, out _))
            {
                MessageBox.Show("Pick a .swf or .ssf file.", "Convert to FLA",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            _decompileCustomFilePath = full;
            if (TxtDecompileCustomFile != null)
                TxtDecompileCustomFile.Text = full;
            if (RadDecompileCustomFile != null)
                RadDecompileCustomFile.IsChecked = true;
            if (TxtDecompileDetectedKind != null)
            {
                try
                {
                    var (isChar, isStage) = DetectCustomSwfKind(full);
                    TxtDecompileDetectedKind.Text = isChar
                        ? "Detected: Character SWF (will apply character timeline & hitbox FLA cleanup)."
                        : isStage
                            ? "Detected: Stage SWF (will apply stage library FLA organization)."
                            : "Detected: Standard SWF/SSF (will export cleaned CS6 FLA).";
                }
                catch
                {
                    TxtDecompileDetectedKind.Text = "Ready to convert to CS6 FLA.";
                }
            }
        }

        private static (bool IsCharacter, bool IsStage) DetectCustomSwfKind(string path)
        {
            var bytes = SwfPackage.ToSwf(File.ReadAllBytes(path));
            if (SwfPackage.IsStage(bytes))
                return (false, true);
            var (linkage, display) = CharacterCloneService.ReadImportIdentity(bytes);
            if (CharacterCloneService.IsPlainLinkage(linkage) && !string.IsNullOrWhiteSpace(display))
                return (true, false);
            return (false, false);
        }

        private void BtnOpenDecompiledFolder_Click(object sender, RoutedEventArgs e)
        {
            var dir = ShellWorkspaceService.DecompiledExpansionsDirectory(_shell);
            Directory.CreateDirectory(dir);
            try { System.Diagnostics.Process.Start("explorer.exe", dir); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Convert to FLA", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        private async void BtnRunDecompile_Click(object sender, RoutedEventArgs e)
        {
            var isCustom = RadDecompileCustomFile?.IsChecked == true;
            string sourcePath;
            string relativeKey;
            bool isEngine = false;
            bool characterPretty;
            bool stageLibrary;

            if (isCustom)
            {
                if (string.IsNullOrWhiteSpace(_decompileCustomFilePath) || !File.Exists(_decompileCustomFilePath))
                {
                    MessageBox.Show("Choose a .swf or .ssf file on disk first.", "Convert to FLA",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                sourcePath = _decompileCustomFilePath;
                relativeKey = "";
                try
                {
                    var detected = await Task.Run(() => DetectCustomSwfKind(sourcePath));
                    characterPretty = detected.IsCharacter;
                    stageLibrary = detected.IsStage;
                }
                catch
                {
                    characterPretty = false;
                    stageLibrary = false;
                }
            }
            else
            {
                if (CmbDecompileSwf.SelectedItem is not DataSwfItem swf)
                {
                    MessageBox.Show("Pick a data folder, then a file.", "Convert to FLA",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                sourcePath = swf.FullPath;
                relativeKey = swf.Relative;
                isEngine = FolderCompileService.IsEngineFolder(SelectedDecompileFolder());
                characterPretty = swf.Relative.StartsWith("character/", StringComparison.OrdinalIgnoreCase);
                stageLibrary = JpexsCliService.IsStageDataSwf(swf.Relative);
            }

            var jpexs = new JpexsCliService();
            if (!isEngine && !jpexs.IsAvailable(null))
            {
                MessageBox.Show(
                    "Next2Flash could not be found. Open the manager once so it can download Next2Flash.",
                    "Convert to FLA", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var launcher = ResolveLauncher();
            using var cts = new System.Threading.CancellationTokenSource();
            var ct = cts.Token;
            launcher?.LockForWork(true, "Converting to FLA…", onCancel: () => cts.Cancel());
            var work = Path.Combine(Path.GetTempPath(), "ssf2mm-fla-src-" + Guid.NewGuid().ToString("N"));
            try
            {
                await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Render);
                var plain = await Task.Run(() => SwfPackage.EnsurePlainSwf(sourcePath, work), ct);
                ct.ThrowIfCancellationRequested();

                string outPath;
                if (isEngine)
                {
                    var dest = FolderCompileService.EngineDecompileDirectory(_shell, sourcePath);
                    Log("Decompiling engine SWF…");
                    outPath = await Task.Run(() =>
                        FolderCompileService.DecompileSwfAsync(plain, dest, LogProgress()), ct);
                }
                else
                {
                    var flaDest = isCustom
                        ? JpexsCliService.DecompiledCustomOutputDirectory(_shell, sourcePath)
                        : JpexsCliService.DecompiledOutputDirectory(_shell, relativeKey);
                    Log("Converting " + Path.GetFileName(sourcePath) + " to FLA…");
                    outPath = await Task.Run(() => jpexs.ConvertSwfToFlaAsync(
                        plain, flaDest, LogProgress(), ct, characterPretty, stageLibrary), ct);
                }

                Log("Wrote " + outPath);
                var open = MessageBox.Show(
                    "Converted successfully!\n\n" + outPath + "\n\nOpen the output folder now?",
                    "Convert to FLA", MessageBoxButton.YesNo, MessageBoxImage.Information);
                if (open == MessageBoxResult.Yes)
                {
                    var openDir = Directory.Exists(outPath) ? outPath : (Path.GetDirectoryName(outPath) ?? outPath);
                    try { System.Diagnostics.Process.Start("explorer.exe", openDir); } catch { }
                }
            }
            catch (OperationCanceledException)
            {
                Log("Convert to FLA canceled.");
            }
            catch (Exception ex)
            {
                Log(ex.Message);
                MessageBox.Show(ex.Message, "Convert to FLA", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                launcher?.LockForWork(false, "");
                if (Directory.Exists(work))
                {
                    try { Directory.Delete(work, recursive: true); }
                    catch { /* the convert already finished */ }
                }
            }
        }

        private void EnsureCompileFolders()
        {
            var items = FolderCompileService.ListCompileTargets(_shell);
            CmbCompileFolder.ItemsSource = items;
            if (items.Count > 0 && CmbCompileFolder.SelectedIndex < 0)
                CmbCompileFolder.SelectedIndex = 0;
        }

        private async void BtnRunCompileFolder_Click(object sender, RoutedEventArgs e)
        {
            if (CmbCompileFolder.SelectedItem is not FolderCompileService.CompileTarget target)
            {
                MessageBox.Show(
                    "Decompile engine2 first, or add a mod with a src folder under expansions/mods.",
                    "Compile folder", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            await RunLogged("Compile folder", () =>
                FolderCompileService.CompileAsync(_shell, target, LogProgress()));
        }

        private void BtnPackageEdit_Click(object sender, RoutedEventArgs e) => Show("packageEdit", "Edit mod info");

        private void BtnPackageZipSection_Click(object sender, RoutedEventArgs e) => Show("packageZip", "Package a mod to share");

        private void BtnIntros_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ShellDirectLaunchService.Launch(_shell, ShellDirectLaunchService.ScreenModMenuIntros);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Manage game intros", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void AppendLog(string line) => Log(line);

        private void ReloadIntros()
        {
            _introsUpdating = true;
            try
            {
                var settings = new SettingsService();
                var prefs = settings.GetLaunchConfigure();
                prefs.EnsureDefaults();
                var files = ShellConfigureLaunchService.ListIntroFiles(_shell);
                // Keep LaunchConfigurePrefs.BootCustomIntros synchronized with expansions/intros on disk.
                prefs.BootCustomIntros = files.ToList();
                LstIntros.ItemsSource = files;

                var choices = ShellConfigureLaunchService.BootIntros
                    .Select(x => new EventFormPick(x.Id, x.Label))
                    .ToList();
                foreach (var c in files.Where(c => !string.IsNullOrWhiteSpace(c.Id)))
                    choices.Add(new EventFormPick("custom:" + c.Id, c.Label));

                if (CmbIntroMode != null)
                {
                    CmbIntroMode.ItemsSource = choices;
                    var hit = choices.FirstOrDefault(c => string.Equals(c.Id, prefs.BootIntro, StringComparison.OrdinalIgnoreCase))
                              ?? choices.FirstOrDefault();
                    CmbIntroMode.SelectedItem = hit;
                }

                if (IntroPoolHost != null)
                {
                    IntroPoolHost.Children.Clear();
                    _introPoolBoxes.Clear();
                    var selectedPool = new HashSet<string>(
                        prefs.BootRandomPool ?? new List<string>(),
                        StringComparer.OrdinalIgnoreCase);
                    var poolCandidates = choices.Where(c => c.Id is not "skip" and not "random").ToList();
                    var useAll = selectedPool.Count == 0;
                    foreach (var c in poolCandidates)
                    {
                        var box = new System.Windows.Controls.CheckBox
                        {
                            Content = c.Label,
                            Tag = c.Id,
                            IsChecked = useAll || selectedPool.Contains(c.Id),
                            Margin = new Thickness(0, 0, 12, 6)
                        };
                        box.SetResourceReference(System.Windows.Controls.Control.ForegroundProperty, "TextPrimaryBrush");
                        box.Checked += IntroPoolBox_Changed;
                        box.Unchecked += IntroPoolBox_Changed;
                        _introPoolBoxes.Add(box);
                        IntroPoolHost.Children.Add(box);
                    }
                }
                UpdateIntroPoolVisibility();
            }
            finally
            {
                _introsUpdating = false;
            }
        }

        private void UpdateIntroPoolVisibility()
        {
            if (PanelIntroPool == null || CmbIntroMode == null)
                return;
            var mode = (CmbIntroMode.SelectedItem as EventFormPick)?.Id ?? "default";
            PanelIntroPool.Visibility = string.Equals(mode, "random", StringComparison.OrdinalIgnoreCase)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void CmbIntroMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_introsUpdating) return;
            UpdateIntroPoolVisibility();
            SaveIntroPlaybackPrefs();
        }

        private void IntroPoolBox_Changed(object sender, RoutedEventArgs e)
        {
            if (_introsUpdating) return;
            SaveIntroPlaybackPrefs();
        }

        private void SaveIntroPlaybackPrefs()
        {
            try
            {
                var settings = new SettingsService();
                var prefs = settings.GetLaunchConfigure();
                prefs.EnsureDefaults();
                prefs.BootIntro = (CmbIntroMode?.SelectedItem as EventFormPick)?.Id ?? "default";
                prefs.BootCustomIntros = ShellConfigureLaunchService.ListIntroFiles(_shell);
                var checkedPool = _introPoolBoxes.Where(b => b.IsChecked == true).Select(b => (string)b.Tag!).ToList();
                prefs.BootRandomPool = checkedPool.Count == _introPoolBoxes.Count ? new List<string>() : checkedPool;
                settings.SetLaunchConfigure(prefs);
                ShellConfigureLaunchService.WriteBoot(_shell, prefs);
                if (TxtIntroStatus != null)
                {
                    TxtIntroStatus.Text = "Saved boot intro preference (" + ((CmbIntroMode?.SelectedItem as EventFormPick)?.Label ?? prefs.BootIntro) + ").";
                    TxtIntroStatus.Visibility = Visibility.Visible;
                }
                Log("Saved boot intro preference: " + prefs.BootIntro);
            }
            catch (Exception ex)
            {
                Log("Failed saving boot intro: " + ex.Message);
            }
        }

        private async void BtnAddMakeIntro_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Add custom boot intro",
                Filter = "Video|*.mp4;*.flv;*.mov;*.webm;*.mkv|All files|*.*"
            };
            if (dlg.ShowDialog() != true)
                return;
            var launcher = ResolveLauncher();
            launcher?.LockForWork(true, "Converting intro video…");
            try
            {
                await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Render);
                var intro = await Task.Run(() => ShellConfigureLaunchService.AddIntroFile(_shell, dlg.FileName));
                Log("Converted " + intro.Label + " to " + intro.Path);
                ReloadIntros();
                SaveIntroPlaybackPrefs();
            }
            catch (Exception ex)
            {
                Log(ex.Message);
                MessageBox.Show(ex.Message, "Manage game intros", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                launcher?.LockForWork(false, "");
            }
        }

        private void BtnRemoveMakeIntro_Click(object sender, RoutedEventArgs e)
        {
            if (LstIntros.SelectedItem is not LaunchCustomIntro hit)
            {
                MessageBox.Show("Pick a custom intro to remove.", "Manage game intros", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            ShellConfigureLaunchService.RemoveIntroFile(_shell, hit.Id);
            Log("Removed intro " + hit.Id);
            ReloadIntros();
            SaveIntroPlaybackPrefs();
        }

        private void BtnOpenIntrosFolder_Click(object sender, RoutedEventArgs e)
        {
            var dir = Path.Combine(ShellWorkspaceService.ExpansionsRoot(_shell), "intros");
            Directory.CreateDirectory(dir);
            try { System.Diagnostics.Process.Start("explorer.exe", dir); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Manage game intros", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        private sealed class PackagePortRefEntry
        {
            public PortedItemRef Item { get; init; } = new();
            public string Label { get; init; } = "";
            public bool Include { get; set; }
        }

        private void EnsurePackageZip()
        {
            var mods = ModPackageService.List(_shell);
            LstPackageZip.ItemsSource = mods;
            TxtPackageZipEmpty.Visibility = mods.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            var ported = PortedContentService.ListPortedItems(_shell);
            if (ported.Count > 0)
            {
                LstPackagePortRefs.ItemsSource = ported.Select(p => new PackagePortRefEntry
                {
                    Item = p,
                    Label = $"[{p.SourceDisplay} · {p.Kind}] {p.Name}" + (string.IsNullOrWhiteSpace(p.Author) ? "" : $" — by {p.Author}"),
                    Include = false
                }).ToList();
                PanelPackagePortRefs.Visibility = Visibility.Visible;
            }
            else
            {
                LstPackagePortRefs.ItemsSource = null;
                PanelPackagePortRefs.Visibility = Visibility.Collapsed;
            }
        }

        private List<PortedItemRef> SelectedPortedReferences()
        {
            if (LstPackagePortRefs?.ItemsSource is not IEnumerable<PackagePortRefEntry> items)
                return new List<PortedItemRef>();
            return items.Where(i => i.Include).Select(i => i.Item).ToList();
        }

        private void EnsurePackageForm()
        {
            if (CmbPackageType.Items.Count == 0)
            {
                foreach (var type in ModPackageService.Types)
                    CmbPackageType.Items.Add(type);
            }
            ReloadPackageList();
        }

        private void ReloadPackageList()
        {
            var mods = ModPackageService.List(_shell);
            LstPackageMods.ItemsSource = mods;
            TxtPackageEmpty.Visibility = mods.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (mods.Count > 0)
                LstPackageMods.SelectedIndex = 0;
            else
                ClearPackageFields();
        }

        private void LstPackageMods_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (LstPackageMods.SelectedItem is not PackageModEntry entry)
                return;
            TxtPackageName.Text = entry.Name;
            TxtPackageCreator.Text = entry.Creator;
            TxtPackageVersion.Text = entry.Version;
            TxtPackageDesc.Text = entry.Description;
            ShowPackageDeps(entry.Dependencies);
            if (!CmbPackageType.Items.Contains(entry.Type))
                CmbPackageType.Items.Add(entry.Type);
            CmbPackageType.SelectedItem = entry.Type;
        }

        private void ClearPackageFields()
        {
            TxtPackageName.Text = "";
            TxtPackageCreator.Text = "";
            TxtPackageVersion.Text = "";
            TxtPackageDesc.Text = "";
            ShowPackageDeps("");
            if (CmbPackageType.Items.Count > 0)
                CmbPackageType.SelectedIndex = 0;
        }

        private PackageModEntry? ReadPackageForm()
        {
            if (LstPackageMods.SelectedItem is not PackageModEntry entry)
            {
                MessageBox.Show("Pick a mod to package.", "Package mods", MessageBoxButton.OK, MessageBoxImage.Information);
                return null;
            }
            entry.Name = TxtPackageName.Text.Trim();
            entry.Creator = TxtPackageCreator.Text.Trim();
            entry.Type = CmbPackageType.SelectedItem as string ?? entry.Type;
            entry.Version = TxtPackageVersion.Text.Trim();
            entry.Description = TxtPackageDesc.Text.Trim();
            entry.Dependencies = ModDependencies.Format(_packageDeps.Select(d => d.Id).ToArray());
            if (string.IsNullOrWhiteSpace(entry.Name))
            {
                MessageBox.Show("Name is required.", "Package mods", MessageBoxButton.OK, MessageBoxImage.Information);
                return null;
            }
            return entry;
        }

        private void ShowPackageDeps(string? text)
        {
            _packageDeps.Clear();
            foreach (var id in ModDependencies.Parse(text))
                _packageDeps.Add((id, id.ToString()));
            PaintPackageDeps();
        }

        private void AddPackageDep(int id, string label)
        {
            if (id <= 0 || _packageDeps.Any(d => d.Id == id))
                return;
            _packageDeps.Add((id, string.IsNullOrWhiteSpace(label) ? id.ToString() : label));
            PaintPackageDeps();
        }

        private void PaintPackageDeps()
        {
            PnlPackageDeps.Children.Clear();
            foreach (var dep in _packageDeps.ToList())
            {
                var chip = new System.Windows.Controls.Button
                {
                    Content = dep.Label + "  ×",
                    Margin = new Thickness(0, 0, 6, 4),
                    Padding = new Thickness(8, 2, 8, 2),
                    Tag = dep.Id
                };
                chip.Click += (_, _) =>
                {
                    _packageDeps.RemoveAll(d => d.Id == (int)chip.Tag);
                    PaintPackageDeps();
                };
                PnlPackageDeps.Children.Add(chip);
            }
        }

        private async void TxtDepSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            var gen = ++_depSearchGen;
            var query = TxtDepSearch.Text.Trim();
            if (query.Length < 2)
            {
                LstDepHits.ItemsSource = null;
                return;
            }
            await Task.Delay(300);
            if (gen != _depSearchGen)
                return;
            try
            {
                using var client = new GameBananaApiClient();
                var (mods, _, _) = await client.SearchModsAsync(query, 1, 12);
                if (gen != _depSearchGen)
                    return;
                LstDepHits.ItemsSource = mods
                    .Select(m => new EventFormPick(m.Id.ToString(), m.Name + " — " + m.Id))
                    .ToList();
            }
            catch (Exception ex)
            {
                if (gen == _depSearchGen)
                    Log(ex.Message);
            }
        }

        private void TxtDepSearch_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key != System.Windows.Input.Key.Enter)
                return;
            foreach (var id in ModDependencies.Parse(TxtDepSearch.Text))
                AddPackageDep(id, id.ToString());
            if (ModDependencies.Parse(TxtDepSearch.Text).Length > 0)
                TxtDepSearch.Text = "";
        }

        private void LstDepHits_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (LstDepHits.SelectedItem is not EventFormPick pick || !int.TryParse(pick.Id, out var id))
                return;
            AddPackageDep(id, pick.Label);
        }

        private void BtnPackageSave_Click(object sender, RoutedEventArgs e)
        {
            var entry = ReadPackageForm();
            if (entry == null)
                return;
            try
            {
                ModPackageService.SaveInfo(entry);
                var msg = "Saved info.json in " + entry.FolderPath;
                Log(msg);
                MessageBox.Show(msg, "Edit mod info", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Package mods", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnPackageZip_Click(object sender, RoutedEventArgs e)
        {
            var portRefs = SelectedPortedReferences();
            var picked = (LstPackageZip.ItemsSource as IEnumerable<PackageModEntry>)?.Where(m => m.Include).ToList()
                ?? new List<PackageModEntry>();
            if (picked.Count == 0 && portRefs.Count == 0)
            {
                MessageBox.Show("Check at least one mod or ported reference to package.", "Package mods",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var safe = picked.Count == 1 && portRefs.Count == 0
                ? string.Join("_", picked[0].Name.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries)).Trim()
                : picked.Count == 0 ? "ported_modlist" : "mods";
            if (string.IsNullOrWhiteSpace(safe))
                safe = "mod";
            var preferZip = portRefs.Count > 0;
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Title = "Package a mod to share",
                FileName = safe + (preferZip ? ".zip" : ".ssfe"),
                Filter = preferZip
                    ? "Zip archive with references (*.zip)|*.zip|Supported package (*.ssfe)|*.ssfe"
                    : "Supported package (*.ssfe)|*.ssfe|Zip archive (*.zip)|*.zip",
                AddExtension = true,
                DefaultExt = preferZip ? ".zip" : ".ssfe"
            };
            if (dlg.ShowDialog() != true)
                return;
            if (picked.Count > 0 && !PackCreditsWindow.PromptAndApply(this, picked.Select(p => p.FolderPath).ToList()))
                return;
            var isSsfe = dlg.FileName.EndsWith(".ssfe", StringComparison.OrdinalIgnoreCase);
            if (isSsfe && picked.Count == 0)
            {
                MessageBox.Show("Reference-only modlists must be saved as a .zip archive.", "Package a mod to share",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var packName = "";
            var packDesc = "";
            if (isSsfe && picked.Count > 1 && !AskPackInfo(out packName, out packDesc))
                return;

            var launcher = ResolveLauncher();
            launcher?.LockForWork(true, "Packaging mod…");
            try
            {
                await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Render);
                var outFile = dlg.FileName;
                string msg = await Task.Run(() =>
                {
                    if (isSsfe)
                    {
                        if (picked.Count == 1)
                        {
                            SsfeSeal.Package(picked[0].FolderPath, outFile);
                            return "Sealed " + picked[0].Name + " into " + outFile
                                + "\nSource, fixtures, and rebuild scripts are left out.";
                        }
                        ModPackageService.PackageSsfe(picked, packName, packDesc, outFile);
                        return "Sealed " + picked.Count + " mods into " + outFile + " as " + packName + ".";
                    }
                    ModPackageService.PackageZip(picked, outFile, portRefs);
                    var refNote = portRefs.Count > 0
                        ? $"\nIncluded {portRefs.Count} RoA/Crusade download reference(s) without bundling their assets."
                        : "";
                    return "Packaged " + picked.Count + " mod" + (picked.Count == 1 ? "" : "s") + " into " + outFile
                        + "\nSource and build.bat are left out of the zip." + refNote;
                });
                Log(msg);
                var open = MessageBox.Show(msg + "\n\nOpen output folder?", "Package a mod to share",
                    MessageBoxButton.YesNo, MessageBoxImage.Information);
                if (open == MessageBoxResult.Yes)
                {
                    var folder = Path.GetDirectoryName(outFile);
                    if (!string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder))
                        try { System.Diagnostics.Process.Start("explorer.exe", folder); } catch { }
                }
            }
            catch (Exception ex)
            {
                Log(ex.Message);
                MessageBox.Show(ex.Message, "Package a mod to share", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                launcher?.LockForWork(false, "");
            }
        }

        private async void BtnExportShareableBuild_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_shell) || !Directory.Exists(_shell))
            {
                MessageBox.Show("No active build folder found.", "Export Shareable Build",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var buildName = Path.GetFileName(_shell.TrimEnd('\\', '/'));
            if (string.IsNullOrWhiteSpace(buildName))
                buildName = "SSF2_Build";
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Title = "Export Shareable Build (without RoA / Crusade ported files)",
                FileName = buildName + "_shareable.zip",
                Filter = "Zip archive (*.zip)|*.zip",
                AddExtension = true,
                DefaultExt = ".zip"
            };
            if (dlg.ShowDialog() != true)
                return;

            var launcher = ResolveLauncher();
            launcher?.LockForWork(true, "Exporting shareable build…");
            try
            {
                await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Render);
                var outFile = dlg.FileName;
                var (filesWritten, strippedPorts) = await Task.Run(() =>
                    PortedContentService.ExportShareableBuildZip(_shell, outFile));
                var msg = $"Exported shareable build to {outFile} ({filesWritten} files)."
                    + (strippedPorts > 0
                        ? $"\n\nOmitted {strippedPorts} RoA/Crusade ported item(s) to save space and respect original creators, and wrote ported-manifest.json so recipients can re-fetch them."
                        : "\n\nNo RoA/Crusade ported items needed to be stripped.");
                Log(msg);
                var open = MessageBox.Show(msg + "\n\nOpen output folder?", "Export Shareable Build",
                    MessageBoxButton.YesNo, MessageBoxImage.Information);
                if (open == MessageBoxResult.Yes)
                {
                    var folder = Path.GetDirectoryName(outFile);
                    if (!string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder))
                        try { System.Diagnostics.Process.Start("explorer.exe", folder); } catch { }
                }
            }
            catch (Exception ex)
            {
                Log(ex.Message);
                MessageBox.Show(ex.Message, "Export Shareable Build", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                launcher?.LockForWork(false, "");
            }
        }

        private void BtnPackageInstall_Click(object sender, RoutedEventArgs e)
        {
            if (TxtImportPackStatus != null)
            {
                TxtImportPackStatus.Text = "";
                TxtImportPackStatus.Visibility = Visibility.Collapsed;
            }
            if (LstImportPackResults != null)
            {
                LstImportPackResults.ItemsSource = null;
                LstImportPackResults.Visibility = Visibility.Collapsed;
            }
            Show("importPack", "Import a mod pack");
        }

        private async void BtnImportPackArchive_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Import a mod archive",
                Filter = "Mod archive (*.ssfe;*.zip;*.rar;*.7z)|*.ssfe;*.zip;*.rar;*.7z"
            };
            if (dlg.ShowDialog() != true)
                return;
            await ImportPackSourceAsync(dlg.FileName, isFolder: false);
        }

        private async void BtnImportPackFolder_Click(object sender, RoutedEventArgs e)
        {
            using var dlg = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "Select a mod pack folder or folder containing characters/stages/mods",
                ShowNewFolderButton = false
            };
            if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK)
                return;
            await ImportPackSourceAsync(dlg.SelectedPath, isFolder: true);
        }

        private async Task ImportPackSourceAsync(string sourcePath, bool isFolder)
        {
            var launcher = ResolveLauncher();
            launcher?.LockForWork(true, "Importing mod pack…");
            try
            {
                await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Render);
                if (!isFolder
                    && sourcePath.EndsWith(".ssfe", StringComparison.OrdinalIgnoreCase)
                    && !SsfeSeal.Accept(sourcePath))
                {
                    MessageBox.Show("That .ssfe package did not pass verification.", "Import a mod pack",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var externalRefs = !isFolder
                    ? await Task.Run(() => ModPackageService.ReadExternalReferencesFromArchive(sourcePath))
                    : new List<PortedItemRef>();

                var placed = await Task.Run(() => isFolder
                    ? ModPackageService.DeployExtracted(_shell, sourcePath, includeSingleGenericMod: true)
                    : ModPackageService.InstallArchive(_shell, sourcePath));

                if (placed.Count > 0 || externalRefs.Count > 0)
                {
                    if (placed.Count > 0)
                    {
                        var lines = placed.Select(p => $"{p.Kind}  —  {p.Name} ({p.Dest})").ToList();
                        var msg = $"Installed {placed.Count} mod{(placed.Count == 1 ? "" : "s")}.";
                        Log(msg + "\n" + string.Join("\n", lines));
                        InvalidateRosterCache();
                        ReloadPackageList();
                        RefreshHomeButtonStates();
                        if (TxtImportPackStatus != null)
                        {
                            TxtImportPackStatus.Text = msg;
                            TxtImportPackStatus.Visibility = Visibility.Visible;
                        }
                        if (LstImportPackResults != null)
                        {
                            LstImportPackResults.ItemsSource = lines;
                            LstImportPackResults.Visibility = Visibility.Visible;
                        }
                        if (externalRefs.Count == 0)
                        {
                            MessageBox.Show(msg + "\n\n" + string.Join("\n", lines), "Import a mod pack",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                    }
                    if (externalRefs.Count > 0)
                    {
                        launcher?.LockForWork(false, "");
                        var refDlg = new SSF2ModManager.Dialogs.PortedContentPromptDialog(
                            _shell,
                            externalRefs,
                            fromManifestOrPack: true)
                        {
                            Owner = Window.GetWindow(this)
                        };
                        refDlg.ShowDialog();
                        InvalidateRosterCache();
                        ReloadPackageList();
                        RefreshHomeButtonStates();
                    }
                    return;
                }

                // Fallback: scan for loose characters, stages, songs, or alts (replaces Check install folder).
                var receipt = await Task.Run(() => isFolder
                    ? OneClickReceive.ClassifyDirectory(sourcePath)
                    : OneClickReceive.ClassifyArchive(sourcePath));
                if (receipt.Items.Count == 0)
                {
                    var note = "No installable mod packs, characters, stages, or songs were found there.";
                    if (receipt.LeftOutNineB > 0)
                        note += $"\n\n• {receipt.LeftOutNineB} file(s) were made for SSF2 0.9b and skipped.";
                    if (TxtImportPackStatus != null)
                    {
                        TxtImportPackStatus.Text = note;
                        TxtImportPackStatus.Visibility = Visibility.Visible;
                    }
                    MessageBox.Show(note, "Import a mod pack", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                launcher?.LockForWork(false, "");
                if (launcher == null)
                {
                    MessageBox.Show("Open Make Mods from the launcher to import loose characters/stages.",
                        "Import a mod pack", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                var kept = await launcher.SoftInstallAndKeepAsync(receipt, "Import a mod pack");
                if (kept == null)
                    return;
                InvalidateRosterCache();
                var keptLines = kept.Select(k => $"{k.Kind}  —  {k.DisplayName}").ToList();
                var summary = kept.Count == 0 ? "Nothing kept." : $"Kept {kept.Count} item(s).";
                Log(summary);
                if (TxtImportPackStatus != null)
                {
                    TxtImportPackStatus.Text = summary;
                    TxtImportPackStatus.Visibility = Visibility.Visible;
                }
                if (LstImportPackResults != null)
                {
                    LstImportPackResults.ItemsSource = keptLines;
                    LstImportPackResults.Visibility = keptLines.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
                }
            }
            catch (Exception ex)
            {
                Log(ex.Message);
                MessageBox.Show(ex.Message, "Import a mod pack", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                launcher?.LockForWork(false, "");
            }
        }

        private List<PackageModEntry>? PackageZipSelection()
        {
            if (LstPackageZip.ItemsSource is not IEnumerable<PackageModEntry> all)
            {
                MessageBox.Show("Pick a mod to package.", "Package mods", MessageBoxButton.OK, MessageBoxImage.Information);
                return null;
            }
            var checkedMods = all.Where(m => m.Include).ToList();
            if (checkedMods.Count == 0)
            {
                MessageBox.Show("Check at least one mod.", "Package mods", MessageBoxButton.OK, MessageBoxImage.Information);
                return null;
            }
            return checkedMods;
        }

        private bool AskPackInfo(out string name, out string description)
        {
            name = "";
            description = "";
            var nameBox = new System.Windows.Controls.TextBox { Margin = new Thickness(0, 0, 0, 8) };
            nameBox.SetResourceReference(System.Windows.FrameworkElement.StyleProperty, "ModernTextBox");
            var descBox = new System.Windows.Controls.TextBox
            {
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                Height = 72,
                Margin = new Thickness(0, 0, 0, 12)
            };
            descBox.SetResourceReference(System.Windows.FrameworkElement.StyleProperty, "ModernTextBox");
            var buttons = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, HorizontalAlignment = System.Windows.HorizontalAlignment.Right };
            var ok = new System.Windows.Controls.Button { Content = "Package", Padding = new Thickness(14, 6, 14, 6), IsDefault = true, Margin = new Thickness(0, 0, 8, 0) };
            ok.SetResourceReference(System.Windows.FrameworkElement.StyleProperty, "AccentButton");
            var cancel = new System.Windows.Controls.Button { Content = "Cancel", Padding = new Thickness(14, 6, 14, 6), IsCancel = true };
            cancel.SetResourceReference(System.Windows.FrameworkElement.StyleProperty, "ModernButton");
            buttons.Children.Add(ok);
            buttons.Children.Add(cancel);
            var form = new StackPanel { Margin = new Thickness(16) };
            var lblName = new TextBlock { Text = "Pack name", Margin = new Thickness(0, 0, 0, 4) };
            lblName.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
            var lblDesc = new TextBlock { Text = "Description", Margin = new Thickness(0, 0, 0, 4) };
            lblDesc.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
            form.Children.Add(lblName);
            form.Children.Add(nameBox);
            form.Children.Add(lblDesc);
            form.Children.Add(descBox);
            form.Children.Add(buttons);
            var win = new Window
            {
                Title = "Package mods",
                Width = 440,
                Height = 270,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI"),
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Content = form,
                ResizeMode = ResizeMode.NoResize
            };
            win.SetResourceReference(Window.BackgroundProperty, "BackgroundBrush");
            win.SetResourceReference(Window.ForegroundProperty, "TextPrimaryBrush");
            var owner = System.Windows.Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsVisible && w.IsLoaded);
            if (owner != null)
                win.Owner = owner;
            ok.Click += (_, _) =>
            {
                if (string.IsNullOrWhiteSpace(nameBox.Text) || string.IsNullOrWhiteSpace(descBox.Text))
                {
                    MessageBox.Show(win, "Name and description are required.", "Package mods", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                win.DialogResult = true;
            };
            if (win.ShowDialog() != true)
                return false;
            name = nameBox.Text.Trim();
            description = descBox.Text.Trim();
            return true;
        }

        private void BtnOpenPaletteMaker_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ShellDirectLaunchService.Launch(_shell, ShellDirectLaunchService.ScreenVaultCostumes,
                    new Dictionary<string, object?>
                    {
                        ["vaultAction"] = "costumes"
                    });
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Palette Maker", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnOpenMenuBg_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ShellDirectLaunchService.Launch(_shell, ShellDirectLaunchService.ScreenMenuBg);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Menu Background", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        public Action<IReadOnlyList<CachedSongInfo>, int>? PlayInManager { get; set; }
        private readonly MusicLibraryCacheService _musicCache = new();
        private MusicLibraryCache? _musicLib;

        private void BtnOpenJukebox_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ShellDirectLaunchService.Launch(_shell, ShellDirectLaunchService.ScreenJukebox);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Music", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnNewEvent_Click(object sender, RoutedEventArgs e) =>
            await OpenNewEventAsync();

        public async Task OpenNewEventAsync()
        {
            await LoadRosterAsync();
            EnsureEventForm();
            SetEventPackMode("");
            TxtEventName.Text = "";
            TxtEventDesc.Text = "";
            _eventPreviewPath = "";
            _eventPreviewCustom = false;
            ShowFighterCount(1);
            ShowDefaultPreview();
            _eventFilling = true;
            CmbEventSource.ItemsSource = EventAuthorService.ListSources(_shell);
            _eventFilling = false;
            if (CmbEventSource.Items.Count > 0)
                CmbEventSource.SelectedIndex = 0;
            Show("newEvent", "Make a new event");
        }

        private void EnsureEventForm()
        {
            if (_eventSlots.Count > 0)
            {
                FillEventPicks();
                return;
            }
            var chars = new List<EventFormPick> { new("(player)", "(player)") };
            chars.AddRange(ShellConfigureLaunchService.ListCharacterChoices(_shell)
                .Select(c => new EventFormPick(c.Id, c.Label)));
            for (var i = 0; i < 4; i++)
            {
                var row = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
                var line = new WrapPanel();
                var slot = new EventSlot
                {
                    Character = new System.Windows.Controls.ComboBox
                    {
                        Width = 170,
                        ItemsSource = chars,
                        DisplayMemberPath = nameof(EventFormPick.Label),
                        SelectedValuePath = nameof(EventFormPick.Id)
                    },
                    Human = new System.Windows.Controls.CheckBox { VerticalAlignment = VerticalAlignment.Center },
                    Level = new System.Windows.Controls.TextBox { Width = 36 },
                    Lives = new System.Windows.Controls.TextBox { Width = 36 },
                    Costume = new System.Windows.Controls.TextBox { Width = 48, Text = "-1" }
                };
                slot.Human.SetResourceReference(System.Windows.Controls.Control.ForegroundProperty, "TextPrimaryBrush");
                line.Children.Add(Field("Fighter", slot.Character));
                line.Children.Add(Field("Costume", slot.Costume));
                line.Children.Add(Field("Human", slot.Human));
                line.Children.Add(Field("Level", slot.Level));
                line.Children.Add(Field("Stocks", slot.Lives));
                row.Children.Add(line);
                slot.Row = row;
                row.Visibility = i == 0 ? Visibility.Visible : Visibility.Collapsed;
                EventFighterHost.Children.Add(row);
                _eventSlots.Add(slot);
            }
            FillEventPicks();
        }

        private static StackPanel Field(string label, UIElement control)
        {
            var host = new StackPanel { Margin = new Thickness(0, 0, 10, 0) };
            var text = new TextBlock { Text = label, FontSize = 11, Margin = new Thickness(0, 0, 0, 2) };
            text.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
            host.Children.Add(text);
            host.Children.Add(control);
            return host;
        }

        private static void Park(StackPanel dock, string label, UIElement control)
        {
            dock.Children.Add(Field(label, control));
        }

        private System.Windows.Controls.CheckBox ItemBox(string id)
        {
            var box = new System.Windows.Controls.CheckBox
            {
                Content = id,
                Tag = id,
                Margin = new Thickness(0, 0, 10, 4)
            };
            box.SetResourceReference(System.Windows.Controls.Control.ForegroundProperty, "TextPrimaryBrush");
            box.Checked += (_, _) => { if (!_eventFilling) _itemTouched.Add(id); };
            box.Unchecked += (_, _) => { if (!_eventFilling) _itemTouched.Add(id); };
            _eventNeedBoxes.Add(box);
            return box;
        }

        private void FillEventPicks()
        {
            if (CmbEventStage == null || CmbEventStageBg == null || CmbEventMusic == null)
                return;
            var stages = StagePicks();
            var selectedStage = PickId(CmbEventStage);
            var selectedBg = PickId(CmbEventStageBg);
            var selectedMusic = PickId(CmbEventMusic);
            CmbEventStage.ItemsSource = stages.Where(s => s.Id.Length > 0).ToList();
            var backgrounds = new List<EventFormPick> { new("", "(stage picture)") };
            backgrounds.AddRange(stages.Where(s => s.Id.Length > 0));
            foreach (var media in StageBackgroundStore.ListLooseMedia(_shell))
                backgrounds.Add(new EventFormPick("media:" + media.Id, "Media: " + media.Name));
            foreach (var pack in StageBackgroundStore.List(_shell))
                backgrounds.Add(new EventFormPick("pack:" + pack.Id, "Background pack: " + pack.Label));
            CmbEventStageBg.ItemsSource = backgrounds;
            CmbEventMusic.ItemsSource = MusicPicks();
            ChoosePick(CmbEventStage, selectedStage);
            ChoosePick(CmbEventStageBg, selectedBg);
            ChoosePick(CmbEventMusic, selectedMusic);
        }

        private List<EventFormPick> StagePicks()
        {
            var list = new List<EventFormPick>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (_doc != null)
            {
                foreach (var stage in ShellStageCloneService.ListPlayableStages(_shell, _doc))
                {
                    if (!seen.Add(stage.Id)) continue;
                    list.Add(new EventFormPick(stage.Id, stage.DisplayName));
                }
            }
            if (list.Count == 0)
            {
                foreach (var id in ShellConfigureLaunchService.ListStages(_shell))
                {
                    if (seen.Add(id))
                        list.Add(new EventFormPick(id, id));
                }
            }
            var extra = ShellWorkspaceService.StageExpansionsDirectory(_shell);
            if (Directory.Exists(extra))
            {
                foreach (var dir in Directory.GetDirectories(extra))
                {
                    var swf = Directory.GetFiles(dir, "*.swf").FirstOrDefault();
                    if (swf == null) continue;
                    var id = Path.GetFileNameWithoutExtension(swf);
                    var label = id;
                    var infoPath = Path.Combine(dir, "info.json");
                    if (File.Exists(infoPath))
                    {
                        try
                        {
                            var node = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(infoPath))?.AsObject();
                            var jsonId = node?["id"]?.ToString()?.Trim();
                            var jsonName = node?["name"]?.ToString()?.Trim();
                            if (!string.IsNullOrEmpty(jsonId)) id = jsonId;
                            if (!string.IsNullOrEmpty(jsonName)) label = jsonName;
                        }
                        catch { }
                    }
                    if (!seen.Add(id)) continue;
                    list.Add(new EventFormPick(id, label));
                }
            }
            return list.OrderBy(s => s.Label, StringComparer.OrdinalIgnoreCase).ToList();
        }

        private List<EventFormPick> MusicPicks()
        {
            var list = new List<EventFormPick> { new("", "(stage default)") };
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                _musicLib ??= _musicCache.EnsureFastLibrary(_shell);
            }
            catch
            {
                /* names fall back to ids */
            }
            if (_musicLib?.Songs != null)
            {
                foreach (var song in _musicLib.Songs.OrderBy(s => s.DisplayLabel, StringComparer.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(song.Id) || !seen.Add(song.Id)) continue;
                    list.Add(new EventFormPick(song.Id, song.DisplayLabel));
                }
            }
            foreach (var id in ShellConfigureLaunchService.ListMusic(_shell))
            {
                if (seen.Add(id))
                    list.Add(new EventFormPick(id, id));
            }
            return list;
        }

        private void OpenFighterMore(EventSlot slot)
        {
            try
            {
                var rows = slot.Dock.Children.Cast<UIElement>().ToList();
                foreach (var row in rows)
                    slot.Dock.Children.Remove(row);
                var stack = new StackPanel { Margin = new Thickness(16) };
                foreach (var row in rows)
                    stack.Children.Add(row);
                var win = new Window
                {
                    Title = "Fighter",
                    Width = 420,
                    Height = 560,
                    WindowStartupLocation = WindowStartupLocation.CenterScreen,
                    Content = new ScrollViewer { Content = stack }
                };
                win.SetResourceReference(Window.BackgroundProperty, "WindowBackgroundBrush");
                var owner = System.Windows.Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsVisible && w.IsLoaded);
                if (owner != null)
                    win.Owner = owner;
                win.Closed += (_, _) =>
                {
                    var back = stack.Children.Cast<UIElement>().ToList();
                    foreach (var row in back)
                    {
                        stack.Children.Remove(row);
                        slot.Dock.Children.Add(row);
                    }
                };
                win.ShowDialog();
            }
            catch (Exception ex)
            {
                Log(ex.Message);
                MessageBox.Show(ex.Message, "Fighter", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void CmbEventSource_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_eventFilling || CmbEventSource.SelectedItem is not EventSourceChoice source)
                return;
            if (string.IsNullOrWhiteSpace(source.ClassName))
                return;
            EventLoadOverlay.Visibility = Visibility.Visible;
            try
            {
                await Dispatcher.InvokeAsync(static () => { }, System.Windows.Threading.DispatcherPriority.Render);
                EnsureEventForm();
                Log("Reading " + source.ClassName + "…");
                var path = string.IsNullOrWhiteSpace(source.Path) || !source.Path.EndsWith(".as", StringComparison.OrdinalIgnoreCase)
                    ? await EventAuthorService.ExportVanillaSourceAsync(_shell, source.ClassName)
                    : source.Path;
                var text = File.ReadAllText(path);
                if (path != source.Path)
                    try { File.Delete(path); } catch { /* temp script */ }
                RememberClone(text);
                ApplyEventRecipe(_eventCloneRecipe!, source.Label);
                TxtEventDesc.Text = EventMenuText.Description(_shell, source);
            }
            catch (Exception ex)
            {
                Log(ex.Message);
            }
            finally
            {
                EventLoadOverlay.Visibility = Visibility.Collapsed;
            }
        }

        private void RememberClone(string text)
        {
            _eventCloneSource = text;
            _eventCloneRecipe = EventRecipe.Parse(text);
        }

        private string CloneScript(EventInfoDraft draft)
        {
            if (string.IsNullOrEmpty(_eventCloneSource) || _eventCloneRecipe == null)
                throw new InvalidOperationException("Pick an event to clone.");
            var after = EventRecipe.Parse(_eventCloneSource);
            after.Stage = PickId(CmbEventStage);
            after.StageBackground = StageBackgroundId();
            after.Music = PickId(CmbEventMusic);
            after.UsingLives = ChkEventStocks.IsChecked == true;
            after.UsingTime = ChkEventTime.IsChecked == true;
            after.Hazards = ChkEventHazards.IsChecked == true;
            after.TeamDamage = ChkEventTeam.IsChecked == true;
            after.Lives = int.TryParse(TxtEventLives.Text, out var lives) ? lives : after.Lives;
            after.Minutes = int.TryParse(TxtEventMinutes.Text, out var minutes) ? minutes : after.Minutes;
            for (var i = 0; i < _eventSlots.Count && i < after.Fighters.Count && i < _eventCloneRecipe.Fighters.Count; i++)
            {
                if (_eventSlots[i].Row.Visibility != Visibility.Visible)
                    continue;
                var who = PickId(_eventSlots[i].Character);
                if (who.Length == 0)
                    continue;
                var fighter = after.Fighters[i];
                fighter.CharacterFromPlayer = who == "(player)";
                fighter.Character = fighter.CharacterFromPlayer ? "(player)" : who;
                fighter.Human = _eventSlots[i].Human.IsChecked == true;
                if (int.TryParse(_eventSlots[i].Level.Text, out var level))
                    fighter.Level = level;
                if (int.TryParse(_eventSlots[i].Lives.Text, out var stocks))
                    fighter.Lives = stocks;
                if (int.TryParse(_eventSlots[i].Costume.Text, out var costume))
                    fighter.Costume = costume;
            }
            return EventCloneEdit.Apply(_eventCloneSource, _eventCloneRecipe, after);
        }

        private void ApplyEventRecipe(EventRecipe recipe, string label)
        {
            _eventFilling = true;
            try
            {
                ChoosePick(CmbEventStage, recipe.Stage);
                if (recipe.StageBackground.Length > 0)
                    ChoosePick(CmbEventStageBg, recipe.StageBackground);
                ChoosePick(CmbEventMusic, recipe.Music);
                ChkEventStocks.IsChecked = recipe.UsingLives;
                TxtEventLives.Text = recipe.Lives.ToString();
                ChkEventTime.IsChecked = recipe.UsingTime;
                TxtEventMinutes.Text = recipe.Minutes.ToString();
                ChkEventHazards.IsChecked = recipe.Hazards;
                ChkEventTeam.IsChecked = recipe.TeamDamage;
                if (recipe.Kind == EventKind.MultiMan && recipe.StockOverride > 0)
                    TxtEventLives.Text = recipe.StockOverride.ToString();
                _eventCast = recipe.Fighters.Select(f => f.Character).ToList();
                _eventStage = recipe.Stage;
                _eventMusic = recipe.Music;
                var shown = Math.Clamp(recipe.Fighters.Count, 1, _eventSlots.Count);
                for (var i = 0; i < _eventSlots.Count; i++)
                {
                    var slot = _eventSlots[i];
                    slot.Row.Visibility = i < shown ? Visibility.Visible : Visibility.Collapsed;
                    if (i < recipe.Fighters.Count && i < shown)
                        ShowFighter(slot, recipe.Fighters[i]);
                    else
                        ClearFighter(slot);
                }
                _eventFighterShown = shown;
            }
            finally
            {
                _eventFilling = false;
            }
        }

        private static void ChooseCombo(System.Windows.Controls.ComboBox box, string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                box.SelectedIndex = -1;
                box.Text = "";
                return;
            }
            if (box.ItemsSource is IEnumerable<string> items && !items.Contains(value, StringComparer.OrdinalIgnoreCase))
            {
                var list = items.ToList();
                list.Add(value);
                box.ItemsSource = list;
            }
            box.SelectedItem = value;
            if (box.SelectedItem == null)
                box.Text = value;
        }

        private static string PickId(System.Windows.Controls.ComboBox box)
        {
            if (box == null)
                return "";
            if (box.SelectedItem is EventFormPick pick)
                return pick.Id;
            return box.Text ?? "";
        }

        private string StageBackgroundId()
        {
            var id = PickId(CmbEventStageBg).Trim();
            return id.StartsWith("pack:", StringComparison.Ordinal) ? "" : id;
        }

        private static void ChoosePick(System.Windows.Controls.ComboBox box, string value)
        {
            if (box.ItemsSource is not IEnumerable<EventFormPick> items)
            {
                ChooseCombo(box, value);
                return;
            }
            var list = items.ToList();
            var hit = list.FirstOrDefault(p => string.Equals(p.Id, value ?? "", StringComparison.OrdinalIgnoreCase));
            if (hit == null && !string.IsNullOrEmpty(value))
            {
                hit = new EventFormPick(value, value);
                list.Add(hit);
                box.ItemsSource = list;
            }
            box.SelectedItem = hit ?? list.FirstOrDefault();
        }


        private List<string> RewriteExtras()
        {
            var currentCast = new List<string>();
            foreach (var slot in _eventSlots)
            {
                var who = PickId(slot.Character);
                if (who.Length > 0) currentCast.Add(who);
            }
            var stage = PickId(CmbEventStage);
            var music = PickId(CmbEventMusic);
            var list = new List<string>();
            foreach (var method in _eventExtras)
            {
                var text = method;
                if (_eventStage.Length > 0 && stage.Length > 0)
                    text = text.Replace("\"" + _eventStage + "\"", "\"" + stage + "\"", StringComparison.Ordinal);
                if (_eventMusic.Length > 0 && music.Length > 0)
                    text = text.Replace("\"" + _eventMusic + "\"", "\"" + music + "\"", StringComparison.Ordinal);
                for (var i = 0; i < _eventCast.Count && i < currentCast.Count; i++)
                {
                    var from = _eventCast[i];
                    var to = currentCast[i];
                    if (from.Length == 0 || to.Length == 0 || from == "(player)" || to == "(player)") continue;
                    if (from.Equals(to, StringComparison.OrdinalIgnoreCase)) continue;
                    text = text.Replace("\"" + from + "\"", "\"" + to + "\"", StringComparison.Ordinal);
                }
                list.Add(text);
            }
            return list;
        }


        private static void ShowFighter(EventSlot slot, EventFighter fighter)
        {
            ChoosePick(slot.Character, fighter.CharacterFromPlayer ? "(player)" : fighter.Character);
            slot.Human.IsChecked = fighter.Human;
            slot.Level.Text = fighter.Level.ToString();
            slot.Lives.Text = fighter.Lives.ToString();
            slot.Costume.Text = fighter.CostumeFromPlayer ? "-1" : fighter.Costume.ToString();
        }

        private static void ClearFighter(EventSlot slot)
        {
            slot.Character.SelectedIndex = -1;
            slot.Human.IsChecked = false;
            slot.Level.Text = "";
            slot.Lives.Text = "";
            slot.Costume.Text = "-1";
        }

        private EventFighter ReadFighter(EventSlot slot, string who, int matchLives)
        {
            var fromPlayer = who == "(player)";
            return new EventFighter
            {
                Character = fromPlayer ? "(player)" : who,
                CharacterFromPlayer = fromPlayer,
                Human = slot.Human.IsChecked == true,
                Level = int.TryParse(slot.Level.Text, out var level) ? level : 9,
                Lives = int.TryParse(slot.Lives.Text, out var lives) ? lives : matchLives,
                Costume = int.TryParse(slot.Costume.Text, out var costume) ? costume : -1
            };
        }

        private void SetEventPackMode(string? dir)
        {
            _eventPackDir = dir ?? "";
            if (_eventPackDir.Length == 0)
                _eventPackId = "";
            var editing = _eventPackDir.Length > 0;
            BtnCreateEvent.Visibility = editing ? Visibility.Collapsed : Visibility.Visible;
            BtnCreateTestEvent.Visibility = editing ? Visibility.Collapsed : Visibility.Visible;
            BtnSaveEventPack.Visibility = editing ? Visibility.Visible : Visibility.Collapsed;
            BtnTestEvent.Visibility = editing ? Visibility.Visible : Visibility.Collapsed;
        }

        private EventInfoDraft EventDraft()
        {
            var draft = new EventInfoDraft
            {
                Name = TxtEventName.Text,
                Description = TxtEventDesc.Text,
                Creator = new SettingsService().GetEventCreator(),
                ChooseCharacter = ChkEventChoose.IsChecked == true,
                StageBackground = PickId(CmbEventStageBg),
                Id = _eventPackDir.Length > 0 ? _eventPackId : "",
                PreviewPath = _eventPreviewPath
            };
            if (_eventSlots.Count > 0)
            {
                var slot = _eventSlots[0];
                var who = PickId(slot.Character);
                if (who.Length > 0 && !who.Equals("(player)", StringComparison.OrdinalIgnoreCase))
                {
                    draft.PreviewCharacter = who;
                    draft.PreviewCostume = int.TryParse(slot.Costume.Text, out var costume) ? costume : -1;
                }
            }
            return draft;
        }


        private void ShowFighterCount(int count)
        {
            if (_eventSlots.Count == 0)
                return;
            count = Math.Clamp(count, 1, _eventSlots.Count);
            _eventFighterShown = count;
            for (var i = 0; i < _eventSlots.Count; i++)
            {
                var show = i < count;
                _eventSlots[i].Row.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
                if (!show)
                    ClearFighter(_eventSlots[i]);
            }
        }

        private void TxtEventName_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_eventPreviewCustom || !IsLoaded)
                return;
            ShowDefaultPreview();
        }

        private void ShowDefaultPreview()
        {
            var title = string.IsNullOrWhiteSpace(TxtEventName.Text) ? "Event" : TxtEventName.Text.Trim();
            ImgEventPreview.Source = RenderPreview(title);
        }

        private void BtnEventMusicPreview_Click(object sender, RoutedEventArgs e)
        {
            var id = PickId(CmbEventMusic);
            if (string.IsNullOrEmpty(id))
            {
                MessageBox.Show("Pick a track.", "Music");
                return;
            }
            try
            {
                _musicLib ??= _musicCache.EnsureFastLibrary(_shell);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Music", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var song = _musicLib?.Songs?.FirstOrDefault(s => string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase));
            if (song == null)
            {
                MessageBox.Show("That track has no preview.", "Music");
                return;
            }
            if (PlayInManager == null)
            {
                MessageBox.Show("The mini player is not open.", "Music");
                return;
            }
            PlayInManager(new[] { song }, 0);
        }

        private void BtnCompileEvent_Click(object sender, RoutedEventArgs e) =>
            OpenCompileEvent();

        public void OpenCompileEvent()
        {
            _eventFilling = true;
            var packs = EventAuthorService.ListPacks(_shell);
            CmbCompilePack.ItemsSource = packs;
            CmbCompilePack.SelectedIndex = packs.Count > 0 ? 0 : -1;
            _eventFilling = false;
            var hasAny = packs.Count > 0;
            if (TxtCompileEmpty != null)
                TxtCompileEmpty.Visibility = hasAny ? Visibility.Collapsed : Visibility.Visible;
            if (BtnRunCompile != null)
                BtnRunCompile.IsEnabled = hasAny;
            if (BtnCompileTest != null)
                BtnCompileTest.IsEnabled = hasAny;
            Show("compile", "Compile an event");
        }

        private async void BtnCreateEvent_Click(object sender, RoutedEventArgs e) =>
            await CreateEventAsync(test: false);

        private async void BtnCreateTestEvent_Click(object sender, RoutedEventArgs e) =>
            await CreateEventAsync(test: true);

        private async Task CreateEventAsync(bool test)
        {
            var launcher = ResolveLauncher();
            try
            {
                if (CmbEventSource.SelectedItem is not EventSourceChoice source)
                {
                    MessageBox.Show("Pick an event.", "Events");
                    return;
                }
                var eventName = TxtEventName.Text.Trim();
                if (string.IsNullOrEmpty(EventAuthorService.SuggestId(eventName)))
                {
                    MessageBox.Show("Event name needs letters or numbers.", "Events");
                    return;
                }
                if (string.IsNullOrWhiteSpace(TxtEventDesc.Text))
                {
                    MessageBox.Show("Description is required.", "Events");
                    return;
                }
                if (EventNames.IsTaken(TakenEventNames(), eventName))
                {
                    MessageBox.Show("An event already uses that name.", "Events");
                    return;
                }
                if (string.IsNullOrWhiteSpace(_eventPreviewPath))
                    _eventPreviewPath = WriteNamedPreview(eventName);
                var draft = EventDraft();
                var script = CloneScript(draft);
                launcher?.LockForWork(true, "Creating and compiling event…");
                await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Render);
                var scriptPath = Path.Combine(Path.GetTempPath(), "ssf2mm-event-" + Guid.NewGuid().ToString("N") + ".as");
                File.WriteAllText(scriptPath, script);
                string dir;
                try
                {
                    dir = await Task.Run(() => EventAuthorService.CreateEvent(_shell, scriptPath, "", draft));
                }
                finally
                {
                    try { File.Delete(scriptPath); } catch { /* temp script */ }
                }
                Log("Created " + dir);
                Log("Compiling event…");
                var (ok, log) = await EventAuthorService.CompileAsync(dir);
                Log(log);
                RefreshHomeButtonStates();
                launcher?.LockForWork(false, "");
                if (!ok)
                {
                    MessageBox.Show("The event was written, and the compile failed.\n\n" + log,
                        "Events", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (!test)
                {
                    var open = MessageBox.Show("Event created and compiled!\n\n" + dir + "\n\nOpen event folder?",
                        "Events", MessageBoxButton.YesNo, MessageBoxImage.Information);
                    if (open == MessageBoxResult.Yes)
                        try { System.Diagnostics.Process.Start("explorer.exe", dir); } catch { }
                    return;
                }
                var id = EventAuthorService.PackEventId(dir);
                if (string.IsNullOrWhiteSpace(id))
                {
                    MessageBox.Show("The pack has no event id.", "Events");
                    return;
                }
                Log("Starting event " + id);
                ShellConfigureLaunchService.Launch(_shell, new LaunchConfigurePrefs
                {
                    StartingMenu = "events",
                    EventId = id
                });
            }
            catch (Exception ex)
            {
                Log(ex.Message);
                MessageBox.Show(ex.Message, "Events", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                launcher?.LockForWork(false, "");
            }
        }

        private void BtnEventPreview_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "PNG|*.png",
                Title = "Event preview"
            };
            if (dlg.ShowDialog() != true)
                return;
            _eventPreviewPath = dlg.FileName;
            _eventPreviewCustom = true;
            ImgEventPreview.Source = LoadFrozenImage(_eventPreviewPath);
        }

        private static BitmapImage LoadFrozenImage(string path)
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            image.DecodePixelWidth = 640;
            image.UriSource = new Uri(path);
            image.EndInit();
            image.Freeze();
            return image;
        }

        public void OnLeaveHosted()
        {
        }

        private static BitmapSource RenderPreview(string title)
        {
            const int w = 320;
            const int h = 180;
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                dc.DrawRectangle(new SolidColorBrush(System.Windows.Media.Color.FromRgb(20, 20, 28)), null, new Rect(0, 0, w, h));
                var text = new FormattedText(
                    string.IsNullOrWhiteSpace(title) ? "Event" : title,
                    System.Globalization.CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight,
                    new Typeface("Segoe UI"),
                    28,
                    Brushes.White,
                    1);
                dc.DrawText(text, new Point(16, (h - text.Height) / 2));
            }
            var bmp = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(visual);
            bmp.Freeze();
            return bmp;
        }

        private string WriteNamedPreview(string title)
        {
            var bmp = RenderPreview(title);
            var path = Path.Combine(Path.GetTempPath(), "ssf2mm-event-preview-" + Guid.NewGuid().ToString("N") + ".png");
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(bmp));
            using (var stream = File.Create(path))
                enc.Save(stream);
            ImgEventPreview.Source = LoadFrozenImage(path);
            return path;
        }

        private IEnumerable<string> TakenEventNames()
        {
            foreach (var ev in ShellConfigureLaunchService.ListEvents(_shell))
            {
                yield return ev.Label;
                yield return ev.Id;
            }
            var root = Path.Combine(_shell, "expansions", "events");
            if (!Directory.Exists(root))
                yield break;
            foreach (var dir in Directory.GetDirectories(root))
            {
                var folder = Path.GetFileName(dir);
                if (string.IsNullOrWhiteSpace(folder) || folder.StartsWith('_') || folder.StartsWith('.'))
                    continue;
                yield return folder;
                var infoPath = Path.Combine(dir, "info.json");
                if (!File.Exists(infoPath))
                    continue;
                JObject info;
                try { info = JObject.Parse(File.ReadAllText(infoPath)); }
                catch { continue; }
                var name = info["name"]?.ToString();
                if (!string.IsNullOrWhiteSpace(name))
                    yield return name;
                var id = info["id"]?.ToString();
                if (!string.IsNullOrWhiteSpace(id))
                    yield return id;
            }
        }

        private async Task OpenEventPack(EventSourceChoice pack)
        {
            await LoadRosterAsync();
            Show("newEvent", "Edit event");
            EventLoadOverlay.Visibility = Visibility.Visible;
            try
            {
                await Dispatcher.InvokeAsync(static () => { }, System.Windows.Threading.DispatcherPriority.Render);
                EnsureEventForm();
                var script = EventAuthorService.PackScript(pack.Path);
                if (script == null)
                    throw new FileNotFoundException("That pack has no event script.", pack.Path);
                Log("Reading " + pack.Label + "…");
                var packText = File.ReadAllText(script);
                RememberClone(packText);
                ApplyEventRecipe(_eventCloneRecipe!, pack.Label);
                var infoPath = Path.Combine(pack.Path, "info.json");
                if (File.Exists(infoPath))
                {
                    var info = JObject.Parse(File.ReadAllText(infoPath));
                    var name = info["name"]?.ToString();
                    if (!string.IsNullOrWhiteSpace(name))
                        TxtEventName.Text = name;
                    var description = info["description"]?.ToString();
                    if (description != null)
                        TxtEventDesc.Text = description;
                    ChoosePick(CmbEventStageBg, info["stageBackground"]?.ToString() ?? "");
                }
                _eventPackId = EventAuthorService.PackEventId(pack.Path);
                SetEventPackMode(pack.Path);
            }
            catch (Exception ex)
            {
                Log(ex.Message);
                MessageBox.Show(ex.Message, "Events", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                EventLoadOverlay.Visibility = Visibility.Collapsed;
            }
        }

        private async Task<(bool Ok, string Log)> SaveOpenPackAsync()
        {
            if (string.IsNullOrWhiteSpace(_eventPackDir))
                return (false, "Pick an event pack.");
            var script = EventAuthorService.PackScript(_eventPackDir);
            if (script == null)
                return (false, "That pack has no event script.");
            var draft = EventDraft();
            var className = Path.GetFileNameWithoutExtension(script);
            var source = CloneScript(draft);
            if (!source.Contains("class " + className))
            {
                var oldClass = System.Text.RegularExpressions.Regex.Match(source, @"class\s+(EventMode[A-Za-z0-9_]*)");
                if (oldClass.Success)
                    source = source.Replace(oldClass.Groups[1].Value, className);
            }
            EventAuthorService.UpdatePack(_eventPackDir, source, draft);
            Log("Compiling " + _eventPackDir + "…");
            return await EventAuthorService.CompileAsync(_eventPackDir);
        }

        private async void BtnSaveEventPack_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var (ok, log) = await SaveOpenPackAsync();
                Log(log);
                MessageBox.Show(ok ? "Compiled successfully." : "Compile failed. See the log.\n\n" + log,
                    "Events", MessageBoxButton.OK, ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                Log(ex.Message);
                MessageBox.Show(ex.Message, "Events", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnTestEvent_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var (ok, log) = await SaveOpenPackAsync();
                Log(log);
                if (!ok)
                {
                    MessageBox.Show("Compile failed. See the log.\n\n" + log, "Events", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                var id = EventAuthorService.PackEventId(_eventPackDir);
                if (string.IsNullOrWhiteSpace(id))
                {
                    MessageBox.Show("The pack has no event id.", "Events");
                    return;
                }
                Log("Starting event " + id);
                var prefs = new LaunchConfigurePrefs
                {
                    StartingMenu = "events",
                    EventId = id
                };
                ShellConfigureLaunchService.Launch(_shell, prefs);
            }
            catch (Exception ex)
            {
                Log(ex.Message);
                MessageBox.Show(ex.Message, "Events", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnCompileTest_Click(object sender, RoutedEventArgs e)
        {
            if (CmbCompilePack.SelectedItem is not EventSourceChoice pack)
            {
                MessageBox.Show("Pick an event pack.", "Compile an event");
                return;
            }
            var launcher = ResolveLauncher();
            launcher?.LockForWork(true, "Compiling " + pack.Label + "…");
            Log("Compiling " + pack.Label + "…");
            try
            {
                await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Render);
                var (ok, log) = await EventAuthorService.CompileAsync(pack.Path);
                Log(log);
                launcher?.LockForWork(false, "");
                if (!ok)
                {
                    MessageBox.Show("Compile failed. See the log.\n\n" + log, "Compile an event", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                var id = EventAuthorService.PackEventId(pack.Path);
                if (string.IsNullOrWhiteSpace(id))
                {
                    MessageBox.Show("The pack has no event id.", "Compile an event");
                    return;
                }
                Log("Starting event " + id);
                ShellConfigureLaunchService.Launch(_shell, new LaunchConfigurePrefs
                {
                    StartingMenu = "events",
                    EventId = id
                });
            }
            catch (Exception ex)
            {
                Log(ex.Message);
                MessageBox.Show(ex.Message, "Compile an event", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                launcher?.LockForWork(false, "");
            }
        }

        private async void BtnRunCompile_Click(object sender, RoutedEventArgs e)
        {
            if (CmbCompilePack.SelectedItem is not EventSourceChoice pack)
            {
                MessageBox.Show("Pick an event pack.", "Compile an event");
                return;
            }
            var launcher = ResolveLauncher();
            launcher?.LockForWork(true, "Compiling " + pack.Label + "…");
            Log("Compiling " + pack.Label + "…");
            try
            {
                await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Render);
                var (ok, log) = await EventAuthorService.CompileAsync(pack.Path);
                Log(log);
                launcher?.LockForWork(false, "");
                MessageBox.Show(ok ? "Compiled successfully." : "Compile failed. See the log.\n\n" + log,
                    "Compile an event", MessageBoxButton.OK, ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                Log(ex.Message);
                MessageBox.Show(ex.Message, "Compile an event", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                launcher?.LockForWork(false, "");
            }
        }

        private async void BtnMakeStage_Click(object sender, RoutedEventArgs e) =>
            await OpenCreateStageAsync();

        private bool _buddyIdEdited;
        private sealed record BuddySourceOption(string Label, string? SourceDir, string DefaultMode);

        private void BtnMakeBuddy_Click(object sender, RoutedEventArgs e)
        {
            var sources = new List<BuddySourceOption>
            {
                new("Blank template (built-in)", null, "ground")
            };
            var buddiesRoot = Path.Combine(_shell, "expansions", "buddies");
            if (Directory.Exists(buddiesRoot))
            {
                foreach (var dir in Directory.GetDirectories(buddiesRoot).OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase))
                {
                    var cfgPath = Path.Combine(dir, "buddy.json");
                    if (!File.Exists(cfgPath))
                        continue;
                    var label = Path.GetFileName(dir);
                    var mode = "ground";
                    try
                    {
                        var j = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(cfgPath));
                        var n = j["name"]?.ToString();
                        if (!string.IsNullOrWhiteSpace(n))
                            label = $"{n} ({Path.GetFileName(dir)})";
                        var m = j["mode"]?.ToString();
                        if (m is "ground" or "float" or "background")
                            mode = m;
                    }
                    catch { }
                    sources.Add(new BuddySourceOption(label, dir, mode));
                }
            }

            CmbBuddySource.ItemsSource = sources;
            CmbBuddySource.SelectedIndex = 0;

            CmbBuddyMode.ItemsSource = new[] { "ground", "float", "background" };
            CmbBuddyMode.SelectedItem = "ground";

            _buddyIdEdited = false;
            TxtBuddyDisplay.Text = "";
            TxtBuddyId.Text = "";
            TxtBuddyCreator.Text = Environment.UserName;

            Show("makeBuddy", "Create a buddy");
        }

        private void CmbBuddySource_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CmbBuddySource.SelectedItem is BuddySourceOption opt)
                CmbBuddyMode.SelectedItem = opt.DefaultMode;
        }

        private void TxtBuddyDisplay_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_buddyIdEdited)
                TxtBuddyId.Text = SuggestLinkage(TxtBuddyDisplay.Text).ToLowerInvariant();
        }

        private void TxtBuddyId_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (TxtBuddyId.IsKeyboardFocusWithin)
                _buddyIdEdited = true;
        }

        private void BtnCreateBuddyConfirm_Click(object sender, RoutedEventArgs e)
        {
            var displayName = (TxtBuddyDisplay.Text ?? "").Trim();
            if (string.IsNullOrWhiteSpace(displayName))
            {
                MessageBox.Show(this, "Please enter a display name for your buddy.", "Create a buddy", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var rawId = (TxtBuddyId.Text ?? "").Trim();
            var id = string.IsNullOrWhiteSpace(rawId)
                ? SuggestLinkage(displayName).ToLowerInvariant()
                : System.Text.RegularExpressions.Regex.Replace(rawId.ToLowerInvariant(), @"[^a-z0-9_]", "_").Trim('_');
            if (string.IsNullOrWhiteSpace(id))
            {
                MessageBox.Show(this, "Please enter a valid internal ID (letters, numbers, and underscores).", "Create a buddy", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var creator = (TxtBuddyCreator.Text ?? "").Trim();
            if (string.IsNullOrWhiteSpace(creator))
                creator = Environment.UserName;

            var mode = CmbBuddyMode.SelectedItem as string ?? "ground";
            var buddiesRoot = Path.Combine(_shell, "expansions", "buddies");
            Directory.CreateDirectory(buddiesRoot);
            var dir = Path.Combine(buddiesRoot, id);
            if (Directory.Exists(dir))
            {
                MessageBox.Show(this, $"A buddy with internal ID '{id}' already exists at:\n{dir}\n\nChoose a different Internal ID.", "Create a buddy", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var selectedSource = CmbBuddySource.SelectedItem as BuddySourceOption;
            if (selectedSource?.SourceDir is string srcDir && Directory.Exists(srcDir))
            {
                CopyDirectoryRecursive(srcDir, dir);
                var cfgPath = Path.Combine(dir, "buddy.json");
                var json = File.Exists(cfgPath)
                    ? Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(cfgPath))
                    : new Newtonsoft.Json.Linq.JObject();
                json["id"] = id;
                json["name"] = displayName;
                json["author"] = creator;
                json["mode"] = mode;
                if (json["sounds"] is not Newtonsoft.Json.Linq.JObject)
                    json["sounds"] = new Newtonsoft.Json.Linq.JObject();
                File.WriteAllText(cfgPath, json.ToString(Newtonsoft.Json.Formatting.Indented));
            }
            else
            {
                CreateBlankBuddyTemplate(dir, id, displayName, creator, mode);
            }

            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", dir) { UseShellExecute = true }); } catch { }
            MessageBox.Show(
                this,
                $"Created buddy '{displayName}' ({id}) by {creator} at:\n{dir}\n\nOpen the + icon on your Character Select HUD in-game to test it!",
                "Create a buddy",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            Show("home", "Make Mods");
        }

        private static void CopyDirectoryRecursive(string srcDir, string dstDir)
        {
            Directory.CreateDirectory(dstDir);
            foreach (var file in Directory.GetFiles(srcDir))
                File.Copy(file, Path.Combine(dstDir, Path.GetFileName(file)), overwrite: true);
            foreach (var sub in Directory.GetDirectories(srcDir))
                CopyDirectoryRecursive(sub, Path.Combine(dstDir, Path.GetFileName(sub)));
        }

        private static void CreateBlankBuddyTemplate(string dir, string id, string displayName, string creator, string mode)
        {
            var spritesDir = Path.Combine(dir, "sprites");
            var soundsDir = Path.Combine(dir, "sounds");
            Directory.CreateDirectory(spritesDir);
            Directory.CreateDirectory(soundsDir);

            using (var iconBmp = new System.Drawing.Bitmap(32, 32))
            using (var g = System.Drawing.Graphics.FromImage(iconBmp))
            {
                g.Clear(System.Drawing.Color.Transparent);
                using var bodyBrush = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(255, 235, 185, 52));
                using var eyeBrush = new System.Drawing.SolidBrush(System.Drawing.Color.Black);
                g.FillEllipse(bodyBrush, 4, 4, 24, 24);
                g.FillEllipse(eyeBrush, 10, 12, 3, 4);
                g.FillEllipse(eyeBrush, 19, 12, 3, 4);
                iconBmp.Save(Path.Combine(dir, "icon.png"));
            }

            var animSpecs = new (string Key, string File, int Ticks, System.Drawing.Color Color)[]
            {
                ("idle", "idle_strip4.png", 5, System.Drawing.Color.FromArgb(255, 235, 185, 52)),
                ("run", "run_strip4.png", 4, System.Drawing.Color.FromArgb(255, 245, 200, 66)),
                ("wait", "wait_strip4.png", 6, System.Drawing.Color.FromArgb(255, 210, 170, 72)),
                ("turn", "turn_strip4.png", 3, System.Drawing.Color.FromArgb(255, 235, 165, 52)),
                ("taunt", "taunt_strip4.png", 5, System.Drawing.Color.FromArgb(255, 120, 215, 130)),
                ("ledge", "ledge_strip4.png", 5, System.Drawing.Color.FromArgb(255, 235, 145, 82)),
                ("happy", "happy_strip4.png", 4, System.Drawing.Color.FromArgb(255, 100, 225, 180)),
                ("sad", "sad_strip4.png", 6, System.Drawing.Color.FromArgb(255, 130, 165, 230))
            };

            var animationsObj = new Newtonsoft.Json.Linq.JObject();
            foreach (var spec in animSpecs)
            {
                using var stripBmp = new System.Drawing.Bitmap(128, 32);
                using var g = System.Drawing.Graphics.FromImage(stripBmp);
                g.Clear(System.Drawing.Color.Transparent);
                for (var f = 0; f < 4; f++)
                {
                    var dy = (f % 2 == 1) ? -2 : 0;
                    using var b = new System.Drawing.SolidBrush(spec.Color);
                    using var eBrush = new System.Drawing.SolidBrush(System.Drawing.Color.Black);
                    g.FillEllipse(b, f * 32 + 4, 4 + dy, 24, 24);
                    g.FillEllipse(eBrush, f * 32 + 10, 12 + dy, 3, 4);
                    g.FillEllipse(eBrush, f * 32 + 19, 12 + dy, 3, 4);
                }
                stripBmp.Save(Path.Combine(spritesDir, spec.File));
                animationsObj[spec.Key] = new Newtonsoft.Json.Linq.JObject
                {
                    ["file"] = "sprites/" + spec.File,
                    ["frames"] = 4,
                    ["fw"] = 32,
                    ["fh"] = 32,
                    ["ox"] = 16,
                    ["oy"] = 28,
                    ["start"] = 0,
                    ["end"] = 4,
                    ["ticks"] = spec.Ticks
                };
            }

            var silentMp3 = BuildSilentMp3Bytes(10);
            var soundFiles = new[] { "intro", "happy", "sad" };
            var soundsObj = new Newtonsoft.Json.Linq.JObject();
            foreach (var role in soundFiles)
            {
                File.WriteAllBytes(Path.Combine(soundsDir, role + ".mp3"), silentMp3);
                soundsObj[role] = "sounds/" + role + ".mp3";
            }

            var json = new Newtonsoft.Json.Linq.JObject
            {
                ["id"] = id,
                ["name"] = displayName,
                ["author"] = creator,
                ["mode"] = mode,
                ["scale"] = 1.0,
                ["animations"] = animationsObj,
                ["sounds"] = soundsObj
            };
            File.WriteAllText(Path.Combine(dir, "buddy.json"), json.ToString(Newtonsoft.Json.Formatting.Indented));
            File.WriteAllText(Path.Combine(dir, "README.txt"),
                "Edit icon.png (32x32), sprites/*_strip4.png, sounds/*.mp3, and buddy.json.\n" +
                "mode: \"ground\" (walks on stage), \"float\" (flies behind fighter), or \"background\" (stays in stage background).\n" +
                "Animations: idle, run, wait, turn, taunt, ledge, happy, sad.\n" +
                "Sounds: sounds/intro.mp3, sounds/happy.mp3, sounds/sad.mp3.\n");
        }

        private static byte[] BuildSilentMp3Bytes(int frameCount)
        {
            // MPEG-1 Layer III, 128 kbps, 44100 Hz, mono/stereo silent frames (417 bytes per frame)
            const int frameSize = 417;
            var bytes = new byte[frameCount * frameSize];
            for (var i = 0; i < frameCount; i++)
            {
                var off = i * frameSize;
                bytes[off] = 0xFF;
                bytes[off + 1] = 0xFB;
                bytes[off + 2] = 0x90;
                bytes[off + 3] = 0x00;
            }
            return bytes;
        }

        public async Task OpenCreateStageAsync()
        {
            TxtStageDisplay.Text = "";
            TxtStageLinkage.Text = "";
            _stageLinkageEdited = false;
            _lastCreatedStageFolder = "";
            _lastCreatedStageId = "";
            _lastCreatedStageDisplay = "";
            _lastCreatedStagePeptideProject = null;
            if (_cachedStages != null)
            {
                CmbStageSource.ItemsSource = _cachedStages;
                if (CmbStageSource.Items.Count > 0 && CmbStageSource.SelectedIndex < 0)
                    CmbStageSource.SelectedIndex = 0;
            }
            Show("makeStage", "Create a stage");
            RefreshStageNameClash();
            if (_cachedStages == null)
            {
                await LoadRosterAsync();
                if (_panel == "makeStage")
                {
                    CmbStageSource.ItemsSource = _cachedStages ?? new List<ShellRosterCharacter>();
                    if (CmbStageSource.Items.Count > 0) CmbStageSource.SelectedIndex = 0;
                    RefreshStageNameClash();
                }
            }
        }

        private void BtnStageBackground_Click(object sender, RoutedEventArgs e) =>
            OpenStageBackgroundFolder();

        public void OpenStageBackgroundFolder()
        {
            try
            {
                var dir = StageBackgroundStore.EnsureFolder(_shell);
                Log("Opening stage background folder: " + dir);
                System.Diagnostics.Process.Start("explorer.exe", dir);
            }
            catch (Exception ex)
            {
                Log(ex.Message);
                MessageBox.Show(ex.Message, "Open stage background folder", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnMakeCharacter_Click(object sender, RoutedEventArgs e)
        {
            await OpenCreateCharacterAsync();
        }

        public async Task OpenCreateCharacterAsync()
        {
            TxtCharDisplay.Text = "";
            TxtCharLinkage.Text = "";
            _charLinkageEdited = false;
            _lastCreatedCharFolder = "";
            _lastCreatedCharId = "";
            _lastCreatedCharDisplay = "";
            _lastCreatedCharPeptideProject = null;
            if (_cachedChars != null)
            {
                CmbCharSource.ItemsSource = _cachedChars;
                if (CmbCharSource.Items.Count > 0 && CmbCharSource.SelectedIndex < 0)
                    CmbCharSource.SelectedIndex = 0;
            }
            Show("makeCharacter", "Create a character");
            RefreshCharNameClash();
            if (_cachedChars == null)
            {
                await LoadRosterAsync();
                if (_panel == "makeCharacter")
                {
                    CmbCharSource.ItemsSource = _cachedChars ?? new List<ShellRosterCharacter>();
                    if (CmbCharSource.Items.Count > 0) CmbCharSource.SelectedIndex = 0;
                    RefreshCharNameClash();
                }
            }
        }

        private async void BtnRunMakeStage_Click(object sender, RoutedEventArgs e)
        {
            if (CmbStageSource.SelectedItem is not ShellRosterCharacter stage) return;
            if (string.IsNullOrWhiteSpace(TxtStageDisplay.Text) && string.IsNullOrWhiteSpace(TxtStageLinkage.Text))
            {
                MessageBox.Show("Enter a display name for your stage.", "Create a stage", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            RefreshStageNameClash();
            var clash = StageNameClash();
            if (!string.IsNullOrWhiteSpace(clash))
            {
                MessageBox.Show(clash, "Create a stage", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var setupPeptide = ChkStageSetupPeptide?.IsChecked == true;
            if (setupPeptide)
            {
                setupPeptide = await EnsurePeptideReadyWithPromptAsync(checkUpdateIfInstalled: true, default);
            }

            var launcher = ResolveLauncher();
            using var cts = new System.Threading.CancellationTokenSource();
            var ct = cts.Token;
            string? createdFolder = null;
            launcher?.LockForWork(true, "Creating stage…", onCancel: () => cts.Cancel(), initialFraction: 0.0);
            try
            {
                await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Render);
                var sourceId = stage.Id;
                var display = TxtStageDisplay.Text;
                var linkage = TxtStageLinkage.Text;
                var shown = string.IsNullOrWhiteSpace(display) ? linkage.Trim() : display.Trim();
                var newId = ShellCharacterCloneService.PreferredLinkage(shown, linkage);
                var folderName = ShellCharacterCloneService.ImportFolderName(shown, newId);
                var folderCandidate = Path.Combine(ShellWorkspaceService.StageExpansionsDirectory(_shell), folderName);
                var existedBefore = Directory.Exists(folderCandidate);

                var tracker = new CharacterCreateProgressTracker((label, frac) =>
                    launcher?.UpdateBusyProgress(label, frac));

                var cloneProgress = new Progress<string>(line =>
                {
                    Log(line);
                    tracker.ReportCloneMessage(line);
                });
                var flaProgress = new Progress<string>(line =>
                {
                    Log(line);
                    tracker.ReportFlaMessage(line);
                });
                var extractProgress = new Progress<string>(line =>
                {
                    Log(line);
                    var (_, softFrac, _, _, _) = SoftExtractService.TryReadProgress(_shell);
                    tracker.ReportExtractMessage(line, softFrac);
                });

                Log("Creating stage…");
                // Always keep source preview if available, then always export FLA + extract stage preview if missing.
                var dest = await Task.Run(() => _stages.CloneIntoShellAsync(
                    _shell, sourceId, display, linkage, null, cloneProgress,
                    ct, skipFla: true, keepSourcePreview: true), ct);
                if (!existedBefore)
                    createdFolder = dest;
                ct.ThrowIfCancellationRequested();

                var folderLeaf = Path.GetFileName(dest.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                var swfDest = Path.Combine(dest, folderLeaf + ".swf");
                var hasPreview = File.Exists(Path.Combine(dest, "stagepreview.png"));

                tracker.BeginParallelPhase();
                Log(hasPreview
                    ? "Exporting stage FLA…"
                    : "Exporting stage FLA and extracting stage preview in parallel…");

                var flaTask = Task.Run(async () =>
                {
                    var fla = await _stages.ExportStageFlaAsync(swfDest, dest, newId, flaProgress, ct);
                    tracker.MarkFlaComplete();
                    return fla;
                }, ct);

                var extractTask = Task.Run(async () =>
                {
                    try
                    {
                        if (!hasPreview)
                        {
                            await SoftExtractService.RunAsync(
                                _shell,
                                new[] { (OneClickKind.Stage, folderLeaf) },
                                extractProgress,
                                ct);
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception extractEx)
                    {
                        Log("Stage preview extraction skipped: " + extractEx.Message);
                    }
                    finally
                    {
                        if (!ct.IsCancellationRequested)
                            tracker.MarkExtractComplete();
                    }
                }, ct);

                await Task.WhenAll(flaTask, extractTask);
                ct.ThrowIfCancellationRequested();
                tracker.Complete();

                _lastCreatedStageFolder = dest;
                _lastCreatedStageId = newId;
                _lastCreatedStageDisplay = string.IsNullOrWhiteSpace(display) ? newId : display.Trim();
                _lastCreatedStagePeptideProject = null;
                if (setupPeptide)
                {
                    try
                    {
                        launcher?.UpdateBusyProgress("Setting up Peptide project…", 0.96);
                        var pepOut = PeptideSetup.ProjectOutputDirectory(_shell, "stage", folderLeaf);
                        var pepProg = new Progress<string>(line => Log("[Peptide] " + line));
                        _lastCreatedStagePeptideProject = await PeptideSetup.ImportToPeptideProjectAsync(
                            _shell, swfDest, pepOut, newId, _lastCreatedStageDisplay, pepProg, ct,
                            linkExportToModFolder: dest);
                        Log("Peptide project ready: " + _lastCreatedStagePeptideProject);
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception pepEx)
                    {
                        Log("Peptide setup failed: " + pepEx.Message);
                        MessageBox.Show(
                            "The stage was created, but setting up the Peptide project failed:\n\n" + pepEx.Message,
                            "Peptide (Experimental)", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                if (BtnMakeStageOpenPeptide != null)
                    BtnMakeStageOpenPeptide.Visibility = string.IsNullOrWhiteSpace(_lastCreatedStagePeptideProject)
                        ? Visibility.Collapsed : Visibility.Visible;
                InvalidateRosterCache();
                if (TxtMakeStageDoneTitle != null)
                    TxtMakeStageDoneTitle.Text = $"{_lastCreatedStageDisplay} is ready!";
                if (TxtMakeStageDonePath != null)
                    TxtMakeStageDonePath.Text = $"{newId}  •  {dest}";
                Log("Done! Ready to edit in " + dest);
                Show("makeStageDone", "Stage created");
                if (!string.IsNullOrWhiteSpace(_lastCreatedStagePeptideProject))
                {
                    try { PeptideSetup.LaunchPeptide(_shell, _lastCreatedStagePeptideProject); }
                    catch (Exception launchEx) { Log("Could not launch Peptide: " + launchEx.Message); }
                }
            }
            catch (OperationCanceledException)
            {
                Log("Stage creation canceled.");
                if (!string.IsNullOrWhiteSpace(createdFolder) && Directory.Exists(createdFolder))
                {
                    try { Directory.Delete(createdFolder, recursive: true); }
                    catch { /* best-effort cleanup */ }
                }
                InvalidateRosterCache();
            }
            catch (Exception ex)
            {
                Log(ex.Message);
                MessageBox.Show(ex.Message, "Create a stage", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                launcher?.LockForWork(false, "");
            }
        }

        private void BtnMakeStageOpenFolder_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_lastCreatedStageFolder) || !Directory.Exists(_lastCreatedStageFolder))
                return;
            try { System.Diagnostics.Process.Start("explorer.exe", _lastCreatedStageFolder); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Open mod folder", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        private void BtnMakeStageTestInGame_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ShellDirectLaunchService.LaunchStageTest(_shell, _lastCreatedStageId);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Test in-game", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnMakeStageCloneAnother_Click(object sender, RoutedEventArgs e)
        {
            await OpenCreateStageAsync();
        }

        private async void BtnRunMakeCharacter_Click(object sender, RoutedEventArgs e)
        {
            if (CmbCharSource.SelectedItem is not ShellRosterCharacter fighter) return;
            if (string.IsNullOrWhiteSpace(TxtCharDisplay.Text) && string.IsNullOrWhiteSpace(TxtCharLinkage.Text))
            {
                MessageBox.Show("Enter a display name for your character.", "Create a character", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            RefreshCharNameClash();
            var clash = CharNameClash();
            if (!string.IsNullOrWhiteSpace(clash))
            {
                MessageBox.Show(clash, "Create a character", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var setupPeptide = ChkCharSetupPeptide?.IsChecked == true;
            if (setupPeptide)
            {
                setupPeptide = await EnsurePeptideReadyWithPromptAsync(checkUpdateIfInstalled: true, default);
            }
            var launcher = ResolveLauncher();
            using var cts = new System.Threading.CancellationTokenSource();
            var ct = cts.Token;
            string? createdFolder = null;
            launcher?.LockForWork(true, "Creating character…", onCancel: () => cts.Cancel(), initialFraction: 0.0);
            try
            {
                // Let WPF paint the busy overlay before background work begins.
                await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.Render);
                var sourceId = fighter.Id;
                var linkage = TxtCharLinkage.Text;
                var display = TxtCharDisplay.Text;
                var folderCandidate = Path.Combine(
                    ShellWorkspaceService.ExpansionsDirectory(_shell),
                    !string.IsNullOrWhiteSpace(linkage)
                        ? CharacterCloneService.SanitizeExpansionFolderName(linkage)
                        : ShellCharacterCloneService.ExpansionFolderName(display, linkage));
                var existedBefore = Directory.Exists(folderCandidate);

                var tracker = new CharacterCreateProgressTracker((label, frac) =>
                    launcher?.UpdateBusyProgress(label, frac));

                var cloneProgress = new Progress<string>(line =>
                {
                    Log(line);
                    tracker.ReportCloneMessage(line);
                });
                var flaProgress = new Progress<string>(line =>
                {
                    Log(line);
                    tracker.ReportFlaMessage(line);
                });
                var extractProgress = new Progress<string>(line =>
                {
                    Log(line);
                    var (_, softFrac, _, _, _) = SoftExtractService.TryReadProgress(_shell);
                    tracker.ReportExtractMessage(line, softFrac);
                });

                Log("Creating character…");
                // Build fighter SWF + info.json + costumes.json + announcer.mp3 first,
                // then export the FLA (writes FLA\) and run SSF2 soft extract (writes assets\) concurrently.
                var result = await Task.Run(() => _characters.CloneIntoShellAsync(
                    _shell, sourceId, linkage, display,
                    null, cloneProgress, ct, linkage, skipFla: true, keepOldAssets: false), ct);
                if (!existedBefore)
                    createdFolder = result.ExpansionFolder;
                ct.ThrowIfCancellationRequested();

                var newId = Path.GetFileNameWithoutExtension(result.FighterSwfPath);
                var folderLeaf = Path.GetFileName(result.ExpansionFolder);
                tracker.BeginParallelPhase();
                Log("Exporting FLA and extracting CSS portraits in parallel…");
                var flaTask = Task.Run(async () =>
                {
                    var fla = await _characters.ExportCharacterFlaAsync(
                        result.FighterSwfPath, result.ExpansionFolder, newId, null, flaProgress, ct);
                    tracker.MarkFlaComplete();
                    return fla;
                }, ct);
                var extractTask = Task.Run(async () =>
                {
                    try
                    {
                        await SoftExtractService.RunAsync(
                            _shell,
                            new[] { (OneClickKind.Character, folderLeaf) },
                            extractProgress,
                            ct);
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception extractEx)
                    {
                        Log("Asset extraction skipped: " + extractEx.Message);
                    }
                    finally
                    {
                        if (!ct.IsCancellationRequested)
                            tracker.MarkExtractComplete();
                    }
                }, ct);
                await Task.WhenAll(flaTask, extractTask);
                ct.ThrowIfCancellationRequested();
                result.FlaPath = await flaTask;
                tracker.Complete();

                _lastCreatedCharFolder = result.ExpansionFolder;
                _lastCreatedCharId = newId;
                _lastCreatedCharDisplay = string.IsNullOrWhiteSpace(display) ? newId : display.Trim();
                _lastCreatedCharPeptideProject = null;
                if (setupPeptide)
                {
                    try
                    {
                        launcher?.UpdateBusyProgress("Setting up Peptide project…", 0.96);
                        var pepOut = PeptideSetup.ProjectOutputDirectory(_shell, "character", folderLeaf);
                        var pepProg = new Progress<string>(line => Log("[Peptide] " + line));
                        _lastCreatedCharPeptideProject = await PeptideSetup.ImportToPeptideProjectAsync(
                            _shell, result.FighterSwfPath, pepOut, newId, _lastCreatedCharDisplay, pepProg, ct,
                            linkExportToModFolder: result.ExpansionFolder);
                        Log("Peptide project ready: " + _lastCreatedCharPeptideProject);
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception pepEx)
                    {
                        Log("Peptide setup failed: " + pepEx.Message);
                        MessageBox.Show(
                            "The character was created, but setting up the Peptide project failed:\n\n" + pepEx.Message,
                            "Peptide (Experimental)", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                if (BtnMakeCharOpenPeptide != null)
                    BtnMakeCharOpenPeptide.Visibility = string.IsNullOrWhiteSpace(_lastCreatedCharPeptideProject)
                        ? Visibility.Collapsed : Visibility.Visible;
                InvalidateRosterCache();
                if (TxtMakeCharDoneTitle != null)
                    TxtMakeCharDoneTitle.Text = $"{_lastCreatedCharDisplay} is ready!";
                if (TxtMakeCharDonePath != null)
                    TxtMakeCharDonePath.Text = $"{newId}  •  {result.ExpansionFolder}";
                Log("Done! Ready to edit in " + result.ExpansionFolder);
                Show("makeCharacterDone", "Character created");
                if (!string.IsNullOrWhiteSpace(_lastCreatedCharPeptideProject))
                {
                    try { PeptideSetup.LaunchPeptide(_shell, _lastCreatedCharPeptideProject); }
                    catch (Exception launchEx) { Log("Could not launch Peptide: " + launchEx.Message); }
                }
            }
            catch (OperationCanceledException)
            {
                Log("Character creation canceled.");
                if (!string.IsNullOrWhiteSpace(createdFolder) && Directory.Exists(createdFolder))
                {
                    try { Directory.Delete(createdFolder, recursive: true); }
                    catch { /* best-effort cleanup of half-created folder */ }
                    try { Services.RosterScale.RosterIndexService.RebuildFromFolders(_shell); }
                    catch { /* ignore */ }
                }
                InvalidateRosterCache();
            }
            catch (Exception ex)
            {
                Log(ex.Message);
                MessageBox.Show(ex.Message, "Create a character", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                launcher?.LockForWork(false, "");
            }
        }

        private void BtnMakeCharOpenFolder_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_lastCreatedCharFolder) || !Directory.Exists(_lastCreatedCharFolder))
                return;
            try { System.Diagnostics.Process.Start("explorer.exe", _lastCreatedCharFolder); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Open mod folder", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        private void BtnMakeCharTestInGame_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ShellDirectLaunchService.LaunchTrainingTest(_shell, _lastCreatedCharId);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Test in-game", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnMakeCharCloneAnother_Click(object sender, RoutedEventArgs e)
        {
            await OpenCreateCharacterAsync();
        }

        private void BtnMakeCharExit_Click(object sender, RoutedEventArgs e)
        {
            Show("home", "Make Mods");
        }

        private void BtnImportStage_Click(object sender, RoutedEventArgs e)
        {
            Show("importStage", "Import a stage");
        }

        private void BtnImportCharacter_Click(object sender, RoutedEventArgs e)
        {
            Show("importCharacter", "Import a character");
        }

        private void BtnClearImportStage_Click(object sender, RoutedEventArgs e)
        {
            _importStagePending.Clear();
            RefreshImportStagePending();
            if (TxtImportStageError != null)
            {
                TxtImportStageError.Text = "";
                TxtImportStageError.Visibility = Visibility.Collapsed;
            }
        }

        private void BtnClearImportChar_Click(object sender, RoutedEventArgs e)
        {
            _importCharPending.Clear();
            RefreshImportCharPending();
            if (TxtImportCharError != null)
            {
                TxtImportCharError.Text = "";
                TxtImportCharError.Visibility = Visibility.Collapsed;
            }
        }

        private LauncherWindow? ResolveLauncher() =>
            Window.GetWindow(this) as LauncherWindow
            ?? System.Windows.Application.Current?.Windows.OfType<LauncherWindow>().FirstOrDefault();

        private async void BtnBrowseStageFile_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Stage files (SSF2, Crusade .bin/.zip/.rar, or archives)",
                Filter = "Stage files (*.swf;*.ssf;*.bin;*.zip;*.rar;*.7z)|*.swf;*.ssf;*.bin;*.zip;*.rar;*.7z",
                Multiselect = true
            };
            if (dlg.ShowDialog() != true)
                return;
            var swfs = new List<string>();
            var external = new List<string>();
            foreach (var p in dlg.FileNames)
            {
                var ext = Path.GetExtension(p).ToLowerInvariant();
                if (ext is ".swf" or ".ssf")
                    swfs.Add(p);
                else
                    external.Add(p);
            }
            if (swfs.Count > 0)
                await AddImportStagePathsAsync(ShellCharacterCloneService.SelectedImportPaths(swfs));
            foreach (var extPath in external)
            {
                var launcher = ResolveLauncher();
                if (launcher == null)
                {
                    MessageBox.Show("Open Make Mods from the launcher to import external stage archives.", "Import a stage",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    break;
                }
                var receipt = await Task.Run(() => OneClickReceive.ClassifyArchive(extPath));
                try
                {
                    if (receipt.Items.Count == 0)
                    {
                        MessageBox.Show(Path.GetFileName(extPath) + " did not contain a recognized stage.", "Import a stage",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                        continue;
                    }
                    await launcher.SoftInstallAndKeepAsync(receipt, "Import Stage");
                }
                finally
                {
                    receipt.Cleanup();
                }
            }
        }

        private async void BtnBrowseStageFolder_Click(object sender, RoutedEventArgs e)
        {
            using var browse = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "Stage folder (game install or loose SWFs)",
                ShowNewFolderButton = false
            };
            if (browse.ShowDialog() != System.Windows.Forms.DialogResult.OK)
                return;
            var folder = browse.SelectedPath;
            try
            {
                System.Windows.Input.Mouse.OverrideCursor = System.Windows.Input.Cursors.Wait;
                var kind = BuilderImportService.Detect(folder);
                if (kind != null)
                {
                    var match = BuilderImportService.Match(folder, kind.Value)
                                ?? new BuilderMatch { Kind = kind.Value, Root = folder };
                    var files = await Task.Run(() => BuilderImportService.List(match, characters: false));
                    if (files.Count == 0)
                    {
                        MessageBox.Show("No stages were found in that " + BuilderImportService.Label(kind.Value) + " folder.",
                            "Import a stage", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    var title = "Import stages from " + BuilderImportService.Label(kind.Value);
                    var pick = new BuilderPickWindow(files, title,
                        "Check the stages to import. " + files.Count + " found.");
                    var owner = KeepCloneAssetsWindow.PickOwner(this, System.Windows.Application.Current?.Windows);
                    if (owner != null) pick.Owner = owner;
                    else pick.WindowStartupLocation = WindowStartupLocation.CenterScreen;
                    if (pick.ShowDialog() != true)
                        return;
                    await AddImportStageBuilderFilesAsync(pick.Selected().ToList());
                    return;
                }

                var loose = Directory.GetFiles(folder, "*.*")
                    .Where(p =>
                    {
                        var ext = Path.GetExtension(p);
                        return ext.Equals(".swf", StringComparison.OrdinalIgnoreCase)
                               || ext.Equals(".ssf", StringComparison.OrdinalIgnoreCase);
                    })
                    .ToList();
                if (loose.Count == 0)
                {
                    var extReceipt = await Task.Run(() => OneClickReceive.ClassifyDirectory(folder));
                    if (extReceipt.Items.Any(i => i.Kind == OneClickKind.Stage))
                    {
                        var launcher = ResolveLauncher();
                        if (launcher == null)
                        {
                            MessageBox.Show("Open Make Mods from the launcher to import external stage folders.", "Import a stage",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                        await launcher.SoftInstallAndKeepAsync(extReceipt, "Import Stage");
                        return;
                    }
                    MessageBox.Show(
                        "That folder is not a known game install and has no .swf / .ssf or supported external stage files.",
                        "Import a stage", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                await AddImportStagePathsAsync(ShellCharacterCloneService.SelectedImportPaths(loose));
            }
            finally
            {
                System.Windows.Input.Mouse.OverrideCursor = null;
            }
        }

        private async Task AddImportStagePathsAsync(IReadOnlyList<string> paths)
        {
            var errors = new List<string>();
            foreach (var path in paths)
            {
                if (!File.Exists(path))
                    continue;
                if (_importStagePending.Any(r => r.Path.Equals(path, StringComparison.OrdinalIgnoreCase)))
                    continue;
                try
                {
                    var bytes = SwfPackage.ToSwf(await File.ReadAllBytesAsync(path));
                    if (!SwfPackage.IsStage(bytes))
                    {
                        errors.Add(Path.GetFileName(path) + " is not a stage.");
                        continue;
                    }
                    var (linkage, display) = ShellStageCloneService.ReadStageImportIdentity(bytes);
                    if (string.IsNullOrWhiteSpace(linkage))
                    {
                        errors.Add(Path.GetFileName(path) + ": could not read identity.");
                        continue;
                    }
                    var hasExplicit = !string.IsNullOrWhiteSpace(display)
                        && !display!.Trim().Equals(linkage, StringComparison.OrdinalIgnoreCase);
                    var shown = hasExplicit ? display!.Trim() : "";
                    _importStagePending.Add(new ImportStagePendingRow(
                        path, Path.GetFileName(path), shown, linkage!, hasExplicit));
                }
                catch (Exception ex)
                {
                    errors.Add(Path.GetFileName(path) + ": " + ex.Message);
                }
            }
            RefreshImportStagePending();
            if (errors.Count > 0)
            {
                TxtImportStageError.Text = string.Join(Environment.NewLine, errors);
                TxtImportStageError.Visibility = Visibility.Visible;
            }
            else
            {
                TxtImportStageError.Text = "";
                TxtImportStageError.Visibility = Visibility.Collapsed;
            }
        }

        private Task AddImportStageBuilderFilesAsync(IReadOnlyList<BuilderFile> files)
        {
            foreach (var file in files)
            {
                if (!File.Exists(file.Path))
                    continue;
                if (_importStagePending.Any(r => r.Path.Equals(file.Path, StringComparison.OrdinalIgnoreCase)))
                    continue;
                var hasExplicit = !string.IsNullOrWhiteSpace(file.DisplayName)
                    && !file.DisplayName.Trim().Equals(file.Id, StringComparison.OrdinalIgnoreCase);
                var shown = hasExplicit ? file.DisplayName.Trim() : "";
                _importStagePending.Add(new ImportStagePendingRow(
                    file.Path, Path.GetFileName(file.Path), shown, file.Id, hasExplicit));
            }
            RefreshImportStagePending();
            TxtImportStageError.Visibility = Visibility.Collapsed;
            return Task.CompletedTask;
        }

        private void RefreshImportStagePending()
        {
            LstImportStagePending.ItemsSource = null;
            LstImportStagePending.ItemsSource = _importStagePending.ToList();
        }

        private async void BtnBrowseCharacterFile_Click(object sender, RoutedEventArgs e)
        {
            var paths = PickSwfs("Character files");
            if (paths == null)
                return;
            await AddImportCharPathsAsync(ShellCharacterCloneService.SelectedImportPaths(paths));
        }

        private async void BtnBrowseCharacterFolder_Click(object sender, RoutedEventArgs e)
        {
            using var browse = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "Character folder (game install or loose SWFs)",
                ShowNewFolderButton = false
            };
            if (browse.ShowDialog() != System.Windows.Forms.DialogResult.OK)
                return;
            var folder = browse.SelectedPath;
            try
            {
                System.Windows.Input.Mouse.OverrideCursor = System.Windows.Input.Cursors.Wait;
                var kind = BuilderImportService.Detect(folder);
                if (kind != null)
                {
                    var match = BuilderImportService.Match(folder, kind.Value)
                                ?? new BuilderMatch { Kind = kind.Value, Root = folder };
                    var files = await Task.Run(() => BuilderImportService.List(match, characters: true));
                    if (files.Count == 0)
                    {
                        MessageBox.Show("No characters were found in that " + BuilderImportService.Label(kind.Value) + " folder.",
                            "Import a character", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    var title = "Import characters from " + BuilderImportService.Label(kind.Value);
                    var pick = new BuilderPickWindow(files, title,
                        "Check the characters to import. " + files.Count + " found.");
                    var owner = KeepCloneAssetsWindow.PickOwner(this, System.Windows.Application.Current?.Windows);
                    if (owner != null) pick.Owner = owner;
                    else pick.WindowStartupLocation = WindowStartupLocation.CenterScreen;
                    if (pick.ShowDialog() != true)
                        return;
                    await AddImportCharBuilderFilesAsync(pick.Selected().ToList());
                    return;
                }

                var loose = Directory.GetFiles(folder, "*.*")
                    .Where(p =>
                    {
                        var ext = Path.GetExtension(p);
                        return ext.Equals(".swf", StringComparison.OrdinalIgnoreCase)
                               || ext.Equals(".ssf", StringComparison.OrdinalIgnoreCase);
                    })
                    .ToList();
                if (loose.Count == 0)
                {
                    MessageBox.Show(
                        "That folder is not a known game install and has no .swf / .ssf files.",
                        "Import a character", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                await AddImportCharPathsAsync(ShellCharacterCloneService.SelectedImportPaths(loose));
            }
            finally
            {
                System.Windows.Input.Mouse.OverrideCursor = null;
            }
        }

        private async Task AddImportCharPathsAsync(IReadOnlyList<string> paths)
        {
            await LoadRosterAsync();
            var taken = ShellCharacterCloneService.TakenLinkageIds(_shell, _doc ?? new JObject());
            foreach (var claimed in _importCharPending.Select(r => r.Linkage))
                taken.Add(claimed);
            var errors = new List<string>();
            foreach (var path in paths)
            {
                if (!File.Exists(path))
                    continue;
                if (_importCharPending.Any(r => r.Path.Equals(path, StringComparison.OrdinalIgnoreCase)))
                    continue;
                try
                {
                    var bytes = SwfPackage.ToSwf(await File.ReadAllBytesAsync(path));
                    if (SwfPackage.IsStage(bytes))
                    {
                        errors.Add(Path.GetFileName(path) + " is a stage.");
                        continue;
                    }
                    var (linkage, display) = CharacterCloneService.ReadImportIdentity(bytes);
                    if (!CharacterCloneService.IsPlainLinkage(linkage) || string.IsNullOrWhiteSpace(display))
                    {
                        errors.Add(Path.GetFileName(path) + ": could not read identity.");
                        continue;
                    }
                    var preferred = ShellCharacterCloneService.PreferredLinkage(display, linkage);
                    var assigned = ShellCharacterCloneService.NextFreeLinkage(taken, preferred);
                    taken.Add(assigned);
                    _importCharPending.Add(new ImportCharPendingRow(
                        path, null, Path.GetFileName(path), display!.Trim(), assigned, linkage!));
                }
                catch (Exception ex)
                {
                    errors.Add(Path.GetFileName(path) + ": " + ex.Message);
                }
            }
            RefreshImportCharPending();
            if (errors.Count > 0)
            {
                TxtImportCharError.Text = string.Join(Environment.NewLine, errors);
                TxtImportCharError.Visibility = Visibility.Visible;
            }
            else
            {
                TxtImportCharError.Text = "";
                TxtImportCharError.Visibility = Visibility.Collapsed;
            }
        }

        private async Task AddImportCharBuilderFilesAsync(IReadOnlyList<BuilderFile> files)
        {
            await LoadRosterAsync();
            var taken = ShellCharacterCloneService.TakenLinkageIds(_shell, _doc ?? new JObject());
            foreach (var claimed in _importCharPending.Select(r => r.Linkage))
                taken.Add(claimed);
            foreach (var file in files)
            {
                if (!File.Exists(file.Path))
                    continue;
                if (_importCharPending.Any(r => r.Path.Equals(file.Path, StringComparison.OrdinalIgnoreCase)))
                    continue;
                try
                {
                    var bytes = SwfPackage.ToSwf(await File.ReadAllBytesAsync(file.Path));
                    if (SwfPackage.IsStage(bytes))
                        continue;
                    var (linkage, display) = CharacterCloneService.ReadImportIdentity(bytes);
                    if (!CharacterCloneService.IsPlainLinkage(linkage))
                        continue;
                    var shown = !string.IsNullOrWhiteSpace(file.DisplayName)
                        ? file.DisplayName.Trim()
                        : (display ?? linkage!);
                    var preferred = ShellCharacterCloneService.PreferredLinkage(shown, linkage);
                    var assigned = ShellCharacterCloneService.NextFreeLinkage(taken, preferred);
                    taken.Add(assigned);
                    _importCharPending.Add(new ImportCharPendingRow(
                        file.Path, file.SidecarDirectory, Path.GetFileName(file.Path),
                        shown, assigned, linkage!));
                }
                catch
                {
                    // skip unreadable
                }
            }
            RefreshImportCharPending();
            TxtImportCharError.Visibility = Visibility.Collapsed;
        }

        private void RefreshImportCharPending()
        {
            LstImportCharPending.ItemsSource = null;
            LstImportCharPending.ItemsSource = _importCharPending.ToList();
        }

        private static string? PickSwf(string title)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title = title,
                Filter = "Flash files (*.swf;*.ssf)|*.swf;*.ssf"
            };
            return dlg.ShowDialog() == true ? dlg.FileName : null;
        }

        private static string[]? PickSwfs(string title)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title = title,
                Filter = "Flash files (*.swf;*.ssf)|*.swf;*.ssf",
                Multiselect = true
            };
            return dlg.ShowDialog() == true ? dlg.FileNames : null;
        }

        private async void BtnRunImportStage_Click(object sender, RoutedEventArgs e)
        {
            var rows = _importStagePending.Where(r => File.Exists(r.Path)).ToList();
            if (rows.Count == 0)
            {
                MessageBox.Show("Browse for stage files or a game folder first.", "Import a stage",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var launcher = ResolveLauncher();
            if (launcher == null)
            {
                MessageBox.Show("Open Make Mods from the launcher to import stages.", "Import a stage",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var items = new List<OneClickItem>();
            foreach (var row in rows)
            {
                var typed = (row.DisplayName ?? "").Trim();
                items.Add(new OneClickItem
                {
                    Kind = OneClickKind.Stage,
                    RelativePath = row.FileName,
                    FullPath = row.Path,
                    Id = row.SourceId,
                    OriginalName = row.SourceId,
                    DisplayName = typed.Length > 0 ? typed : row.SourceId,
                    HasExplicitName = typed.Length > 0 && !OneClickReceive.NeedsNaming(typed, row.SourceId),
                    Selected = true
                });
            }
            var receipt = new OneClickReceipt { ExtractedRoot = "", DeleteExtractOnCleanup = false, Items = items };
            Log("Soft-installing " + items.Count + " stage(s)…");
            var kept = await launcher.SoftInstallAndKeepAsync(receipt, "Import a stage");
            if (kept == null)
                return;
            _importStagePending.Clear();
            RefreshImportStagePending();
            Log(kept.Count == 0
                ? "Nothing kept."
                : "Kept " + kept.Count + " stage(s).");
        }

        private async void BtnRunImportCharacter_Click(object sender, RoutedEventArgs e)
        {
            var rows = _importCharPending.Where(r => File.Exists(r.Path)).ToList();
            if (rows.Count == 0)
            {
                MessageBox.Show("Browse for character files or a game folder first.", "Import character",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var launcher = ResolveLauncher();
            if (launcher == null)
            {
                MessageBox.Show("Open Make Mods from the launcher to import characters.", "Import character",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var items = new List<OneClickItem>();
            foreach (var row in rows)
            {
                items.Add(new OneClickItem
                {
                    Kind = OneClickKind.Character,
                    RelativePath = row.FileName,
                    FullPath = row.Path,
                    Id = row.SourceLinkage,
                    OriginalName = row.SourceLinkage,
                    DisplayName = string.IsNullOrWhiteSpace(row.DisplayName) ? row.SourceLinkage : row.DisplayName.Trim(),
                    LinkageOverride = string.IsNullOrWhiteSpace(row.Linkage) ? null : row.Linkage.Trim(),
                    SidecarDirectory = row.SidecarDirectory,
                    Selected = true
                });
            }
            var receipt = new OneClickReceipt { ExtractedRoot = "", DeleteExtractOnCleanup = false, Items = items };
            Log("Soft-installing " + items.Count + " character(s)…");
            var kept = await launcher.SoftInstallAndKeepAsync(receipt, "Import a character");
            if (kept == null)
                return;
            var folders = kept
                .Where(k => k.Kind == OneClickKind.Character && !string.IsNullOrWhiteSpace(k.InstalledId))
                .Select(k => Path.Combine(ShellWorkspaceService.CharacterExpansionsDirectory(_shell), k.InstalledId!))
                .Where(Directory.Exists)
                .ToList();
            ShowImportCharResults(folders);
            _importCharPending.Clear();
            RefreshImportCharPending();
            Log(kept.Count == 0
                ? "Nothing kept."
                : "Kept " + kept.Count + " character(s).");
        }

        private void ShowImportCharResults(IReadOnlyList<string> folders)
        {
            var rows = new List<ImportCharResultRow>();
            foreach (var folder in folders)
            {
                if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
                    continue;
                var id = Path.GetFileName(folder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                var display = ExpansionAssetsEditor.DisplayNameForFolder(folder);
                var hasAssets = File.Exists(ExpansionAssetsEditor.AssetsPath(folder));
                rows.Add(new ImportCharResultRow(id, display, folder, hasAssets));
            }
            LstImportCharResults.ItemsSource = rows;
            var hasRows = rows.Count > 0;
            if (TxtImportCharResultsHeader != null)
                TxtImportCharResultsHeader.Visibility = hasRows ? Visibility.Visible : Visibility.Collapsed;
            if (LstImportCharResults != null)
                LstImportCharResults.Visibility = hasRows ? Visibility.Visible : Visibility.Collapsed;
        }

        private void BtnImportCharEditCss_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not System.Windows.Controls.Button btn || btn.Tag is not ImportCharResultRow row)
                return;
            OpenEditCssIconForFolder(row.Folder);
        }

        private void BtnImportCharOpenFolder_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not System.Windows.Controls.Button btn || btn.Tag is not ImportCharResultRow row)
                return;
            if (!Directory.Exists(row.Folder))
                return;
            try { System.Diagnostics.Process.Start("explorer.exe", row.Folder); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Open folder", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        private void TxtStageDisplay_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_stageLinkageEdited)
                TxtStageLinkage.Text = SuggestLinkage(TxtStageDisplay.Text);
            RefreshStageNameClash();
        }

        private void TxtStageLinkage_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (TxtStageLinkage.IsKeyboardFocusWithin)
                _stageLinkageEdited = true;
            RefreshStageNameClash();
        }

        private void TxtCharDisplay_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_charLinkageEdited)
                TxtCharLinkage.Text = SuggestLinkage(TxtCharDisplay.Text);
            RefreshCharNameClash();
        }

        private void TxtCharLinkage_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (TxtCharLinkage.IsKeyboardFocusWithin)
                _charLinkageEdited = true;
            RefreshCharNameClash();
        }

        private string? StageNameClash()
        {
            var roster = CmbStageSource.ItemsSource as System.Collections.Generic.IEnumerable<ShellRosterCharacter>;
            return ShellStageCloneService.TakenNameMessage(
                roster ?? System.Array.Empty<ShellRosterCharacter>(),
                TxtStageDisplay.Text, TxtStageLinkage.Text);
        }

        private string? CharNameClash()
        {
            var roster = CmbCharSource.ItemsSource as System.Collections.Generic.IEnumerable<ShellRosterCharacter>;
            return ShellCharacterCloneService.TakenNameMessage(
                roster ?? System.Array.Empty<ShellRosterCharacter>(),
                TxtCharDisplay.Text, TxtCharLinkage.Text);
        }

        private void RefreshStageNameClash()
        {
            if (TxtStageNameError == null || BtnMakeStageGo == null) return;
            var msg = StageNameClash();
            TxtStageNameError.Text = msg ?? "";
            TxtStageNameError.Visibility = string.IsNullOrWhiteSpace(msg) ? Visibility.Collapsed : Visibility.Visible;
            var hasName = !string.IsNullOrWhiteSpace(TxtStageDisplay.Text) || !string.IsNullOrWhiteSpace(TxtStageLinkage.Text);
            BtnMakeStageGo.IsEnabled = hasName && string.IsNullOrWhiteSpace(msg);
        }

        private void RefreshCharNameClash()
        {
            if (TxtCharNameError == null || BtnMakeCharacterGo == null) return;
            var msg = CharNameClash();
            TxtCharNameError.Text = msg ?? "";
            TxtCharNameError.Visibility = string.IsNullOrWhiteSpace(msg) ? Visibility.Collapsed : Visibility.Visible;
            var hasName = !string.IsNullOrWhiteSpace(TxtCharDisplay.Text) || !string.IsNullOrWhiteSpace(TxtCharLinkage.Text);
            BtnMakeCharacterGo.IsEnabled = hasName && string.IsNullOrWhiteSpace(msg);
        }

        private static string SuggestLinkage(string display)
        {
            var id = Regex.Replace(display ?? "", @"[^A-Za-z0-9]+", "");
            if (string.IsNullOrEmpty(id)) return "";
            if (char.IsDigit(id[0])) id = "s" + id;
            return id;
        }

        public void WarmRosterInBackground() => _ = LoadRosterAsync();

        private void InvalidateRosterCache()
        {
            _doc = null;
            _cachedChars = null;
            _cachedStages = null;
            _rosterTask = null;
            WarmRosterInBackground();
        }

        private Task LoadRosterAsync(bool forceRefresh = false)
        {
            if (!forceRefresh && _doc != null && _cachedChars != null && _cachedStages != null)
                return Task.CompletedTask;
            if (!forceRefresh && _rosterTask != null && !_rosterTask.IsCompleted)
                return _rosterTask;
            _rosterTask = Task.Run(() =>
            {
                JObject doc;
                try
                {
                    doc = _mappings.LoadDocumentAsync(_shell, exportIfMissing: false).GetAwaiter().GetResult();
                }
                catch (Exception ex)
                {
                    DebugLogger.Log("[make-mods] " + ex.Message);
                    doc = new JObject();
                }
                var chars = ShellCharacterCloneService.ListPlayableCharacters(_shell, doc);
                var stages = ShellStageCloneService.ListPlayableStages(_shell, doc);
                _doc = doc;
                _cachedChars = chars;
                _cachedStages = stages;
            });
            return _rosterTask;
        }

        private async Task RunLogged(string title, Func<Task<string>> work)
        {
            var launcher = System.Windows.Application.Current?.Windows.OfType<LauncherWindow>().FirstOrDefault();
            launcher?.LockForWork(true, title + "…");
            try
            {
                Log(title + "…");
                var path = await work();
                Log(path);
                MessageBox.Show(path, title, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                Log(ex.Message);
                MessageBox.Show(ex.Message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                launcher?.LockForWork(false, "");
            }
        }

        private IProgress<string> LogProgress() => new Progress<string>(Log);

        private void Log(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
                return;
            DebugLogger.Log("[make-mods] " + line);
            if (!Dispatcher.CheckAccess())
            {
                _ = Dispatcher.BeginInvoke(() => ResolveLauncher()?.UpdateBusyMessage(line));
                return;
            }
            ResolveLauncher()?.UpdateBusyMessage(line);
        }

        private static string WritePreviewPng(string label)
        {
            var path = Path.Combine(Path.GetTempPath(), "ssf2mm-stagepreview.png");
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                dc.DrawRectangle(new SolidColorBrush(System.Windows.Media.Color.FromRgb(40, 48, 72)), null, new Rect(0, 0, 96, 72));
                var text = new FormattedText(
                    string.IsNullOrWhiteSpace(label) ? "Stage" : label,
                    System.Globalization.CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight,
                    new Typeface("Segoe UI"),
                    12,
                    Brushes.White,
                    1.0);
                dc.DrawText(text, new Point(6, 28));
            }
            var bmp = new RenderTargetBitmap(96, 72, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(visual);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(bmp));
            using var fs = File.Create(path);
            enc.Save(fs);
            return path;
        }

        private void BtnPeptideSection_Click(object sender, RoutedEventArgs e)
        {
            Show("peptide", "Peptide (Experimental)");
        }

        private void BtnMakeCharOpenPeptide_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_lastCreatedCharPeptideProject))
                return;
            try { PeptideSetup.LaunchPeptide(_shell, _lastCreatedCharPeptideProject); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Peptide (Experimental)", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        private void BtnMakeStageOpenPeptide_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_lastCreatedStagePeptideProject))
                return;
            try { PeptideSetup.LaunchPeptide(_shell, _lastCreatedStagePeptideProject); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Peptide (Experimental)", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        private void SetPeptideActionStatus(string message, bool isError = false)
        {
            if (TxtPeptideActionStatus == null) return;
            TxtPeptideActionStatus.Text = message;
            TxtPeptideActionStatus.Foreground = isError
                ? new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xE0, 0x70, 0x70))
                : new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x6B, 0xD4, 0x8A));
            TxtPeptideActionStatus.Visibility = string.IsNullOrWhiteSpace(message)
                ? Visibility.Collapsed : Visibility.Visible;
        }

        private async Task<bool> EnsurePeptideReadyWithPromptAsync(bool checkUpdateIfInstalled, System.Threading.CancellationToken ct)
        {
            var launcher = ResolveLauncher();
            if (!PeptideSetup.IsInstalled(_shell))
            {
                var installDir = PeptideSetup.InstallDirectory(_shell);
                var ask = MessageBox.Show(
                    $"Peptide was not found next to SSF2 Shell ({installDir}).\n\nDownload the latest Peptide release from GitHub now?",
                    "Peptide (Experimental)",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);
                if (ask != MessageBoxResult.Yes)
                    return false;

                try
                {
                    launcher?.LockForWork(true, "Downloading Peptide…");
                    var prog = new Progress<string>(line =>
                    {
                        Log("[Peptide] " + line);
                        launcher?.UpdateBusyProgress(line, 0.5);
                    });
                    await PeptideSetup.DownloadOrUpdateAsync(_shell, prog, ct);
                    return true;
                }
                catch (Exception ex)
                {
                    Log("[Peptide] download failed: " + ex.Message);
                    MessageBox.Show(ex.Message, "Peptide Download", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
                finally
                {
                    launcher?.LockForWork(false, "");
                }
            }

            if (checkUpdateIfInstalled)
            {
                try
                {
                    using var timeoutCts = System.Threading.CancellationTokenSource.CreateLinkedTokenSource(ct);
                    timeoutCts.CancelAfter(TimeSpan.FromSeconds(5));
                    var status = await PeptideSetup.CheckUpdateStatusAsync(_shell, timeoutCts.Token);
                    if (status.UpdateAvailable && !string.IsNullOrWhiteSpace(status.LatestTag))
                    {
                        var installedLabel = string.IsNullOrWhiteSpace(status.InstalledTag) ? "unknown" : status.InstalledTag;
                        var askUpdate = MessageBox.Show(
                            $"A newer Peptide release ({status.LatestTag}) is available (installed: {installedLabel}). Update now?",
                            "Peptide Update",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Information);
                        if (askUpdate == MessageBoxResult.Yes)
                        {
                            try
                            {
                                launcher?.LockForWork(true, "Updating Peptide…");
                                var prog = new Progress<string>(line =>
                                {
                                    Log("[Peptide] " + line);
                                    launcher?.UpdateBusyProgress(line, 0.5);
                                });
                                await PeptideSetup.DownloadOrUpdateAsync(_shell, prog, ct);
                            }
                            catch (Exception ex)
                            {
                                Log("[Peptide] update failed: " + ex.Message);
                                MessageBox.Show(ex.Message, "Peptide Update", MessageBoxButton.OK, MessageBoxImage.Warning);
                            }
                            finally
                            {
                                launcher?.LockForWork(false, "");
                            }
                        }
                    }
                }
                catch
                {
                    // Offline or timed out: continue with installed Peptide.
                }
            }
            return true;
        }

        private async Task RefreshPeptidePanelAsync(bool checkRemote = true)
        {
            var installDir = PeptideSetup.InstallDirectory(_shell);
            var exe = PeptideSetup.FindExecutable(_shell);
            var installed = exe != null;
            var actualDir = exe != null ? (Path.GetDirectoryName(exe) ?? installDir) : installDir;
            var localTag = installed ? (PeptideSetup.ReadReleaseTag(actualDir) ?? "") : "";

            if (TxtPeptidePath != null)
                TxtPeptidePath.Text = actualDir;
            if (BtnPeptideLaunch != null)
                BtnPeptideLaunch.IsEnabled = installed;
            if (BtnPeptideOpenFolder != null)
                BtnPeptideOpenFolder.IsEnabled = Directory.Exists(actualDir);
            if (BtnPeptideDownloadUpdate != null)
                BtnPeptideDownloadUpdate.Content = installed ? "Update Peptide" : "Download Peptide";

            if (TxtPeptideStatus != null)
            {
                TxtPeptideStatus.Text = installed
                    ? $"Installed{(localTag.Length > 0 ? $" ({localTag})" : "")}"
                    : "Not installed — will download next to SSF2 Shell";
            }

            if (!checkRemote)
                return;

            var status = await PeptideSetup.CheckUpdateStatusAsync(_shell);
            if (TxtPeptideStatus == null) return;
            if (!status.Installed)
            {
                TxtPeptideStatus.Text = string.IsNullOrWhiteSpace(status.LatestTag)
                    ? "Not installed — will download next to SSF2 Shell"
                    : $"Not installed — latest release is {status.LatestTag}";
            }
            else if (status.UpdateAvailable && !string.IsNullOrWhiteSpace(status.LatestTag))
            {
                var cur = string.IsNullOrWhiteSpace(status.InstalledTag) ? "unknown" : status.InstalledTag;
                TxtPeptideStatus.Text = $"Installed ({cur}) — update available: {status.LatestTag}";
                if (BtnPeptideDownloadUpdate != null)
                    BtnPeptideDownloadUpdate.Content = $"Update to {status.LatestTag}";
            }
            else if (!string.IsNullOrWhiteSpace(status.LatestTag))
            {
                TxtPeptideStatus.Text = $"Installed ({status.InstalledTag}) — up to date";
            }
        }

        private void BtnPeptideReportIssue_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://github.com/otsono/Peptide/issues")
                {
                    UseShellExecute = true,
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Peptide Issues", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnPeptideDownloadUpdate_Click(object sender, RoutedEventArgs e)
        {
            var launcher = ResolveLauncher();
            launcher?.LockForWork(true, "Downloading Peptide…");
            try
            {
                var prog = new Progress<string>(line =>
                {
                    Log("[Peptide] " + line);
                    launcher?.UpdateBusyProgress(line, 0.5);
                });
                await PeptideSetup.DownloadOrUpdateAsync(_shell, prog);
                SetPeptideActionStatus("Peptide is up to date.");
                await RefreshPeptidePanelAsync(checkRemote: true);
            }
            catch (Exception ex)
            {
                Log("[Peptide] " + ex.Message);
                SetPeptideActionStatus(ex.Message, isError: true);
                MessageBox.Show(ex.Message, "Peptide (Experimental)", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                launcher?.LockForWork(false, "");
            }
        }

        private async void BtnPeptideCheckUpdates_Click(object sender, RoutedEventArgs e)
        {
            SetPeptideActionStatus("Checking GitHub for Peptide updates…");
            await RefreshPeptidePanelAsync(checkRemote: true);
            SetPeptideActionStatus("Update check complete.");
        }

        private void BtnPeptideLaunch_Click(object sender, RoutedEventArgs e)
        {
            try { PeptideSetup.LaunchPeptide(_shell); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Peptide (Experimental)", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        private void BtnPeptideOpenFolder_Click(object sender, RoutedEventArgs e)
        {
            var dir = Path.GetDirectoryName(PeptideSetup.FindExecutable(_shell)) ?? PeptideSetup.InstallDirectory(_shell);
            if (!Directory.Exists(dir)) return;
            try { System.Diagnostics.Process.Start("explorer.exe", dir); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Open Peptide folder", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }
    }

    public sealed class StageAssetRow
    {
        public StageAssetRow(string label, ImageSource? image)
        {
            Label = label;
            Image = image;
        }

        public string Label { get; }
        public ImageSource? Image { get; }
    }

    public sealed class ImportCharResultRow
    {
        public ImportCharResultRow(string id, string displayName, string folder, bool hasAssets)
        {
            Id = id;
            DisplayName = displayName;
            Folder = folder;
            HasAssets = hasAssets;
        }

        public string Id { get; }
        public string DisplayName { get; }
        public string Folder { get; }
        public bool HasAssets { get; }
        public Visibility AssetsButtonVisibility =>
            HasAssets ? Visibility.Visible : Visibility.Collapsed;
        public string Label =>
            string.IsNullOrWhiteSpace(DisplayName) || DisplayName.Equals(Id, StringComparison.OrdinalIgnoreCase)
                ? Id
                : DisplayName;
    }

    public sealed class ImportStagePendingRow : System.ComponentModel.INotifyPropertyChanged
    {
        private string _displayName;

        public ImportStagePendingRow(string path, string fileName, string displayName, string sourceId, bool hasExplicitName = false)
        {
            Path = path;
            FileName = fileName;
            _displayName = displayName;
            SourceId = sourceId;
            HasExplicitName = hasExplicitName;
        }

        public string Path { get; }
        public string FileName { get; }
        public string SourceId { get; }
        public bool HasExplicitName { get; }

        public string DisplayName
        {
            get => _displayName;
            set
            {
                var next = value ?? "";
                if (_displayName == next) return;
                _displayName = next;
                PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(DisplayName)));
            }
        }

        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
    }

    public sealed class ImportCharPendingRow : System.ComponentModel.INotifyPropertyChanged
    {
        private string _displayName;
        private string _linkage;
        private bool _linkageEdited;

        public ImportCharPendingRow(
            string path,
            string? sidecarDirectory,
            string fileName,
            string displayName,
            string linkage,
            string sourceLinkage)
        {
            Path = path;
            SidecarDirectory = sidecarDirectory;
            FileName = fileName;
            _displayName = displayName;
            _linkage = linkage;
            SourceLinkage = sourceLinkage;
        }

        public string Path { get; }
        public string? SidecarDirectory { get; }
        public string FileName { get; }
        public string SourceLinkage { get; }

        public string DisplayName
        {
            get => _displayName;
            set
            {
                var next = (value ?? "").Trim();
                if (_displayName == next) return;
                _displayName = next;
                PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(DisplayName)));
                if (!_linkageEdited)
                {
                    SetLinkage(
                        ShellCharacterCloneService.PreferredLinkage(
                            string.IsNullOrWhiteSpace(_displayName) ? SourceLinkage : _displayName,
                            SourceLinkage),
                        markEdited: false);
                }
            }
        }

        public string Linkage
        {
            get => _linkage;
            set => SetLinkage(value, markEdited: true);
        }

        private void SetLinkage(string? value, bool markEdited)
        {
            var next = (value ?? "").Trim();
            if (_linkage == next) return;
            _linkage = next;
            if (markEdited)
                _linkageEdited = true;
            PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(Linkage)));
        }

        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
    }
}
