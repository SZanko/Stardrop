using Stardrop.Models.Data.Enums;
using Stardrop.Tests.Infrastructure;
using Stardrop.Utilities.Internal;
using Xunit;

namespace Stardrop.Tests
{
    [Trait(Traits.Category, Traits.Unit)]
    public class EnumParserTests
    {
        // --- null input ---

        [Fact]
        public void GetDescription_NullEnum_ReturnsNull()
        {
            NexusServers? value = null;
            Assert.Null(value.GetDescription());
        }

        // --- NexusServers: values WITH [Description] ---

        [Theory]
        [InlineData(NexusServers.NexusCDN, "Nexus CDN")]
        [InlineData(NexusServers.LosAngeles, "Los Angeles")]
        public void GetDescription_NexusServers_WithDescription_ReturnsAttributeText(NexusServers server, string expected)
        {
            Assert.Equal(expected, server.GetDescription());
        }

        // --- NexusServers: values WITHOUT [Description] fall back to member name ---

        [Theory]
        [InlineData(NexusServers.Chicago, "Chicago")]
        [InlineData(NexusServers.Paris, "Paris")]
        [InlineData(NexusServers.Amsterdam, "Amsterdam")]
        [InlineData(NexusServers.Prague, "Prague")]
        [InlineData(NexusServers.Miami, "Miami")]
        [InlineData(NexusServers.Singapore, "Singapore")]
        public void GetDescription_NexusServers_WithoutDescription_ReturnsMemberName(NexusServers server, string expected)
        {
            Assert.Equal(expected, server.GetDescription());
        }

        // --- ModGrouping: values WITH [Description] ---

        [Theory]
        [InlineData(ModGrouping.ContentPack, "Content Pack")]
        [InlineData(ModGrouping.FolderCondensed, "Folder (Condensed)")]
        public void GetDescription_ModGrouping_WithDescription_ReturnsAttributeText(ModGrouping grouping, string expected)
        {
            Assert.Equal(expected, grouping.GetDescription());
        }

        // --- ModGrouping: values WITHOUT [Description] ---

        [Theory]
        [InlineData(ModGrouping.None, "None")]
        [InlineData(ModGrouping.Folder, "Folder")]
        public void GetDescription_ModGrouping_WithoutDescription_ReturnsMemberName(ModGrouping grouping, string expected)
        {
            Assert.Equal(expected, grouping.GetDescription());
        }

        // --- DisplayFilter: no members have [Description], all fall back to member name ---

        [Theory]
        [InlineData(DisplayFilter.None, "None")]
        [InlineData(DisplayFilter.ShowEnabled, "ShowEnabled")]
        [InlineData(DisplayFilter.ShowDisabled, "ShowDisabled")]
        [InlineData(DisplayFilter.RequireConfig, "RequireConfig")]
        public void GetDescription_DisplayFilter_NeverHasDescription_ReturnsMemberName(DisplayFilter filter, string expected)
        {
            Assert.Equal(expected, filter.GetDescription());
        }
    }
}
