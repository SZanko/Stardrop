using System;
using System.Collections.Generic;
using System.Text.Json;
using Stardrop.Models.Data;
using Stardrop.Models.Data.Enums;
using Stardrop.Models.Nexus;
using Stardrop.Models.Nexus.Web;
using Stardrop.Tests.Infrastructure;
using Xunit;
using static Stardrop.Models.SMAPI.Web.ModEntryMetadata;

namespace Stardrop.Tests
{
    /// <summary>
    /// Wire-format pins for the cache files: Versions.json (UpdateCache), Keys.json, Links.json, Notion.json and the
    /// collection cache. Reads use the production read options and writes the production write options (see
    /// <see cref="PersistedJson"/>); the collection cache uses its own case-insensitive options. Wrong outcomes are
    /// pinned as they are today and marked PIN; Phase 5 (NULL-02) flips them.
    /// </summary>
    [Trait(Traits.Category, Traits.Unit)]
    public class CachePersistenceTests
    {
        private static UpdateCache? LoadUpdateCache(string json)
        {
            return JsonSerializer.Deserialize<UpdateCache>(json, PersistedJson.Read);
        }

        private static List<ModKeyInfo>? LoadKeys(string json)
        {
            return JsonSerializer.Deserialize<List<ModKeyInfo>>(json, PersistedJson.Read);
        }

        private static List<NXM>? LoadLinks(string json)
        {
            return JsonSerializer.Deserialize<List<NXM>>(json, PersistedJson.Read);
        }

        private static PairedKeys? LoadPairedKeys(string json)
        {
            return JsonSerializer.Deserialize<PairedKeys>(json, PersistedJson.Read);
        }

        private static CollectionInstall? LoadCollection(string json)
        {
            return JsonSerializer.Deserialize<CollectionInstall>(json, PersistedJson.Collection);
        }

        // ── Versions.json (UpdateCache) ──

        [Fact]
        public void UpdateCache_LoadFixture_ReadsMods()
        {
            var cache = LoadUpdateCache(Fixtures.ReadText("Persisted/update-cache.json"));

            Assert.NotNull(cache);
            Assert.Equal(new DateTime(2024, 5, 6, 7, 8, 9, DateTimeKind.Utc), cache.LastRuntime);
            Assert.Equal(2, cache.Mods.Count);
            Assert.Equal("Fixture.ModA", cache.Mods[0].UniqueId);
            Assert.Equal("1.2.0", cache.Mods[0].SuggestedVersion);
            Assert.Equal(WikiCompatibilityStatus.Ok, cache.Mods[0].Status);
            Assert.Equal("https://www.nexusmods.com/stardewvalley/mods/1", cache.Mods[0].Link);
            Assert.Equal("Fixture.ModB", cache.Mods[1].UniqueId);
            Assert.Equal("2.0.1", cache.Mods[1].SuggestedVersion);
            Assert.Equal(WikiCompatibilityStatus.Ok, cache.Mods[1].Status);
        }

        [Fact]
        public void UpdateCache_RoundTrip_PreservesLastRuntimeTicks()
        {
            var first = LoadUpdateCache("{\"LastRuntime\":\"2024-05-06T07:08:09.1234567Z\",\"Mods\":[]}");
            Assert.NotNull(first);

            var second = LoadUpdateCache(JsonSerializer.Serialize(first, PersistedJson.Write));

            Assert.NotNull(second);
            Assert.Equal(DateTimeKind.Utc, first.LastRuntime.Kind);
            Assert.Equal(first.LastRuntime.Ticks, second.LastRuntime.Ticks);
            Assert.Equal(DateTimeKind.Utc, second.LastRuntime.Kind);
            Assert.Equal(new DateTime(2024, 5, 6, 7, 8, 9, DateTimeKind.Utc).AddTicks(1234567), second.LastRuntime);
        }

        [Fact]
        public void UpdateCache_RoundTrip_PreservesFixtureMods()
        {
            var first = LoadUpdateCache(Fixtures.ReadText("Persisted/update-cache.json"));
            Assert.NotNull(first);

            var second = LoadUpdateCache(JsonSerializer.Serialize(first, PersistedJson.Write));

            Assert.NotNull(second);
            Assert.Equal(first.Mods.Count, second.Mods.Count);
            for (var index = 0; index < first.Mods.Count; index++)
            {
                Assert.Equal(first.Mods[index].UniqueId, second.Mods[index].UniqueId);
                Assert.Equal(first.Mods[index].SuggestedVersion, second.Mods[index].SuggestedVersion);
                Assert.Equal(first.Mods[index].Status, second.Mods[index].Status);
                Assert.Equal(first.Mods[index].Link, second.Mods[index].Link);
            }
        }

