using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class WineEnvironmentTests
    {
        [Theory]
        [InlineData("\uE8B7")]
        [InlineData("\uE768")]
        [InlineData("\uE769")]
        [InlineData("\uE896")]
        [InlineData("\uE710")]
        [InlineData("\uE713")]
        [InlineData("\uE70D")]
        [InlineData("\uE76B")]
        [InlineData("\uE76C")]
        [InlineData("\uE892")]
        [InlineData("\uE893")]
        [InlineData("\uE8EE")]
        [InlineData("\uE8ED")]
        [InlineData("\uE8B1")]
        [InlineData("\uE72A")]
        [InlineData("\uE767")]
        [InlineData("\uE73E")]
        [InlineData("\uE895")]
        [InlineData("\uE999")] // unmapped PUA fallback
        public void ReplacePrivateUseChars_RemovesAllPrivateUseCodepoints(string input)
        {
            var result = WineEnvironment.ReplacePrivateUseChars(input);

            result.Should().NotBeNullOrEmpty();
            foreach (var c in result)
                (c >= '\uE000' && c <= '\uF8FF').Should().BeFalse($"U+{(int)c:X4} should not remain in '{result}'");
        }

        [Fact]
        public void ReplacePrivateUseChars_LeavesNormalTextUnchanged()
        {
            const string text = "Play SSF2 Beta — v1.0.3";
            WineEnvironment.ReplacePrivateUseChars(text).Should().Be(text);
        }
    }
}
