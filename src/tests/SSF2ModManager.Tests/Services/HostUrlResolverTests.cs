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
        [InlineData("https://archive.org/download/ssf2-mod-collection/matz-sandbox.zip", "archiveorg")]
        [InlineData("https://example.com/mod.zip", "direct")]
        public void HostName_detects(string url, string host) =>
            HostUrlResolver.HostName(url).Should().Be(host);

        [Theory]
        [InlineData("https://archive.org/download/ssf2-mod-collection/matz-sandbox.zip", true)]
        [InlineData(
            "https://archive.org/download/ssf2-mod-collection/matz-sandbox.zip/data%2FSBXBGM_targetpalace.swf",
            true)]
        [InlineData("https://www.mediafire.com/file/x/y.rar/file", true)]
        [InlineData("https://gamebanana.com/mods/1", false)]
        public void IsPasteDownloadUrl(string url, bool ok) =>
            HostUrlResolver.IsPasteDownloadUrl(url).Should().Be(ok);

        [Fact]
        public void NormalizeArchiveOrg_details_to_download() =>
            HostUrlResolver.NormalizeArchiveOrg("https://archive.org/details/ssf2-mod-collection")
                .Should().Be("https://archive.org/download/ssf2-mod-collection");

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

        [Fact]
        public void UnwrapRedirectTarget_youtube_q_to_mediafire()
        {
            var yt =
                "https://www.youtube.com/redirect?event=video_description&q=https%3A%2F%2Fwww.mediafire.com%2Ffile%2Fx%2Fy.rar%2Ffile&v=abc";
            HostUrlResolver.UnwrapRedirectTarget(yt)
                .Should().Be("https://www.mediafire.com/file/x/y.rar/file");
            HostUrlResolver.HostName(yt).Should().Be("mediafire");
            HostUrlResolver.IsPasteDownloadUrl(yt).Should().BeTrue();
        }

        [Fact]
        public void HostName_ignores_mediafire_in_query_of_other_host()
        {
            // Without unwrap, a non-YouTube page mentioning mediafire in ?q= must not be mediafire.
            HostUrlResolver.HostName("https://example.com/path?q=https://www.mediafire.com/file/x/y.rar")
                .Should().Be("direct");
        }

        [Fact]
        public void ExtractDriveFolderId_and_file_ids_from_folder_html()
        {
            var url = "https://drive.google.com/drive/folders/1pcqcrQ2r8aHJynrT7w_DeeBjDcpRMaU1?usp=sharing";
            HostUrlResolver.ExtractDriveFolderId(url).Should().Be("1pcqcrQ2r8aHJynrT7w_DeeBjDcpRMaU1");
            HostUrlResolver.HostName(url).Should().Be("gdrive");
            HostUrlResolver.IsPasteDownloadUrl(url).Should().BeTrue();

            var html = """
                <div data-id="1pcqcrQ2r8aHJynrT7w_DeeBjDcpRMaU1"></div>
                <div data-id="1pojNQzQvRP-QuaqRrsoxGSc_7y5A440C">Project PS 5.1.zip</div>
                <div data-id="1pojNQzQvRP-QuaqRrsoxGSc_7y5A440C">dup</div>
                """;
            var ids = HostUrlResolver.ExtractDriveFolderFileIds(html, "1pcqcrQ2r8aHJynrT7w_DeeBjDcpRMaU1");
            ids.Should().Equal("1pojNQzQvRP-QuaqRrsoxGSc_7y5A440C");
        }

        [Fact]
        public void NormalizeMediaFire_strips_action_check_and_upgrades_http()
        {
            HostUrlResolver.NormalizeMediaFire(
                    "http://www.mediafire.com/file/syt8729tqsbllkl/Smash+Fan+Cut.zip/file?action=check&dkey=abc")
                .Should().Be("https://www.mediafire.com/file/syt8729tqsbllkl/Smash+Fan+Cut.zip/file");
        }
    }
}