        [Fact]
        public void UpdateCache_LoadEmptyObject_UsesParameterisedConstructor()
        {
            var cache = LoadUpdateCache("{}");

            Assert.NotNull(cache);
            Assert.Equal(DateTime.MinValue, cache.LastRuntime);
            Assert.Empty(cache.Mods);
        }

        [Fact]
        public void UpdateCache_LoadNullMods_IsNull()
        {
            var cache = LoadUpdateCache("{\"Mods\":null}");

            Assert.NotNull(cache);
            // PIN: current behaviour, see NULL-02 (Phase 5). An explicit null replaces the constructor's empty list.
            Assert.Null(cache.Mods);
        }

        [Fact]
        public void UpdateCache_LowercaseLastRuntimeKey_IsNotRead()
        {
            var cache = LoadUpdateCache("{\"lastruntime\":\"2024-05-06T07:08:09Z\"}");

            Assert.NotNull(cache);
            // Reading is case-sensitive, so the wrong-case key is ignored and the value stays at its default
            Assert.Equal(DateTime.MinValue, cache.LastRuntime);
        }

        [Fact]
        public void UpdateCache_StringStatus_ThrowsJsonException()
        {
            Assert.ThrowsAny<JsonException>(() => LoadUpdateCache("{\"Mods\":[{\"UniqueId\":\"a\",\"Status\":\"Ok\"}]}"));
        }

        // ── Keys.json ──

        [Fact]
        public void ModKeys_LoadFixture_ReadsEntries()
        {
            var keys = LoadKeys(Fixtures.ReadText("Persisted/mod-keys.json"));

            Assert.NotNull(keys);
            Assert.Equal(2, keys.Count);
            Assert.Equal("Fixture.ModA", keys[0].UniqueId);
            Assert.Equal("Fixture Mod A", keys[0].Name);
            Assert.Equal("https://www.nexusmods.com/stardewvalley/mods/1", keys[0].PageUrl);
            Assert.Equal("Fixture.ModB", keys[1].UniqueId);
            Assert.Equal("Fixture Mod B", keys[1].Name);
        }

        [Fact]
        public void ModKeys_RoundTrip_PreservesEveryEntry()
        {
            var first = LoadKeys(Fixtures.ReadText("Persisted/mod-keys.json"));
            Assert.NotNull(first);

            var second = LoadKeys(JsonSerializer.Serialize(first, PersistedJson.Write));

            Assert.NotNull(second);
            Assert.Equal(first.Count, second.Count);
            for (var index = 0; index < first.Count; index++)
            {
                Assert.Equal(first[index].UniqueId, second[index].UniqueId);
                Assert.Equal(first[index].Name, second[index].Name);
                Assert.Equal(first[index].PageUrl, second[index].PageUrl);
            }
        }

        [Theory]
        [InlineData("[]", 0)]
        [InlineData("null", -1)]
        [InlineData("[null]", 1)]
        public void ModKeys_Degenerate(string json, int expectedCount)
        {
            var keys = LoadKeys(json);

            if (expectedCount < 0)
            {
                // PIN: current behaviour, see NULL-02 (Phase 5). A literal null file reads as a null list.
                Assert.Null(keys);
                return;
            }

            Assert.NotNull(keys);
            Assert.Equal(expectedCount, keys.Count);
            if (expectedCount == 1)
            {
                // PIN: current behaviour, see NULL-02 (Phase 5). A null element is kept in the list.
                Assert.Null(keys[0]);
            }
        }

        [Fact]
        public void ModKeys_ObjectRoot_ThrowsJsonException()
        {
            Assert.ThrowsAny<JsonException>(() => LoadKeys("{\"UniqueId\":\"a\"}"));
        }

        // ── Links.json ──

        [Fact]
        public void Links_LoadFixture_ReadsLinks()
        {
            var links = LoadLinks(Fixtures.ReadText("Persisted/links.json"));

            Assert.NotNull(links);
            Assert.Equal(3, links.Count);
            Assert.Equal("nxm://stardewvalley/mods/1/files/2?key=fixturekey&expires=1700000000&user_id=1", links[0].Link);
            Assert.Equal(NXM.NXMPurpose.Mod, links[0].Purpose);
            Assert.Equal(NXM.NXMPurpose.Collection, links[1].Purpose);
            Assert.Null(links[2].Purpose);
            Assert.Equal(new DateTime(2024, 5, 6, 7, 8, 9, DateTimeKind.Utc).AddTicks(1234567), links[0].Timestamp);
            Assert.Equal(DateTimeKind.Utc, links[0].Timestamp.Kind);
            Assert.Equal(new DateTime(2024, 7, 8, 9, 10, 11, DateTimeKind.Utc), links[2].Timestamp);
        }

