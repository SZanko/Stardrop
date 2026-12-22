using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Stardrop.Models;
using Stardrop.Models.Data.Enums;
using Stardrop.Models.SMAPI;
using Stardrop.Tests.Infrastructure;
using Xunit;

namespace Stardrop.Tests
{
    /// <summary>
    /// Wire-format pins for Settings.json. Reads use the production read options and writes the production write
    /// options (see <see cref="PersistedJson"/>). Wrong outcomes are pinned as they are today and marked PIN.
    /// </summary>
    [Trait(Traits.Category, Traits.Unit)]
    public class SettingsPersistenceTests
    {
        private static readonly string[] _wireKeys =
        {
            "Theme", "Language", "ModGroupingMethod", "Version", "LastSelectedProfileName", "SMAPIFolderPath",
            "ModFolderPath", "ModInstallPath", "CollectionInstallPath", "IgnoreHiddenFolders",
            "EnableProfileSpecificModConfigs", "ShouldWriteToModConfigs", "EnableModsOnAdd", "AlwaysAskToDelete",
            "ShouldAutomaticallySaveProfileChanges", "ShowModThumbnails", "PreferredNexusServer",
            "IsAskingBeforeAcceptingNXM", "AlwaysAskForCollectionInstallTarget", "UseNXMLinks",
            "CollectionsSkipSMAPIUpdateCheck", "GameDetails", "NexusDetails"
        };

        private static Settings? Load(string json)
        {
            return JsonSerializer.Deserialize<Settings>(json, PersistedJson.Read);
        }

        private static Settings LoadFixture(string name)
        {
            var settings = Load(Fixtures.ReadText($"Persisted/{name}"));
            Assert.NotNull(settings);
            return settings;
        }

        private static List<string> WrittenKeys(Settings settings)
        {
            var text = JsonSerializer.Serialize(settings, PersistedJson.Write);
            using var document = JsonDocument.Parse(text);
            return document.RootElement.EnumerateObject().Select(property => property.Name).ToList();
        }

        // ── current shape ──

        [Fact]
        public void Load_CurrentFixture_ReadsEveryMember()
        {
            var settings = LoadFixture("settings.current.json");

            Assert.Equal("Dark", settings.Theme);
            Assert.Equal("de", settings.Language);
            Assert.Equal(ModGrouping.Folder, settings.ModGroupingMethod);
            Assert.Equal("1.10.4", settings.Version);
            Assert.Equal("Fixture Profile", settings.LastSelectedProfileName);
            Assert.Equal("/fixture/game", settings.SMAPIFolderPath);
            Assert.Equal("/fixture/game/Mods", settings.ModFolderPath);
            Assert.Equal("/fixture/install", settings.ModInstallPath);
            Assert.Equal("/fixture/collections", settings.CollectionInstallPath);
            Assert.False(settings.IgnoreHiddenFolders);
            Assert.True(settings.EnableProfileSpecificModConfigs);
            Assert.True(settings.ShouldWriteToModConfigs);
            Assert.True(settings.EnableModsOnAdd);
            Assert.False(settings.AlwaysAskToDelete);
            Assert.False(settings.ShouldAutomaticallySaveProfileChanges);
            Assert.True(settings.ShowModThumbnails);
            Assert.Equal((NexusServers)2, settings.PreferredNexusServer);
            Assert.False(settings.IsAskingBeforeAcceptingNXM);
            Assert.False(settings.AlwaysAskForCollectionInstallTarget);
            Assert.False(settings.UseNXMLinks);
            Assert.False(settings.CollectionsSkipSMAPIUpdateCheck);

            Assert.NotNull(settings.GameDetails);
            Assert.Equal("1.6.15", settings.GameDetails.GameVersion);
            Assert.Equal("4.1.10", settings.GameDetails.SmapiVersion);
            Assert.Equal(GameDetails.OS.Linux, settings.GameDetails.System);

            Assert.NotNull(settings.NexusDetails);
            Assert.Equal("fixture-user", settings.NexusDetails.Username);
            Assert.False(settings.NexusDetails.IsPremium);
            Assert.Equal(new byte[] { 1, 2, 3 }, settings.NexusDetails.Key);
        }

