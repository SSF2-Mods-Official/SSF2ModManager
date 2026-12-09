using System.IO;
using SSF2ModManager.Models;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class BrowseModsCacheFreshTests
    {
        [Fact]
        public void Fresh_snapshot_and_details_skip_the_network()
        {
            var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-browse-" + Guid.NewGuid().ToString("N"));
            var previous = BrowseModsCache.FolderOverride;
            BrowseModsCache.FolderOverride = dir;
            try
            {
                Assert.True(BrowseModsCache.ShouldFetchNetwork(refreshRequested: false));
                var index = new GameBananaMod
                {
                    Id = 42,
                    Name = "Cached",
                    Version = "1",
                    DateModifiedTimestamp = 9
                };
                BrowseModsCache.SaveSnapshot(new[] { index });
                BrowseModsCache.PutDetails(index, new GameBananaMod { Id = 42, Name = "Cached", FullText = "body" });
                Assert.False(BrowseModsCache.ShouldFetchNetwork(refreshRequested: false));
                Assert.True(BrowseModsCache.ShouldFetchNetwork(refreshRequested: true));
                Assert.True(BrowseModsCache.TryGetDetails(index, out var details));
                Assert.Equal("body", details!.FullText);
            }
            finally
            {
                BrowseModsCache.FolderOverride = previous;
                try { Directory.Delete(dir, true); } catch { /* ignore */ }
            }
        }

        [Fact]
        public void Stale_snapshot_still_loads_when_allowStale_is_true()
        {
            var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-browse-stale-" + Guid.NewGuid().ToString("N"));
            var previous = BrowseModsCache.FolderOverride;
            var prevTtl = BrowseModsCache.SnapshotTtl;
            BrowseModsCache.FolderOverride = dir;
            try
            {
                var index = new GameBananaMod { Id = 185, Name = "Existing", Version = "1" };
                BrowseModsCache.SaveSnapshot(new[] { index });
                BrowseModsCache.SnapshotTtl = TimeSpan.Zero;

                Assert.True(BrowseModsCache.ShouldFetchNetwork(refreshRequested: false));
                Assert.False(BrowseModsCache.TryLoadSnapshot(out _, allowStale: false));
                Assert.True(BrowseModsCache.TryLoadSnapshot(out var staleMods, allowStale: true));
                Assert.Single(staleMods);
                Assert.Equal(185, staleMods[0].Id);
            }
            finally
            {
                BrowseModsCache.SnapshotTtl = prevTtl;
                BrowseModsCache.FolderOverride = previous;
                try { Directory.Delete(dir, true); } catch { /* ignore */ }
            }
        }
    }
}
