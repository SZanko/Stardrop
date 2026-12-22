using Stardrop.Models.Data;
using Stardrop.Models.Nexus.Converters;
using Stardrop.Models.Nexus.Web;
using Stardrop.Models.SMAPI.Converters;
using Stardrop.Tests.Infrastructure;
using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using Xunit;

namespace Stardrop.Tests
{
    /// <summary>
    /// Pins every JSON converter's read and write behaviour. Each converter is reached through a nested holder type
    /// carrying one Value property, so the JSON under test is wrapped as {"Value": ...}. Exception assertions check
    /// the type only.
    ///
    /// Deliberately not pinned: out-of-range floating inputs such as 1e30 or 9.3e18 for the flexible number
    /// converters. The double-to-long cast they end in gives different results on .NET 8 and .NET 9+, so a pin
    /// would encode the runtime rather than the converter (edge TEST-03 / precision, converter half).
    /// </summary>
    [Trait(Traits.Category, Traits.Unit)]
    public class JsonConverterTests
    {
        private sealed class EnumHolder
        {
            [JsonConverter(typeof(FlexibleEnumConverter<NXM.NXMPurpose>))]
            public NXM.NXMPurpose Value { get; set; }
        }

        private sealed class Int32Holder
        {
            [JsonConverter(typeof(FlexibleInt32Converter))]
            public int? Value { get; set; }
        }

        private sealed class Int64Holder
        {
            [JsonConverter(typeof(FlexibleInt64Converter))]
            public long? Value { get; set; }
        }

        private sealed class BooleanHolder
        {
            [JsonConverter(typeof(BooleanConverter))]
            public bool Value { get; set; }
        }

        private sealed class AssumeTrueHolder
        {
            [JsonConverter(typeof(BooleanConverterAssumeTrue))]
            public bool Value { get; set; }
        }

        private sealed class ModKeyHolder
        {
            [JsonConverter(typeof(ModKeyConverter))]
            public string[]? Value { get; set; }
        }

        private static THolder Read<THolder>(string valueJson, JsonSerializerOptions? options = null)
        {
            var holder = JsonSerializer.Deserialize<THolder>("{\"Value\":" + valueJson + "}", options);

            return holder ?? throw new InvalidOperationException("The holder deserialized to null.");
        }

        // ── FlexibleEnumConverter<NXMPurpose> ──

        // PIN: anything that is not a known name (ignoring case) or a defined number falls back to the first member.
        [Theory]
        [InlineData("\"Mod\"", NXM.NXMPurpose.Mod)]
        [InlineData("\"mod\"", NXM.NXMPurpose.Mod)]
        [InlineData("\"Collection\"", NXM.NXMPurpose.Collection)]
        [InlineData("\"bogus\"", NXM.NXMPurpose.Mod)]
        [InlineData("7", NXM.NXMPurpose.Mod)]
        [InlineData("-1", NXM.NXMPurpose.Mod)]
        [InlineData("null", NXM.NXMPurpose.Mod)]
        [InlineData("true", NXM.NXMPurpose.Mod)]
        [InlineData("1.5", NXM.NXMPurpose.Mod)]
        [InlineData("1", NXM.NXMPurpose.Collection)]
        [InlineData("\"1\"", NXM.NXMPurpose.Collection)]
        public void FlexibleEnum_Read(string valueJson, NXM.NXMPurpose expected)
        {
            Assert.Equal(expected, Read<EnumHolder>(valueJson).Value);
        }

        [Fact]
        public void FlexibleEnum_ReadArray_ThrowsJsonException()
        {
            Assert.Throws<JsonException>(() => Read<EnumHolder>("[1]"));
        }

        [Fact]
        public void FlexibleEnum_Write_WritesName()
        {
            var json = JsonSerializer.Serialize(new EnumHolder { Value = NXM.NXMPurpose.Collection });

            Assert.Equal("{\"Value\":\"Collection\"}", json);
        }

        // ── FlexibleInt32Converter ──

