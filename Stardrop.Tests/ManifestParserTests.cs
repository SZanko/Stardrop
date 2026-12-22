using SharpCompress.Archives;
using Stardrop.Models.SMAPI;
using Stardrop.Tests.Infrastructure;
using Stardrop.Utilities.Internal;
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace Stardrop.Tests
{
    /// <summary>
    /// Characterisation of <see cref="ManifestParser"/>. Pure and parallel: no app statics are touched.
    /// Quirks: an unparseable manifest escapes as <see cref="JsonException"/> from the fallback (pinned, FIX-01);
    /// a raw newline inside a string value is only parsed because the fallback strips newlines.
    /// </summary>
    [Trait(Traits.Category, Traits.Unit)]
    public class ManifestParserTests
    {
        private const string ValidManifest = "{\"Name\":\"A\",\"UniqueID\":\"x\",\"Version\":\"1.0.0\"}";

        // --- valid shapes ---

        [Fact]
        public void GetData_PlainObject_ParsesMembers()
        {
            var manifest = ManifestParser.GetData("{\"Name\":\"Cool Mod\",\"UniqueID\":\"Fix.CoolMod\",\"Version\":\"1.2.3\",\"Author\":\"Fixture\",\"Description\":\"Does things\"}");

            Assert.NotNull(manifest);
            Assert.Equal("Cool Mod", manifest.Name);
            Assert.Equal("Fix.CoolMod", manifest.UniqueID);
            Assert.Equal("1.2.3", manifest.Version);
            Assert.Equal("Fixture", manifest.Author);
            Assert.Equal("Does things", manifest.Description);
        }

        [Theory]
        [InlineData("{\"Name\":\"A\", // line comment\n\"Version\":\"1.0.0\"}")]
        [InlineData("{\"Name\":\"A\", /* block comment */ \"Version\":\"1.0.0\"}")]
        [InlineData("{\"Name\":\"A\",\"Version\":\"1.0.0\",}")]
        [InlineData("{\"Name\":\"A\",\"Version\":\"1.0.0\",\"UpdateKeys\":[\"Nexus:1\",]}")]
        public void GetData_CommentsAndTrailingCommas_Parses(string text)
        {
            var manifest = ManifestParser.GetData(text);

            Assert.NotNull(manifest);
            Assert.Equal("A", manifest.Name);
            Assert.Equal("1.0.0", manifest.Version);
        }

        [Theory]
        [InlineData("{\"name\":\"A\"}", "A", null)]
        [InlineData("{\"UNIQUEID\":\"x\"}", null, "x")]
        public void GetData_PropertyNameInOtherCase_Parses(string text, string? expectedName, string? expectedUniqueId)
        {
            var manifest = ManifestParser.GetData(text);

            Assert.NotNull(manifest);
            Assert.Equal(expectedName, manifest.Name);
            Assert.Equal(expectedUniqueId, manifest.UniqueID);
        }

        [Fact]
        public void GetData_NumericUpdateKey_BecomesNexusKeyWithSpace()
        {
            var manifest = ManifestParser.GetData("{\"UpdateKeys\":[541,\"GitHub:a/b\"]}");

            Assert.NotNull(manifest);
            Assert.Equal(new[] { "Nexus: 541", "GitHub:a/b" }, manifest.UpdateKeys);
        }

        [Fact]
        public void GetData_NullUpdateKeys_LeavesArrayNull()
        {
            var manifest = ManifestParser.GetData("{\"Name\":\"A\",\"UpdateKeys\":null}");

            Assert.NotNull(manifest);
            Assert.Null(manifest.UpdateKeys);
        }

        [Fact]
        public void GetData_DependencyIsRequired_UsesAssumeTrueConverter()
        {
            var manifest = ManifestParser.GetData(
                "{\"Dependencies\":[" +
                "{\"UniqueID\":\"a\",\"IsRequired\":\"false\"}," +
                "{\"UniqueID\":\"b\",\"IsRequired\":\"garbage\"}," +
                "{\"UniqueID\":\"c\"}]}");

            Assert.NotNull(manifest);
            Assert.NotNull(manifest.Dependencies);
            Assert.Equal(3, manifest.Dependencies.Length);
            Assert.False(manifest.Dependencies[0].IsRequired);
            Assert.True(manifest.Dependencies[1].IsRequired);
            // PIN: an absent IsRequired takes the constructor default (true).
            Assert.True(manifest.Dependencies[2].IsRequired);
        }

        [Theory]
        [InlineData("\n")]
        [InlineData("\r\n")]
        public void GetData_RawNewlineInsideString_ParsesViaFallbackWithNewlineRemoved(string newline)
        {
            var manifest = ManifestParser.GetData("{\"Name\":\"A" + newline + "B\"}");

            Assert.NotNull(manifest);
            Assert.Equal("AB", manifest.Name);
        }

        [Fact]
        public void GetData_LiteralNull_ReturnsNull()
        {
            Assert.Null(ManifestParser.GetData("null"));
        }

        [Fact]
        public void GetData_ExplicitNullMembers_ReachTheModel()
        {
            var manifest = ManifestParser.GetData("{\"Name\":null,\"Version\":null}");

            Assert.NotNull(manifest);
            Assert.Null(manifest.Name);
            Assert.Null(manifest.Version);
        }

        // --- unparseable even after newline stripping ---

        public static TheoryData<string> UnparseableManifests => new TheoryData<string>
        {
            "",
            "   ",
            "not json",
            "{\"Name\":\"A\"",
            "{'Name':'A'}",
            "{Name:\"A\"}",
            "[1,2]",
            "﻿{\"Name\":\"A\"}",
            // newline stripping makes the // comment swallow the rest of the document
            "{\"Name\":\"A\n\", // c\n\"Version\":\"1.0.0\"}",
            "{\"Version\":1}",
            "{\"UpdateKeys\":\"Nexus:1\"}"
        };

        [Theory]
        [MemberData(nameof(UnparseableManifests))]
        public void GetData_UnparseableEvenAfterNewlineStripping_PinnedThrowsJsonException(string text)
        {
            // PIN: current behaviour, see FIX-01. Flipped in the fix commit.
            Assert.Throws<JsonException>(() => ManifestParser.GetData(text));
        }

        // --- GetDataAsync over a zip entry ---

        [Fact]
        public async Task GetDataAsync_ZipEntryWithUtf8Bom_Parses()
        {
            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(ValidManifest)).ToArray();

            var manifest = await ParseZipEntryAsync(bytes);

            Assert.NotNull(manifest);
            Assert.Equal("A", manifest.Name);
            Assert.Equal("x", manifest.UniqueID);
            Assert.Equal("1.0.0", manifest.Version);
        }

        [Fact]
        public async Task GetDataAsync_ZipEntryUtf16LeWithBom_Parses()
        {
            var bytes = Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes(ValidManifest)).ToArray();

            var manifest = await ParseZipEntryAsync(bytes);

            Assert.NotNull(manifest);
            Assert.Equal("A", manifest.Name);
            Assert.Equal("x", manifest.UniqueID);
        }

        [Fact]
        public async Task GetDataAsync_ZipEntryUnparseable_PinnedThrowsJsonException()
        {
            // PIN: current behaviour, see FIX-01. Flipped in the fix commit.
            await Assert.ThrowsAsync<JsonException>(() => ParseZipEntryAsync(Encoding.UTF8.GetBytes("nope")));
        }

        /// <summary>Builds an in-memory zip holding one manifest entry and runs it through GetDataAsync.</summary>
        private static async Task<Manifest?> ParseZipEntryAsync(byte[] entryBytes)
        {
            using var stream = new MemoryStream();
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
            {
                var entry = zip.CreateEntry("mod/manifest.json");
                using (var entryStream = entry.Open())
                {
                    entryStream.Write(entryBytes, 0, entryBytes.Length);
                }
            }
            stream.Position = 0;

            using var archive = ArchiveFactory.OpenArchive(stream);
            var manifestEntry = archive.Entries.First(e => e.Key is not null && e.Key.EndsWith("manifest.json", StringComparison.Ordinal));
            return await ManifestParser.GetDataAsync(manifestEntry);
        }
    }
}
