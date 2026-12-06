using System.IO;
using System.IO.Compression;
using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class FfmpegPublishLayoutTests
    {
        [Fact]
        public void PublishZip_MissingRuntimeFfmpeg_Fails()
        {
            var zip = WriteZip(entryName: "ffmpeg/LICENSE", payload: "license"u8.ToArray());
            try
            {
                var act = () => FfmpegPublishLayout.RequireZip(zip);
                act.Should().Throw<InvalidOperationException>()
                    .WithMessage("*runtime/ffmpeg/ffmpeg.exe*");
            }
            finally
            {
                File.Delete(zip);
            }
        }

        [Fact]
        public void PublishZip_WithOnlyFfmpegExe_Passes()
        {
            var zip = WriteZip(FfmpegPublishLayout.RequiredEntry, new byte[] { 0x4D, 0x5A });
            try
            {
                var act = () => FfmpegPublishLayout.RequireZip(zip);
                act.Should().NotThrow();
            }
            finally
            {
                File.Delete(zip);
            }
        }

        [Fact]
        public void PublishZip_WithFfprobe_Fails()
        {
            var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-ffzip-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            var zip = Path.Combine(dir, "out.zip");
            try
            {
                using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
                {
                    Add(archive, FfmpegPublishLayout.RequiredEntry, new byte[] { 0x4D, 0x5A });
                    Add(archive, "runtime/ffmpeg/ffprobe.exe", new byte[] { 0x4D, 0x5A });
                }
                var act = () => FfmpegPublishLayout.RequireZip(zip);
                act.Should().Throw<InvalidOperationException>().WithMessage("*ffprobe.exe*");
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { /* ignore */ }
            }
        }

        [Fact]
        public void PublishZip_FromEnvironment_MatchesReleaseZip()
        {
            var zip = Environment.GetEnvironmentVariable("SSF2MM_PUBLISH_ZIP");
            if (string.IsNullOrWhiteSpace(zip))
                return;
            FfmpegPublishLayout.RequireZip(zip);
        }

        private static string WriteZip(string entryName, byte[] payload)
        {
            var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-ffzip-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            var zip = Path.Combine(dir, "out.zip");
            using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
                Add(archive, entryName, payload);
            return zip;
        }

        private static void Add(ZipArchive archive, string name, byte[] payload)
        {
            var entry = archive.CreateEntry(name.Replace('\\', '/'));
            using var stream = entry.Open();
            stream.Write(payload, 0, payload.Length);
        }
    }
}
