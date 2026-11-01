using System.IO;
using FluentAssertions;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class MusicLibraryExpansionSeedTests
    {
        [Fact]
        public void EnsureFastLibrary_IncludesUploadedV09bWithSongcacheTitle()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-music-v09b-" + Path.GetRandomFileName());
            var prevCache = MusicLibraryCacheService.CacheFilePathOverride;
            try
            {
                Directory.CreateDirectory(Path.Combine(root, "data", "sound"));
                Directory.CreateDirectory(Path.Combine(root, "data", "ssf2mm", "music_player"));
                Directory.CreateDirectory(Path.Combine(root, "expansions", "songs", "Uploaded Songs"));
                Directory.CreateDirectory(Path.Combine(root, "expansions", "user"));
                File.WriteAllText(Path.Combine(root, "data", "sound", "bgm_stock.swf"), "x");
                File.WriteAllText(
                    Path.Combine(root, "data", "ssf2mm", "music_player", "list.json"),
                    """{"tracks":{"bgm_stock":{"title":"Stock Song","artist":"","loopMs":0}}}""");
                var mp3 = Path.Combine(root, "expansions", "songs", "Uploaded Songs", "bgm_v09b_centralhighway2.mp3");
                File.WriteAllBytes(mp3, new byte[] { 0xFF, 0xFB, 0x90, 0x00 });
                File.WriteAllText(
                    Path.Combine(root, "expansions", "user", "songcache.json"),
                    """{"tracks":{"bgm_v09b_centralhighway2":{"title":"Central Highway","artist":"","file":""}},"stages":{},"other":[]}""");

                MusicLibraryCacheService.CacheFilePathOverride =
                    Path.Combine(root, "music-library-cache.json");
                var cache = new MusicLibraryCacheService().EnsureFastLibrary(root);
                var song = cache.Songs.Single(s => s.Id == "bgm_v09b_centralhighway2");
                song.Name.Should().Be("Central Highway");
                song.PreviewMp3Path.Should().Be(mp3);
            }
            finally
            {
                MusicLibraryCacheService.CacheFilePathOverride = prevCache;
                try { Directory.Delete(root, true); } catch { /* ignore */ }
            }
        }

        [Fact]
        public void SeedFromMappings_IncludesMusicPackNotInMappings()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-music-exp-" + Path.GetRandomFileName());
            try
            {
                Directory.CreateDirectory(Path.Combine(root, "data", "sound"));
                Directory.CreateDirectory(Path.Combine(root, "data", "misc"));
                File.WriteAllText(Path.Combine(root, "data", "sound", "bgm_expansionhit.swf"), "x");

                ContentPackService.EnsureRoot(root);
                var index = ContentPackService.LoadIndex(root);
                ContentPackService.RegisterMusicPack(index, "bgm_expansionhit");
                ContentPackService.SaveIndex(root, index);
                ContentPackService.SavePack(root, new ContentPackInfo
                {
                    PackId = "bgm_expansionhit",
                    Type = ContentPackType.Music,
                    Name = "Expansion Hit",
                    ContentRelativePath = "bgm_expansionhit.swf"
                });

                // Mappings only has stock — expansion is pack-only.
                var doc = JObject.Parse("""{"music":{"bgm_stock":{"file":"bgm_stock.swf","name":"Stock"}}}""");
                File.WriteAllText(Path.Combine(root, "data", "sound", "bgm_stock.swf"), "x");

                var cache = new MusicLibraryCacheService().SeedFromMappings(root, doc);
                cache.Songs.Select(s => s.Id).Should().Contain(new[] { "bgm_stock", "bgm_expansionhit" });
                cache.Songs.Single(s => s.Id == "bgm_expansionhit").Name.Should().Be("Expansion Hit");
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { /* ignore */ }
            }
        }
    }
}
