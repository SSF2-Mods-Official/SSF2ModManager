using System;
using System.IO;
using System.Text.Json;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests
{
    public class PeptideSetupTests
    {
        [Fact]
        public void InstallDirectory_PlacesPeptideBesideSsf2Shell()
        {
            var temp = Path.Combine(Path.GetTempPath(), "ssf2mm-pep-" + Guid.NewGuid().ToString("N"));
            var shell = Path.Combine(temp, "SSF2 Shell");
            var expected = Path.Combine(temp, "Peptide");

            Assert.Equal(expected, PeptideSetup.InstallDirectory(shell));
        }

        [Fact]
        public void ReleaseTag_RoundTrips()
        {
            var temp = Path.Combine(Path.GetTempPath(), "ssf2mm-pep-tag-" + Guid.NewGuid().ToString("N"));
            try
            {
                Assert.Null(PeptideSetup.ReadReleaseTag(temp));
                PeptideSetup.WriteReleaseTag(temp, "v1.0.0-beta.5\n");
                Assert.Equal("v1.0.0-beta.5", PeptideSetup.ReadReleaseTag(temp));
            }
            finally
            {
                var exportDir = Path.Combine(temp, "Peptide", "my_char", "export");
                if (Directory.Exists(exportDir))
                {
                    try { Directory.Delete(exportDir, recursive: false); } catch { /* ignore */ }
                }
                if (Directory.Exists(temp))
                    Directory.Delete(temp, recursive: true);
            }
        }

        [Fact]
        public void ParseRemoteRelease_PicksWindowsZipAsset()
        {
            const string json = """
            {
              "tag_name": "v1.0.0-beta.5",
              "assets": [
                { "name": "Linux.-.Peptide.1.0.0-beta.5.zip", "browser_download_url": "https://example.invalid/linux.zip" },
                { "name": "Mac.-.Peptide.1.0.0-beta.5.zip", "browser_download_url": "https://example.invalid/mac.zip" },
                { "name": "Windows.-.Peptide.1.0.0-beta.5.zip", "browser_download_url": "https://example.invalid/win.zip" }
              ]
            }
            """;
            using var doc = JsonDocument.Parse(json);
            var release = PeptideSetup.ParseRemoteRelease(doc.RootElement);
            Assert.NotNull(release);
            Assert.Equal("v1.0.0-beta.5", release!.Tag);
            Assert.Equal("https://example.invalid/win.zip", release.ZipUrl);
        }

        [Fact]
        public void FindPeptideProjectInFolder_FindsProjectUnderPeptideSubdir()
        {
            var temp = Path.Combine(Path.GetTempPath(), "ssf2mm-pep-proj-" + Guid.NewGuid().ToString("N"));
            try
            {
                var projDir = Path.Combine(temp, "Peptide", "my_char");
                Directory.CreateDirectory(projDir);
                var projFile = Path.Combine(projDir, "my_char.fraytools");
                File.WriteAllText(projFile, "{}");

                Assert.Equal(projFile, PeptideSetup.FindPeptideProjectInFolder(temp));
            }
            finally
            {
                var exportDir = Path.Combine(temp, "Peptide", "my_char", "export");
                if (Directory.Exists(exportDir))
                {
                    try { Directory.Delete(exportDir, recursive: false); } catch { /* ignore */ }
                }
                if (Directory.Exists(temp))
                    Directory.Delete(temp, recursive: true);
            }
        }

        [Fact]
        public void LinkExportFolderToModRoot_RoutesExportsToModRoot()
        {
            var temp = Path.Combine(Path.GetTempPath(), "ssf2mm-pep-junc-" + Guid.NewGuid().ToString("N"));
            var modRoot = Path.Combine(temp, "mod");
            var projDir = Path.Combine(temp, "Peptide Projects", "character", "my_char");
            try
            {
                Directory.CreateDirectory(modRoot);
                Directory.CreateDirectory(projDir);
                var projFile = Path.Combine(projDir, "my_char.fraytools");
                File.WriteAllText(projFile, "{}");

                Assert.True(PeptideSetup.LinkExportFolderToModRoot(projFile, modRoot));
                var exportDir = Path.Combine(projDir, "export");
                Assert.True((File.GetAttributes(exportDir) & FileAttributes.ReparsePoint) != 0);

                File.WriteAllText(Path.Combine(exportDir, "MyChar.swf"), "swf-bytes");
                Assert.True(File.Exists(Path.Combine(modRoot, "MyChar.swf")));
                Assert.Equal("swf-bytes", File.ReadAllText(Path.Combine(modRoot, "MyChar.swf")));
            }
            finally
            {
                var exportDir = Path.Combine(projDir, "export");
                if (Directory.Exists(exportDir))
                {
                    try { Directory.Delete(exportDir, recursive: false); } catch { /* ignore */ }
                }
                if (Directory.Exists(temp))
                    Directory.Delete(temp, recursive: true);
            }
        }

        [Fact]
        public void LinkExportFolderToModRoot_RefusesAncestorCycle()
        {
            var temp = Path.Combine(Path.GetTempPath(), "ssf2mm-pep-cycle-" + Guid.NewGuid().ToString("N"));
            try
            {
                var projDir = Path.Combine(temp, "Peptide", "my_char");
                Directory.CreateDirectory(projDir);
                var projFile = Path.Combine(projDir, "my_char.fraytools");
                File.WriteAllText(projFile, "{}");

                Assert.False(PeptideSetup.LinkExportFolderToModRoot(projFile, temp));
                Assert.False(Directory.Exists(Path.Combine(projDir, "export")));
            }
            finally
            {
                if (Directory.Exists(temp))
                    Directory.Delete(temp, recursive: true);
            }
        }

        [Fact]
        public void ScaffoldGenericFrayStageScripts_IsRecognizedByFrayStageExportService()
        {
            var temp = Path.Combine(Path.GetTempPath(), "ssf2mm-fray-scaf-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(Path.Combine(temp, "src", "library"));
                File.WriteAllText(Path.Combine(temp, "info.json"), "{\"id\":\"my_stage\"}");
                File.WriteAllText(Path.Combine(temp, "src", "library", "manifest.json"), "{}");

                var scriptsDir = Path.Combine(temp, "src", "scripts");
                PeptideSetup.ScaffoldGenericFrayStageScripts(scriptsDir, "my_stage");

                var located = FrayStageExportService.Locate(temp);
                Assert.NotNull(located);
                var packPath = FrayStageExportService.EmbedPackPath(located!.Main);
                Assert.NotNull(packPath);
                Assert.EndsWith(Path.Combine("_pack", "Stage.bin"), packPath!, StringComparison.OrdinalIgnoreCase);
            }
            finally
            {
                if (Directory.Exists(temp))
                    Directory.Delete(temp, recursive: true);
            }
        }

        [Fact]
        public void IsSsf2ApiClass_FiltersDonorStageClips()
        {
            Assert.True(FrayStageExportService.IsSsf2ApiClass("SSF2Stage"));
            Assert.True(FrayStageExportService.IsSsf2ApiClass("SSF2API"));
            Assert.True(FrayStageExportService.IsSsf2ApiClass("CState"));
            Assert.True(FrayStageExportService.IsSsf2ApiClass("ControlBits"));
            Assert.True(FrayStageExportService.IsSsf2ApiClass("fl.motion.AdjustColor"));
            Assert.False(FrayStageExportService.IsSsf2ApiClass("smashville_fla.BlathersSleep_17"));
            Assert.False(FrayStageExportService.IsSsf2ApiClass("Cool_Ville_2_UFO"));
            Assert.False(FrayStageExportService.IsSsf2ApiClass("RainWeather"));
        }

        [Fact]
        public async System.Threading.Tasks.Task ExportAsync_CompilesRealCoolVille2IfPresent()
        {
            const string src = @"C:\Users\<you>\Documents\GitHub\SSF2 Mod Manager Test Build\SSF2 Shell\expansions\stages\Cool Ville 2";
            if (!Directory.Exists(src) || string.IsNullOrWhiteSpace(AppPaths.Next2FlashRoot))
                return;

            var tmp = Path.Combine(Path.GetTempPath(), "ssf2mm-cv2-real-" + Guid.NewGuid().ToString("N"));
            try
            {
                CopyDirectory(src, tmp);
                var result = await FrayStageExportService.ExportAsync(tmp);
                Assert.True(result.Ok, result.Log.Length > 2000 ? result.Log[^2000..] : result.Log);
                Assert.True(File.Exists(result.Swf));
            }
            finally
            {
                if (Directory.Exists(tmp))
                    Directory.Delete(tmp, recursive: true);
            }
        }

        private static void CopyDirectory(string source, string dest)
        {
            Directory.CreateDirectory(dest);
            foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
            {
                var rel = Path.GetRelativePath(source, file);
                var target = Path.Combine(dest, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(file, target, overwrite: true);
            }
        }
    }
}
