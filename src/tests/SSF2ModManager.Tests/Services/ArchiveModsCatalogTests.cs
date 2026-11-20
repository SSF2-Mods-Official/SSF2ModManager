using FluentAssertions;
using Newtonsoft.Json;
using SSF2ModManager.Models;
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
    }
}
