using System.IO;
using System.Threading;
using System.Windows;
using FluentAssertions;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services;
using SSF2ModManager.Views;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class ShellCharacterCloneServiceTests
    {
        [Fact]
        public void InstallExpansionFromTemplate_ReplacesBuuAndRenamesAssets()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-shell-exp-" + Guid.NewGuid().ToString("N"));
            var template = Path.Combine(root, "template");
            var dest = Path.Combine(root, "expansions", "myfighter");
            var cloned = Path.Combine(root, "cloned.swf");
            Directory.CreateDirectory(template);
            try
            {
                File.WriteAllText(Path.Combine(template, "buu.swf"), "donor-fighter");
                File.WriteAllText(Path.Combine(template, "assets_buu.swf"), "donor-assets");
                File.WriteAllText(cloned, "cloned-fighter");

                var folder = ShellCharacterCloneService.InstallExpansionFromTemplate(
                    template, dest, "My Fighter!", "My Fighter", cloned);

                folder.Should().Be(dest);
                File.ReadAllText(Path.Combine(dest, "My_Fighter_.swf")).Should().Be("cloned-fighter");
                File.Exists(Path.Combine(dest, "buu.swf")).Should().BeFalse();
                File.Exists(Path.Combine(dest, "assets_buu.swf")).Should().BeFalse();
                File.Exists(Path.Combine(dest, "assets.swf")).Should().BeFalse();
                File.Exists(Path.Combine(dest, "assets_My_Fighter_.swf")).Should().BeFalse();
                File.Exists(Path.Combine(dest, "classic.json")).Should().BeFalse();
                Directory.Exists(Path.Combine(dest, "FLA")).Should().BeFalse();
                File.Exists(Path.Combine(dest, "css_meta.json")).Should().BeFalse();

                var meta = JObject.Parse(File.ReadAllText(Path.Combine(dest, "info.json")));
                meta["name"]!.ToString().Should().Be("My Fighter");
                meta["id"]!.ToString().Should().Be("My_Fighter_");
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { /* ignore */ }
            }
        }

        [Fact]
        public void ListPlayableCharacters_SkipsRandomAndMissingFiles()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-shell-roster-" + Guid.NewGuid().ToString("N"));
            var charDir = Path.Combine(root, "data", "character");
            Directory.CreateDirectory(charDir);
            try
            {
                File.WriteAllText(Path.Combine(charDir, "mario.swf"), "x");
                var doc = JObject.Parse("""
                {
                  "character": {
                    "mario": { "file": "mario.swf", "name": "Mario" },
                    "missing": { "file": "missing.swf", "name": "Gone" }
                  },
                  "character_select_screen": {
                    "rows": [ ["mario", "random", "empty1", "missing"] ]
                  }
                }
                """);

                var list = ShellCharacterCloneService.ListPlayableCharacters(root, doc);
                list.Should().ContainSingle();
                list[0].Id.Should().Be("mario");
                list[0].DisplayName.Should().Be("Mario");
                list[0].Label.Should().Be("Mario  (mario)");

                File.Delete(Path.Combine(charDir, "mario.swf"));
                File.WriteAllText(Path.Combine(charDir, "mario.ssf"), "x");
                doc["character"]!["mario"]!["file"] = "mario.ssf";
                var packed = ShellCharacterCloneService.ListPlayableCharacters(root, doc);
                packed.Should().ContainSingle();
                packed[0].SwfPath.Should().EndWith("mario.ssf");
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { /* ignore */ }
            }
        }

        [Fact]
        public void ExpansionFolderAndGameId_CloneDee_KeepsSpacesAndMatchesRealExpansions()
        {
            ShellCharacterCloneService.ExpansionFolderName("Clone Dee", "Clone Dee")
                .Should().Be("Clone Dee");
            ShellCharacterCloneService.ExpansionGameId("Clone Dee")
                .Should().Be("Clone_Dee");
        }

        [Fact]
        public void InstallExpansionFromTemplate_CloneDeeFolder_WritesCloneDeeSwf()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-shell-exp-" + Guid.NewGuid().ToString("N"));
            var template = Path.Combine(root, "template");
            var dest = Path.Combine(root, "expansions", "Clone Dee");
            var cloned = Path.Combine(root, "cloned.swf");
            Directory.CreateDirectory(template);
            try
            {
                File.WriteAllText(Path.Combine(template, "buu.swf"), "donor-fighter");
                File.WriteAllText(Path.Combine(template, "assets.swf"), "donor-assets");
                File.WriteAllText(cloned, "cloned-fighter");

                var folder = ShellCharacterCloneService.InstallExpansionFromTemplate(
                    template, dest, "Clone Dee", "Clone Dee", cloned);

                folder.Should().Be(dest);
                Path.GetFileName(folder).Should().Be("Clone Dee");
                File.ReadAllText(Path.Combine(dest, "Clone_Dee.swf")).Should().Be("cloned-fighter");
                File.Exists(Path.Combine(dest, "assets.swf")).Should().BeFalse();

                File.Exists(Path.Combine(dest, "css_meta.json")).Should().BeFalse();
                var meta = JObject.Parse(File.ReadAllText(Path.Combine(dest, "info.json")));
                meta["name"]!.ToString().Should().Be("Clone Dee");
                meta["id"]!.ToString().Should().Be("Clone_Dee");
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { /* ignore */ }
            }
        }

        [Fact]
        public void CloneAssetSource_TakenLinkage_IsThatCharacter()
        {
            ShellCharacterCloneService.CloneAssetSource("mario", new[] { "mario", "link" })
                .Should().Be("mario");
        }

        [Fact]
        public void CloneAssetSource_NumberedClone_UsesBase()
        {
            ShellCharacterCloneService.CloneAssetSource("donkeykong2", new[] { "donkeykong" })
                .Should().Be("donkeykong");
            ShellCharacterCloneService.CloneAssetSource("donkeykong3", new[] { "donkeykong", "donkeykong2" })
                .Should().Be("donkeykong");
        }

        [Fact]
        public void CloneAssetSource_NewCharacter_IsNull()
        {
            ShellCharacterCloneService.CloneAssetSource("vegeta", new[] { "mario" })
                .Should().BeNull();
            ShellCharacterCloneService.CloneAssetSource("mario1", new[] { "mario" })
                .Should().BeNull();
        }

        [Fact]
        public void CloneAssetChoices_ListsOnlyClones()
        {
            var files = new[]
            {
                new ImportCloneAssetChoice { Path = @"C:\a.swf", FileName = "a.swf", DisplayName = "Mario", SourceId = "mario" },
                new ImportCloneAssetChoice { Path = @"C:\b.swf", FileName = "b.swf", DisplayName = "Vegeta", SourceId = "vegeta" },
                new ImportCloneAssetChoice { Path = @"C:\c.swf", FileName = "c.swf", DisplayName = "Donkey Kong", SourceId = "donkeykong2" }
            };
            var list = ShellCharacterCloneService.CloneAssetChoices(files, new[] { "mario", "donkeykong" });
            list.Should().HaveCount(2);
            list[0].SourceId.Should().Be("mario");
            list[1].SourceId.Should().Be("donkeykong");
            list[1].DisplayName.Should().Be("Donkey Kong");
        }

        [Fact]
        public void InstallExpansionFromTemplate_KeepOldAssets_WritesInfoJson()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-shell-exp-" + Guid.NewGuid().ToString("N"));
            var template = Path.Combine(root, "template");
            var dest = Path.Combine(root, "expansions", "mario2");
            var cloned = Path.Combine(root, "cloned.swf");
            Directory.CreateDirectory(template);
            try
            {
                File.WriteAllText(Path.Combine(template, "assets.swf"), "donor-assets");
                File.WriteAllText(cloned, "cloned-fighter");

                ShellCharacterCloneService.InstallExpansionFromTemplate(
                    template, dest, "mario2", "Mario", cloned, "mario");

                File.Exists(Path.Combine(dest, "css_meta.json")).Should().BeFalse();
                var meta = JObject.Parse(File.ReadAllText(Path.Combine(dest, "info.json")));
                meta["oldassets"]!.Value<bool>().Should().BeTrue();
                meta["oldassetid"]!.ToString().Should().Be("mario");
                meta["name"]!.ToString().Should().Be("Mario");
                meta["id"]!.ToString().Should().Be("mario2");
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { /* ignore */ }
            }
        }

        [Fact]
        public void PickOwner_UnshownWindow_IsSkipped()
        {
            Exception? error = null;
            Window? owner = null;
            var thread = new Thread(() =>
            {
                try
                {
                    var hosted = new Window();
                    owner = KeepCloneAssetsWindow.PickOwner(hosted, new[] { hosted });
                }
                catch (Exception ex)
                {
                    error = ex;
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            error.Should().BeNull();
            owner.Should().BeNull();
        }

        [Fact]
        public void SetRowsChecked_ChecksEveryRow()
        {
            Exception? error = null;
            var thread = new Thread(() =>
            {
                try
                {
                    var rows = new[]
                    {
                        new System.Windows.Controls.CheckBox(),
                        new System.Windows.Controls.CheckBox()
                    };
                    KeepCloneAssetsWindow.SetRowsChecked(rows, true);
                    if (rows[0].IsChecked != true || rows[1].IsChecked != true)
                        throw new InvalidOperationException("Check all left a row unchecked.");
                    KeepCloneAssetsWindow.SetRowsChecked(rows, false);
                    if (rows[0].IsChecked != false || rows[1].IsChecked != false)
                        throw new InvalidOperationException("Clearing Check all left a row checked.");
                }
                catch (Exception ex)
                {
                    error = ex;
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            error.Should().BeNull();
        }

        [Fact]
        public void CollectTakenSymbolNames_ReadsStockAndExpansionExports()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-taken-" + Guid.NewGuid().ToString("N"));
            var stock = Path.Combine(root, "data", "character");
            var expansion = Path.Combine(root, "expansions", "character", "zamus2");
            var template = Path.Combine(root, "expansions", "character", "template");
            Directory.CreateDirectory(stock);
            Directory.CreateDirectory(expansion);
            Directory.CreateDirectory(template);
            try
            {
                File.WriteAllBytes(Path.Combine(stock, "zamus.swf"), SymbolSwf("MetroidSymbolCSS"));
                File.WriteAllBytes(Path.Combine(expansion, "zamus2.swf"), SymbolSwf("fairSparkle"));
                File.WriteAllBytes(Path.Combine(template, "buu.swf"), SymbolSwf("TemplateOnly"));
                var taken = ShellCharacterCloneService.CollectTakenSymbolNames(root);
                taken.Should().Contain("MetroidSymbolCSS");
                taken.Should().Contain("fairSparkle");
                taken.Should().NotContain("TemplateOnly");
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { /* ignore */ }
            }
        }

        [Fact]
        public void ReservedExpansionIds_MetalIsTaken_SoImportDoesNotKeepMetal()
        {
            ShellCharacterCloneService.IsReservedExpansionId("metal").Should().BeTrue();
            ShellCharacterCloneService.IsReservedExpansionId("metalsonic").Should().BeFalse();
            var taken = new[] { "metal" };
            var chosen = ShellCharacterCloneService.ChooseImportLinkage("metal", "Metal Sonic", taken);
            chosen.Should().NotBe("metal");
            var assigned = ShellCharacterCloneService.NextFreeLinkage(taken, chosen);
            assigned.Should().NotBe("metal");
        }

        [Fact]
        public void FfdecRunner_BypassesWorkerForStandardCliVerbs_AndKeepsCustomWorkerVerbs()
        {
            JpexsCliService.IsWorkerIncompatibleCommand("-export fla \"out.fla\" \"in.swf\"").Should().BeTrue();
            JpexsCliService.IsWorkerIncompatibleCommand("-format sound:flv -export sound \"dir\" \"in.swf\"").Should().BeTrue();
            JpexsCliService.IsWorkerIncompatibleCommand("-selectclass SSF2API -export script \"dir\" \"in.swf\"").Should().BeTrue();
            JpexsCliService.IsWorkerIncompatibleCommand("-replace \"in.swf\" \"out.swf\" \"args.txt\"").Should().BeTrue();
            JpexsCliService.IsWorkerIncompatibleCommand("-importScript \"in.swf\" \"out.swf\" \"dir\"").Should().BeTrue();

            JpexsCliService.IsWorkerIncompatibleCommand("-identdump \"in.swf\" \"out.xml\"").Should().BeFalse();
            JpexsCliService.IsWorkerIncompatibleCommand("-identrewrite \"in.swf\" \"out.swf\" \"pairs.txt\"").Should().BeFalse();
            JpexsCliService.IsWorkerIncompatibleCommand("-untypestance \"in.swf\" \"out.swf\"").Should().BeFalse();
        }

        [Fact]
        public void BuildTrustStore_TryGet_MatchesRegardlessOfDriveLetterCasing()
        {
            var prev = BuildTrustStore.FilePath;
            var tmp = Path.Combine(Path.GetTempPath(), "ssf2mm-trust-ci-" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                BuildTrustStore.FilePath = tmp;
                BuildTrustStore.Remember(@"C:\FakeShell\Build", "expansions/character/Goku/Goku.swf", "abc123", 42, 1000, "r1");
                BuildTrustStore.TryGet(@"c:\fakeshell\build", "expansions/character/Goku/Goku.swf", out var entry).Should().BeTrue();
                entry.Sha256.Should().Be("abc123");
                entry.Length.Should().Be(42);
            }
            finally
            {
                BuildTrustStore.FilePath = prev;
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { /* ignore */ }
            }
        }

        [Fact]
        public void PruneEmptyDirectories_RemovesEmptySubfoldersAndKeepsNonEmptyDirs()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-prune-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(root, "CappyF_cfalcon_ftilt4"));
            Directory.CreateDirectory(Path.Combine(root, "nested", "empty_child"));
            Directory.CreateDirectory(Path.Combine(root, "common"));
            File.WriteAllText(Path.Combine(root, "common", "helper.as"), "package {}");
            try
            {
                var removed = JpexsCliService.PruneEmptyDirectories(root);
                removed.Should().Be(3);
                Directory.Exists(root).Should().BeTrue();
                Directory.Exists(Path.Combine(root, "common")).Should().BeTrue();
                Directory.Exists(Path.Combine(root, "CappyF_cfalcon_ftilt4")).Should().BeFalse();
                Directory.Exists(Path.Combine(root, "nested")).Should().BeFalse();
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { /* ignore */ }
            }
        }

        [Fact]
        public async Task EnsureAnnouncerMp3Async_WritesValidMp3WithoutId3v2Header()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-announcer-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                await ShellCharacterCloneService.EnsureAnnouncerMp3Async(root, "Cappy Falcon");
                var mp3Path = Path.Combine(root, "announcer.mp3");
                File.Exists(mp3Path).Should().BeTrue();
                var bytes = await File.ReadAllBytesAsync(mp3Path);
                bytes.Length.Should().BeGreaterThan(256);
                // Must start with MPEG frame sync (0xFF 0xFB/0xFA/0xF3/0xF2), not ID3v2 ("ID3").
                bytes[0].Should().Be(0xFF);
                (bytes[1] & 0xE0).Should().Be(0xE0);
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { /* ignore */ }
            }
        }

        [Fact]
        public void FlaCleanupSteps_Organize_PreservesDottedFlashSymbolNames()
        {
            var entries = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase)
            {
                ["DOMDocument.xml"] = System.Text.Encoding.UTF8.GetBytes(
                    "<DOMDocument xmlns=\"http://ns.adobe.com/xfl/2008/\"><symbols>" +
                    "<Include href=\"captainfalcon fla.Collison Box 29.xml\"/>" +
                    "<Include href=\"captainfalcon fla.ground Ref mc 25.xml\"/>" +
                    "<Include href=\"Item_jab.xml\"/>" +
                    "</symbols></DOMDocument>"),
                ["LIBRARY/captainfalcon fla.Collison Box 29.xml"] = System.Text.Encoding.UTF8.GetBytes(
                    "<DOMSymbolItem xmlns=\"http://ns.adobe.com/xfl/2008/\" name=\"captainfalcon fla.Collison Box 29\">" +
                    "<timeline><DOMTimeline name=\"captainfalcon fla.Collison Box 29\"><layers><DOMLayer name=\"Layer 1\">" +
                    "<frames><DOMFrame index=\"0\"><elements><DOMShape><edges><Edge edges=\"!0 0|100 0|100 100|0 100|0 0\"/></edges></DOMShape></elements></DOMFrame></frames>" +
                    "</DOMLayer></layers></DOMTimeline></timeline></DOMSymbolItem>"),
                ["LIBRARY/captainfalcon fla.ground Ref mc 25.xml"] = System.Text.Encoding.UTF8.GetBytes(
                    "<DOMSymbolItem xmlns=\"http://ns.adobe.com/xfl/2008/\" name=\"captainfalcon fla.ground Ref mc 25\">" +
                    "<timeline><DOMTimeline name=\"captainfalcon fla.ground Ref mc 25\"><layers><DOMLayer name=\"Layer 1\">" +
                    "<frames><DOMFrame index=\"0\"><elements><DOMShape/></elements></DOMFrame></frames>" +
                    "</DOMLayer></layers></DOMTimeline></timeline></DOMSymbolItem>")
            };
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["captainfalcon fla.Collison Box 29"] = "Animations/Stand/Movieclips/captainfalcon fla.Collison Box 29",
                ["captainfalcon fla.Collison Box 29.xml"] = "Animations/Stand/Movieclips/captainfalcon fla.Collison Box 29",
                ["captainfalcon fla.ground Ref mc 25"] = "Animations/Stand/Movieclips/captainfalcon fla.ground Ref mc 25",
                ["captainfalcon fla.ground Ref mc 25.xml"] = "Animations/Stand/Movieclips/captainfalcon fla.ground Ref mc 25",
            };
            var moved = FlaStepWizard.FlaCleanupSteps.RelocateLibraryFiles(entries, map);
            moved.Should().Be(2);
            entries.Should().ContainKey("LIBRARY/Animations/Stand/Movieclips/captainfalcon fla.Collison Box 29.xml");
            entries.Should().ContainKey("LIBRARY/Animations/Stand/Movieclips/captainfalcon fla.ground Ref mc 25.xml");
            entries.Should().NotContainKey("LIBRARY/Animations/Stand/Movieclips/captainfalcon fla.xml");

            var rewrittenDom = FlaStepWizard.FlaCleanupSteps.ApplyOrganizeXml(
                System.Text.Encoding.UTF8.GetString(entries["DOMDocument.xml"]), map);
            rewrittenDom.Should().Contain("href=\"Animations/Stand/Movieclips/captainfalcon fla.Collison Box 29.xml\"");
            rewrittenDom.Should().Contain("href=\"Animations/Stand/Movieclips/captainfalcon fla.ground Ref mc 25.xml\"");
            rewrittenDom.Should().NotContain("captainfalcon fla.xml");
        }

        [Fact]
        public void FlaCleanupSteps_HostGround_KeepsSecondaryStanceLayerOutsideGroundAndUnoutlined()
        {
            var hostXml =
                "<DOMSymbolItem xmlns=\"http://ns.adobe.com/xfl/2008/\" name=\"CappyF\">" +
                "<timeline><DOMTimeline name=\"CappyF\"><layers>" +
                "<DOMLayer name=\"Layer 1\"><frames>" +
                "<DOMFrame index=\"0\" duration=\"3\"><elements><DOMSymbolInstance libraryItemName=\"Animations/B_up_air/B_up_air\" name=\"stance\"/></elements></DOMFrame>" +
                "</frames></DOMLayer>" +
                "<DOMLayer name=\"Layer 2\"><frames>" +
                "<DOMFrame index=\"0\"><elements><DOMSymbolInstance libraryItemName=\"Animations/Stand/Stand\" name=\"stance\"/></elements></DOMFrame>" +
                "<DOMFrame index=\"1\"><elements><DOMSymbolInstance libraryItemName=\"Animations/Walk/Walk\" name=\"stance\"/></elements></DOMFrame>" +
                "<DOMFrame index=\"2\"><elements><DOMSymbolInstance libraryItemName=\"Animations/Run/Run\" name=\"stance\"/></elements></DOMFrame>" +
                "</frames></DOMLayer>" +
                "<DOMLayer name=\"Layer 3\"><frames>" +
                "<DOMFrame index=\"0\" duration=\"3\"><elements><DOMSymbolInstance libraryItemName=\"captainfalcon fla.ground Ref mc 25\"/></elements></DOMFrame>" +
                "</frames></DOMLayer>" +
                "</layers></DOMTimeline></timeline></DOMSymbolItem>";
            var doc = System.Xml.Linq.XDocument.Parse(hostXml);
            var layers = doc.Descendants().Single(e => e.Name.LocalName == "layers");

            FlaStepWizard.FlaCleanupSteps.RenameLayers(layers, "CappyF");
            FlaStepWizard.FlaCleanupSteps.Outline(layers, "CappyF");
            FlaStepWizard.FlaCleanupSteps.ApplyFoldersAndLock(layers, "CappyF", isDoc: false);

            var domLayers = layers.Elements().Where(e => e.Name.LocalName == "DOMLayer").ToList();
            var groundFolder = domLayers.SingleOrDefault(l =>
                string.Equals((string?)l.Attribute("name"), "Ground", StringComparison.OrdinalIgnoreCase) &&
                string.Equals((string?)l.Attribute("layerType"), "folder", StringComparison.OrdinalIgnoreCase));
            groundFolder.Should().NotBeNull();
            var groundIdx = domLayers.IndexOf(groundFolder!).ToString();

            // Both stance layers must stay outside Ground, un-outlined, and unlocked.
            var stanceLayers = domLayers.Where(l =>
                l.Descendants().Any(d => d.Name.LocalName == "DOMSymbolInstance" && (string?)d.Attribute("name") == "stance")).ToList();
            stanceLayers.Should().HaveCount(2);
            foreach (var sl in stanceLayers)
            {
                ((string?)sl.Attribute("parentLayerIndex")).Should().NotBe(groundIdx);
                ((string?)sl.Attribute("outline")).Should().NotBe("true");
                ((string?)sl.Attribute("locked")).Should().NotBe("true");
            }
            // Main 3-frame stance layer should be named "CappyF", not "CappyF 2".
            var mainStance = stanceLayers.Single(l =>
                l.Descendants().Count(d => d.Name.LocalName == "DOMSymbolInstance" && (string?)d.Attribute("name") == "stance") == 3);
            ((string?)mainStance.Attribute("name")).Should().Be("CappyF");

            // Ground ref layer should be inside Ground and outlined.
            var groundRef = domLayers.Single(l =>
                l.Descendants().Any(d => d.Name.LocalName == "DOMSymbolInstance" &&
                    ((string?)d.Attribute("libraryItemName") ?? "").Contains("ground Ref")));
            ((string?)groundRef.Attribute("parentLayerIndex")).Should().Be(groundIdx);
            ((string?)groundRef.Attribute("outline")).Should().Be("true");
        }

        [Fact]
        public void FlaBoxLayerMerge_AllowsFlashAutoGeneratedFlaLinkageCollisionSymbols()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-box-fla-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            var flaPath = Path.Combine(root, "CappyF.fla");
            try
            {
                using (var zip = System.IO.Compression.ZipFile.Open(flaPath, System.IO.Compression.ZipArchiveMode.Create))
                {
                    void Add(string name, string content)
                    {
                        var e = zip.CreateEntry(name);
                        using var sw = new StreamWriter(e.Open(), new System.Text.UTF8Encoding(false));
                        sw.Write(content);
                    }
                    Add("DOMDocument.xml",
                        "<DOMDocument xmlns=\"http://ns.adobe.com/xfl/2008/\"><symbols>" +
                        "<Include href=\"Animations/Stand/Movieclips/captainfalcon fla.Collison Box 29.xml\"/>" +
                        "<Include href=\"Item_jab.xml\"/>" +
                        "</symbols></DOMDocument>");
                    Add("LIBRARY/Animations/Stand/Movieclips/captainfalcon fla.Collison Box 29.xml",
                        "<DOMSymbolItem xmlns=\"http://ns.adobe.com/xfl/2008/\" name=\"Animations/Stand/Movieclips/captainfalcon fla.Collison Box 29\" linkageClassName=\"captainfalcon_fla.CollisonBox_29\" linkageExportForAS=\"true\">" +
                        "<timeline><DOMTimeline name=\"captainfalcon fla.Collison Box 29\"><layers>" +
                        "<DOMLayer name=\"Actions\"><frames><DOMFrame index=\"0\"><Actionscript><script><![CDATA[this.visible = false;\n]]></script></Actionscript><elements/></DOMFrame></frames></DOMLayer>" +
                        "<DOMLayer name=\"Shape\"><frames><DOMFrame index=\"0\"><elements><DOMShape/></elements></DOMFrame></frames></DOMLayer>" +
                        "</layers></DOMTimeline></timeline></DOMSymbolItem>");
                    Add("LIBRARY/Item_jab.xml",
                        "<DOMSymbolItem xmlns=\"http://ns.adobe.com/xfl/2008/\" name=\"Item_jab\">" +
                        "<timeline><DOMTimeline name=\"Item_jab\"><layers>" +
                        "<DOMLayer name=\"HitBox\" outline=\"true\"><frames><DOMFrame index=\"0\" duration=\"2\"><elements><DOMSymbolInstance libraryItemName=\"Animations/Stand/Movieclips/captainfalcon fla.Collison Box 29\" name=\"hitBox\"/></elements></DOMFrame></frames></DOMLayer>" +
                        "<DOMLayer name=\"HitBox\" outline=\"true\"><frames><DOMFrame index=\"0\" duration=\"2\"><elements><DOMSymbolInstance libraryItemName=\"Animations/Stand/Movieclips/captainfalcon fla.Collison Box 29\" name=\"hitBox2\"/></elements></DOMFrame></frames></DOMLayer>" +
                        "</layers></DOMTimeline></timeline></DOMSymbolItem>");
                }

                var result = FlaStepWizard.FlaCleanupSteps.Merge(flaPath);
                result.Ok.Should().BeTrue(result.Message);

                using var verify = System.IO.Compression.ZipFile.OpenRead(flaPath);
                using var sr = new StreamReader(verify.GetEntry("LIBRARY/Item_jab.xml")!.Open());
                var doc = System.Xml.Linq.XDocument.Parse(sr.ReadToEnd());
                var hitLayers = doc.Descendants().Where(e => e.Name.LocalName == "DOMLayer" && (string?)e.Attribute("name") == "HitBox").ToList();
                hitLayers.Should().HaveCount(1);
                hitLayers[0].Descendants().Count(e => e.Name.LocalName == "DOMSymbolInstance").Should().Be(2);
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { /* ignore */ }
            }
        }

        private static byte[] SymbolSwf(string className)
        {
            var name = System.Text.Encoding.UTF8.GetBytes(className);
            var bodyLen = 4 + name.Length + 1;
            var length = 13 + 2 + bodyLen + 2;
            var swf = new byte[length];
            swf[0] = (byte)'F';
            swf[1] = (byte)'W';
            swf[2] = (byte)'S';
            swf[3] = 10;
            swf[4] = (byte)length;
            swf[5] = (byte)(length >> 8);
            swf[6] = (byte)(length >> 16);
            swf[7] = (byte)(length >> 24);
            swf[10] = 1;
            swf[11] = 1;
            var code = (76 << 6) | bodyLen;
            swf[13] = (byte)code;
            swf[14] = (byte)(code >> 8);
            swf[15] = 1;
            swf[17] = 1;
            System.Buffer.BlockCopy(name, 0, swf, 19, name.Length);
            return swf;
        }
    }
}
