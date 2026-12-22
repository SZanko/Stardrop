using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Stardrop.Models;
using Stardrop.Models.Data;
using Stardrop.Tests.Infrastructure;
using Xunit;

namespace Stardrop.Tests
{
    /// <summary>
    /// Wire-format pins for the profile files (Profiles/*.json) and the profile export format. Reads use the
    /// production read options and writes the production write options (see <see cref="PersistedJson"/>). The profile
    /// fixtures are reconstructions from the model at v1.0.0 and today, not captured user files. Wrong outcomes are
    /// pinned as they are today and marked PIN; Phase 5 (NULL-02) flips them.
    /// </summary>
    [Trait(Traits.Category, Traits.Unit)]
    public class ProfilePersistenceTests
    {
        private static Profile? Load(string json)
        {
            return JsonSerializer.Deserialize<Profile>(json, PersistedJson.Read);
        }

        private static ProfileExternal? LoadExternal(string json)
        {
            return JsonSerializer.Deserialize<ProfileExternal>(json, PersistedJson.Read);
        }

        private static string Write(Profile profile)
        {
            return JsonSerializer.Serialize(profile, PersistedJson.Write);
        }

        private static List<string> KeysOf(string json)
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.EnumerateObject().Select(property => property.Name).ToList();
        }

        // The PreservedModConfigs values are JsonDocuments, which must be disposed
        private static void DisposeConfigs(Profile? profile)
        {
            if (profile?.PreservedModConfigs is null)
            {
                return;
            }

            foreach (var document in profile.PreservedModConfigs.Values)
            {
                document?.Dispose();
            }
        }

        private static void WithProfile(string json, Action<Profile> assertions)
        {
            var profile = Load(json);
            try
            {
                Assert.NotNull(profile);
                assertions(profile);
            }
            finally
            {
                DisposeConfigs(profile);
            }
        }

        private static void WithFixture(string name, Action<Profile> assertions)
        {
            WithProfile(Fixtures.ReadText($"Persisted/{name}"), assertions);
        }

        // ── older and current shapes ──

        [Fact]
        public void Load_V1_0_0Shape_ReadsLegacyStringIdsWithDefaults()
        {
            WithFixture("profile.v1.0.0.json", profile =>
            {
                Assert.Equal("Fixture Legacy", profile.Name);
                Assert.True(profile.IsProtected);
                Assert.Equal(2, profile.EnabledModIds.Count);
                Assert.Equal("Fixture.ModA", profile.EnabledModIds[0].UniqueId);
                Assert.Equal("Fixture.ModB", profile.EnabledModIds[1].UniqueId);
                Assert.All(profile.EnabledModIds, reference => Assert.Null(reference.SourceId));
                Assert.Empty(profile.Notes);
                Assert.Null(profile.SourceId);
                Assert.False(profile.IsFromCollection);
                Assert.True(profile.PreservedModConfigs["Fixture.ModA"].RootElement.GetProperty("Enabled").GetBoolean());
            });
        }

        [Fact]
        public void Load_CurrentFixture_ReadsEveryMember()
        {
            WithFixture("profile.current.json", profile =>
            {
                Assert.Equal("Fixture Profile", profile.Name);
                Assert.False(profile.IsProtected);
                Assert.Equal("stardewvalley-fixture", profile.SourceId);
                Assert.True(profile.IsFromCollection);

                Assert.Equal(2, profile.EnabledModIds.Count);
                Assert.Equal("Fixture.ModA", profile.EnabledModIds[0].UniqueId);
                Assert.Null(profile.EnabledModIds[0].SourceId);
                Assert.Equal("Fixture.ModB", profile.EnabledModIds[1].UniqueId);
                Assert.Equal("stardewvalley-fixture", profile.EnabledModIds[1].SourceId);

                Assert.Single(profile.PreservedModConfigs);
                Assert.True(profile.PreservedModConfigs["Fixture.ModA"].RootElement.GetProperty("Enabled").GetBoolean());

                var note = Assert.Single(profile.Notes);
                Assert.Equal("Fixture.ModA", note.UniqueId);
                Assert.Equal("fixture note", note.Note);
            });
        }

