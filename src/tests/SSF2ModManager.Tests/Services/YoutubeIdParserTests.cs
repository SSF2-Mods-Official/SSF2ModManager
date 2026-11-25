using SSF2ModManager.Models;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class YoutubeIdParserTests
    {
        [Fact]
        public void ExtractIdsFromMod_ReadsEmbeddedMediaWhenTextHasNoLink()
        {
            var mod = new GameBananaMod
            {
                Id = 738055,
                FullText = "<p>Aqui estoy de vuelta hoy les traigo un stage de Fnaf</p>",
                EmbeddedMedia = new() { "https://www.youtube.com/watch?v=diz_iA5BzRg" }
            };
            Assert.Equal(new[] { "diz_iA5BzRg" }, YoutubeIdParser.ExtractIdsFromMod(mod));
            Assert.Empty(YoutubeIdParser.ExtractIds(mod.FullText));
        }
    }
}
