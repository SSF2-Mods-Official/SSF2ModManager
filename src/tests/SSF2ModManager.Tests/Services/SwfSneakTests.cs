using System.IO;
using System.IO.Compression;
using System.Text;
using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class SwfSneakTests
    {
        [Fact]
        public void PlainUrlLoader_IsRefused()
        {
            SwfApiScan.RefusedIn(Fws("....URLLoader....")).Should().Contain("URLLoader");
        }

        [Fact]
        public void SplitUrlLoader_IsRefused()
        {
            var body = Encoding.ASCII.GetBytes("FWS....URL\0\0Loader....");
            SwfApiScan.RefusedIn(body).Should().Contain("URLLoader");
        }

        [Fact]
        public void NestedSwf_IsRefused()
        {
            var inner = Cws("URLLoader");
            var outer = new byte[8 + inner.Length];
            Encoding.ASCII.GetBytes("FWS").CopyTo(outer, 0);
            inner.CopyTo(outer, 8);
            SwfApiScan.RefusedIn(outer).Should().Contain("URLLoader");
        }

        [Fact]
        public void Garbage_IsUnreadable()
        {
            SwfApiScan.RefusedIn(Encoding.ASCII.GetBytes("not-a-swf")).Should().Contain("unreadable");
        }

        [Fact]
        public void NestedFalseCwsMark_DoesNotMakeOuterUnreadable()
        {
            // Inflated body contains the letters "CWS" but not a real nested SWF.
            var hits = SwfApiScan.RefusedIn(Fws("safe....CWS....payload"));
            hits.Should().NotContain("unreadable");
            hits.Should().BeEmpty();
        }

        [Fact]
        public void KnucklesDat100_IsReadable()
        {
            var path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "SSF2ModManager", "temp", "analyze-knuckles", "extract", "data", "DAT100.ssf");
            if (!File.Exists(path))
                return;
            var hits = SwfApiScan.RefusedIn(path);
            hits.Should().NotContain("unreadable");
        }

        [Fact]
        public void FileStream_IsRefused()
        {
            SwfApiScan.RefusedIn(Fws("new FileStream()")).Should().Contain("FileStream");
        }

        [Fact]
        public void GetDefinitionByName_Alone_IsAllowed()
        {
            SwfApiScan.RefusedIn(Fws("getDefinitionByName(\"flash.filters.GradientBevelFilter\")"))
                .Should().BeEmpty();
        }

        [Fact]
        public void GetDefinitionByName_WithUrlLoader_StillRefusesLoader()
        {
            SwfApiScan.RefusedIn(Fws("getDefinitionByName(\"flash.net.URLLoader\")"))
                .Should().Contain("URLLoader");
        }

        [Fact]
        public void LoadBytes_IsRefused()
        {
            SwfApiScan.RefusedIn(Fws("loader.loadBytes(hidden)")).Should().Contain("loadBytes");
        }

        [Fact]
        public void FromCharCode_IsRefused()
        {
            SwfApiScan.RefusedIn(Fws("String.fromCharCode(70,105,108,101)")).Should().Contain("fromCharCode");
        }

        [Fact]
        public void EngineName_Passes()
        {
            SwfApiScan.RefusedIn(Fws("com.mcleodgaming.ssf2.Main")).Should().BeEmpty();
        }

        [Fact]
        public void OutsidePath_IsRefused()
        {
            ModFolder.Inside("../secrets.txt").Should().BeFalse();
            ModFolder.Inside("C:/Users/me/Desktop/note.txt").Should().BeFalse();
            ModFolder.Inside("/etc/passwd").Should().BeFalse();
            ModFolder.Inside("notes/readme.txt").Should().BeTrue();
        }

        [Fact]
        public void FailedScan_IsNotRemembered()
        {
            var root = Path.Combine(Path.GetTempPath(), "sneak-" + Guid.NewGuid().ToString("N"));
            var trust = Path.Combine(root, "trust.json");
            Directory.CreateDirectory(Path.Combine(root, "expansions", "mods", "bad"));
            File.WriteAllBytes(Path.Combine(root, "expansions", "mods", "bad", "mod.swf"), Fws("FileStream"));
            File.WriteAllBytes(Path.Combine(root, "SSF2.swf"), Fws("booter"));
            var previous = BuildTrustStore.FilePath;
            try
            {
                BuildTrustStore.FilePath = trust;
                var report = BuildTrust.Check(root);
                report.DoNotRun.Should().NotBeEmpty();
                BuildTrustStore.TryGet(root, "expansions/mods/bad/mod.swf", out _).Should().BeFalse();
            }
            finally
            {
                BuildTrustStore.FilePath = previous;
                Directory.Delete(root, true);
            }
        }

        [Fact]
        public void LegacySsf2mmModSwf_IsNotAudited()
        {
            var root = Path.Combine(Path.GetTempPath(), "sneak-" + Guid.NewGuid().ToString("N"));
            var trust = Path.Combine(root, "trust.json");
            var legacy = Path.Combine(root, "expansions", "ssf2mm", "expansions", "mod.swf");
            Directory.CreateDirectory(Path.GetDirectoryName(legacy)!);
            File.WriteAllBytes(legacy, Fws("FileStream"));
            File.WriteAllBytes(Path.Combine(root, "SSF2.swf"), Fws("booter"));
            var previous = BuildTrustStore.FilePath;
            try
            {
                BuildTrustStore.FilePath = trust;
                var report = BuildTrust.Check(root);
                report.DoNotRun.Should().BeEmpty();
            }
            finally
            {
                BuildTrustStore.FilePath = previous;
                Directory.Delete(root, true);
            }
        }

        [Fact]
        public void PassedScan_IsRemembered()
        {
            var root = Path.Combine(Path.GetTempPath(), "sneak-" + Guid.NewGuid().ToString("N"));
            var trust = Path.Combine(root, "trust.json");
            var mod = Path.Combine(root, "expansions", "mods", "ok", "mod.swf");
            Directory.CreateDirectory(Path.GetDirectoryName(mod)!);
            File.WriteAllBytes(mod, Fws("com.mcleodgaming.ssf2.Main"));
            File.WriteAllBytes(Path.Combine(root, "SSF2.swf"), Fws("booter"));
            var previous = BuildTrustStore.FilePath;
            try
            {
                BuildTrustStore.FilePath = trust;
                var report = BuildTrust.Check(root);
                report.DoNotRun.Should().BeEmpty();
                BuildTrustStore.TryGet(root, "expansions/mods/ok/mod.swf", out var entry).Should().BeTrue();
                entry.Sha256.Should().Be(BuildTrustStore.Sha256(mod));
                entry.Rules.Should().Be(SwfApiScan.RulesId);
            }
            finally
            {
                BuildTrustStore.FilePath = previous;
                Directory.Delete(root, true);
            }
        }

        [Fact]
        public void StaleRules_AreScannedAgain()
        {
            var root = Path.Combine(Path.GetTempPath(), "sneak-" + Guid.NewGuid().ToString("N"));
            var trust = Path.Combine(root, "trust.json");
            var mod = Path.Combine(root, "expansions", "mods", "hid", "mod.swf");
            Directory.CreateDirectory(Path.GetDirectoryName(mod)!);
            File.WriteAllBytes(mod, Fws("String.fromCharCode(1)"));
            File.WriteAllBytes(Path.Combine(root, "SSF2.swf"), Fws("booter"));
            var previous = BuildTrustStore.FilePath;
            try
            {
                BuildTrustStore.FilePath = trust;
                BuildTrustStore.Remember(root, "expansions/mods/hid/mod.swf", BuildTrustStore.Sha256(mod), new FileInfo(mod).Length, BuildTrustStore.UnixSeconds(mod), "old-rules");
                var report = BuildTrust.Check(root);
                report.DoNotRun.Should().Contain(item => item.Contains("fromCharCode"));
                BuildTrustStore.TryGet(root, "expansions/mods/hid/mod.swf", out var entry).Should().BeTrue();
                entry.Rules.Should().Be("old-rules");
            }
            finally
            {
                BuildTrustStore.FilePath = previous;
                Directory.Delete(root, true);
            }
        }

        [Fact]
        public void EnsureClean_ProceedAnyway_ApprovesExactHashOnly()
        {
            var root = Path.Combine(Path.GetTempPath(), "sneak-allow-" + Guid.NewGuid().ToString("N"));
            var allowPath = Path.Combine(root, "allowlist.json");
            Directory.CreateDirectory(root);
            var flagged = Fws("new URLLoader()");
            var modified = Fws("new URLLoader() ");
            var prevOverride = SwfApiScan.ConfirmProceedOverride;
            var prevAllowPath = SwfApiScan.AllowlistPathOverride;
            try
            {
                SwfApiScan.AllowlistPathOverride = allowPath;
                SwfApiScan.ResetAllowlistCache();

                SwfApiScan.ConfirmProceedOverride = null;
                var throwNull = () => SwfApiScan.EnsureClean(flagged, "test.swf");
                throwNull.Should().Throw<InvalidDataException>();

                SwfApiScan.ConfirmProceedOverride = (_, _) => false;
                var throwDecline = () => SwfApiScan.EnsureClean(flagged, "test.swf");
                throwDecline.Should().Throw<InvalidDataException>();

                var prompts = 0;
                SwfApiScan.ConfirmProceedOverride = (_, _) =>
                {
                    prompts++;
                    return true;
                };
                SwfApiScan.EnsureClean(flagged, "test.swf");
                prompts.Should().Be(1);
                SwfApiScan.IsUserAllowed(flagged).Should().BeTrue();

                // Subsequent checks succeed without prompting again, even with null override
                SwfApiScan.ConfirmProceedOverride = null;
                SwfApiScan.ResetAllowlistCache();
                SwfApiScan.EnsureClean(flagged, "test.swf");

                // Modifying 1 byte invalidates approval
                SwfApiScan.IsUserAllowed(modified).Should().BeFalse();
                var throwModified = () => SwfApiScan.EnsureClean(modified, "test.swf");
                throwModified.Should().Throw<InvalidDataException>();
            }
            finally
            {
                SwfApiScan.ConfirmProceedOverride = prevOverride;
                SwfApiScan.AllowlistPathOverride = prevAllowPath;
                SwfApiScan.ResetAllowlistCache();
                Directory.Delete(root, true);
            }
        }

        private static byte[] Fws(string body)
        {
            var text = "FWS" + body;
            return Encoding.ASCII.GetBytes(text);
        }

        private static byte[] Cws(string body)
        {
            var raw = Encoding.ASCII.GetBytes(body);
            using var payload = new MemoryStream();
            using (var zlib = new ZLibStream(payload, CompressionLevel.SmallestSize, true))
                zlib.Write(raw, 0, raw.Length);
            var compressed = payload.ToArray();
            var result = new byte[8 + compressed.Length];
            Encoding.ASCII.GetBytes("CWS").CopyTo(result, 0);
            compressed.CopyTo(result, 8);
            return result;
        }
    }
}
