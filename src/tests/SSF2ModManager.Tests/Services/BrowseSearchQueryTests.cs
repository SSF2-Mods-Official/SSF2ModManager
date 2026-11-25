using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class BrowseSearchQueryTests
    {
        [Fact]
        public void Parse_Empty()
        {
            Assert.True(BrowseSearchQuery.Parse("").IsEmpty);
            Assert.True(BrowseSearchQuery.Parse(null).IsEmpty);
        }

        [Fact]
        public void Parse_FromAndFreeText()
        {
            var q = BrowseSearchQuery.Parse("sonic from:Glitch");
            Assert.Equal("sonic", q.FreeText);
            Assert.Equal("Glitch", q.FromAuthor);
            Assert.True(q.MatchesAuthor("GlitchModder"));
            Assert.False(q.MatchesAuthor("Other"));
        }

        [Fact]
        public void Parse_QuotedFrom()
        {
            var q = BrowseSearchQuery.Parse("from:\"Foo Bar\" stage");
            Assert.Equal("stage", q.FreeText);
            Assert.Equal("Foo Bar", q.FromAuthor);
        }

        [Fact]
        public void Parse_CommaSeparatedFilters()
        {
            var q = BrowseSearchQuery.Parse("from:Alice, after:2024-01-01, before:2025-01-01");
            Assert.Equal(new[] { "Alice" }, q.FromAuthors);
            Assert.Equal(new DateTime(2024, 1, 1), q.After);
            Assert.Equal(new DateTime(2025, 1, 1), q.Before);
        }

        [Fact]
        public void Parse_MultipleFromAuthors()
        {
            var q = BrowseSearchQuery.Parse("from:Alice,Bob");
            Assert.Equal(new[] { "Alice", "Bob" }, q.FromAuthors);
            Assert.True(q.MatchesAuthor("BobTheBuilder"));
            Assert.False(q.MatchesAuthor("Carol"));
        }

        [Fact]
        public void Parse_DateRangeDots()
        {
            var q = BrowseSearchQuery.Parse("2024-01-01..2024-12-31");
            Assert.Equal(new DateTime(2024, 1, 1), q.After);
            // end day inclusive → before exclusive = next day
            Assert.Equal(new DateTime(2025, 1, 1), q.Before);
            Assert.True(q.MatchesDate(new DateTime(2024, 12, 31)));
            Assert.False(q.MatchesDate(new DateTime(2025, 1, 1)));
        }

        [Fact]
        public void Parse_DateRangeWithFrom()
        {
            var q = BrowseSearchQuery.Parse("from:Glitch, 2024-06-01..2024-06-30");
            Assert.Equal("Glitch", q.FromAuthor);
            Assert.Equal(new DateTime(2024, 6, 1), q.After);
            Assert.Equal(new DateTime(2024, 7, 1), q.Before);
        }

        [Fact]
        public void Parse_AfterBefore()
        {
            var q = BrowseSearchQuery.Parse("after:2024-01-01 before:2025-06-15");
            Assert.Equal(new DateTime(2024, 1, 1), q.After);
            Assert.Equal(new DateTime(2025, 6, 15), q.Before);
            Assert.True(q.MatchesDate(new DateTime(2024, 6, 1)));
            Assert.False(q.MatchesDate(new DateTime(2023, 12, 31)));
            Assert.False(q.MatchesDate(new DateTime(2025, 6, 15)));
            Assert.False(q.MatchesDate(null));
        }

        [Fact]
        public void FromAuthorToken_QuotesSpaces()
        {
            Assert.Equal("from:Bob", BrowseSearchQuery.FromAuthorToken("Bob"));
            Assert.Equal("from:\"Ada Lovelace\"", BrowseSearchQuery.FromAuthorToken("Ada Lovelace"));
        }

        [Fact]
        public void Parse_GameBananaLink()
        {
            var q = BrowseSearchQuery.Parse("https://gamebanana.com/mods/720946");
            Assert.Equal(720946, q.LinkGameBananaModId);
            Assert.True(string.IsNullOrEmpty(q.FreeText));
            Assert.True(q.MatchesLink(720946, "https://gamebanana.com/mods/720946", null, null));
            Assert.False(q.MatchesLink(1, "https://gamebanana.com/mods/1", null, null));
        }

        [Fact]
        public void Parse_Ssf2mmAndYoutube()
        {
            var ssf = BrowseSearchQuery.Parse("ssf2mm:https://gamebanana.com/mmdl/1,Mod,149685");
            Assert.Equal(149685, ssf.LinkGameBananaModId);
            var yt = BrowseSearchQuery.Parse("https://youtu.be/dQw4w9WgXcQ");
            Assert.Equal("dQw4w9WgXcQ", yt.LinkYoutubeId);
            Assert.True(yt.MatchesLink(0, "https://youtube.com/watch?v=dQw4w9WgXcQ", "dQw4w9WgXcQ", "dQw4w9WgXcQ"));
            Assert.False(yt.MatchesLink(0, null, "other", "other"));
        }
    }
}
