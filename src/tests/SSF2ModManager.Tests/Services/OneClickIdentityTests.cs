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
    }
}
