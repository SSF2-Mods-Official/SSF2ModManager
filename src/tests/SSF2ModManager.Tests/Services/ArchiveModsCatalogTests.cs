using System;
using System.IO;
using FluentAssertions;
using Newtonsoft.Json;
using SSF2ModManager.Models;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class ArchiveModsCatalogTests
    {
        [Fact]
        public void Index_deserializes_entries()
        {
            var json = """
                {
                  "version": 1,
                  "updated": "2026-11-20T00:00:00Z",
                  "entries": [
                    {
                      "id": "abc",
                      "name": "Test Char",
                      "creator": "Author",
                      "modType": "character",
                      "summary": "A test",
                      "downloadUrl": "https://www.mediafire.com/file/x/y.rar/file",
                      "host": "mediafire",
                      "youtubeId": "abc",
                      "youtubeUrl": "https://www.youtube.com/watch?v=abc",
                      "uploaded": "2024-01-01",
                      "permission": "unclear",
                      "onGameBanana": "no"
                    }
                  ]
                }
                """;
            var index = JsonConvert.DeserializeObject<ArchiveModIndex>(json);
            index!.Entries.Should().HaveCount(1);
            index.Entries[0].PreviewUrl.Should().Contain("img.youtube.com/vi/abc/");
            index.Entries[0].ModType.Should().Be("character");
        }

        [Fact]
        public void SelectBestCandidates_prefers_newer_updated_timestamp_over_larger_byte_length()
        {
            var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-archive-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var olderLarger = Path.Combine(dir, "bundled-crlf.json");
                var newerSmaller = Path.Combine(dir, "cache-lf.json");

                // Older file padded with whitespace / CRLF so its byte length is much larger
                File.WriteAllText(olderLarger, "{\r\n  \"version\": 1,\r\n  \"updated\": \"2026-11-21T08:04:27Z\",\r\n  \"entries\": []" + new string(' ', 500) + "\r\n}\r\n");
                File.WriteAllText(newerSmaller, "{\n  \"version\": 1,\n  \"updated\": \"2026-12-27T23:10:05Z\",\n  \"entries\": []\n}\n");

                new FileInfo(olderLarger).Length.Should().BeGreaterThan(new FileInfo(newerSmaller).Length);

                var ordered = ArchiveModsCatalog.SelectBestCandidates(new[] { olderLarger, newerSmaller }, newerSmaller);
                ordered.Should().HaveCount(2);
                ordered[0].FullName.Should().Be(newerSmaller);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }
    }
}