        [Fact]
        public void RoundTrip_CurrentFixture_PreservesEveryMember()
        {
            var first = LoadFixture("settings.current.json");
            var written = JsonSerializer.Serialize(first, PersistedJson.Write);
            var second = Load(written);

            Assert.NotNull(second);
            Assert.Equal(first.Theme, second.Theme);
            Assert.Equal(first.Language, second.Language);
            Assert.Equal(first.ModGroupingMethod, second.ModGroupingMethod);
            Assert.Equal(first.Version, second.Version);
            Assert.Equal(first.LastSelectedProfileName, second.LastSelectedProfileName);
            Assert.Equal(first.SMAPIFolderPath, second.SMAPIFolderPath);
            Assert.Equal(first.ModFolderPath, second.ModFolderPath);
            Assert.Equal(first.ModInstallPath, second.ModInstallPath);
            Assert.Equal(first.CollectionInstallPath, second.CollectionInstallPath);
            Assert.Equal(first.IgnoreHiddenFolders, second.IgnoreHiddenFolders);
            Assert.Equal(first.EnableProfileSpecificModConfigs, second.EnableProfileSpecificModConfigs);
            Assert.Equal(first.ShouldWriteToModConfigs, second.ShouldWriteToModConfigs);
            Assert.Equal(first.EnableModsOnAdd, second.EnableModsOnAdd);
            Assert.Equal(first.AlwaysAskToDelete, second.AlwaysAskToDelete);
            Assert.Equal(first.ShouldAutomaticallySaveProfileChanges, second.ShouldAutomaticallySaveProfileChanges);
            Assert.Equal(first.ShowModThumbnails, second.ShowModThumbnails);
            Assert.Equal(first.PreferredNexusServer, second.PreferredNexusServer);
            Assert.Equal(first.IsAskingBeforeAcceptingNXM, second.IsAskingBeforeAcceptingNXM);
            Assert.Equal(first.AlwaysAskForCollectionInstallTarget, second.AlwaysAskForCollectionInstallTarget);
            Assert.Equal(first.UseNXMLinks, second.UseNXMLinks);
            Assert.Equal(first.CollectionsSkipSMAPIUpdateCheck, second.CollectionsSkipSMAPIUpdateCheck);

            Assert.NotNull(second.GameDetails);
            Assert.Equal(first.GameDetails.GameVersion, second.GameDetails.GameVersion);
            Assert.Equal(first.GameDetails.SmapiVersion, second.GameDetails.SmapiVersion);
            Assert.Equal(first.GameDetails.System, second.GameDetails.System);

            Assert.NotNull(second.NexusDetails);
            Assert.Equal(first.NexusDetails.Username, second.NexusDetails.Username);
            Assert.Equal(first.NexusDetails.IsPremium, second.NexusDetails.IsPremium);
            Assert.Equal(first.NexusDetails.Key, second.NexusDetails.Key);
        }

        [Fact]
        public void Serialize_Default_WritesWireKeysInOrder()
        {
            var settings = new Settings();

            Assert.Equal(_wireKeys, WrittenKeys(settings));

            var text = JsonSerializer.Serialize(settings, PersistedJson.Write);
            using var document = JsonDocument.Parse(text);
            Assert.Equal(JsonValueKind.Null, document.RootElement.GetProperty("Language").ValueKind);
        }

        // ── empty and degenerate input ──

        [Fact]
        public void Load_EmptyObject_KeepsInitializerDefaults()
        {
            var settings = Load("{}");

            Assert.NotNull(settings);
            Assert.Equal("Stardrop", settings.Theme);
            Assert.Equal(ModGrouping.None, settings.ModGroupingMethod);
            Assert.True(settings.IgnoreHiddenFolders);
            Assert.True(settings.AlwaysAskToDelete);
            Assert.True(settings.ShouldAutomaticallySaveProfileChanges);
            Assert.True(settings.IsAskingBeforeAcceptingNXM);
            Assert.True(settings.AlwaysAskForCollectionInstallTarget);
            Assert.True(settings.UseNXMLinks);
            Assert.True(settings.CollectionsSkipSMAPIUpdateCheck);
            Assert.Equal(NexusServers.NexusCDN, settings.PreferredNexusServer);
            Assert.Null(settings.Language);
            Assert.Null(settings.Version);
            Assert.Null(settings.ModFolderPath);
            Assert.Null(settings.CollectionInstallPath);
            Assert.Null(settings.GameDetails);
            Assert.Null(settings.NexusDetails);
        }

