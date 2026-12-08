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
    }
}
