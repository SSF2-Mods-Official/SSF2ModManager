using System.Linq;
using SSF2ModManager.Models;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class BrowseSearchInputTests
    {
        [Fact]
        public void Keystrokes_filter_the_loaded_list_and_do_not_refetch()
        {
            Assert.False(BrowseSearchInput.RefetchOnKeystroke);
            Assert.True(BrowseSearchInput.DebounceMs > 0);
            var rows = new[]
            {
                new GameBananaMod { Id = 1, Name = "Mario Pack" },
                new GameBananaMod { Id = 2, Name = "Luigi Pack" }
            };
            var query = BrowseSearchQuery.Parse("luigi");
            var kept = rows.Where(m => query.MatchesFreeText(m.Name, "", "")).ToList();
            Assert.Single(kept);
            Assert.Equal(2, kept[0].Id);
        }
    }
}