        [Fact]
        public void Load_LiteralNull_ReturnsNull()
        {
            // PIN: Program.cs:109 would assign this null to Program.settings; the null handling is owned by NULL-02 (Phase 5)
            Assert.Null(Load("null"));
        }

        [Theory]
        [InlineData("")]
        [InlineData("[]")]
        [InlineData("{/*x*/}")]
        [InlineData("{} // c")]
        [InlineData("{")]
        [InlineData("﻿{}")]
        public void Load_UnparseableText_ThrowsJsonException(string text)
        {
            Assert.ThrowsAny<JsonException>(() => Load(text));
        }

        // ── older release shapes (reconstructions from the model at each git tag) ──

        [Theory]
        [InlineData("settings.v1.0.0.json")]
        [InlineData("settings.v1.10.0.json")]
        public void Load_OlderReleaseShape_KeepsInitializersForAbsentKeys(string fixture)
        {
            var settings = LoadFixture(fixture);

            // AlwaysAskForCollectionInstallTarget arrived after v1.10.0, so neither fixture has the key
            Assert.True(settings.AlwaysAskForCollectionInstallTarget);
        }

        [Fact]
        public void Load_V1_0_0Shape_DefaultsKeysAddedLater()
        {
            var settings = LoadFixture("settings.v1.0.0.json");

            Assert.True(settings.UseNXMLinks);
            Assert.True(settings.CollectionsSkipSMAPIUpdateCheck);
            Assert.False(settings.ShowModThumbnails);
            Assert.Null(settings.CollectionInstallPath);
            Assert.Equal("Light", settings.Theme);
            Assert.Equal(GameDetails.OS.Windows, settings.GameDetails.System);
        }

        [Fact]
        public void Load_V1_10_0Shape_ReadsKeysPresentInThatRelease()
        {
            var settings = LoadFixture("settings.v1.10.0.json");

            Assert.Equal("/fixture/collections", settings.CollectionInstallPath);
            Assert.False(settings.UseNXMLinks);
            Assert.True(settings.CollectionsSkipSMAPIUpdateCheck);
            Assert.True(settings.ShowModThumbnails);
            Assert.Equal(NexusServers.Singapore, settings.PreferredNexusServer);
            Assert.Equal(ModGrouping.ContentPack, settings.ModGroupingMethod);
        }

        // ── explicit nulls ──

        [Fact]
        public void Load_ExplicitNullsFixture_OverwritesReferenceDefaultsWithNull()
        {
            var settings = LoadFixture("settings.explicit-nulls.json");

            // PIN: wrong, owned by NULL-02 (Phase 5). The initializer default "Stardrop" is overwritten by an explicit null.
            Assert.Null(settings.Theme);
            // PIN: wrong, owned by NULL-02 (Phase 5). Every reference member can become null from the file.
            Assert.Null(settings.Language);
            Assert.Null(settings.Version);
            Assert.Null(settings.LastSelectedProfileName);
            Assert.Null(settings.SMAPIFolderPath);
            Assert.Null(settings.ModFolderPath);
            Assert.Null(settings.ModInstallPath);
            Assert.Null(settings.CollectionInstallPath);
            Assert.Null(settings.GameDetails);
            Assert.Null(settings.NexusDetails);

            // Members absent from the fixture keep their initializer defaults
            Assert.Equal(ModGrouping.None, settings.ModGroupingMethod);
            Assert.True(settings.IgnoreHiddenFolders);
            Assert.True(settings.AlwaysAskToDelete);
            Assert.True(settings.ShouldAutomaticallySaveProfileChanges);
            Assert.True(settings.IsAskingBeforeAcceptingNXM);
            Assert.True(settings.AlwaysAskForCollectionInstallTarget);
            Assert.True(settings.UseNXMLinks);
            Assert.True(settings.CollectionsSkipSMAPIUpdateCheck);
            Assert.Equal(NexusServers.NexusCDN, settings.PreferredNexusServer);
        }