        [Fact]
        public void Links_UndefinedNumericPurpose_IsAccepted()
        {
            var links = LoadLinks("[{\"Link\":\"x\",\"Purpose\":42}]");

            Assert.NotNull(links);
            var link = Assert.Single(links);
            Assert.NotNull(link.Purpose);
            // The enum is read as a plain number, so a value no member has is kept as it is
            Assert.Equal(42, (int)link.Purpose.Value);
            Assert.False(Enum.IsDefined(link.Purpose.Value));
        }

        [Fact]
        public void Links_StringPurpose_ThrowsJsonException()
        {
            Assert.ThrowsAny<JsonException>(() => LoadLinks("[{\"Link\":\"x\",\"Purpose\":\"Mod\"}]"));
        }

        [Fact]
        public void Links_MissingTimestamp_IsMinValue()
        {
            var links = LoadLinks("[{\"Link\":\"x\"}]");

            Assert.NotNull(links);
            var link = Assert.Single(links);
            Assert.Equal(DateTime.MinValue, link.Timestamp);
        }

        [Fact]
        public void Links_RoundTrip_PreservesEveryEntry()
        {
            var first = LoadLinks(Fixtures.ReadText("Persisted/links.json"));
            Assert.NotNull(first);

            var second = LoadLinks(JsonSerializer.Serialize(first, PersistedJson.Write));

            Assert.NotNull(second);
            Assert.Equal(first.Count, second.Count);
            for (var index = 0; index < first.Count; index++)
            {
                Assert.Equal(first[index].Link, second[index].Link);
                Assert.Equal(first[index].Timestamp.Ticks, second[index].Timestamp.Ticks);
                Assert.Equal(first[index].Timestamp.Kind, second[index].Timestamp.Kind);
                Assert.Equal(first[index].Purpose, second[index].Purpose);
            }

            // The link without a Purpose stays without one
            Assert.Null(second[2].Purpose);
        }

        // ── Notion.json (PairedKeys) ──

        [Fact]
        public void PairedKeys_LoadFixture_ReadsBytes()
        {
            var keys = LoadPairedKeys(Fixtures.ReadText("Persisted/notion.json"));

            Assert.NotNull(keys);
            Assert.Equal(new byte[] { 1, 2, 3 }, keys.Lock);
            Assert.Equal(new byte[] { 4, 5, 6 }, keys.Vector);
        }

        [Fact]
        public void PairedKeys_RoundTrip_PreservesBytes()
        {
            var first = LoadPairedKeys(Fixtures.ReadText("Persisted/notion.json"));
            Assert.NotNull(first);

            var second = LoadPairedKeys(JsonSerializer.Serialize(first, PersistedJson.Write));

            Assert.NotNull(second);
            Assert.Equal(first.Lock, second.Lock);
            Assert.Equal(first.Vector, second.Vector);
        }

        [Theory]
        [InlineData("{}")]
        [InlineData("{\"Lock\":null,\"Vector\":null}")]
        public void PairedKeys_EmptyOrExplicitNull(string json)
        {
            var keys = LoadPairedKeys(json);

            Assert.NotNull(keys);
            // PIN: current behaviour, see NULL-02 (Phase 5). The arrays are null, not empty.
            Assert.Null(keys.Lock);
            Assert.Null(keys.Vector);
        }

        [Theory]
        [InlineData("{\"Lock\":\"!!\"}")]
        [InlineData("{\"Lock\":[1,2,3]}")]
        public void PairedKeys_Invalid_ThrowsJsonException(string json)
        {
            Assert.ThrowsAny<JsonException>(() => LoadPairedKeys(json));
        }

        // ── collection cache (CollectionInstall) ──

