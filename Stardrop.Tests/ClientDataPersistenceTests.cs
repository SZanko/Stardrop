using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Stardrop.Models.Data;
using Stardrop.Tests.Infrastructure;
using Xunit;

namespace Stardrop.Tests
{
    /// <summary>
    /// Wire-format pins for Cache/Data.json (ClientData). Reads use the production read options and writes the
    /// production write options (see <see cref="PersistedJson"/>). Wrong outcomes are pinned as they are today and marked PIN.
    /// </summary>
    [Trait(Traits.Category, Traits.Unit)]
    public class ClientDataPersistenceTests
    {
        private static ClientData? Load(string json)
        {
            return JsonSerializer.Deserialize<ClientData>(json, PersistedJson.Read);
        }

        private static ClientData LoadFixture(string name)
        {
            var data = Load(Fixtures.ReadText($"Persisted/{name}"));
            Assert.NotNull(data);
            return data;
        }

        private static ClientData RoundTrip(ClientData data)
        {
            var written = JsonSerializer.Serialize(data, PersistedJson.Write);
            var read = Load(written);
            Assert.NotNull(read);
            return read;
        }

        private static ModInstallData EntryAt(ClientData data, int index)
        {
            Assert.NotNull(data.ModInstallData);
            var entry = data.ModInstallData[index];
            Assert.NotNull(entry);
            return entry;
        }

        // ── current shape ──

        [Fact]
        public void Load_CurrentFixture_ReadsEveryMember()
        {
            var data = LoadFixture("client-data.current.json");

            Assert.NotNull(data.ModInstallData);
            Assert.Equal(2, data.ModInstallData.Count);

            var loose = EntryAt(data, 0);
            Assert.Equal("Fixture.ModA", loose.UniqueId);
            Assert.Null(loose.SourceId);
            Assert.Null(loose.LastUpdateTimestamp);

            var collection = EntryAt(data, 1);
            Assert.Equal("Fixture.ModB", collection.UniqueId);
            Assert.Equal("stardewvalley-fixture", collection.SourceId);
            Assert.Equal(new DateTime(2024, 6, 7, 8, 9, 10, DateTimeKind.Utc), collection.InstallTimestamp);
            Assert.NotNull(collection.LastUpdateTimestamp);
            Assert.Equal(new DateTime(2024, 7, 8, 9, 10, 11, 500, DateTimeKind.Utc), collection.LastUpdateTimestamp.Value);

            Assert.Equal(new Dictionary<string, bool> { ["Name"] = true, ["Version"] = false, ["Author"] = true }, data.ColumnActiveStates);
            Assert.Equal(new Dictionary<string, int> { ["Name"] = 0, ["Version"] = 2, ["Author"] = 1 }, data.ColumnOrder);

            Assert.NotNull(data.LastSessionData);
            Assert.Equal(650.5, data.LastSessionData.Height);
            Assert.Equal(1111, data.LastSessionData.Width);
            Assert.Equal(-5, data.LastSessionData.PositionX);
            Assert.Equal(40, data.LastSessionData.PositionY);

            Assert.Equal(new Dictionary<string, string> { ["Fixture.ModA"] = "2.0.0", ["Fixture.ModB"] = "3.1.0-beta" }, data.IgnoredUpdates);
        }

