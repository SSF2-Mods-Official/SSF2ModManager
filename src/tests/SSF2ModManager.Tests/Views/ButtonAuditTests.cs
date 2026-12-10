using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Models;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Views
{
    public class ButtonAuditTests
    {
        private static string RepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "src", "Views")))
                dir = dir.Parent;
            dir.Should().NotBeNull("tests should locate SSF2ModManager repo root");
            return dir!.FullName;
        }

        [Fact]
        public void EveryXamlButton_HasValidClickHandlerOrCancelOrCommand()
        {
            var viewsDir = Path.Combine(RepoRoot(), "src", "Views");
            var xamls = Directory.GetFiles(viewsDir, "*.xaml", SearchOption.TopDirectoryOnly)
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                .ToList();
            xamls.Should().NotBeEmpty();

            var missingHandlers = new List<string>();
            var unwiredButtons = new List<string>();
            var totalButtons = 0;

            foreach (var xamlPath in xamls)
            {
                var stem = Path.GetFileNameWithoutExtension(xamlPath);
                var xamlText = File.ReadAllText(xamlPath);
                var csFiles = Directory.GetFiles(viewsDir, stem + "*.cs", SearchOption.TopDirectoryOnly);
                var csText = string.Join("\n", csFiles.Select(File.ReadAllText));

                foreach (Match m in Regex.Matches(xamlText, @"<Button\b([^>]*)>", RegexOptions.Singleline))
                {
                    totalButtons++;
                    var attrs = m.Groups[1].Value;
                    var clickMatch = Regex.Match(attrs, @"\bClick\s*=\s*""([^""]+)""");
                    var cmdMatch = Regex.Match(attrs, @"\bCommand\s*=\s*""([^""]+)""");
                    var isCancelMatch = Regex.Match(attrs, @"\bIsCancel\s*=\s*""True""", RegexOptions.IgnoreCase);
                    var nameMatch = Regex.Match(attrs, @"\bx:Name\s*=\s*""([^""]+)""");
                    var contentMatch = Regex.Match(attrs, @"\bContent\s*=\s*""([^""]+)""");
                    var label = nameMatch.Success ? nameMatch.Groups[1].Value : (contentMatch.Success ? contentMatch.Groups[1].Value : "<unnamed>");

                    if (clickMatch.Success)
                    {
                        var handler = clickMatch.Groups[1].Value;
                        if (!Regex.IsMatch(csText, @"\bvoid\s+" + Regex.Escape(handler) + @"\s*\("))
                            missingHandlers.Add($"{Path.GetFileName(xamlPath)}: {label} -> {handler}");
                    }
                    else if (!cmdMatch.Success && !isCancelMatch.Success)
                    {
                        var wiredInCode = nameMatch.Success &&
                            Regex.IsMatch(csText, @"\b" + Regex.Escape(nameMatch.Groups[1].Value) + @"\.Click\s*\+=");
                        if (!wiredInCode)
                            unwiredButtons.Add($"{Path.GetFileName(xamlPath)}: {label}");
                    }
                }
            }

            totalButtons.Should().BeGreaterThan(150);
            missingHandlers.Should().BeEmpty("every XAML Click handler must exist in code-behind");
            unwiredButtons.Should().BeEmpty("every button should have Click, Command, IsCancel=True, or code-behind Click+=");
        }

        [Fact]
        public void MakeModsWindow_DoesNotExposeStageAssetSwap()
        {
            var xamlPath = Path.Combine(RepoRoot(), "src", "Views", "MakeModsWindow.xaml");
            var xaml = File.ReadAllText(xamlPath);
            xaml.Should().NotContain("PanelStageAsset");
            xaml.Should().NotContain("BtnStageAsset_Click");
        }

        [Fact]
        public void StageBackgroundStore_CreateAndList_WritesPackAndPreview()
        {
            var tempRoot = Path.Combine(Path.GetTempPath(), "ssf2mm-stagebg-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempRoot);
            try
            {
                var pngBytes = Convert.FromBase64String(
                    "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");
                var srcPng = Path.Combine(tempRoot, "sky.png");
                File.WriteAllBytes(srcPng, pngBytes);

                var shellRoot = Path.Combine(tempRoot, "Shell");
                Directory.CreateDirectory(shellRoot);

                var packDir = StageBackgroundStore.Create(shellRoot, "Night Sky", srcPng, "finaldestination");
                Directory.Exists(packDir).Should().BeTrue();
                File.Exists(Path.Combine(packDir, "background.png")).Should().BeTrue();
                File.Exists(Path.Combine(packDir, "stagepreview.png")).Should().BeTrue();

                var info = JObject.Parse(File.ReadAllText(Path.Combine(packDir, "info.json")));
                info["name"]?.ToString().Should().Be("Night Sky");
                info["defaultStage"]?.ToString().Should().Be("finaldestination");
                info["asset"]?.ToString().Should().Be("background.png");
                info["enabled"]?.Value<bool>().Should().BeTrue();

                var list = StageBackgroundStore.List(shellRoot);
                list.Should().ContainSingle(c => c.Name == "Night Sky");
            }
            finally
            {
                try { Directory.Delete(tempRoot, recursive: true); } catch { }
            }
        }

        [Fact]
        public void ConfigureLaunchButton_WritesValidLaunchJson()
        {
            var tempRoot = Path.Combine(Path.GetTempPath(), "ssf2mm-cfg-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempRoot);
            try
            {
                var prefs = new LaunchConfigurePrefs
                {
                    StartingMenu = "versus",
                    LoadMatchImmediate = true,
                    MatchStage = "finaldestination",
                    MatchLives = 3,
                    MatchTime = 5,
                    OpenFullscreen = false,
                    UseOnEveryLaunch = true
                };
                prefs.EnsureDefaults();
                prefs.Players[0].Character = "mario";
                prefs.Players[0].Human = true;
                prefs.Players[1].Character = "sonic";
                prefs.Players[1].Human = false;
                prefs.Players[1].Level = 7;

                ShellConfigureLaunchService.WriteLaunch(tempRoot, prefs);

                var launchPath = Path.Combine(tempRoot, "expansions", "state", "launch.json");
                File.Exists(launchPath).Should().BeTrue();
                var json = JObject.Parse(File.ReadAllText(launchPath));
                json["screen"]?.ToString().Should().Be("versus");
                json["stage"]?.ToString().Should().Be("finaldestination");
                json["lives"]?.Value<int>().Should().Be(3);
                json["players"]?.Should().NotBeNull();
            }
            finally
            {
                try { Directory.Delete(tempRoot, recursive: true); } catch { }
            }
        }

        [Fact]
        public void ManageModsToggleButton_PersistsEnabledState()
        {
            var tempRoot = Path.Combine(Path.GetTempPath(), "ssf2mm-manage-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempRoot);
            try
            {
                var charDir = Path.Combine(tempRoot, "expansions", "character", "TestFighter");
                Directory.CreateDirectory(charDir);
                File.WriteAllText(Path.Combine(charDir, "TestFighter.swf"), "FWS_STUB");
                File.WriteAllText(Path.Combine(charDir, "info.json"), new JObject
                {
                    ["name"] = "Test Fighter",
                    ["id"] = "TestFighter",
                    ["type"] = "Character",
                    ["enabled"] = true
                }.ToString());

                var sections = ExpansionModsService.Load(tempRoot);
                var entry = sections.SelectMany(s => s.Mods).FirstOrDefault(m => m.Name == "Test Fighter");
                entry.Should().NotBeNull();
                entry!.Enabled.Should().BeTrue();

                entry.Enabled = false;
                ExpansionModsService.Save(entry);

                var reloaded = ExpansionModsService.Load(tempRoot).SelectMany(s => s.Mods).First(m => m.Name == "Test Fighter");
                reloaded.Enabled.Should().BeFalse();

                reloaded.Enabled = true;
                ExpansionModsService.Save(reloaded);
                ExpansionModsService.Load(tempRoot).SelectMany(s => s.Mods).First(m => m.Name == "Test Fighter").Enabled.Should().BeTrue();
            }
            finally
            {
                try { Directory.Delete(tempRoot, recursive: true); } catch { }
            }
        }

        [Fact]
        public void PackageModsButtons_EditInfoAndPackageZip()
        {
            var tempRoot = Path.Combine(Path.GetTempPath(), "ssf2mm-pkg-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempRoot);
            try
            {
                var stageDir = Path.Combine(tempRoot, "expansions", "stages", "TestStage");
                Directory.CreateDirectory(Path.Combine(stageDir, "FLA"));
                File.WriteAllText(Path.Combine(stageDir, "TestStage.swf"), "FWS_STAGE_STUB");
                File.WriteAllText(Path.Combine(stageDir, "info.json"), new JObject
                {
                    ["name"] = "Test Stage",
                    ["id"] = "TestStage",
                    ["type"] = "Stage",
                    ["enabled"] = true
                }.ToString());

                var list = ModPackageService.List(tempRoot);
                var pkg = list.FirstOrDefault(p => p.Name == "Test Stage");
                pkg.Should().NotBeNull();

                pkg!.Creator = "TestCreator";
                pkg.Version = "1.2";
                pkg.Description = "Stage description";
                ModPackageService.SaveInfo(pkg);

                var savedInfo = JObject.Parse(File.ReadAllText(Path.Combine(stageDir, "info.json")));
                savedInfo["creator"]?.ToString().Should().Be("TestCreator");
                savedInfo["version"]?.ToString().Should().Be("1.2");

                var zipPath = Path.Combine(tempRoot, "TestStage.zip");
                ModPackageService.PackageZip(new List<PackageModEntry> { pkg }, zipPath);
                File.Exists(zipPath).Should().BeTrue();
                new FileInfo(zipPath).Length.Should().BeGreaterThan(0);
            }
            finally
            {
                try { Directory.Delete(tempRoot, recursive: true); } catch { }
            }
        }

        [Fact]
        public void SettingsModel_SaveAndReload_PersistsPreferences()
        {
            var tempRoot = Path.Combine(Path.GetTempPath(), "ssf2mm-settings-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempRoot);
            try
            {
                var settingsPath = Path.Combine(tempRoot, "settings.json");
                var model = new SettingsModel
                {
                    Theme = "Dark",
                    UpdateAutomatically = false,
                    CompressData = true,
                    OpenLogWithGame = true
                };
                File.WriteAllText(settingsPath, JsonConvert.SerializeObject(model, Formatting.Indented));

                var reloaded = JsonConvert.DeserializeObject<SettingsModel>(File.ReadAllText(settingsPath));
                reloaded.Should().NotBeNull();
                reloaded!.Theme.Should().Be("Dark");
                reloaded.UpdateAutomatically.Should().BeFalse();
                reloaded.CompressData.Should().BeTrue();
                reloaded.OpenLogWithGame.Should().BeTrue();
            }
            finally
            {
                try { Directory.Delete(tempRoot, recursive: true); } catch { }
            }
        }

        [Fact]
        public void MakeModsWindow_HasFlatActionListAndNoRedundantSubmenus()
        {
            var xaml = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Views", "MakeModsWindow.xaml"));
            var cs = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Views", "MakeModsWindow.xaml.cs"));

            var expectedHandlers = new[]
            {
                "BtnMakeCharacter_Click",
                "BtnEditCssIcon_Click",
                "BtnMakeStage_Click",
                "BtnStageBackground_Click",
                "BtnOpenPaletteMaker_Click",
                "BtnNewEvent_Click",
                "BtnCompileEvent_Click",
                "BtnOpenJukebox_Click",
                "BtnIntros_Click",
                "BtnOpenMenuBg_Click",
                "BtnImportCharacter_Click",
                "BtnImportStage_Click",
                "BtnPackageInstall_Click",
                "BtnPackageEdit_Click",
                "BtnPackageZipSection_Click",
                "BtnDecompileSection_Click",
                "BtnCompileFolder_Click",
                "BtnPressor_Click"
            };
            var cssCs = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Views", "MakeModsWindow.CssIcon.cs"));
            foreach (var h in expectedHandlers)
            {
                xaml.Should().Contain(h);
                (cs.Contains(h) || cssCs.Contains(h)).Should().BeTrue($"handler {h} should exist");
            }

            foreach (var removed in new[] { "PanelEvents", "PanelStage\"", "PanelCharacter", "PanelPackageHome", "PanelN2f", "MusicMenu", "PanelCostume" })
            {
                xaml.Should().NotContain(removed);
            }
        }

        [Fact]
        public async System.Threading.Tasks.Task CreateCharacter_HasSegoeForm_NoCheckboxes_NextSteps_DeepLink_AndAnnouncerMp3()
        {
            var xaml = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Views", "MakeModsWindow.xaml"));
            xaml.Should().Contain("x:Name=\"FormScroll\"");
            xaml.Should().Contain("FontFamily=\"Segoe UI\"");
            xaml.Should().NotContain("x:Name=\"TxtLog\"");
            xaml.Should().NotContain("ChkCharKeepOldAssets");
            xaml.Should().NotContain("ChkCharWantFla");
            xaml.Should().Contain("x:Name=\"PanelMakeCharacterDone\"");
            xaml.Should().NotContain("BtnMakeCharEditAssets_Click");
            xaml.Should().NotContain("Edit icons &amp; portraits");
            xaml.Should().Contain("BtnMakeCharOpenFolder_Click");
            xaml.Should().Contain("BtnMakeCharTestInGame_Click");
            xaml.Should().Contain("BtnMakeCharCloneAnother_Click");
            xaml.Should().Contain("BtnMakeCharExit_Click");

            var launcherXaml = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Views", "LauncherWindow.xaml"));
            launcherXaml.Should().Contain("x:Name=\"TxtBusyPercent\"");
            launcherXaml.Should().Contain("x:Name=\"BtnBusyCancel\"");

            var cs = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Views", "MakeModsWindow.xaml.cs"));
            cs.Should().Contain("DebugLogger.Log(\"[make-mods] \" + line)");
            cs.Should().Contain("Show(\"makeCharacterDone\", \"Character created\")");
            cs.Should().Contain("ShellDirectLaunchService.LaunchTrainingTest");
            var openIdx = cs.IndexOf("public async Task OpenCreateCharacterAsync()", StringComparison.Ordinal);
            var showIdx = cs.IndexOf("Show(\"makeCharacter\", \"Create a character\");", openIdx, StringComparison.Ordinal);
            var awaitIdx = cs.IndexOf("await LoadRosterAsync();", openIdx, StringComparison.Ordinal);
            openIdx.Should().BeGreaterThan(0);
            showIdx.Should().BeGreaterThan(openIdx);
            awaitIdx.Should().BeGreaterThan(showIdx);

            ProtocolService.TryParseOpenRoute("ssf2mm://open/make-mods/create-character", out var route).Should().BeTrue();
            route.Should().Be("make-mods/create-character");
            ProtocolService.TryParse("ssf2mm://open/make-mods/create-character", out _).Should().BeFalse();

            var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-announcer-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                await ShellCharacterCloneService.EnsureAnnouncerMp3Async(dir, "Guy Fury");
                var mp3 = Path.Combine(dir, "announcer.mp3");
                File.Exists(mp3).Should().BeTrue();
                new FileInfo(mp3).Length.Should().BeGreaterThan(0);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public void CharacterCreateProgressTracker_IsMonotonicFromZeroToOneHundredPercent()
        {
            var observed = new List<(string Label, double Fraction)>();
            var tracker = new CharacterCreateProgressTracker((label, frac) => observed.Add((label, frac)));

            tracker.ReportCloneMessage("Loading roster…");
            tracker.ReportCloneMessage("Renaming goku → TestChar with JPEXS…");
            tracker.ReportCloneMessage("Dumping identifiers via FFDec (in-memory)…");
            tracker.ReportCloneMessage("Rewriting SWF identifiers in memory…");
            tracker.ReportCloneMessage("Copying expansion template…");
            tracker.ReportCloneMessage("Writing costumes.json and announcer.mp3…");
            tracker.BeginParallelPhase();
            tracker.ReportFlaMessage("Exporting FLA (TestChar.fla)…");
            tracker.ReportExtractMessage("Starting SSF2 for soft extract…");
            tracker.ReportFlaMessage("FLA: FFDec done (12.0s)");
            tracker.ReportExtractMessage("CSS portraits 1/1: TestChar", 1.0);
            tracker.MarkExtractComplete();
            tracker.MarkFlaComplete();
            tracker.Complete();

            observed.Should().NotBeEmpty();
            observed[0].Fraction.Should().BeGreaterThan(0.0);
            observed[^1].Fraction.Should().Be(1.0);
            for (var i = 1; i < observed.Count; i++)
                observed[i].Fraction.Should().BeGreaterThanOrEqualTo(observed[i - 1].Fraction);
        }

        [Fact]
        public void ShellDirectLaunchService_TrainingTest_PicksVanillaOpponentAndBuildsImmediateTrainingMatch()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-train-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(root, "data", "character"));
            Directory.CreateDirectory(Path.Combine(root, "data", "stage"));
            try
            {
                File.WriteAllBytes(Path.Combine(root, "data", "character", "mario.swf"), Array.Empty<byte>());
                File.WriteAllBytes(Path.Combine(root, "data", "character", "goku.swf"), Array.Empty<byte>());
                File.WriteAllBytes(Path.Combine(root, "data", "character", "random.swf"), Array.Empty<byte>());
                File.WriteAllBytes(Path.Combine(root, "data", "stage", "traininggrid.swf"), Array.Empty<byte>());

                var opp = ShellDirectLaunchService.PickRandomVanillaCharacter(root, excludeId: "Jiggles", rng: new Random(42));
                opp.Should().BeOneOf("mario", "goku");

                var extra = ShellDirectLaunchService.BuildTrainingTestExtra(root, "Jiggles", opp);
                extra["bootIntro"].Should().Be("skip");
                var match = extra["match"].Should().BeOfType<Dictionary<string, object?>>().Subject;
                match["immediate"].Should().Be(true);
                match["stage"].Should().Be("traininggrid");
                var players = match["players"].Should().BeOfType<object[]>().Subject;
                players.Should().HaveCount(4);
                var p1 = players[0].Should().BeOfType<Dictionary<string, object?>>().Subject;
                var p2 = players[1].Should().BeOfType<Dictionary<string, object?>>().Subject;
                p1["character"].Should().Be("Jiggles");
                p1["human"].Should().Be(true);
                p2["character"].Should().Be(opp);
                p2["human"].Should().Be(false);
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }
    }
}
