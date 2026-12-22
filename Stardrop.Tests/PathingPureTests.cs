using Stardrop.Tests.Infrastructure;
using Stardrop.Utilities;
using System;
using System.IO;
using System.Linq;
using Xunit;

namespace Stardrop.Tests
{
    /// <summary>
    /// Pins the pure <see cref="Pathing"/> functions: the file-name sanitizers, the path comparisons and the
    /// archive-entry guard <see cref="Pathing.GetSafeDestinationPath"/>. None of them touch a static, so the class
    /// runs in parallel. Pinned quirks: <see cref="Pathing.IsSamePath"/> ignores case on every platform (wrong on a
    /// case-sensitive file system), and any ".." segment is refused even when it would stay inside the destination.
    /// </summary>
    [Trait(Traits.Category, Traits.Unit)]
    public sealed class PathingPureTests : IDisposable
    {
        private static readonly string _base = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "stardrop-pathing-base"));

        private readonly TempDirectory _temp = new TempDirectory();

        public void Dispose()
        {
            _temp.Dispose();
        }

        // Null and empty stay as they are; everything else is a suffix below the rooted base.
        private static string? UnderBase(string? suffix)
        {
            return String.IsNullOrEmpty(suffix) ? suffix : Path.Combine(_base, suffix);
        }

        // --- GetSafePathSegment ---

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        [InlineData("...")]
        [InlineData("..")]
        [InlineData(".")]
        public void GetSafePathSegment_DegenerateName_ReturnsUnnamed(string? name)
        {
            Assert.Equal("unnamed", Pathing.GetSafePathSegment(name));
        }

        [Theory]
        [InlineData(" a ", "a")]
        [InlineData("a.", "a")]
        [InlineData("a b.", "a b")]
        public void GetSafePathSegment_EdgeWhitespaceAndTrailingDots_AreTrimmed(string name, string expected)
        {
            Assert.Equal(expected, Pathing.GetSafePathSegment(name));
        }

        [Theory]
        [InlineData(47, "a_b")]
        [InlineData(0, "a_b")]
        public void GetSafePathSegment_SlashOrNul_IsReplaced(int separatorCode, string expected)
        {
            // The character is built from its code: a NUL inside a test name would break the TRX file.
            var name = "a" + (char)separatorCode + "b";

            Assert.Equal(expected, Pathing.GetSafePathSegment(name));
        }

        [Theory]
        [InlineData("a\\b")]
        [InlineData("a:b*c?")]
        public void GetSafePathSegment_PlatformDependentCharacters_FollowInvalidFileNameChars(string name)
        {
            // PIN: on Linux none of these are invalid and the name comes back unchanged; on Windows they become '_'.
            var invalid = Path.GetInvalidFileNameChars();
            var expected = new string(name.Select(character => invalid.Contains(character) ? '_' : character).ToArray());

            Assert.Equal(expected, Pathing.GetSafePathSegment(name));
        }

        [Fact]
        public void GetSafePathSegment_CustomReplacement_IsUsed()
        {
            Assert.Equal("a-b", Pathing.GetSafePathSegment("a/b", '-'));
        }

        // --- ReplaceInvalidFileNameCharacters ---

        [Theory]
        [InlineData(" a. ", " a. ")]
        [InlineData("a/b", "a_b")]
        public void ReplaceInvalidFileNameCharacters_DoesNotTrim(string name, string expected)
        {
            Assert.Equal(expected, Pathing.ReplaceInvalidFileNameCharacters(name));
        }

        // --- GetSafeDestinationPath (zip-slip guard) ---

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        public void GetSafeDestinationPath_BlankRelativePath_ReturnsDestination(string? relativePath)
        {
            Assert.Equal(_temp.Root, Pathing.GetSafeDestinationPath(_temp.Root, relativePath));
        }

        [Theory]
        [InlineData("a/b.txt", "a|b.txt")]
        [InlineData("a\\b.txt", "a|b.txt")]
        [InlineData("./a", "a")]
        [InlineData("a/./b", "a|b")]
        [InlineData("/abs/x", "abs|x")]
        [InlineData("a//b", "a|b")]
        [InlineData("...", "unnamed")]
        [InlineData("a/.../b", "a|unnamed|b")]
        public void GetSafeDestinationPath_RelativePath_IsCombinedUnderDestination(string relativePath, string expectedSegments)
        {
            var expected = Path.Combine(new[] { _temp.Root }.Concat(expectedSegments.Split('|')).ToArray());

            Assert.Equal(expected, Pathing.GetSafeDestinationPath(_temp.Root, relativePath));
        }

        [Theory]
        [InlineData("../x")]
        [InlineData("a/../b")]
        [InlineData("a/..")]
        [InlineData("..\\x")]
        [InlineData("a\\..\\..\\x")]
        public void GetSafeDestinationPath_AnyParentSegment_ReturnsNull(string relativePath)
        {
            // PIN: this is the zip-slip guard. Any ".." segment is refused, including "a/../b", which would stay
            // inside the destination. Keep every row.
            Assert.Null(Pathing.GetSafeDestinationPath(_temp.Root, relativePath));
        }

        [Fact]
        public void GetSafeDestinationPath_DestinationWithTrailingSeparator_IsTolerated()
        {
            var destination = _temp.Root + Path.DirectorySeparatorChar;

            Assert.Equal(Path.Combine(_temp.Root, "a", "b"), Pathing.GetSafeDestinationPath(destination, "a/b"));
        }

        // --- IsSamePath / IsSameOrUnder ---

        [Theory]
        [InlineData("a/b", "a/B", true)] // PIN: case-insensitive even on a case-sensitive Linux file system
        [InlineData("a/b/", "a/b", true)]
        [InlineData("a/x/../b", "a/b", true)]
        [InlineData(null, "a", false)]
        [InlineData("a", null, false)]
        [InlineData("", "a", false)]
        [InlineData(null, null, false)]
        public void IsSamePath_Pairs(string? first, string? second, bool expected)
        {
            Assert.Equal(expected, Pathing.IsSamePath(UnderBase(first), UnderBase(second)));
        }

        [Theory]
        [InlineData("a/b/c", "a/b", true)]
        [InlineData("a/bc", "a/b", false)] // sibling-prefix guard
        [InlineData("a/b", "a/b", true)]
        [InlineData("a/b/../c", "a/b", false)]
        [InlineData("a", "a/b", false)]
        [InlineData(null, "a", false)]
        [InlineData("a", null, false)]
        public void IsSameOrUnder_Pairs(string? path, string? potentialParent, bool expected)
        {
            Assert.Equal(expected, Pathing.IsSameOrUnder(UnderBase(path), UnderBase(potentialParent)));
        }
    }
}