        [Fact]
        public void RoundTrip_CurrentFixture_PreservesEveryMember()
        {
            var first = LoadFixture("client-data.current.json");
            var second = RoundTrip(first);

            Assert.NotNull(first.ModInstallData);
            Assert.NotNull(second.ModInstallData);
            Assert.Equal(first.ModInstallData.Count, second.ModInstallData.Count);
            for (var index = 0; index < first.ModInstallData.Count; index++)
            {
                var before = EntryAt(first, index);
                var after = EntryAt(second, index);
                Assert.Equal(before.UniqueId, after.UniqueId);
                Assert.Equal(before.SourceId, after.SourceId);
                Assert.Equal(before.InstallTimestamp.Ticks, after.InstallTimestamp.Ticks);
                Assert.Equal(before.InstallTimestamp.Kind, after.InstallTimestamp.Kind);
                Assert.Equal(before.LastUpdateTimestamp?.Ticks, after.LastUpdateTimestamp?.Ticks);
                Assert.Equal(before.LastUpdateTimestamp?.Kind, after.LastUpdateTimestamp?.Kind);
            }

            Assert.Equal(first.ColumnActiveStates, second.ColumnActiveStates);
            Assert.Equal(first.ColumnOrder, second.ColumnOrder);
            Assert.Equal(first.IgnoredUpdates, second.IgnoredUpdates);

            Assert.NotNull(first.LastSessionData);
            Assert.NotNull(second.LastSessionData);
            Assert.Equal(first.LastSessionData.Height, second.LastSessionData.Height);
            Assert.Equal(first.LastSessionData.Width, second.LastSessionData.Width);
            Assert.Equal(first.LastSessionData.PositionX, second.LastSessionData.PositionX);
            Assert.Equal(first.LastSessionData.PositionY, second.LastSessionData.PositionY);
        }

        // ── timestamps ──

        [Fact]
        public void RoundTrip_UtcTimestamp_PreservesTicksAndKind()
        {
            var data = Load("{\"ModInstallData\":[{\"UniqueId\":\"Fixture.ModA\",\"InstallTimestamp\":\"2024-05-06T07:08:09.1234567Z\"}]}");
            Assert.NotNull(data);
            var original = EntryAt(data, 0).InstallTimestamp;

            var again = EntryAt(RoundTrip(data), 0).InstallTimestamp;

            Assert.Equal(DateTimeKind.Utc, original.Kind);
            Assert.Equal(new DateTime(2024, 5, 6, 7, 8, 9, DateTimeKind.Utc).AddTicks(1234567), original);
            Assert.Equal(original.Ticks, again.Ticks);
            Assert.Equal(DateTimeKind.Utc, again.Kind);
        }

        [Fact]
        public void Load_OffsetTimestamp_EqualsUtcInstant()
        {
            var data = Load("{\"ModInstallData\":[{\"UniqueId\":\"Fixture.ModA\",\"InstallTimestamp\":\"2024-05-06T09:08:09+02:00\"}]}");
            Assert.NotNull(data);

            // Never assert the Local-kind value itself: it depends on the machine's time zone
            var utc = EntryAt(data, 0).InstallTimestamp.ToUniversalTime();

            Assert.Equal(new DateTime(2024, 5, 6, 7, 8, 9, DateTimeKind.Utc), utc);
        }

        [Fact]
        public void Load_MissingInstallTimestamp_IsMinValue()
        {
            var data = Load("{\"ModInstallData\":[{\"UniqueId\":\"Fixture.ModA\"}]}");
            Assert.NotNull(data);

            Assert.Equal(DateTime.MinValue, EntryAt(data, 0).InstallTimestamp);
        }

        // ── older release shapes (reconstructions from the model at each git tag) ──

        [Fact]
        public void Load_V1_0_0Shape_HasNoSessionOrOrderData()
        {
            var data = LoadFixture("client-data.v1.0.0.json");

            Assert.Null(data.LastSessionData);
            Assert.Empty(data.ColumnOrder);
            Assert.Empty(data.IgnoredUpdates);
            Assert.NotNull(data.ModInstallData);
            Assert.Equal(2, data.ModInstallData.Count);
            Assert.All(data.ModInstallData, entry => Assert.Null(entry.SourceId));
            Assert.Equal(new Dictionary<string, bool> { ["Name"] = true, ["Version"] = false }, data.ColumnActiveStates);
        }

