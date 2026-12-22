using System.IO;
using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class OneClickIdentityTests
    {
        [Fact]
        public void TimelineFlaRoot_FromDocument()
        {
            SwfPackage.TimelineFlaRoot("knuckles_fla.MainTimeline").Should().Be("knuckles");
            SwfPackage.IsIgnoredTimelineRoot("misc").Should().BeTrue();
            SwfPackage.IsIgnoredTimelineRoot("menu_modes").Should().BeTrue();
            SwfPackage.IsIgnoredTimelineRoot("knuckles").Should().BeFalse();
        }

        [Fact]
        public void ClassifyDirectory_KnucklesPack_ListsFightersNotMisc()
        {
            var root = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "SSF2ModManager", "temp", "analyze-knuckles", "extract");
            var dat100 = Path.Combine(root, "data", "DAT100.ssf");
            if (!File.Exists(dat100))
                return; // optional live fixture from the analyze folder

            var receipt = OneClickReceive.ClassifyDirectory(root);
            receipt.Items.Should().Contain(i =>
                i.Kind == OneClickKind.Character
                && i.Id == "knuckles"
                && i.OriginalName == "Knuckles");
            receipt.Items.Should().NotContain(i =>
                (i.Id ?? "").Contains("misc", StringComparison.OrdinalIgnoreCase)
                || (i.RelativePath ?? "").Contains("DAT8", StringComparison.OrdinalIgnoreCase)
                || (i.RelativePath ?? "").Contains("DAT32", StringComparison.OrdinalIgnoreCase)
                || (i.RelativePath ?? "").Contains("DAT43", StringComparison.OrdinalIgnoreCase)
                || (i.RelativePath ?? "").Contains("DAT84", StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public void PruneCompanionReplacerArtifacts_DropsRestareaKirbyAndUncompressedDuplicate()
        {
            var temp = Path.Combine(Path.GetTempPath(), "ssf2mm-prune-test-" + Guid.NewGuid().ToString("N"));
            var sub = Path.Combine(temp, "X_Mod");
            Directory.CreateDirectory(sub);
            try
            {
                var dat269 = Path.Combine(sub, "DAT269.ssf");
                var dat117 = Path.Combine(sub, "DAT117.ssf");
                var dat13 = Path.Combine(sub, "DAT13.ssf");
                var dup = Path.Combine(temp, "megaman (DAT Uncompressed).ssf");
                File.WriteAllBytes(dat269, Array.Empty<byte>());
                File.WriteAllBytes(dat117, Array.Empty<byte>());
                File.WriteAllBytes(dat13, Array.Empty<byte>());
                File.WriteAllBytes(dup, Array.Empty<byte>());

                var receipt = new OneClickReceipt { ExtractedRoot = temp };
                receipt.Items.Add(new OneClickItem { Kind = OneClickKind.Character, Id = "megaman", OriginalName = "Mega Man", FullPath = dat269, RelativePath = "X_Mod/DAT269.ssf", Selected = true });
                receipt.Items.Add(new OneClickItem { Kind = OneClickKind.Character, Id = "kirby", OriginalName = "Kirby", FullPath = dat117, RelativePath = "X_Mod/DAT117.ssf", Selected = true });
                receipt.Items.Add(new OneClickItem { Kind = OneClickKind.Stage, Id = "restarea", OriginalName = "Rest Area", FullPath = dat13, RelativePath = "X_Mod/DAT13.ssf", Selected = true });
                receipt.Items.Add(new OneClickItem { Kind = OneClickKind.Character, Id = "megaman", OriginalName = "Mega Man", FullPath = dup, RelativePath = "megaman (DAT Uncompressed).ssf", Selected = true });

                OneClickReceive.PruneCompanionReplacerArtifacts(receipt);

                receipt.Items.Should().ContainSingle();
                receipt.Items[0].FullPath.Should().Be(dat269);
            }
            finally
            {
                try { Directory.Delete(temp, true); } catch { }
            }
        }

        [Fact]
        public void PruneCompanionReplacerArtifacts_KeepsStandaloneKirbyMod()
        {
            var temp = Path.Combine(Path.GetTempPath(), "ssf2mm-kirby-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            try
            {
                var dat117 = Path.Combine(temp, "DAT117.ssf");
                File.WriteAllBytes(dat117, Array.Empty<byte>());
                var receipt = new OneClickReceipt { ExtractedRoot = temp };
                receipt.Items.Add(new OneClickItem { Kind = OneClickKind.Character, Id = "kirby", OriginalName = "Kirby", FullPath = dat117, RelativePath = "DAT117.ssf", Selected = true });

                OneClickReceive.PruneCompanionReplacerArtifacts(receipt);

                receipt.Items.Should().ContainSingle();
                receipt.Items[0].Id.Should().Be("kirby");
            }
            finally
            {
                try { Directory.Delete(temp, true); } catch { }
            }
        }

        [Fact]
        public void ClassifyDirectory_VanillaReplacerDats_KeepsOnlySingleCharacterAndCostume()
        {
            var vanilla = @"C:\Program Files (x86)\Super Smash Flash 2 Beta\data";
            var dats = new[] { 13, 43, 67, 117, 141, 175, 202, 231, 235, 269 };
            if (!dats.All(d => File.Exists(Path.Combine(vanilla, $"DAT{d}.ssf"))))
                return;

            var temp = Path.Combine(Path.GetTempPath(), "ssf2mm-xmod-test-" + Guid.NewGuid().ToString("N"));
            var sub = Path.Combine(temp, "X_Mod (SSF2 Beta 1.4.0.1)");
            Directory.CreateDirectory(sub);
            try
            {
                foreach (var d in dats)
                    File.Copy(Path.Combine(vanilla, $"DAT{d}.ssf"), Path.Combine(sub, $"DAT{d}.ssf"));
                File.Copy(Path.Combine(vanilla, "DAT269.ssf"), Path.Combine(temp, "megaman (DAT Uncompressed).ssf"));

                var receipt = OneClickReceive.ClassifyDirectory(temp);
                receipt.Items.Where(i => i.Kind == OneClickKind.Character).Should().ContainSingle(i => i.Id == "megaman");
                receipt.Items.Where(i => i.Kind == OneClickKind.Costume).Should().ContainSingle(i => i.Id == "megaman");
                receipt.Items.Where(i => i.Kind == OneClickKind.Stage).Should().BeEmpty();
                receipt.Items.Where(i => i.Kind == OneClickKind.Song).Should().BeEmpty();
            }
            finally
            {
                try { Directory.Delete(temp, true); } catch { }
            }
        }
    }
}
