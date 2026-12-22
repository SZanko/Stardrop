using Stardrop.Tests.Infrastructure;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace Stardrop.Tests
{
    [Trait(Traits.Category, Traits.Unit)]
    public sealed class TempDirectoryTests : IDisposable
    {
        private readonly TempDirectory _temp = new TempDirectory();

        public void Dispose()
        {
            _temp.Dispose();
        }

        [Fact]
        public void Constructor_CreatesRootUnderSystemTempWithSentinel()
        {
            Assert.True(Directory.Exists(_temp.Root));
            Assert.StartsWith(Path.GetFullPath(Path.GetTempPath()), _temp.Root);
            Assert.StartsWith(TempDirectory.Prefix, new DirectoryInfo(_temp.Root).Name);
            Assert.True(File.Exists(Path.Combine(_temp.Root, TempDirectory.SentinelFileName)));
        }

        [Fact]
        public void Constructor_ParallelInstances_AllRootsDistinct()
        {
            var instances = new TempDirectory[16];
            try
            {
                Parallel.For(0, instances.Length, i => instances[i] = new TempDirectory());

                var roots = instances.Select(instance => instance.Root).ToList();
                Assert.Equal(16, roots.Distinct().Count());
                Assert.All(roots, root => Assert.True(Directory.Exists(root)));
            }
            finally
            {
                foreach (var instance in instances)
                {
                    instance?.Dispose();
                }
            }
        }

        [Fact]
        public void Dispose_RemovesRoot()
        {
            var extra = new TempDirectory();
            var root = extra.Root;

            extra.Dispose();

            Assert.False(Directory.Exists(root));
        }

        [Fact]
        public void Dispose_RootWithoutSentinel_LeavesDirectoryInPlace()
        {
            var extra = new TempDirectory();
            var root = extra.Root;
            File.Delete(Path.Combine(root, TempDirectory.SentinelFileName));

            extra.Dispose();

            try
            {
                Assert.True(Directory.Exists(root));
            }
            finally
            {
                Directory.Delete(root, recursive: true);
            }
        }

        [Fact]
        public void Dispose_RootContainingSymlinkToOutside_KeepsOutsideContent()
        {
            if (OperatingSystem.IsWindows())
            {
                // Creating symlinks needs elevated rights on Windows; Linux CI is the target.
                return;
            }

            using var outside = new TempDirectory();
            var keep = outside.WriteFile("keep.txt", "keep me");
            var extra = new TempDirectory();
            Directory.CreateSymbolicLink(Path.Combine(extra.Root, "link"), outside.Root);

            extra.Dispose();

            Assert.False(Directory.Exists(extra.Root));
            Assert.True(File.Exists(keep));
        }

        [Fact]
        public void WriteFile_InsideRoot_CreatesFileWithContents()
        {
            var path = _temp.WriteFile(Path.Combine("sub", "dir", "f.txt"), "hello");

            Assert.Equal(Path.Combine(_temp.Root, "sub", "dir", "f.txt"), path);
            Assert.Equal("hello", File.ReadAllText(path));
        }

        [Fact]
        public void WriteFile_OutsideRoot_ThrowsAndWritesNothing()
        {
            var name = $"escape-{Guid.NewGuid():N}.txt";
            var parent = Path.GetDirectoryName(_temp.Root)!;

            Assert.Throws<UnsafePathException>(() => _temp.WriteFile(Path.Combine("..", name), "nope"));

            Assert.False(File.Exists(Path.Combine(parent, name)));
        }

        [Fact]
        public void DeleteDirectory_Root_Throws()
        {
            Assert.Throws<UnsafePathException>(() => _temp.DeleteDirectory(_temp.Root));

            Assert.True(Directory.Exists(_temp.Root));
        }

        [Fact]
        public void DeleteDirectory_OtherTempRoot_ThrowsAndLeavesItIntact()
        {
            using var other = new TempDirectory();

            Assert.Throws<UnsafePathException>(() => _temp.DeleteDirectory(other.Root));

            Assert.True(Directory.Exists(other.Root));
            Assert.True(File.Exists(Path.Combine(other.Root, TempDirectory.SentinelFileName)));
        }

        [Fact]
        public void DeleteFile_ParentTraversal_Throws()
        {
            var victim = Path.Combine(Path.GetDirectoryName(_temp.Root)!, $"victim-{Guid.NewGuid():N}.txt");
            File.WriteAllText(victim, "do not delete");
            try
            {
                Assert.Throws<UnsafePathException>(() => _temp.DeleteFile(Path.Combine("..", Path.GetFileName(victim))));

                Assert.True(File.Exists(victim));
            }
            finally
            {
                File.Delete(victim);
            }
        }
    }
}
