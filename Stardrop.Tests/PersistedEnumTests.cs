using System;
using Stardrop.Models.Data.Enums;
using Stardrop.Models.Nexus;
using Stardrop.Models.Nexus.Web;
using Stardrop.Models.SMAPI;
using Stardrop.Tests.Infrastructure;
using Xunit;
using static Stardrop.Models.SMAPI.Web.ModEntryMetadata;

namespace Stardrop.Tests
{
    /// <summary>
    /// The numeric value of every enum that is written to disk is a wire contract: a reordered or inserted member
    /// silently changes what an existing file means. Settings.json stores ModGrouping, NexusServers and GameDetails.OS
    /// as numbers, Links.json stores NXMPurpose, Versions.json stores WikiCompatibilityStatus and the collection cache
    /// stores CollectionModStatus. CollectionModSourceType and CollectionModRuleType are written by name in the
    /// collection cache (converters on the enums), but the rule converter also reads numbers and falls back to the
    /// first member, so their numbers are pinned as well. Every enum also gets a member-count fact so an appended
    /// member fails the suite too and has to be pinned deliberately.
    /// </summary>
    [Trait(Traits.Category, Traits.Unit)]
    public class PersistedEnumTests
    {
        [Theory]
        [InlineData(ModGrouping.None, 0)]
        [InlineData(ModGrouping.Folder, 1)]
        [InlineData(ModGrouping.ContentPack, 2)]
        [InlineData(ModGrouping.FolderCondensed, 3)]
        public void ModGrouping_Member_HasPersistedNumber(ModGrouping member, int expected)
        {
            Assert.Equal(expected, (int)member);
        }

        [Fact]
        public void ModGrouping_MemberCount_IsPinned()
        {
            Assert.Equal(4, Enum.GetValues<ModGrouping>().Length);
        }

        [Theory]
        [InlineData(NexusServers.NexusCDN, 0)]
        [InlineData(NexusServers.Chicago, 1)]
        [InlineData(NexusServers.Paris, 2)]
        [InlineData(NexusServers.Amsterdam, 3)]
        [InlineData(NexusServers.Prague, 4)]
        [InlineData(NexusServers.LosAngeles, 5)]
        [InlineData(NexusServers.Miami, 6)]
        [InlineData(NexusServers.Singapore, 7)]
        public void NexusServers_Member_HasPersistedNumber(NexusServers member, int expected)
        {
            Assert.Equal(expected, (int)member);
        }

        [Fact]
        public void NexusServers_MemberCount_IsPinned()
        {
            Assert.Equal(8, Enum.GetValues<NexusServers>().Length);
        }

        [Theory]
        [InlineData(CollectionModStatus.Pending, 0)]
        [InlineData(CollectionModStatus.AwaitingManualDownload, 1)]
        [InlineData(CollectionModStatus.Downloading, 2)]
        [InlineData(CollectionModStatus.Installed, 3)]
        [InlineData(CollectionModStatus.Failed, 4)]
        [InlineData(CollectionModStatus.Skipped, 5)]
        [InlineData(CollectionModStatus.AppliedAsOverlay, 6)]
        [InlineData(CollectionModStatus.AwaitingTargets, 7)]
        public void CollectionModStatus_Member_HasPersistedNumber(CollectionModStatus member, int expected)
        {
            Assert.Equal(expected, (int)member);
        }

        [Fact]
        public void CollectionModStatus_MemberCount_IsPinned()
        {
            Assert.Equal(8, Enum.GetValues<CollectionModStatus>().Length);
        }

        [Theory]
        [InlineData(GameDetails.OS.Unknown, 0)]
        [InlineData(GameDetails.OS.Linux, 1)]
        [InlineData(GameDetails.OS.Mac, 2)]
        [InlineData(GameDetails.OS.Windows, 3)]
        public void GameDetailsOS_Member_HasPersistedNumber(GameDetails.OS member, int expected)
        {
            Assert.Equal(expected, (int)member);
        }

        [Fact]
        public void GameDetailsOS_MemberCount_IsPinned()
        {
            Assert.Equal(4, Enum.GetValues<GameDetails.OS>().Length);
        }

        [Theory]
        [InlineData(NXM.NXMPurpose.Mod, 0)]
        [InlineData(NXM.NXMPurpose.Collection, 1)]
        [InlineData(NXM.NXMPurpose.Unknown, 2)]
        public void NXMPurpose_Member_HasPersistedNumber(NXM.NXMPurpose member, int expected)
        {
            Assert.Equal(expected, (int)member);
        }

        [Fact]
        public void NXMPurpose_MemberCount_IsPinned()
        {
            Assert.Equal(3, Enum.GetValues<NXM.NXMPurpose>().Length);
        }

        [Theory]
        [InlineData(WikiCompatibilityStatus.Unknown, 0)]
        [InlineData(WikiCompatibilityStatus.Ok, 1)]
        [InlineData(WikiCompatibilityStatus.Optional, 2)]
        [InlineData(WikiCompatibilityStatus.Unofficial, 3)]
        [InlineData(WikiCompatibilityStatus.Workaround, 4)]
        [InlineData(WikiCompatibilityStatus.Broken, 5)]
        [InlineData(WikiCompatibilityStatus.Abandoned, 6)]
        [InlineData(WikiCompatibilityStatus.Obsolete, 7)]
        public void WikiCompatibilityStatus_Member_HasPersistedNumber(WikiCompatibilityStatus member, int expected)
        {
            Assert.Equal(expected, (int)member);
        }

        [Fact]
        public void WikiCompatibilityStatus_MemberCount_IsPinned()
        {
            Assert.Equal(8, Enum.GetValues<WikiCompatibilityStatus>().Length);
        }

        [Theory]
        [InlineData(CollectionModSourceType.Nexus, 0)]
        [InlineData(CollectionModSourceType.Direct, 1)]
        [InlineData(CollectionModSourceType.Browse, 2)]
        [InlineData(CollectionModSourceType.Bundle, 3)]
        public void CollectionModSourceType_Member_HasPersistedNumber(CollectionModSourceType member, int expected)
        {
            Assert.Equal(expected, (int)member);
        }

        [Fact]
        public void CollectionModSourceType_MemberCount_IsPinned()
        {
            Assert.Equal(4, Enum.GetValues<CollectionModSourceType>().Length);
        }

        [Theory]
        [InlineData(CollectionModRuleType.Unknown, 0)]
        [InlineData(CollectionModRuleType.Before, 1)]
        [InlineData(CollectionModRuleType.After, 2)]
        [InlineData(CollectionModRuleType.Conflicts, 3)]
        [InlineData(CollectionModRuleType.Requires, 4)]
        [InlineData(CollectionModRuleType.Recommends, 5)]
        [InlineData(CollectionModRuleType.Provides, 6)]
        public void CollectionModRuleType_Member_HasPersistedNumber(CollectionModRuleType member, int expected)
        {
            Assert.Equal(expected, (int)member);
        }

        [Fact]
        public void CollectionModRuleType_MemberCount_IsPinned()
        {
            Assert.Equal(7, Enum.GetValues<CollectionModRuleType>().Length);
        }
    }
}