        // PIN: strings are parsed as integers or truncated decimals; a number token must be a plain int32.
        [Theory]
        [InlineData("5", 5)]
        [InlineData("\"5\"", 5)]
        [InlineData("\" 5 \"", 5)]
        [InlineData("\"5.9\"", 5)]
        [InlineData("\"1e3\"", 1000)]
        [InlineData("-0", 0)]
        [InlineData("\"abc\"", null)]
        [InlineData("\"\"", null)]
        [InlineData("null", null)]
        [InlineData("true", null)]
        [InlineData("1.5", null)]
        [InlineData("1e3", null)]
        [InlineData("\"1,5\"", null)]
        [InlineData("\"0x10\"", null)]
        [InlineData("3000000000", null)]
        [InlineData("\"3000000000\"", null)]
        [InlineData("\"-3000000000\"", null)]
        public void FlexibleInt32_Read(string valueJson, int? expected)
        {
            Assert.Equal(expected, Read<Int32Holder>(valueJson).Value);
        }

        [Fact]
        public void FlexibleInt32_ReadObject_ThrowsJsonException()
        {
            Assert.Throws<JsonException>(() => Read<Int32Holder>("{}"));
        }

        // ── FlexibleInt64Converter ──

        [Theory]
        [InlineData("5", 5L)]
        [InlineData("\"5\"", 5L)]
        [InlineData("3000000000", 3000000000L)]
        [InlineData("\"-3000000000\"", -3000000000L)]
        [InlineData("\"abc\"", null)]
        [InlineData("null", null)]
        [InlineData("true", null)]
        [InlineData("1.5", null)]
        [InlineData("1e3", null)]
        public void FlexibleInt64_Read(string valueJson, long? expected)
        {
            Assert.Equal(expected, Read<Int64Holder>(valueJson).Value);
        }

        [Fact]
        public void FlexibleInt64_ReadObject_ThrowsJsonException()
        {
            Assert.Throws<JsonException>(() => Read<Int64Holder>("{}"));
        }

        [Fact]
        public void FlexibleNumberReader_ParseInt64Null_ReturnsNull()
        {
            Assert.Null(FlexibleNumberReader.ParseInt64(null));
        }

        // ── BooleanConverter ──

        [Theory]
        [InlineData("true", true)]
        [InlineData("false", false)]
        [InlineData("\"true\"", true)]
        [InlineData("\"TRUE\"", true)]
        [InlineData("\"false\"", false)]
        [InlineData("\"garbage\"", false)]
        [InlineData("\"\"", false)]
        [InlineData("null", false)]
        public void BooleanConverter_Read(string valueJson, bool expected)
        {
            Assert.Equal(expected, Read<BooleanHolder>(valueJson).Value);
        }

        [Fact]
        public void BooleanConverter_MissingProperty_IsFalse()
        {
            var holder = JsonSerializer.Deserialize<BooleanHolder>("{}");

            Assert.NotNull(holder);
            Assert.False(holder.Value);
        }

        [Theory]
        [InlineData("1")]
        [InlineData("[]")]
        [InlineData("{}")]
        public void BooleanConverter_NonBooleanToken_ThrowsJsonException(string valueJson)
        {
            Assert.Throws<JsonException>(() => Read<BooleanHolder>(valueJson));
        }

        [Fact]
        public void BooleanConverter_Write_ThrowsInvalidOperationException()
        {
            Assert.Throws<InvalidOperationException>(() => JsonSerializer.Serialize(new BooleanHolder { Value = true }));
        }

        // ── BooleanConverterAssumeTrue ──

        // PIN: unparseable strings and null read as true here, unlike BooleanConverter.
        [Theory]
        [InlineData("true", true)]
        [InlineData("false", false)]
        [InlineData("\"true\"", true)]
        [InlineData("\"TRUE\"", true)]
        [InlineData("\"false\"", false)]
        [InlineData("\"garbage\"", true)]
        [InlineData("\"\"", true)]
        [InlineData("null", true)]
        public void BooleanConverterAssumeTrue_Read(string valueJson, bool expected)
        {
            Assert.Equal(expected, Read<AssumeTrueHolder>(valueJson).Value);
        }

        // PIN: a missing property never reaches the converter, so the default false applies, not the assumed true.
        [Fact]
        public void BooleanConverterAssumeTrue_MissingProperty_IsFalse()
        {
            var holder = JsonSerializer.Deserialize<AssumeTrueHolder>("{}");

            Assert.NotNull(holder);
            Assert.False(holder.Value);
        }

        [Theory]
        [InlineData("1")]
        [InlineData("[]")]
        [InlineData("{}")]
        public void BooleanConverterAssumeTrue_NonBooleanToken_ThrowsJsonException(string valueJson)
        {
            Assert.Throws<JsonException>(() => Read<AssumeTrueHolder>(valueJson));
        }