        [Theory]
        [InlineData("IgnoreHiddenFolders")]
        [InlineData("PreferredNexusServer")]
        [InlineData("ModGroupingMethod")]
        public void Load_ExplicitNullOnValueType_ThrowsJsonException(string key)
        {
            // PIN: Program.cs replaces all settings on JsonException, fixed in Phase 5 (FIX-01)
            Assert.ThrowsAny<JsonException>(() => Load($"{{\"{key}\":null}}"));
        }

        // ── enums are persisted as numbers ──

        [Theory]
        [InlineData(0, NexusServers.NexusCDN)]
        [InlineData(7, NexusServers.Singapore)]
        public void Load_PreferredNexusServerNumber_MapsToNamedServer(int number, NexusServers expected)
        {
            var settings = Load($"{{\"PreferredNexusServer\":{number.ToString(CultureInfo.InvariantCulture)}}}");

            Assert.NotNull(settings);
            Assert.Equal(expected, settings.PreferredNexusServer);
            Assert.True(Enum.IsDefined(settings.PreferredNexusServer));
        }

        [Theory]
        [InlineData(8)]
        [InlineData(99)]
        [InlineData(-1)]
        public void Load_PreferredNexusServerNumber_UndefinedValueIsAcceptedAsIs(int number)
        {
            var settings = Load($"{{\"PreferredNexusServer\":{number.ToString(CultureInfo.InvariantCulture)}}}");

            // PIN: wrong, an undefined number is neither rejected nor reset; the numeric wire contract is today's behaviour
            Assert.NotNull(settings);
            Assert.Equal((NexusServers)number, settings.PreferredNexusServer);
            Assert.False(Enum.IsDefined(settings.PreferredNexusServer));
        }

        [Theory]
        [InlineData("{\"PreferredNexusServer\":\"Paris\"}")]
        [InlineData("{\"GameDetails\":{\"System\":\"Windows\"}}")]
        public void Load_EnumAsString_ThrowsJsonException(string json)
        {
            Assert.ThrowsAny<JsonException>(() => Load(json));
        }

        [Fact]
        public void Load_GameDetailsSystemNumber_MapsToOs()
        {
            var settings = Load("{\"GameDetails\":{\"System\":3}}");

            Assert.NotNull(settings);
            Assert.NotNull(settings.GameDetails);
            Assert.Equal(GameDetails.OS.Windows, settings.GameDetails.System);
        }

        // ── key handling ──

        [Theory]
        [InlineData("{\"theme\":\"Dark\"}")]
        [InlineData("{\"Unknown\":1}")]
        public void Load_WrongCaseOrUnknownKey_IsIgnored(string json)
        {
            var settings = Load(json);

            Assert.NotNull(settings);
            Assert.Equal("Stardrop", settings.Theme);
            Assert.True(settings.IgnoreHiddenFolders);
            Assert.Equal(NexusServers.NexusCDN, settings.PreferredNexusServer);
        }

        [Fact]
        public void Load_TrailingComma_IsAccepted()
        {
            var settings = Load("{\"Theme\":\"Dark\",}");

            Assert.NotNull(settings);
            Assert.Equal("Dark", settings.Theme);
        }

        [Fact]
        public void Load_LegacyLanguageName_IsKeptVerbatim()
        {
            var settings = Load("{\"Language\":\"English\"}");

            // Normalised to a language code later by Translation.NormalizeLanguage, not by the read
            Assert.NotNull(settings);
            Assert.Equal("English", settings.Language);
        }

        [Theory]
        [InlineData("\"AQID\"", "AQID", false)]
        [InlineData("\"!!\"", null, true)]
        [InlineData("null", null, false)]
        public void Load_NexusKey(string keyJson, string? expectedBase64, bool throws)
        {
            var json = $"{{\"NexusDetails\":{{\"Key\":{keyJson}}}}}";
            if (throws)
            {
                Assert.ThrowsAny<JsonException>(() => Load(json));
                return;
            }

            var settings = Load(json);
            Assert.NotNull(settings);
            Assert.NotNull(settings.NexusDetails);
            if (expectedBase64 is null)
            {
                Assert.Null(settings.NexusDetails.Key);
            }
            else
            {
                Assert.Equal(new byte[] { 1, 2, 3 }, settings.NexusDetails.Key);
                Assert.Equal(expectedBase64, Convert.ToBase64String(settings.NexusDetails.Key));
            }
        }
    }
}
