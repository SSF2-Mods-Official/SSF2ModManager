using SSF2ModManager.Models;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class BrowseModFilterTests
    {
        [Fact]
        public void ReceiptIntro_MentionsReplacementOnlyWhenListed()
        {
            var plain = new OneClickReceipt { Items = { new OneClickItem { Kind = OneClickKind.Stage, RelativePath = "own/s.ssf" } } };
            Assert.Equal("Choose what to install into SSF2 Shell.\n\n" + OneClickReceive.TempNote(false), OneClickReceive.ReceiptIntro(plain));

            plain.Items.Add(new OneClickItem { Kind = OneClickKind.Stage, RelativePath = "Over FD/s.ssf", Selected = false, Note = "Replaces a built-in stage" });
            plain.LeftOutNineB = 2;
            var intro = OneClickReceive.ReceiptIntro(plain);
            Assert.Contains("replaces a built-in stage", intro);
            Assert.Contains("2 file(s) made for SSF2 0.9b were left out", intro);
            Assert.DoesNotContain("folder named Over", intro);
        }

        [Fact]
        public void NothingToInstall_ExplainsWhy()
        {
            Assert.Null(OneClickReceive.NothingToInstallMessage(new OneClickReceipt
            {
                Items = { new OneClickItem { Kind = OneClickKind.Stage, RelativePath = "s.ssf" } }
            }));
            var nine = OneClickReceive.NothingToInstallMessage(new OneClickReceipt { LeftOutNineB = 12, LeftOutUnknown = 3 }, "CR7");
            Assert.Contains("CR7 can't be installed", nine);
            Assert.Contains("12 file(s) are made for SSF2 0.9b", nine);
            Assert.Contains("3 file(s) aren't", nine);
            Assert.Contains("no SSF2 game files", OneClickReceive.NothingToInstallMessage(new OneClickReceipt()));
            Assert.Contains(ManagerTemp.Root, nine);
            Assert.Contains("has been deleted", nine);
        }

        [Fact]
        public void ReceiptIntro_SaysWhereDownloadIsAndThatItIsDeleted()
        {
            var intro = OneClickReceive.ReceiptIntro(new OneClickReceipt
            {
                Items = { new OneClickItem { Kind = OneClickKind.Stage, RelativePath = "s.ssf", Selected = true } }
            });
            Assert.Contains(ManagerTemp.Root, intro);
            Assert.Contains("is deleted when you install or cancel", intro);
        }

        [Fact]
        public void ExtractGuard_AllowsSsfAndNamesBlockedType()
        {
            long bytes = 0;
            var count = 0;
            Assert.Null(ArchiveExtractGuard.Reject(@"SSF2 CR7\dat36.ssf", 1000, ref bytes, ref count));
            var blocked = ArchiveExtractGuard.Reject(@"SSF2 CR7\setup.exe", 1000, ref bytes, ref count);
            Assert.Contains(".exe", blocked);
        }

        [Theory]
        [InlineData("Characters", "character")]
        [InlineData("Maps", "stage")]
        [InlineData("Sounds", "music")]
        [InlineData("Skins", "mod")]
        [InlineData("Game files", "mod")]
        [InlineData(null, "mod")]
        public void KindFor_RootCategory(string? root, string kind)
        {
            Assert.Equal(kind, BrowseModFilter.KindFor(root));
        }
    }
}
