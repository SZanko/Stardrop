using Stardrop.Tests.Infrastructure;
using Stardrop.Utilities;
using System;
using System.Text.Json.Nodes;
using Xunit;

namespace Stardrop.Tests
{
    /// <summary>
    /// Pins JsonTools.Merge. Results are compared structurally so writer whitespace does not matter.
    /// </summary>
    [Trait(Traits.Category, Traits.Unit)]
    public class JsonToolsTests
    {
        private static void AssertJsonEqual(string expected, string actual)
        {
            Assert.True(
                JsonNode.DeepEquals(JsonNode.Parse(expected), JsonNode.Parse(actual)),
                $"Expected {expected} but merge produced {actual}");
        }

        [Fact]
        public void Merge_NewValueWins()
        {
            AssertJsonEqual("{\"a\":2}", JsonTools.Merge("{\"a\":1}", "{\"a\":2}", false));
        }

        // PIN: a null in the new content never overrides the original value.
        [Fact]
        public void Merge_NewNullValue_KeepsOriginal()
        {
            AssertJsonEqual("{\"a\":1}", JsonTools.Merge("{\"a\":1}", "{\"a\":null}", false));
        }

        [Fact]
        public void Merge_NestedObjects_MergeRecursively()
        {
            AssertJsonEqual("{\"o\":{\"x\":1,\"y\":2}}", JsonTools.Merge("{\"o\":{\"x\":1,\"y\":1}}", "{\"o\":{\"y\":2}}", false));
        }

        // PIN: arrays are replaced by the new array, not concatenated.
        [Fact]
        public void Merge_Arrays_AreReplaced()
        {
            AssertJsonEqual("{\"a\":[3]}", JsonTools.Merge("{\"a\":[1,2]}", "{\"a\":[3]}", false));
        }

        [Theory]
        [InlineData(false, "{\"a\":1}")]
        [InlineData(true, "{\"a\":1,\"b\":2}")]
        public void Merge_KeyOnlyInNew(bool includeMissingProperties, string expectedJson)
        {
            AssertJsonEqual(expectedJson, JsonTools.Merge("{\"a\":1}", "{\"b\":2}", includeMissingProperties));
        }

        [Fact]
        public void Merge_ScalarRoot_ThrowsInvalidOperationException()
        {
            Assert.Throws<InvalidOperationException>(() => JsonTools.Merge("5", "6", false));
        }

        // PIN: when the root kinds differ the original text is returned untouched.
        [Fact]
        public void Merge_RootKindMismatch_ReturnsOriginal()
        {
            Assert.Equal("{\"a\":1}", JsonTools.Merge("{\"a\":1}", "[1]", false));
        }
    }
}