        [Fact]
        public void BooleanConverterAssumeTrue_Write_ThrowsInvalidOperationException()
        {
            Assert.Throws<InvalidOperationException>(() => JsonSerializer.Serialize(new AssumeTrueHolder { Value = true }));
        }

        // ── ModKeyConverter ──

        // PIN: numeric keys become "Nexus: n" (with a space); a null element stays null.
        [Theory]
        [InlineData("[]", "[]")]
        [InlineData("[\"a\"]", "[\"a\"]")]
        [InlineData("[1]", "[\"Nexus: 1\"]")]
        [InlineData("[541,\"b\"]", "[\"Nexus: 541\",\"b\"]")]
        [InlineData("[null]", "[null]")]
        [InlineData("[\"a\",]", "[\"a\"]")]
        [InlineData("null", "null")]
        public void ModKeyConverter_Read(string valueJson, string expectedArrayJson)
        {
            var options = new JsonSerializerOptions { AllowTrailingCommas = true };

            var holder = Read<ModKeyHolder>(valueJson, options);

            Assert.Equal(expectedArrayJson, JsonSerializer.Serialize(holder.Value));
        }

        [Theory]
        [InlineData("[true]")]
        [InlineData("[1.5]")]
        [InlineData("[3000000000]")]
        [InlineData("\"a\"")]
        [InlineData("5")]
        [InlineData("{}")]
        [InlineData("[[]]")]
        public void ModKeyConverter_InvalidToken_ThrowsJsonException(string valueJson)
        {
            Assert.Throws<JsonException>(() => Read<ModKeyHolder>(valueJson));
        }

        [Fact]
        public void ModKeyConverter_Write_ThrowsInvalidOperationException()
        {
            Assert.Throws<InvalidOperationException>(() => JsonSerializer.Serialize(new ModKeyHolder { Value = new[] { "a" } }));
        }

        // ── ModReferenceConverter ──

        // PIN: a bare string is the legacy form; an object needs a non-empty UniqueId (any case) or it reads as null.
        [Theory]
        [InlineData("\"a.b\"", "a.b", null)]
        [InlineData("\"\"", null, null)]
        [InlineData("null", null, null)]
        [InlineData("{}", null, null)]
        [InlineData("{\"SourceId\":\"x\"}", null, null)]
        [InlineData("{\"UniqueId\":\"\"}", null, null)]
        [InlineData("{\"UniqueId\":\"a\",\"SourceId\":\"s\"}", "a", "s")]
        [InlineData("{\"uniqueid\":\"a\"}", "a", null)]
        [InlineData("{\"UniqueId\":\"a\",\"Extra\":1}", "a", null)]
        public void ModReference_Read(string json, string? expectedUniqueId, string? expectedSourceId)
        {
            var reference = JsonSerializer.Deserialize<ModReference>(json);

            if (expectedUniqueId is null)
            {
                Assert.Null(reference);
                return;
            }

            Assert.NotNull(reference);
            Assert.Equal(expectedUniqueId, reference.UniqueId);
            Assert.Equal(expectedSourceId, reference.SourceId);
        }

        [Theory]
        [InlineData("5")]
        [InlineData("true")]
        [InlineData("[]")]
        [InlineData("{\"UniqueId\":5}")]
        public void ModReference_ReadInvalid_ThrowsJsonException(string json)
        {
            Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<ModReference>(json));
        }

        // PIN: a null or empty SourceId writes the legacy bare string, so existing profile files do not churn.
        [Theory]
        [InlineData("a", null, "\"a\"")]
        [InlineData("a", "", "\"a\"")]
        [InlineData("a", "s", "{\"UniqueId\":\"a\",\"SourceId\":\"s\"}")]
        public void ModReference_Write(string uniqueId, string? sourceId, string expectedJson)
        {
            Assert.Equal(expectedJson, JsonSerializer.Serialize(new ModReference(uniqueId, sourceId)));
        }

        [Fact]
        public void ModReference_Equality_IgnoresUniqueIdCase()
        {
            var left = new ModReference("Some.Mod", "Src");
            var right = new ModReference("some.MOD", "src");

            Assert.Equal(left, right);
            Assert.Equal(left.GetHashCode(), right.GetHashCode());
        }

        // PIN: a null SourceId (loose install) and an empty one are different references.
        [Fact]
        public void ModReference_NullAndEmptySourceId_AreNotEqual()
        {
            var loose = new ModReference("a", null);
            var empty = new ModReference("a", "");

            Assert.NotEqual(loose, empty);
        }
    }
}
