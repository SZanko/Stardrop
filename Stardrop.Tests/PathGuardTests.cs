using Stardrop.Tests.Infrastructure;
using System;
using System.IO;
using Xunit;

namespace Stardrop.Tests
{
    [Trait(Traits.Category, Traits.Unit)]
    public sealed class PathGuardTests : IDisposable
    {
        private readonly TempDirectory _temp = new TempDirectory();

        public void Dispose()
        {
            _temp.Dispose();
        }

        [Fact]
        public void EnsureInside_RelativeChild_ReturnsFullPathUnderRoot()
        {
            var result = PathGuard.EnsureInside(_temp.Root, Path.Combine("a", "b.txt"));

            Assert.Equal(Path.Combine(_temp.Root, "a", "b.txt"), result);
        }

        [Fact]
        public void EnsureInside_TraversalThatStaysInside_ReturnsNormalizedPath()
        {
            var result = PathGuard.EnsureInside(_temp.Root, Path.Combine("a", "..", "b"));

            Assert.Equal(Path.Combine(_temp.Root, "b"), result);
        }

        [Fact]
        public void EnsureInside_ParentTraversal_Throws()
        {
            Assert.Throws<UnsafePathException>(() => PathGuard.EnsureInside(_temp.Root, Path.Combine("..", "x")));
        }

        [Fact]
        public void EnsureInside_SiblingWithSharedPrefix_Throws()
        {
            var sibling = _temp.Root + "-evil";

            Assert.Throws<UnsafePathException>(() => PathGuard.EnsureInside(_temp.Root, sibling));
        }

        [Fact]
        public void EnsureInside_AbsolutePathOutside_Throws()
        {
            var parent = Path.GetDirectoryName(_temp.Root)!;

            Assert.Throws<UnsafePathException>(() => PathGuard.EnsureInside(_temp.Root, parent));
        }

        [Fact]
        public void EnsureInside_RootWithoutAllowRoot_Throws()
        {
            Assert.Throws<UnsafePathException>(() => PathGuard.EnsureInside(_temp.Root, _temp.Root));
        }

        [Fact]
        public void EnsureInside_RootWithAllowRoot_ReturnsRoot()
        {
            var result = PathGuard.EnsureInside(_temp.Root, _temp.Root, allowRoot: true);

            Assert.Equal(Path.TrimEndingDirectorySeparator(_temp.Root), result);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void EnsureInside_EmptyOrWhitespace_Throws(string candidate)
        {
            Assert.Throws<UnsafePathException>(() => PathGuard.EnsureInside(_temp.Root, candidate));
        }

        [Fact]
        public void EnsureInside_SymlinkToOutside_Throws()
        {
            if (OperatingSystem.IsWindows())
            {
                // Creating symlinks needs elevated rights on Windows; Linux CI is the target.
                return;
            }

            using var outside = new TempDirectory();
            Directory.CreateSymbolicLink(Path.Combine(_temp.Root, "escape"), outside.Root);

            Assert.Throws<UnsafePathException>(() => PathGuard.EnsureInside(_temp.Root, "escape"));
        }

        [Fact]
        public void EnsureInside_PathThroughSymlinkedDirectory_Throws()
        {
            if (OperatingSystem.IsWindows())
            {
                // Creating symlinks needs elevated rights on Windows; Linux CI is the target.
                return;
            }

            using var outside = new TempDirectory();
            Directory.CreateSymbolicLink(Path.Combine(_temp.Root, "escape"), outside.Root);

            Assert.Throws<UnsafePathException>(() => PathGuard.EnsureInside(_temp.Root, Path.Combine("escape", "child.txt")));
        }
    }
}