        [Fact]
        public void CollectionInstall_LoadFixture_IsCaseInsensitive()
        {
            var install = LoadCollection(Fixtures.ReadText("Persisted/collection-install.json"));

            Assert.NotNull(install);
            // The fixture writes the key as "sourceid", which only the case-insensitive options can read
            Assert.Equal("stardewvalley-fixture-collection", install.SourceId);
            Assert.Equal("fixture-collection", install.Slug);
            Assert.Equal("stardewvalley", install.DomainName);
            Assert.Equal(3, install.RevisionNumber);
            Assert.Equal("Fixture Collection", install.Name);
            Assert.Equal(new DateTime(2024, 5, 6, 7, 8, 9, DateTimeKind.Utc).AddTicks(1234567), install.InstallTimestamp);

            var entry = Assert.Single(install.Mods);
            Assert.Equal("Fixture Mod A", entry.Name);
            Assert.Equal(CollectionModStatus.Installed, entry.Status);
            Assert.Equal(CollectionModSourceType.Nexus, entry.SourceType);
            Assert.Equal(1, entry.NexusModId);
            Assert.Equal(2, entry.NexusFileId);
            var installed = Assert.Single(entry.InstalledMods);
            Assert.Equal("Fixture.ModA", installed.UniqueId);

            var rule = Assert.Single(install.Rules);
            Assert.Equal(CollectionModRuleType.Requires, rule.Type);
            Assert.Equal(0, rule.SourceIndex);
            Assert.Equal(1, rule.TargetIndex);
        }

        [Fact]
        public void CollectionInstall_LoadEmptyObject_KeepsDefaults()
        {
            var install = LoadCollection("{}");

            Assert.NotNull(install);
            Assert.Equal("stardewvalley", install.DomainName);
            Assert.Equal(string.Empty, install.SourceId);
            Assert.Empty(install.Mods);
            Assert.Empty(install.Rules);
            Assert.True(install.RecommendsNewProfile);
            // InstallTimestamp is not asserted: its initializer is DateTime.Now
        }

        [Fact]
        public void CollectionInstall_ExplicitNulls_OverwriteWithNull()
        {
            var install = LoadCollection("{\"Mods\":null,\"Rules\":null,\"Name\":null}");

            Assert.NotNull(install);
            // PIN: current behaviour, see NULL-02 (Phase 5). An explicit null replaces the initialiser default.
            Assert.Null(install.Mods);
            Assert.Null(install.Rules);
            Assert.Null(install.Name);
        }

        [Fact]
        public void CollectionInstall_StringStatus_ThrowsJsonException()
        {
            Assert.ThrowsAny<JsonException>(() => LoadCollection("{\"Mods\":[{\"Status\":\"Installed\"}]}"));
        }

        [Fact]
        public void CollectionInstall_RoundTrip_PreservesMembers()
        {
            var first = LoadCollection(Fixtures.ReadText("Persisted/collection-install.json"));
            Assert.NotNull(first);

            var written = JsonSerializer.Serialize(first, PersistedJson.Collection);
            var second = LoadCollection(written);

            Assert.NotNull(second);
            Assert.Equal(first.SourceId, second.SourceId);
            Assert.Equal(first.Slug, second.Slug);
            Assert.Equal(first.DomainName, second.DomainName);
            Assert.Equal(first.RevisionNumber, second.RevisionNumber);
            Assert.Equal(first.Name, second.Name);
            Assert.Equal(first.InstallTimestamp.Ticks, second.InstallTimestamp.Ticks);
            Assert.Equal(first.Mods.Count, second.Mods.Count);
            for (var index = 0; index < first.Mods.Count; index++)
            {
                Assert.Equal(first.Mods[index].Name, second.Mods[index].Name);
                Assert.Equal(first.Mods[index].Status, second.Mods[index].Status);
                Assert.Equal(first.Mods[index].NexusModId, second.Mods[index].NexusModId);
            }

            Assert.Equal(first.Rules.Count, second.Rules.Count);
            for (var index = 0; index < first.Rules.Count; index++)
            {
                Assert.Equal(first.Rules[index].Type, second.Rules[index].Type);
                Assert.Equal(first.Rules[index].SourceIndex, second.Rules[index].SourceIndex);
                Assert.Equal(first.Rules[index].TargetIndex, second.Rules[index].TargetIndex);
            }

            // On disk the entry status is a number while the rule type and source type are names
            using var document = JsonDocument.Parse(written);
            var entry = document.RootElement.GetProperty("Mods")[0];
            Assert.Equal(JsonValueKind.Number, entry.GetProperty("Status").ValueKind);
            Assert.Equal(JsonValueKind.String, entry.GetProperty("SourceType").ValueKind);
            Assert.Equal(JsonValueKind.String, document.RootElement.GetProperty("Rules")[0].GetProperty("Type").ValueKind);
        }
    }
}