        [Fact]
        public void RoundTrip_CurrentFixture_PreservesMembers()
        {
            WithFixture("profile.current.json", first =>
            {
                var written = Write(first);

                WithProfile(written, second =>
                {
                    Assert.Equal(first.Name, second.Name);
                    Assert.Equal(first.IsProtected, second.IsProtected);
                    Assert.Equal(first.SourceId, second.SourceId);
                    Assert.Equal(first.EnabledModIds, second.EnabledModIds);
                    Assert.Equal(first.EnabledModIds[1].SourceId, second.EnabledModIds[1].SourceId);
                    Assert.Equal(first.Notes, second.Notes);
                    Assert.Equal(first.PreservedModConfigs.Keys, second.PreservedModConfigs.Keys);
                    Assert.True(second.PreservedModConfigs["Fixture.ModA"].RootElement.GetProperty("Enabled").GetBoolean());
                });

                // A reference without a SourceId is written back as a bare string, one with a SourceId as an object
                using var document = JsonDocument.Parse(written);
                var ids = document.RootElement.GetProperty("EnabledModIds");
                Assert.Equal(JsonValueKind.String, ids[0].ValueKind);
                Assert.Equal(JsonValueKind.Object, ids[1].ValueKind);
                Assert.Equal("Fixture.ModB", ids[1].GetProperty("UniqueId").GetString());
                Assert.Equal("stardewvalley-fixture", ids[1].GetProperty("SourceId").GetString());
            });
        }

        [Fact]
        public void Serialize_Default_WritesWireKeysInOrder()
        {
            var keys = KeysOf(Write(new Profile()));

            Assert.Equal(new[] { "Name", "IsProtected", "SourceId", "EnabledModIds", "PreservedModConfigs", "Notes" }, keys);
        }

        // ── degenerate input ──

        [Fact]
        public void Load_EmptyObject_KeepsConstructorDefaults()
        {
            WithProfile("{}", profile =>
            {
                Assert.Equal("Unknown", profile.Name);
                Assert.False(profile.IsProtected);
                Assert.Null(profile.SourceId);
                Assert.Empty(profile.EnabledModIds);
                Assert.Empty(profile.PreservedModConfigs);
                Assert.Empty(profile.Notes);
            });
        }

        [Fact]
        public void Load_LiteralNull_ReturnsNull()
        {
            Assert.Null(Load("null"));
        }

        [Fact]
        public void Load_ExplicitNullsFixture_OverwritesDefaultsWithNull()
        {
            var profile = Load(Fixtures.ReadText("Persisted/profile.explicit-nulls.json"));

            Assert.NotNull(profile);
            // PIN: current behaviour, see NULL-02 (Phase 5). An explicit null replaces the constructor default,
            // so every consumer of these members has to guard against null.
            Assert.Null(profile.Name);
            Assert.Null(profile.SourceId);
            Assert.Null(profile.EnabledModIds);
            Assert.Null(profile.PreservedModConfigs);
            Assert.Null(profile.Notes);
        }

        [Fact]
        public void Load_NullAndEmptyIdElements_AreKept()
        {
            WithProfile("{\"EnabledModIds\":[null,\"\",\"a\"]}", profile =>
            {
                // PIN: current behaviour, see NULL-02 (Phase 5). The converter returns null for a null or empty id
                // and the list keeps the null element, so two of the three elements are null.
                Assert.Equal(3, profile.EnabledModIds.Count);
                Assert.Null(profile.EnabledModIds[0]);
                Assert.Null(profile.EnabledModIds[1]);
                Assert.NotNull(profile.EnabledModIds[2]);
                Assert.Equal("a", profile.EnabledModIds[2].UniqueId);
            });
        }

        [Fact]
        public void Load_SameIdInDifferentFormsAndCase_KeepsEveryEntry()
        {
            WithProfile("{\"EnabledModIds\":[\"a.b\",{\"UniqueId\":\"A.B\"},\"a.b\"]}", profile =>
            {
                // Profiles keep duplicates as written: there is no de-duplication on load
                Assert.Equal(3, profile.EnabledModIds.Count);
                Assert.Equal(profile.EnabledModIds[0], profile.EnabledModIds[1]);
                Assert.Equal(profile.EnabledModIds[0].GetHashCode(), profile.EnabledModIds[1].GetHashCode());
                Assert.Equal("A.B", profile.EnabledModIds[1].UniqueId);
            });
        }

