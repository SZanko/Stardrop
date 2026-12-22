using Stardrop.Tests.Infrastructure;
using Stardrop.Utilities;
using Xunit;

namespace Stardrop.Tests
{
    /// <summary>
    /// Pins the <see cref="Toolkit"/> members that reach the app statics: the checksum failure log and the size
    /// formatter, which reads the translation and the current culture. Runs in the LegacyStatics collection, with the
    /// invariant culture for every formatted size.
    /// </summary>
    [Trait(Traits.Category, Traits.Unit)]
    public class ToolkitLegacyTests : LegacyStaticsTestBase
    {
        // --- GetFileChecksum failure path ---

        [Fact]
        public void GetFileChecksum_MissingFile_ReturnsNullAndLogsWarning()
        {
            Assert.False(Scope.Helper.HasWarning());

            var checksum = Toolkit.GetFileChecksum(Temp.Resolve("missing.bin"));

            Assert.Null(checksum);
            Assert.True(Scope.Helper.HasWarning());
        }

        [Fact]
        public void GetFileChecksum_Directory_ReturnsNullAndLogsWarning()
        {
            var directory = Temp.CreateDirectory("dir");

            var checksum = Toolkit.GetFileChecksum(directory);

            Assert.Null(checksum);
            Assert.True(Scope.Helper.HasWarning());
        }

        // --- ToHumanReadableSize ---

        [Theory]
        [InlineData(0, "0 B")]
        [InlineData(1023, "1,023 B")]
        [InlineData(1024, "1.00 KB")]
        [InlineData(1536, "1.50 KB")]
        [InlineData(1048575, "1,024.00 KB")]
        [InlineData(1048576, "1.00 MB")]
        [InlineData(1073741823, "1,024.00 MB")]
        [InlineData(1073741824, "1.00 GB")]
        [InlineData(-5, "-5 B")] // PIN: negative values fall into the bytes branch
        public void ToHumanReadableSize_InvariantCultureWithDefaultTranslation(long bytes, string expected)
        {
            using var culture = new CultureScope();
            Program.translation.LoadTranslations();

            Assert.Equal(expected, Toolkit.ToHumanReadableSize(bytes));
        }

        [Fact]
        public void ToHumanReadableSize_NothingLoaded_UsesMissingKeyText()
        {
            using var culture = new CultureScope();

            Assert.Equal("1.00 (No translation provided for key internal.measurements.kilobytes_size)", Toolkit.ToHumanReadableSize(1024));
        }
    }
}
