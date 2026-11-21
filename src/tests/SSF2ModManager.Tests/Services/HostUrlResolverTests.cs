using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class HostUrlResolverTests
    {
        [Theory]
        [InlineData("https://www.mediafire.com/file/mitika2fdqty1cw/GotenBD3.rar/file", "mediafire")]
        [InlineData("https://drive.google.com/file/d/abc123/view", "gdrive")]
        [InlineData("https://www.dropbox.com/s/x/file.zip?dl=0", "dropbox")]
        [InlineData("https://example.com/mod.zip", "direct")]
        public void HostName_detects(string url, string host) =>
            HostUrlResolver.HostName(url).Should().Be(host);

        [Fact]
        public void ExtractDriveId_from_path() =>
            HostUrlResolver.ExtractDriveId("https://drive.google.com/file/d/FILEID99/view?usp=sharing")
                .Should().Be("FILEID99");

        [Fact]
        public void ExtractDriveId_from_query() =>
            HostUrlResolver.ExtractDriveId("https://drive.google.com/open?id=QUERYID")
                .Should().Be("QUERYID");

        [Fact]
        public void NormalizeDropbox_sets_dl1() =>
            HostUrlResolver.NormalizeDropbox("https://www.dropbox.com/s/x/a.zip?dl=0")
                .Should().Contain("dl=1");

        [Fact]
        public void UserContentDownloadUrl_for_hakurei() =>
            HostUrlResolver.UserContentDownloadUrl("1gyD48T7JTBLDthjPXUHtO0GToLJSiw_M")
                .Should().Be(
                    "https://drive.usercontent.google.com/download?id=1gyD48T7JTBLDthjPXUHtO0GToLJSiw_M&export=download&confirm=t");

        [Fact]
        public void ExtractDriveId_hakurei_share() =>
            HostUrlResolver.ExtractDriveId(
                    "https://drive.google.com/file/d/1gyD48T7JTBLDthjPXUHtO0GToLJSiw_M/view")
                .Should().Be("1gyD48T7JTBLDthjPXUHtO0GToLJSiw_M");

        [Fact]
        public void MediaFire_html_fixture_extracts_cdn()
        {
            var html = """
                <html><a aria-label="Download file" class="input popsok"
                href="https://download123.mediafire.com/abc/GotenBD3.rar" id="downloadButton">Download</a></html>
                """;
            var m = System.Text.RegularExpressions.Regex.Match(
                html,
                @"aria-label=""Download file""[^>]*href=""(https://download\d+\.mediafire\.com/[^""]+)""|href=""(https://download\d+\.mediafire\.com/[^""]+)""[^>]*(?:aria-label=""Download file""|id=""downloadButton"")",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline);
            m.Success.Should().BeTrue();
            var href = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
            href.Should().StartWith("https://download123.mediafire.com/");
        }
    }
}
