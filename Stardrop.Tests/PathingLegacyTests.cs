using Stardrop.Tests.Infrastructure;
using Stardrop.Utilities;
using System;
using System.IO;
using Xunit;

namespace Stardrop.Tests
{
    [Trait(Traits.Category, Traits.Unit)]
    public class PathingLegacyTests : LegacyStaticsTestBase
    {
        private string DataPath(params string[] segments)
        {
            var parts = new string[segments.Length + 2];
            parts[0] = "Stardrop";
            parts[1] = "Data";
            Array.Copy(segments, 0, parts, 2, segments.Length);
            return Temp.Resolve(parts);
        }

        private static string Invoke(string builderName)
        {
            return builderName switch
            {
                "GetLogFolderPath" => Pathing.GetLogFolderPath(),
                "GetSettingsPath" => Pathing.GetSettingsPath(),
                "GetProfilesFolderPath" => Pathing.GetProfilesFolderPath(),
                "GetSelectedModsFolderPath" => Pathing.GetSelectedModsFolderPath(),
                "GetCacheFolderPath" => Pathing.GetCacheFolderPath(),
                "GetVersionCachePath" => Pathing.GetVersionCachePath(),
                "GetKeyCachePath" => Pathing.GetKeyCachePath(),
                "GetDataCachePath" => Pathing.GetDataCachePath(),
                "GetNotionCachePath" => Pathing.GetNotionCachePath(),
                "GetLinksCachePath" => Pathing.GetLinksCachePath(),
                "GetNexusPath" => Pathing.GetNexusPath(),
                "GetThumbnailsPath" => Pathing.GetThumbnailsPath(),
                "GetSmapiUpgradeFolderPath" => Pathing.GetSmapiUpgradeFolderPath(),
                "GetCollectionsRootPath" => Pathing.GetCollectionsRootPath(),
                "GetDefaultCollectionsFolderPath" => Pathing.GetDefaultCollectionsFolderPath(),
                "GetCollectionsCacheFolderPath" => Pathing.GetCollectionsCacheFolderPath(),
                _ => throw new ArgumentException($"Unknown builder {builderName}", nameof(builderName))
            };
        }

        [Theory]
        [InlineData("GetLogFolderPath", "Logs")]
        [InlineData("GetSettingsPath", "Settings.json")]
        [InlineData("GetProfilesFolderPath", "Profiles")]
        [InlineData("GetSelectedModsFolderPath", "Selected Mods")]
        [InlineData("GetCacheFolderPath", "Cache")]
        [InlineData("GetVersionCachePath", "Cache/Versions.json")]
        [InlineData("GetKeyCachePath", "Cache/Keys.json")]
        [InlineData("GetDataCachePath", "Cache/Data.json")]
        [InlineData("GetNotionCachePath", "Cache/Notion.json")]
        [InlineData("GetLinksCachePath", "Cache/Links.json")]
        [InlineData("GetNexusPath", "Nexus")]
        [InlineData("GetThumbnailsPath", "Thumbnails/Nexus")]
        [InlineData("GetSmapiUpgradeFolderPath", "SMAPI")]
        [InlineData("GetCollectionsRootPath", "Collections")]
        [InlineData("GetDefaultCollectionsFolderPath", "Collections/Mods")]
        [InlineData("GetCollectionsCacheFolderPath", "Collections/Cache")]
        public void PathBuilder_AfterSetHomePath_ResolvesUnderTempHome(string builderName, string relativePath)
        {
            var expected = DataPath(relativePath.Split('/'));

            Assert.Equal(expected, Invoke(builderName));
        }

        [Fact]
        public void GetCollectionCachePath_SourceId_IsJsonFileUnderCollectionsCache()
        {
            Assert.Equal(DataPath("Collections", "Cache", "src.json"), Pathing.GetCollectionCachePath("src"));
        }

        [Fact]
        public void GetCollectionOverlaysFolderPath_SourceId_IsUnderOverlays()
        {
            Assert.Equal(DataPath("Collections", "Cache", "Overlays", "src"), Pathing.GetCollectionOverlaysFolderPath("src"));
        }

