using Stardrop.Models.Nexus.Web;
using Stardrop.Tests.Infrastructure;
using Stardrop.Utilities.External;
using System;
using Xunit;

namespace Stardrop.Tests
{
    /// <summary>
    /// Pins nxm:// link parsing: <see cref="NexusClient.TryParseModNxmLink"/> and <see cref="NXM.CalculatePurpose"/>.
    /// Both run the link through Regex.Unescape and match unanchored, case-sensitive patterns. Pure, so parallel.
    /// </summary>
    [Trait(Traits.Category, Traits.Unit)]
    public class NxmLinkTests
    {
        private const string ValidLink = "nxm://stardewvalley/mods/541/files/1234?key=abc123&expires=1700000000&user_id=99";
        private const string CollectionLink = "nxm://stardewvalley/collections/abc123/revisions/7";

        private static string JsonEscaped(string link)
        {
            return link.Replace("/", "\\/");
        }

        public static TheoryData<string> ValidModLinks => new TheoryData<string>
        {
            ValidLink,
            "  " + ValidLink,
            "prefix " + ValidLink + " suffix",
            JsonEscaped(ValidLink),
            ValidLink.Replace("abc123", "a%20b"),
            ValidLink + "&extra=1"
        };

        public static TheoryData<string> NonMatchingLinks => new TheoryData<string>
        {
            ValidLink.Replace("nxm://", "NXM://"),
            ValidLink.Replace("stardewvalley", "StardewValley"),
            ValidLink.Replace("stardewvalley", "skyrim"),
            ValidLink.Replace("key=abc123&", ""),
            ValidLink.Replace("&expires=1700000000", ""),
            ValidLink.Replace("&user_id=99", ""),
            ValidLink.Replace("/mods/541/", "/mods/abc/"),
            CollectionLink,
            "https://www.nexusmods.com/stardewvalley/mods/541",
            "",
            "bad\\"
        };

        // --- TryParseModNxmLink ---

        [Theory]
        [MemberData(nameof(ValidModLinks))]
        public void TryParseModNxmLink_ValidModLink_ReturnsParts(string link)
        {
            var parsed = NexusClient.TryParseModNxmLink(link, out var domain, out var modId, out var fileId);

            Assert.True(parsed);
            Assert.Equal("stardewvalley", domain);
            Assert.Equal(541, modId);
            Assert.Equal(1234, fileId);
        }

        [Theory]
        [MemberData(nameof(NonMatchingLinks))]
        public void TryParseModNxmLink_NonMatchingLink_ReturnsFalseWithDefaults(string link)
        {
            var parsed = NexusClient.TryParseModNxmLink(link, out var domain, out var modId, out var fileId);

            Assert.False(parsed);
            Assert.Equal(String.Empty, domain);
            Assert.Equal(0, modId);
            Assert.Equal(0, fileId);
        }

        [Fact]
        public void TryParseModNxmLink_ModIdOverflow_ReturnsFalseButKeepsDomain()
        {
            // PIN: the domain is assigned before the ids are parsed, so an id beyond Int32 leaves it set. FIX-01 candidate (Phase 5/7).
            var link = ValidLink.Replace("541", "99999999999");

            var parsed = NexusClient.TryParseModNxmLink(link, out var domain, out var modId, out var fileId);

            Assert.False(parsed);
            Assert.Equal("stardewvalley", domain);
            Assert.Equal(0, modId);
            Assert.Equal(0, fileId);
        }

        [Theory]
        [InlineData("bad\\u12")]
        [InlineData("\\q")]
        public void TryParseModNxmLink_MalformedEscape_ThrowsArgumentException(string link)
        {
            // PIN: a malformed escape throws out of the parser (RegexParseException is an ArgumentException) instead of
            // returning false. FIX-01 candidate (Phase 5/7).
            Assert.ThrowsAny<ArgumentException>(() => NexusClient.TryParseModNxmLink(link, out _, out _, out _));
        }

        // --- NXM.CalculatePurpose ---

        [Theory]
        [InlineData(ValidLink, NXM.NXMPurpose.Mod)]
        [InlineData(CollectionLink, NXM.NXMPurpose.Collection)]
        [InlineData(CollectionLink + "?user_id=3", NXM.NXMPurpose.Collection)]
        [InlineData("nxm://stardewvalley/collections/abc-1/revisions/7", NXM.NXMPurpose.Unknown)]
        [InlineData("nxm://stardewvalley/collections/abc123/revisions/x", NXM.NXMPurpose.Unknown)]
        [InlineData("NXM://stardewvalley/mods/541/files/1234?key=abc123&expires=1700000000&user_id=99", NXM.NXMPurpose.Unknown)]
        [InlineData("https://www.nexusmods.com/stardewvalley/mods/541", NXM.NXMPurpose.Unknown)]
        [InlineData("", NXM.NXMPurpose.Unknown)]
        [InlineData("nxm://stardewvalley/mods/99999999999/files/1234?key=abc123&expires=1700000000&user_id=99", NXM.NXMPurpose.Mod)]
        [InlineData("nxm:\\/\\/stardewvalley\\/mods\\/541\\/files\\/1234?key=abc123&expires=1700000000&user_id=99", NXM.NXMPurpose.Mod)]
        public void CalculatePurpose_Link_ReturnsPurpose(string link, NXM.NXMPurpose expected)
        {
            Assert.Equal(expected, NXM.CalculatePurpose(new NXM { Link = link }));
        }

        [Fact]
        public void CalculatePurpose_NullLink_ReturnsUnknown()
        {
            Assert.Equal(NXM.NXMPurpose.Unknown, NXM.CalculatePurpose(new NXM { Link = null }));
        }

        [Fact]
        public void CalculatePurpose_MalformedEscape_ThrowsArgumentException()
        {
            // PIN: same escape exception as TryParseModNxmLink. FIX-01 candidate (Phase 5/7).
            Assert.ThrowsAny<ArgumentException>(() => NXM.CalculatePurpose(new NXM { Link = "bad\\u12" }));
        }

        // --- NXM.ResolvePurpose ---

        [Fact]
        public void ResolvePurpose_Unset_ComputesAndCaches()
        {
            var nxm = new NXM { Link = CollectionLink };

            Assert.Null(nxm.Purpose);
            Assert.Equal(NXM.NXMPurpose.Collection, nxm.ResolvePurpose());
            Assert.Equal(NXM.NXMPurpose.Collection, nxm.Purpose);
        }

        [Fact]
        public void ResolvePurpose_Preset_IsNotRecomputed()
        {
            var nxm = new NXM { Link = CollectionLink, Purpose = NXM.NXMPurpose.Mod };

            Assert.Equal(NXM.NXMPurpose.Mod, nxm.ResolvePurpose());
            Assert.Equal(NXM.NXMPurpose.Mod, nxm.Purpose);
        }
    }
}
