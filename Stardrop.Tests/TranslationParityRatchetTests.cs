using Stardrop.Tests.Infrastructure;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Stardrop.Tests
{
    /// <summary>
    /// Proves on synthetic data that the parity ratchet fails in both directions (new drift, stale baseline entry),
    /// so a comparison that always reports "clean" cannot stay green. No file is touched.
    /// </summary>
    [Trait(Traits.Category, Traits.Unit)]
    public sealed class TranslationParityRatchetTests
    {
        private static readonly string[] NoKeys = Array.Empty<string>();

        private static TranslationParity.DriftEntry Entry(string[] missing, string[] extra)
        {
            return new TranslationParity.DriftEntry(missing, extra);
        }

        private static Dictionary<string, TranslationParity.DriftEntry> Drift(string language, string[] missing, string[] extra)
        {
            return new Dictionary<string, TranslationParity.DriftEntry> { [language] = Entry(missing, extra) };
        }

        // ── ComputeDrift ──

        [Fact]
        public void ComputeDrift_IdenticalKeys_IsEmpty()
        {
            var drift = TranslationParity.ComputeDrift(new[] { "a", "b" }, new[] { "b", "a" });

            Assert.True(drift.IsEmpty);
        }

        [Fact]
        public void ComputeDrift_MissingAndExtraKeys_AreSortedOrdinal()
        {
            var drift = TranslationParity.ComputeDrift(new[] { "b", "a", "c" }, new[] { "z", "c", "Y" });

            Assert.Equal(new[] { "a", "b" }, drift.Missing);
            Assert.Equal(new[] { "Y", "z" }, drift.Extra);
        }

        [Fact]
        public void ComputeDrift_CaseVariantKey_CountsAsMissingAndExtra()
        {
            var drift = TranslationParity.ComputeDrift(new[] { "ui.A" }, new[] { "ui.a" });

            Assert.Equal(new[] { "ui.A" }, drift.Missing);
            Assert.Equal(new[] { "ui.a" }, drift.Extra);
        }

        [Fact]
        public void ComputeDrift_EmptyLanguage_ReportsEveryDefaultKeyMissing()
        {
            var drift = TranslationParity.ComputeDrift(new[] { "a", "b", "c" }, NoKeys);

            Assert.Equal(new[] { "a", "b", "c" }, drift.Missing);
            Assert.Empty(drift.Extra);
        }

        // ── Compare ──

        [Fact]
        public void Compare_MatchingBaseline_IsClean()
        {
            var baseline = Drift("de", new[] { "a" }, new[] { "x" });
            var computed = Drift("de", new[] { "a" }, new[] { "x" });

            var comparison = TranslationParity.Compare(baseline, computed);

            Assert.True(comparison.IsClean);
        }

        [Fact]
        public void Compare_NewMissingKey_IsNewDrift()
        {
            var baseline = Drift("de", new[] { "a" }, NoKeys);
            var computed = Drift("de", new[] { "a", "b" }, NoKeys);

            var comparison = TranslationParity.Compare(baseline, computed);

            Assert.False(comparison.IsClean);
            Assert.Equal(new[] { "de missing b" }, comparison.NewDrift);
            Assert.Empty(comparison.Stale);
        }

        [Fact]
        public void Compare_NewExtraKey_IsNewDrift()
        {
            var baseline = Drift("de", NoKeys, NoKeys);
            var computed = Drift("de", NoKeys, new[] { "x" });

            var comparison = TranslationParity.Compare(baseline, computed);

            Assert.False(comparison.IsClean);
            Assert.Equal(new[] { "de extra x" }, comparison.NewDrift);
            Assert.Empty(comparison.Stale);
        }

        [Fact]
        public void Compare_FilledGapStillInBaseline_IsStale()
        {
            var baseline = Drift("de", new[] { "a", "b" }, NoKeys);
            var computed = Drift("de", new[] { "a" }, NoKeys);

            var comparison = TranslationParity.Compare(baseline, computed);

            Assert.False(comparison.IsClean);
            Assert.Empty(comparison.NewDrift);
            Assert.Equal(new[] { "de missing b" }, comparison.Stale);
        }

        [Fact]
        public void Compare_RemovedStaleKeyStillInBaseline_IsStale()
        {
            var baseline = Drift("de", NoKeys, new[] { "x", "y" });
            var computed = Drift("de", NoKeys, new[] { "y" });

            var comparison = TranslationParity.Compare(baseline, computed);

            Assert.False(comparison.IsClean);
            Assert.Empty(comparison.NewDrift);
            Assert.Equal(new[] { "de extra x" }, comparison.Stale);
        }

        [Fact]
        public void Compare_LanguageWithoutBaselineEntry_IsNewDrift()
        {
            var baseline = new Dictionary<string, TranslationParity.DriftEntry>();
            var computed = Drift("fr", new[] { "a" }, new[] { "x" });

            var comparison = TranslationParity.Compare(baseline, computed);

            Assert.Equal(new[] { "fr extra x", "fr missing a" }, comparison.NewDrift);
            Assert.Empty(comparison.Stale);
        }

        [Fact]
        public void Compare_BaselineLanguageWithoutFile_IsStale()
        {
            var baseline = Drift("fr", new[] { "a" }, new[] { "x" });
            var computed = new Dictionary<string, TranslationParity.DriftEntry>();

            var comparison = TranslationParity.Compare(baseline, computed);

            Assert.Empty(comparison.NewDrift);
            Assert.Equal(new[] { "fr extra x", "fr missing a" }, comparison.Stale);
        }

        // ── Baseline text ──

        [Fact]
        public void SerializeBaseline_IsDeterministicSortedAndOmitsCleanLanguages()
        {
            var drift = new Dictionary<string, TranslationParity.DriftEntry>
            {
                ["nl"] = Entry(new[] { "b", "a" }, NoKeys),
                ["de"] = Entry(NoKeys, new[] { "z", "y" }),
                ["fr"] = Entry(NoKeys, NoKeys)
            };

            var first = TranslationParity.SerializeBaseline(drift);
            var second = TranslationParity.SerializeBaseline(drift);

            Assert.Equal(first, second);
            Assert.True(first.IndexOf("\"de\"", StringComparison.Ordinal) < first.IndexOf("\"nl\"", StringComparison.Ordinal));
            Assert.True(first.IndexOf("\"a\"", StringComparison.Ordinal) < first.IndexOf("\"b\"", StringComparison.Ordinal));
            Assert.True(first.IndexOf("\"y\"", StringComparison.Ordinal) < first.IndexOf("\"z\"", StringComparison.Ordinal));
            Assert.DoesNotContain("\"fr\"", first);
            Assert.DoesNotContain('\r', first);
            Assert.EndsWith("}\n", first);
            Assert.False(first.EndsWith("\n\n", StringComparison.Ordinal));
        }

        [Fact]
        public void ParseBaseline_RoundTripsSerializeBaseline()
        {
            var drift = new Dictionary<string, TranslationParity.DriftEntry>
            {
                ["de"] = Entry(new[] { "a", "b" }, new[] { "x" }),
                ["nl"] = Entry(NoKeys, new[] { "y" })
            };

            var text = TranslationParity.SerializeBaseline(drift);
            var parsed = TranslationParity.ParseBaseline(text);

            Assert.Equal(new[] { "de", "nl" }, parsed.Keys);
            Assert.Equal(new[] { "a", "b" }, parsed["de"].Missing);
            Assert.Equal(new[] { "x" }, parsed["de"].Extra);
            Assert.Empty(parsed["nl"].Missing);
            Assert.Equal(new[] { "y" }, parsed["nl"].Extra);
            Assert.Equal(text, TranslationParity.SerializeBaseline(parsed));
        }

        // ── Invariants and key reading ──

        [Theory]
        [InlineData("{\"a\": \"x\", \"a\": \"y\"}", "duplicate key 'a'")]
        [InlineData("{\"ui.A\": \"x\", \"ui.a\": \"y\"}", "differ only in case")]
        [InlineData("{\"a\": 5}", "expected a string")]
        [InlineData("{\"a\": \"  \"}", "is empty")]
        [InlineData("[\"a\"]", "expected an object")]
        public void FindInvariantViolations_BrokenFile_IsReported(string json, string expectedFragment)
        {
            var violations = TranslationParity.FindInvariantViolations(json);

            Assert.Contains(violations, violation => violation.Contains(expectedFragment, StringComparison.Ordinal));
        }

        [Fact]
        public void FindInvariantViolations_CleanFile_IsEmpty()
        {
            var violations = TranslationParity.FindInvariantViolations("{\"a\": \"x\", \"b\": \"y\"}");

            Assert.Empty(violations);
        }

        [Fact]
        public void ReadKeys_CommentsTrailingCommasAndDuplicates_AreKept()
        {
            const string json = "{\n  // a comment line\n  \"b\": \"one\", // trailing note\n  \"a\": \"two\",\n  \"b\": \"three\",\n}";

            var keys = TranslationParity.ReadKeys(json);

            Assert.Equal(new[] { "b", "a", "b" }, keys.ToArray());
        }
    }
}
