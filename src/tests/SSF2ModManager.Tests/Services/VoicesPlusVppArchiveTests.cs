using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class VoicesPlusVppArchiveTests
    {
        [Fact]
        public void RoundTrip_AllPackageKinds_MaterializesValidBytes()
        {
            var tagPool = new[]
            {
                new VoicesPlusVppArchive.SwfTag(9, false, new byte[] { 0xFF, 0x00, 0x00 }), // SetBackgroundColor
                new VoicesPlusVppArchive.SwfTag(82, true, Encoding.ASCII.GetBytes("register(\"mario\")"))
            };
            var headerMid = new byte[] { 0x78, 0x00, 0x05, 0x5F, 0x00, 0x00, 0x0F, 0xA0, 0x00, 0x00, 0x18, 0x01, 0x00 };

            var entries = new[]
            {
                new VoicesPlusVppArchive.VppEntry
                {
                    RelativePath = "readme.txt",
                    Kind = VoicesPlusVppArchive.PackageKind.Raw,
                    RawBytes = Encoding.UTF8.GetBytes("hello")
                },
                new VoicesPlusVppArchive.VppEntry
                {
                    RelativePath = "fws.swf",
                    Kind = VoicesPlusVppArchive.PackageKind.SwfFws,
                    SwfVersion = 15,
                    HeaderMid = headerMid,
                    TagRefs = new[] { 0, 1 }
                },
                new VoicesPlusVppArchive.VppEntry
                {
                    RelativePath = "cws.swf",
                    Kind = VoicesPlusVppArchive.PackageKind.SwfCws,
                    SwfVersion = 15,
                    HeaderMid = headerMid,
                    TagRefs = new[] { 0, 1 }
                },
                new VoicesPlusVppArchive.VppEntry
                {
                    RelativePath = "fws.ssf",
                    Kind = VoicesPlusVppArchive.PackageKind.SsfFws,
                    SwfVersion = 15,
                    HeaderMid = headerMid,
                    TagRefs = new[] { 0, 1 }
                },
                new VoicesPlusVppArchive.VppEntry
                {
                    RelativePath = "cws.ssf",
                    Kind = VoicesPlusVppArchive.PackageKind.SsfCws,
                    SwfVersion = 15,
                    HeaderMid = headerMid,
                    TagRefs = new[] { 0, 1 }
                }
            };

            using var vppStream = new MemoryStream();
            VoicesPlusVppArchive.Write(vppStream, tagPool, entries);
            vppStream.Position = 0;

            var read = VoicesPlusVppArchive.Read(vppStream);
            read.TagPool.Should().HaveCount(2);
            read.Entries.Should().HaveCount(5);

            var raw = VoicesPlusVppArchive.MaterializeEntry(read.Entries[0], read.TagPool);
            Encoding.UTF8.GetString(raw).Should().Be("hello");

            var swfFws = VoicesPlusVppArchive.MaterializeEntry(read.Entries[1], read.TagPool);
            Encoding.ASCII.GetString(swfFws, 0, 3).Should().Be("FWS");

            var swfCws = VoicesPlusVppArchive.MaterializeEntry(read.Entries[2], read.TagPool);
            Encoding.ASCII.GetString(swfCws, 0, 3).Should().Be("CWS");
            SwfPackage.ToSwf(swfCws).Should().Equal(swfFws);

            var ssfFws = VoicesPlusVppArchive.MaterializeEntry(read.Entries[3], read.TagPool);
            ssfFws[0].Should().Be(0x78); // zlib header
            SwfPackage.ToSwf(ssfFws).Should().Equal(swfFws);

            var ssfCws = VoicesPlusVppArchive.MaterializeEntry(read.Entries[4], read.TagPool);
            ssfCws[0].Should().Be(0x78); // zlib header
            SwfPackage.ToSwf(ssfCws).Should().Equal(swfFws);
        }

        [Fact]
        public void ClassifyArchive_CompactZipWithVpp_UnpacksVoicesAndAudioAndIgnoresExe()
        {
            var tagPool = new[]
            {
                new VoicesPlusVppArchive.SwfTag(82, true, Encoding.ASCII.GetBytes("register(\"mario\")")),
                new VoicesPlusVppArchive.SwfTag(82, true, Encoding.ASCII.GetBytes("announcer_bank"))
            };
            var headerMid = new byte[] { 0x78, 0x00, 0x05, 0x5F, 0x00, 0x00, 0x0F, 0xA0, 0x00, 0x00, 0x18, 0x01, 0x00 };

            var vppEntries = new[]
            {
                new VoicesPlusVppArchive.VppEntry
                {
                    RelativePath = "Alternate Voices Plus/Vanilla Voices/Mario/Mario (Charles Martinet)/DAT93.ssf",
                    Kind = VoicesPlusVppArchive.PackageKind.SsfFws,
                    SwfVersion = 15,
                    HeaderMid = headerMid,
                    TagRefs = new[] { 0 }
                },
                new VoicesPlusVppArchive.VppEntry
                {
                    RelativePath = "Alternate Voices Plus/Vanilla Voices/Announcer + SFX/Announcer (SSBB)/DAT43.ssf",
                    Kind = VoicesPlusVppArchive.PackageKind.SsfFws,
                    SwfVersion = 15,
                    HeaderMid = headerMid,
                    TagRefs = new[] { 1 }
                }
            };

            var tempZip = Path.Combine(Path.GetTempPath(), "avp-vpp-test-" + Guid.NewGuid().ToString("N") + ".zip");
            OneClickReceipt? receipt = null;
            try
            {
                using (var fs = File.Create(tempZip))
                using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
                {
                    var exeEntry = zip.CreateEntry("Extract Voices Plus.exe");
                    using (var es = exeEntry.Open())
                        es.Write(Encoding.ASCII.GetBytes("MZ-not-run"));

                    var vppEntry = zip.CreateEntry("voices.vpp");
                    using var vs = vppEntry.Open();
                    VoicesPlusVppArchive.Write(vs, tagPool, vppEntries);
                }

                receipt = OneClickReceive.ClassifyArchive(tempZip);
                receipt.Items.Should().HaveCount(2);

                receipt.Items.Should().ContainSingle(i =>
                    i.Kind == OneClickKind.Alt && i.Id == "mario" && i.DisplayName == "Charles Martinet");
                receipt.Items.Should().ContainSingle(i =>
                    i.Kind == OneClickKind.AudioPack && i.Id == "announcer/SSBB" && i.DisplayName == "Announcer (SSBB)");

                Directory.GetFiles(receipt.ExtractedRoot, "*.exe", SearchOption.AllDirectories).Should().BeEmpty();
            }
            finally
            {
                receipt?.Cleanup();
                try { File.Delete(tempZip); } catch { }
            }
        }
    }
}
