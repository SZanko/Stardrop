using Stardrop.Models;
using Stardrop.Models.SMAPI;
using Stardrop.Tests.Infrastructure;
using System;
using System.IO;
using Xunit;

namespace Stardrop.Tests
{
    /// <summary>
    /// Pins the Mod version members. A Mod reads the app statics when constructed, so these run in the LegacyStatics
    /// collection with the mod folder inside the scope's temp directory. EXTR-07 (Phase 6) must keep these results.
    /// </summary>
    [Trait(Traits.Category, Traits.Unit)]
    public class ModVersionTests : LegacyStaticsTestBase
    {
        private Mod CreateMod(string version)
        {
            var directory = Temp.CreateDirectory("Mods", "FixtureMod");
            var manifest = new Manifest { UniqueID = "Fixture.Mod", Version = version, Name = "Fixture Mod", Author = "Fixture Author" };

            return new Mod(manifest, new FileInfo(Path.Combine(directory, "manifest.json")), "Fixture.Mod", version, "Fixture Mod", null, "Fixture Author");
        }

        // PIN: v-prefixed and short candidates parse with SemVersionStyles.Any; a prerelease of the same version is not newer.
        [Theory]
        [InlineData("1.2.1", true)]
        [InlineData("1.10.0", true)]
        [InlineData("v1.3.0", true)]
        [InlineData("1.3", true)]
        [InlineData("1.2.0", false)]
        [InlineData("1.2.0-beta", false)]
        [InlineData("", false)]
        public void IsModOutdated_Candidate(string candidate, bool expected)
        {
            var mod = CreateMod("1.2.0");

            Assert.Equal(expected, mod.IsModOutdated(candidate));
        }

        // PIN: IsModOutdated parses outright, so an unparseable candidate throws (HasNewerVersion guards with TryParse).
        [Fact]
        public void IsModOutdated_UnparseableCandidate_ThrowsFormatException()
        {
            var mod = CreateMod("1.2.0");

            Assert.Throws<FormatException>(() => mod.IsModOutdated("garbage"));
        }

        [Fact]
        public void Constructor_UnparseableOwnVersion_BecomesBadVersion()
        {
            var mod = CreateMod("not-a-version");

            Assert.Equal("bad-version", mod.Version.Prerelease);
            Assert.False(mod.HasValidVersion());
            Assert.False(mod.IsModOutdated("9.9.9"));
        }

        [Fact]
        public void HasNewerVersion_UnparseableSuggestion_IsFalse()
        {
            var mod = CreateMod("1.2.0");
            mod.SuggestedVersion = "garbage";

            Assert.False(mod.HasNewerVersion);
        }

        [Fact]
        public void HasNewerVersion_NewerSuggestion_IsTrue()
        {
            var mod = CreateMod("1.2.0");
            mod.SuggestedVersion = "1.3.0";

            Assert.True(mod.HasNewerVersion);
        }

        [Fact]
        public void HasAvailableUpdate_IgnoredVersionEqualsSuggestion_IsFalse()
        {
            var mod = CreateMod("1.2.0");
            mod.SuggestedVersion = "1.3.0";
            Assert.True(mod.HasAvailableUpdate);

            mod.IgnoredVersion = "1.3.0";

            Assert.True(mod.HasNewerVersion);
            Assert.False(mod.HasAvailableUpdate);
        }
    }
}