        [Fact]
        public void ModReference_NullVersusEmptySourceId_AreNotEqual()
        {
            var withNull = new ModReference("a.b", null);
            var withEmpty = new ModReference("a.b", string.Empty);

            Assert.NotEqual(withNull, withEmpty);
            Assert.False(withNull.Equals(withEmpty));
            Assert.False(withNull.Matches("a.b", string.Empty));
        }

        [Fact]
        public void Load_PreservedConfigNullValue_KeepsEntryWithNullKindDocument()
        {
            WithProfile("{\"PreservedModConfigs\":{\"a\":null}}", profile =>
            {
                // PIN: current behaviour, see NULL-02 (Phase 5). The entry is kept. The JsonDocument converter
                // handles null itself, so the value is a document whose root is a JSON null, not a null reference
                // (observed on .NET 8; research assumed a null reference).
                Assert.True(profile.PreservedModConfigs.ContainsKey("a"));
                Assert.NotNull(profile.PreservedModConfigs["a"]);
                Assert.Equal(JsonValueKind.Null, profile.PreservedModConfigs["a"].RootElement.ValueKind);
            });
        }

        [Fact]
        public void Load_NoteWithMissingMembers_HasNullMembers()
        {
            WithProfile("{\"Notes\":[{}]}", profile =>
            {
                var note = Assert.Single(profile.Notes);
                // PIN: current behaviour, see NULL-02 (Phase 5). The ModNote record has non-nullable members
                // that stay null when the file does not set them.
                Assert.Null(note.UniqueId);
                Assert.Null(note.Note);
            });
        }

        [Fact]
        public void Load_JsonIgnoredMembers_AreNotRead()
        {
            WithProfile("{\"IsFromCollection\":true,\"IsFirstCollectionProfile\":true}", profile =>
            {
                Assert.False(profile.IsFromCollection);
                Assert.False(profile.IsFirstCollectionProfile);
            });
        }

        [Fact]
        public void Load_EnabledModIdsAsString_ThrowsJsonException()
        {
            Assert.ThrowsAny<JsonException>(() => Load("{\"EnabledModIds\":\"a\"}"));
        }

        // ── export format ──

        [Fact]
        public void Load_ProfileExternalFixture_ReadsModData()
        {
            var profile = LoadExternal(Fixtures.ReadText("Persisted/profile-external.json"));

            Assert.NotNull(profile);
            try
            {
                Assert.Equal("Fixture Export", profile.Name);
                Assert.Equal(2, profile.EnabledModIds.Count);
                Assert.NotNull(profile.ModData);
                Assert.Equal(2, profile.ModData.Count);
                Assert.Equal(new PortableModData("Fixture.ModA", "1.0.0", "Fixture Mod A", "Fixture Author", "https://www.nexusmods.com/stardewvalley/mods/1"), profile.ModData[0]);
                Assert.Equal("Fixture.ModB", profile.ModData[1].UniqueId);
                Assert.Equal("2.1.0", profile.ModData[1].Version);
            }
            finally
            {
                DisposeConfigs(profile);
            }
        }

        [Fact]
        public void Serialize_ProfileExternal_WritesModDataFirst()
        {
            var keys = KeysOf(JsonSerializer.Serialize(new ProfileExternal(), PersistedJson.Write));

            Assert.Equal(new[] { "ModData", "Name", "IsProtected", "SourceId", "EnabledModIds", "PreservedModConfigs", "Notes" }, keys);
        }

        [Fact]
        public void Load_ProfileExternalExplicitNullModData_IsNull()
        {
            var profile = LoadExternal("{\"ModData\":null}");

            Assert.NotNull(profile);
            // PIN: current behaviour, see NULL-02 (Phase 5). An explicit null replaces the constructor's empty list.
            Assert.Null(profile.ModData);
        }
    }
}