        [Fact]
        public void Load_V1_9_0Shape_ReadsSessionAndOrder()
        {
            var data = LoadFixture("client-data.v1.9.0.json");

            Assert.NotNull(data.LastSessionData);
            Assert.Equal(700, data.LastSessionData.Height);
            Assert.Equal(1200, data.LastSessionData.Width);
            Assert.Equal(10, data.LastSessionData.PositionX);
            Assert.Equal(20, data.LastSessionData.PositionY);
            Assert.Equal(new Dictionary<string, int> { ["Name"] = 0, ["Version"] = 1 }, data.ColumnOrder);
            Assert.Empty(data.IgnoredUpdates);
        }

        // ── empty and degenerate input ──

        [Fact]
        public void Load_EmptyObject_LeavesModInstallDataNull()
        {
            var data = Load("{}");

            Assert.NotNull(data);
            // PIN: wrong, owned by NULL-02 (Phase 5). ModInstallData has no initializer, so callers must null-check it.
            Assert.Null(data.ModInstallData);
            Assert.Empty(data.ColumnActiveStates);
            Assert.Empty(data.ColumnOrder);
            Assert.Empty(data.IgnoredUpdates);
            Assert.Null(data.LastSessionData);
        }

        [Fact]
        public void Load_LiteralNull_ReturnsNull()
        {
            // PIN: wrong, owned by NULL-02 (Phase 5). The production read would hand this null to its callers.
            Assert.Null(Load("null"));
        }

        [Fact]
        public void Load_ExplicitNullsFixture_OverwritesDictionariesWithNull()
        {
            var data = LoadFixture("client-data.explicit-nulls.json");

            // PIN: wrong, owned by NULL-02 (Phase 5). MainWindowViewModel indexes ColumnActiveStates and would throw.
            Assert.Null(data.ModInstallData);
            Assert.Null(data.ColumnActiveStates);
            Assert.Null(data.ColumnOrder);
            Assert.Null(data.IgnoredUpdates);
            Assert.Null(data.LastSessionData);
        }

        [Fact]
        public void Load_NullListElement_IsKept()
        {
            var data = Load("{\"ModInstallData\":[null]}");

            // PIN: wrong, owned by NULL-02 (Phase 5). A null entry survives the read.
            Assert.NotNull(data);
            Assert.NotNull(data.ModInstallData);
            Assert.Single(data.ModInstallData);
            Assert.Null(data.ModInstallData[0]);
        }

        [Fact]
        public void Load_PartialLastSessionData_KeepsDefaults()
        {
            var data = Load("{\"LastSessionData\":{\"PositionX\":5}}");

            Assert.NotNull(data);
            Assert.NotNull(data.LastSessionData);
            Assert.Equal(1430, data.LastSessionData.Width);
            Assert.Equal(800, data.LastSessionData.Height);
            Assert.Equal(5, data.LastSessionData.PositionX);
            Assert.Equal(0, data.LastSessionData.PositionY);
        }

        [Theory]
        [InlineData("{\"ColumnActiveStates\":{\"a\":\"yes\"}}")]
        [InlineData("{\"ModInstallData\":[{\"UniqueId\":\"a\",\"InstallTimestamp\":\"not a date\"}]}")]
        public void Load_WrongTypedValue_ThrowsJsonException(string json)
        {
            Assert.ThrowsAny<JsonException>(() => Load(json));
        }

        // ── serialisation ──

        [Fact]
        public void Serialize_Default_WritesWireKeysInOrder()
        {
            var text = JsonSerializer.Serialize(new ClientData(), PersistedJson.Write);
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;

            Assert.Equal(
                new[] { "ModInstallData", "ColumnActiveStates", "ColumnOrder", "LastSessionData", "IgnoredUpdates" },
                root.EnumerateObject().Select(property => property.Name).ToArray());
            Assert.Equal(JsonValueKind.Null, root.GetProperty("ModInstallData").ValueKind);
            Assert.Equal(JsonValueKind.Null, root.GetProperty("LastSessionData").ValueKind);
        }
    }
}