        [Fact]
        public void GetCollectionOverlayPath_SourceIdAndName_IsUnderOverlayFolder()
        {
            Assert.Equal(DataPath("Collections", "Cache", "Overlays", "src", "a.zip"), Pathing.GetCollectionOverlayPath("src", "a.zip"));
        }

        [Fact]
        public void GetCollectionInstallPath_SourceId_IsUnderDefaultCollectionsFolder()
        {
            Assert.Equal(DataPath("Collections", "Mods", "src"), Pathing.GetCollectionInstallPath("src"));
        }

        [Fact]
        public void GetCollectionsFolderPath_InstallPathUnset_ReturnsDefault()
        {
            Assert.Null(Program.settings.CollectionInstallPath);

            Assert.Equal(DataPath("Collections", "Mods"), Pathing.GetCollectionsFolderPath());
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void GetCollectionsFolderPath_BlankInstallPath_ReturnsDefault(string installPath)
        {
            Program.settings.CollectionInstallPath = installPath;

            Assert.Equal(DataPath("Collections", "Mods"), Pathing.GetCollectionsFolderPath());
        }

        [Fact]
        public void GetCollectionsFolderPath_InstallPathSet_ReturnsSetting()
        {
            var custom = Temp.CreateDirectory("Custom");
            Program.settings.CollectionInstallPath = custom;

            Assert.Equal(custom, Pathing.GetCollectionsFolderPath());
        }

        [Theory]
        [InlineData("src/Mod", "src")]
        [InlineData("src", "src")]
        [InlineData("../Mods/s", "s")]
        public void GetCollectionSourceId_PathUnderCollectionsFolder_ReturnsFirstSegment(string relativePath, string expected)
        {
            var modPath = Path.Combine(Pathing.GetCollectionsFolderPath(), relativePath.Replace('/', Path.DirectorySeparatorChar));

            Assert.Equal(expected, Pathing.GetCollectionSourceId(modPath));
        }

        [Fact]
        public void GetCollectionSourceId_CollectionsFolderItself_ReturnsNull()
        {
            Assert.Null(Pathing.GetCollectionSourceId(Pathing.GetCollectionsFolderPath()));
        }

        [Fact]
        public void GetCollectionSourceId_SiblingSharingThePrefix_ReturnsNull()
        {
            var sibling = Path.Combine(Pathing.GetCollectionsFolderPath() + "2", "src");

            Assert.Null(Pathing.GetCollectionSourceId(sibling));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void GetCollectionSourceId_NullOrEmptyInput_ReturnsNull(string? modDirectoryPath)
        {
            Assert.Null(Pathing.GetCollectionSourceId(modDirectoryPath));
        }

        [Fact]
        public void GetSmapiPath_AfterSetSmapiPath_PointsAtPlatformExecutable()
        {
            var game = Temp.CreateDirectory("OtherGame");
            Pathing.SetSmapiPath(game);

            var executable = OperatingSystem.IsWindows() ? "StardewModdingAPI.exe" : "StardewModdingAPI.dll";

            Assert.Equal(Path.Combine(game, executable), Pathing.GetSmapiPath());
        }

        [Fact]
        public void SetSmapiPath_WithUseDefaultModPath_SetsModsUnderGamePath()
        {
            var game = Temp.CreateDirectory("OtherGame");

            Pathing.SetSmapiPath(game, useDefaultModPath: true);

            Assert.Equal(game, Pathing.defaultGamePath);
            Assert.Equal(Path.Combine(game, "Mods"), Pathing.defaultModPath);
        }

        [Fact]
        public void GetSmapiLogFolderPath_EndsWithStardewValleyErrorLogs()
        {
            var path = Pathing.GetSmapiLogFolderPath();

            Assert.EndsWith(Path.Combine("StardewValley", "ErrorLogs"), path);
            if (OperatingSystem.IsMacOS())
            {
                Assert.Contains(".config", path);
            }
        }
    }
}
