using Stardrop.Tests.Infrastructure;
using Stardrop.Utilities;
using System;
using Xunit;

namespace Stardrop.Tests
{
    /// <summary>
    /// Pins the pure <see cref="Toolkit"/> helpers: the checksum happy path and the http(s) allow-list that decides
    /// what a collection-supplied address may open. The size formatter and the checksum failure log need the app
    /// statics and live in the LegacyStatics collection (ToolkitLegacyTests).
    /// </summary>
    [Trait(Traits.Category, Traits.Unit)]
    public sealed class ToolkitTests : IDisposable
    {
        private readonly TempDirectory _temp = new TempDirectory();

        public void Dispose()
        {
            _temp.Dispose();
        }

        // --- GetFileChecksum ---

        [Theory]
        [InlineData("hello", "5d41402abc4b2a76b9719d911017c592")]
        [InlineData("", "d41d8cd98f00b204e9800998ecf8427e")]
        public void GetFileChecksum_KnownContent_ReturnsLowercaseMd5(string contents, string expected)
        {
            var path = _temp.WriteFile("content.bin", contents);

            Assert.Equal(expected, Toolkit.GetFileChecksum(path));
        }

        // --- TryGetWebAddress ---

        [Theory]
        [InlineData("www.x.com", "https://www.x.com/")]
        [InlineData("http://x.com", "http://x.com/")]
        [InlineData("HTTPS://X.COM", "https://x.com/")]
        [InlineData("  https://x.com  ", "https://x.com/")]
        [InlineData("https://x.com/a b", "https://x.com/a%20b")]
        public void TryGetWebAddress_WebAddress_IsAcceptedAndNormalised(string url, string expected)
        {
            Assert.True(Toolkit.TryGetWebAddress(url, out var webAddress));
            Assert.Equal(expected, webAddress);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        [InlineData("ftp://x")]
        [InlineData("javascript:alert(1)")]
        [InlineData("x.com")]
        public void TryGetWebAddress_NonWebInput_IsRejectedWithEmptyAddress(string? url)
        {
            Assert.False(Toolkit.TryGetWebAddress(url, out var webAddress));
            Assert.Equal(String.Empty, webAddress);
        }

        // --- IsFromSite ---

        [Theory]
        [InlineData("https://www.nexusmods.com/x", "nexusmods.com", true)]
        [InlineData("https://nexusmods.com", "www.nexusmods.com", true)]
        [InlineData("https://NEXUSMODS.com", "nexusmods.com", true)]
        [InlineData("https://evilnexusmods.com", "nexusmods.com", false)] // spoofing guard: look-alike host
        [InlineData("https://nexusmods.com.evil.com", "nexusmods.com", false)] // spoofing guard: expected host as a prefix
        [InlineData("ftp://nexusmods.com", "nexusmods.com", false)]
        [InlineData("nexusmods.com/x", "nexusmods.com", false)]
        public void IsFromSite_Pairs(string url, string expectedHostname, bool expected)
        {
            Assert.Equal(expected, Toolkit.IsFromSite(url, expectedHostname));
        }
    }
}
