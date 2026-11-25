using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class ExpansionArtIdentityTests
    {
        [Fact]
        public void PickSeriesIcon_AmyLike_PrefersUnderscoreSymbol_NotFla()
        {
            var names = new[]
            {
                "rosy", "rosy_head", "sonic_symbol1", "sonic_fla.Symbol298_129", "Symbol123"
            };
            ExpansionArtIdentityResolver.PickSeriesIcon(names.Where(n => n.IndexOf('.') < 0))
                .Should().Be("sonic_symbol1");
        }

        [Fact]
        public void PickSeriesIcon_WolfLike_Prefers_Symbol()
        {
            var names = new[]
            {
                "wolf", "wolf_head", "goku_head", "Starwolf_Symbol", "wolf_symbol_UNUSED"
            };
            ExpansionArtIdentityResolver.PickSeriesIcon(names)
                .Should().Be("Starwolf_Symbol");
        }

        [Fact]
        public void PickLinkageRoot_AmyLike_RosyNotSonic()
        {
            var bare = new List<string> { "rosy", "rosy_head", "sonic", "sonic_symbol1" };
            var set = new HashSet<string>(bare, StringComparer.OrdinalIgnoreCase);
            ExpansionArtIdentityResolver.PickLinkageRoot(bare, set, preferRoot: "sonic", displayName: "Amy")
                .Should().Be("rosy");
        }

        [Fact]
        public void PickLinkageRoot_WolfLike_IgnoresGokuHead()
        {
            var bare = new List<string> { "wolf", "wolf_head", "goku_head", "Starwolf_Symbol" };
            var set = new HashSet<string>(bare, StringComparer.OrdinalIgnoreCase);
            ExpansionArtIdentityResolver.PickLinkageRoot(bare, set, preferRoot: null, displayName: "wolf")
                .Should().Be("wolf");
        }

        [Fact]
        public void Resolve_AmyLikeSwf_NoGetChar1()
        {
            // Non-printable separators so the ASCII run scanner yields distinct tokens.
            var pool = AsciiPool("displayName", "Amy", "linkage_id", "linkage_id2");
            var swf = BuildSymbolSwf(
                new[] { "rosy", "rosy_head", "sonic_symbol1" },
                asciiExtra: pool);

            var art = ExpansionArtIdentityResolver.Resolve(swf);
            art.LinkageId.Should().Be("rosy");
            art.HeadLinkage.Should().Be("rosy_head");
            art.SeriesIcon.Should().Be("sonic_symbol1");
            art.IsNineB.Should().BeFalse();
            art.DisplayName.Should().Be("Amy");
        }

        [Fact]
        public void Resolve_WolfLikeSwf_IsNineB()
        {
            var pool = AsciiPool("displayName", "wolf") + "\u0001getChar1";
            var swf = BuildSymbolSwf(
                new[] { "wolf", "wolf_head", "goku_head", "Starwolf_Symbol" },
                asciiExtra: pool);

            var art = ExpansionArtIdentityResolver.Resolve(swf);
            art.LinkageId.Should().Be("wolf");
            art.HeadLinkage.Should().Be("wolf_head");
            art.SeriesIcon.Should().Be("Starwolf_Symbol");
            art.IsNineB.Should().BeTrue();
            art.DisplayName.Should().Be("wolf");
        }

        [Fact]
        public void ReadImportIdentity_AmyLike_NeverReturnsLinkageId2OrSonic()
        {
            var pool = AsciiPool(
                "displayName", "Amy", "linkage_id", "linkage_id2", "statsName", "sonic");
            var swf = BuildSymbolSwf(
                new[] { "rosy", "rosy_head", "sonic_symbol1", "sonic" },
                asciiExtra: pool);

            var (linkage, display) = CharacterCloneService.ReadImportIdentity(swf);
            linkage.Should().Be("rosy");
            display.Should().Be("Amy");
            linkage.Should().NotBe("linkage_id2");
            linkage.Should().NotBe("sonic");
        }

        private static string AsciiPool(params string[] tokens)
        {
            // Join with SOH so each token is its own printable run for the scanners.
            return string.Join("\u0001", tokens);
        }

        [Fact]
        public void IsIdentityOrStatsKey_RejectsKeyNeighbors()
        {
            ExpansionArtIdentityResolver.IsIdentityOrStatsKey("linkage_id2").Should().BeTrue();
            ExpansionArtIdentityResolver.IsIdentityOrStatsKey("seriesIcon").Should().BeTrue();
            ExpansionArtIdentityResolver.IsIdentityOrStatsKey("rosy").Should().BeFalse();
            ExpansionArtIdentityResolver.IsIdentityOrStatsKey("Amy").Should().BeFalse();
        }

        /// <summary>Minimal FWS with a SymbolClass tag (type 76) and optional ASCII blob tag.</summary>
        private static byte[] BuildSymbolSwf(IReadOnlyList<string> names, string? asciiExtra = null)
        {
            using var body = new MemoryStream();
            // numSymbols
            body.WriteByte((byte)names.Count);
            body.WriteByte((byte)(names.Count >> 8));
            for (var i = 0; i < names.Count; i++)
            {
                var id = i + 1;
                body.WriteByte((byte)id);
                body.WriteByte((byte)(id >> 8));
                var utf = Encoding.UTF8.GetBytes(names[i]);
                body.Write(utf, 0, utf.Length);
                body.WriteByte(0);
            }
            var symbolBody = body.ToArray();
            var tags = new List<byte[]> { Tag(76, symbolBody) };
            if (!string.IsNullOrEmpty(asciiExtra))
            {
                // Tag type 77 (Metadata) holding ASCII so Resolve's string scan sees it.
                tags.Add(Tag(77, Encoding.ASCII.GetBytes(asciiExtra)));
            }
            return BuildSwf(tags.ToArray());
        }

        private static byte[] Tag(int code, byte[] body)
        {
            if (body.Length < 0x3F)
            {
                var head = (ushort)((code << 6) | body.Length);
                var tag = new byte[2 + body.Length];
                tag[0] = (byte)head;
                tag[1] = (byte)(head >> 8);
                Buffer.BlockCopy(body, 0, tag, 2, body.Length);
                return tag;
            }
            var longHead = (ushort)((code << 6) | 0x3F);
            var tagLong = new byte[6 + body.Length];
            tagLong[0] = (byte)longHead;
            tagLong[1] = (byte)(longHead >> 8);
            tagLong[2] = (byte)body.Length;
            tagLong[3] = (byte)(body.Length >> 8);
            tagLong[4] = (byte)(body.Length >> 16);
            tagLong[5] = (byte)(body.Length >> 24);
            Buffer.BlockCopy(body, 0, tagLong, 6, body.Length);
            return tagLong;
        }

        private static byte[] BuildSwf(params byte[][] tags)
        {
            using var ms = new MemoryStream();
            ms.Write(new byte[] { (byte)'F', (byte)'W', (byte)'S', 8 }, 0, 4);
            ms.Write(new byte[4], 0, 4);
            ms.WriteByte(0);
            ms.Write(new byte[] { 0, 0 }, 0, 2);
            ms.Write(new byte[] { 1, 0 }, 0, 2);
            foreach (var tag in tags)
                ms.Write(tag, 0, tag.Length);
            ms.Write(new byte[] { 0, 0 }, 0, 2);
            var bytes = ms.ToArray();
            var len = bytes.Length;
            bytes[4] = (byte)len;
            bytes[5] = (byte)(len >> 8);
            bytes[6] = (byte)(len >> 16);
            bytes[7] = (byte)(len >> 24);
            return bytes;
        }
    }
}
