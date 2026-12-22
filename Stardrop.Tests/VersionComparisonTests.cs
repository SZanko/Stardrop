using Semver;
using Stardrop.Models.SMAPI;
using Stardrop.Tests.Infrastructure;
using Stardrop.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Stardrop.Tests
{
    /// <summary>
    /// Pins today's version-comparison behaviour wherever it is reachable without Program statics. EXTR-07
    /// (Phase 6) consolidates comparison into one comparer and must keep these orderings.
    /// Quirks pinned on purpose:
    /// - GameDetails.HasSMAPIUpdated means "differs from the installed version", so an older SMAPI counts as updated.
    /// - SemVersion.CompareSortOrderTo orders build metadata, so 1.0.0+a and 1.0.0+b differ, while
    ///   ComparePrecedenceTo ignores metadata.
    /// - SemVersionStyles.Any treats 1, 1.0 and 1.0.0 as equal and accepts a leading v; a four-part version does not parse.
    /// </summary>
    [Trait(Traits.Category, Traits.Unit)]
    public class VersionComparisonTests
    {
        private static GameDetails InstalledSmapi(string version)
        {
            return new GameDetails { SmapiVersion = version };
        }

        // PIN: HasSMAPIUpdated is "differs", not "newer": 3.9.0 against an installed 4.0.8 still returns true.
        [Theory]
        [InlineData("4.0.8", false)]
        [InlineData("4.0.9", true)]
        [InlineData("4.1.0", true)]
        [InlineData("3.9.0", true)]
        [InlineData("4.0.8-beta", true)]
        [InlineData("4.0.8+build1", true)]
        [InlineData("4.0", true)]
        [InlineData("", false)]
        public void HasSMAPIUpdated_AgainstInstalled408(string candidate, bool expected)
        {
            Assert.Equal(expected, InstalledSmapi("4.0.8").HasSMAPIUpdated(candidate));
        }

        // PIN: this overload parses with the library default style, so a leading v and garbage both throw.
        [Theory]
        [InlineData("v4.0.8")]
        [InlineData("garbage")]
        public void HasSMAPIUpdated_UnparseableVersion_Throws(string candidate)
        {
            Assert.ThrowsAny<ArgumentException>(() => InstalledSmapi("4.0.8").HasSMAPIUpdated(candidate));
        }

        // PIN: unparsed keys (junk, four-part versions) trail the sorted entries in insertion order.
        [Fact]
        public void SortNewestFirst_MixedKeys_OrdersNewestFirstWithUnparsedTrailing()
        {
            var changelogs = new Dictionary<string, List<string>>();
            foreach (var key in new[] { "1.2.3", "v1.10.0", "1.9.0", "1.10.0-beta.1", "2.8.35", "2.8.9", "1.0.0.1", "junk" })
            {
                changelogs[key] = new List<string> { "change for " + key };
            }

            var ordered = ChangelogWindowViewModel.SortNewestFirst(changelogs);

            Assert.Equal(
                new[] { "2.8.35", "2.8.9", "v1.10.0", "1.10.0-beta.1", "1.9.0", "1.2.3", "1.0.0.1", "junk" },
                ordered.Select(item => item.Version).ToArray());
        }

        [Fact]
        public void SortNewestFirst_HtmlEncodedEntry_IsDecoded()
        {
            var changelogs = new Dictionary<string, List<string>>
            {
                ["1.0.0"] = new List<string> { "a &amp; b" }
            };

            var ordered = ChangelogWindowViewModel.SortNewestFirst(changelogs);

            Assert.Equal("a & b", Assert.Single(Assert.Single(ordered).Changes));
        }

        // PIN: 1, 1.0 and 1.0.0 are equal; a prerelease sorts below its release; beta.2 sorts below beta.10 (numeric
        // identifiers compare numerically); metadata-only differences are non-zero under CompareSortOrderTo.
        [Theory]
        [InlineData("1.0", "1.0.0", 0)]
        [InlineData("1", "1.0.0", 0)]
        [InlineData("1.0.0-beta", "1.0.0", -1)]
        [InlineData("1.0.0-beta.2", "1.0.0-beta.10", -1)]
        [InlineData("1.0.0+a", "1.0.0+b", -1)]
        public void SemVersion_CompareSortOrder(string left, string right, int expectedSign)
        {
            var result = SemVersion.Parse(left, SemVersionStyles.Any).CompareSortOrderTo(SemVersion.Parse(right, SemVersionStyles.Any));

            Assert.Equal(expectedSign, Math.Sign(result));
        }

        [Fact]
        public void SemVersion_LeadingV_ParsesOnlyWithAny()
        {
            Assert.True(SemVersion.TryParse("v1.2.3", SemVersionStyles.Any, out var version));
            Assert.Equal(new SemVersion(1, 2, 3), version);
            Assert.False(SemVersion.TryParse("v1.2.3", SemVersionStyles.Strict, out _));
        }

        [Fact]
        public void SemVersion_FourPartVersion_DoesNotParseWithAny()
        {
            Assert.False(SemVersion.TryParse("1.0.0.1", SemVersionStyles.Any, out _));
        }

        // PIN: precedence ignores build metadata, sort order does not (see SemVersion_CompareSortOrder).
        [Fact]
        public void SemVersion_BuildMetadataOnly_HasEqualPrecedence()
        {
            var left = SemVersion.Parse("1.0.0+a", SemVersionStyles.Any);
            var right = SemVersion.Parse("1.0.0+b", SemVersionStyles.Any);

            Assert.Equal(0, left.ComparePrecedenceTo(right));
        }
    }
}
