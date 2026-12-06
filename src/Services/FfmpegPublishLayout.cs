using System.IO;
using System.IO.Compression;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// The release zip must contain the one ffmpeg.exe <see cref="AppPaths.FfmpegExe"/> runs.
    /// </summary>
    public static class FfmpegPublishLayout
    {
        public const string RequiredEntry = "runtime/ffmpeg/ffmpeg.exe";

        public static void RequireZip(string zipPath)
        {
            if (string.IsNullOrWhiteSpace(zipPath) || !File.Exists(zipPath))
                throw new InvalidOperationException("publish zip is missing runtime/ffmpeg/ffmpeg.exe");

            using var zip = ZipFile.OpenRead(zipPath);
            var names = zip.Entries
                .Select(e => e.FullName.Replace('\\', '/'))
                .ToList();

            var hasExe = names.Any(n => n.Equals(RequiredEntry, StringComparison.OrdinalIgnoreCase));
            if (!hasExe)
                throw new InvalidOperationException("publish zip is missing runtime/ffmpeg/ffmpeg.exe");

            var extra = names.FirstOrDefault(n =>
                n.EndsWith("/ffprobe.exe", StringComparison.OrdinalIgnoreCase) ||
                n.EndsWith("/ffplay.exe", StringComparison.OrdinalIgnoreCase) ||
                n.Equals("ffprobe.exe", StringComparison.OrdinalIgnoreCase) ||
                n.Equals("ffplay.exe", StringComparison.OrdinalIgnoreCase));
            if (extra != null)
                throw new InvalidOperationException(
                    "publish zip includes " + extra + ". The manager only runs runtime/ffmpeg/ffmpeg.exe.");
        }
    }
}
