using Stardrop.Tests.Infrastructure;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using Xunit;

namespace Stardrop.Tests
{
    [Trait(Traits.Category, Traits.Unit)]
    public sealed class TranslationParityTests
    {
        private const string DefaultLanguage = "default";

        private const string RegenerationCommand = TranslationParity.UpdateEnvironmentVariable + "=1 dotnet test Stardrop.Tests/Stardrop.Tests.csproj --filter \"FullyQualifiedName~TranslationParityTests\"";

        private static string I18nFolder => Path.Combine(AppContext.BaseDirectory, "i18n");

        public static IEnumerable<object[]> LanguageFileNames()
        {
            if (!Directory.Exists(I18nFolder))
            {
                return Enumerable.Empty<object[]>();
            }

            return Directory.EnumerateFiles(I18nFolder, "*.json")
                .Select(path => Path.GetFileName(path))
                .OrderBy(name => name, StringComparer.Ordinal)
                .Select(name => new object[] { name })
                .ToList();
        }

        [Fact]
        public void I18nFolder_ContainsDefaultAndTranslations()
        {
            Assert.True(Directory.Exists(I18nFolder), $"i18n folder not found at {I18nFolder}");

            var files = Directory.EnumerateFiles(I18nFolder, "*.json").Select(path => Path.GetFileName(path)).ToList();
            Assert.Contains("default.json", files);
            Assert.Contains(files, name => !string.Equals(name, "default.json", StringComparison.Ordinal));

            var defaultKeys = TranslationParity.ReadKeys(File.ReadAllText(Path.Combine(I18nFolder, "default.json")));
            Assert.NotEmpty(defaultKeys);
        }

        [Theory]
        [MemberData(nameof(LanguageFileNames))]
        public void LanguageFile_SatisfiesStrictInvariants(string fileName)
        {
            var text = File.ReadAllText(Path.Combine(I18nFolder, fileName));

            var violations = TranslationParity.FindInvariantViolations(text);
            Assert.True(violations.Count == 0, $"{fileName} violates i18n invariants: {string.Join("; ", violations)}");

            // The same call production makes in Translation.LoadTranslations must accept the file.
            var parsed = JsonSerializer.Deserialize<Dictionary<string, string>>(text, new JsonSerializerOptions
            {
                AllowTrailingCommas = true,
                ReadCommentHandling = JsonCommentHandling.Skip,
                PropertyNameCaseInsensitive = true
            });
            Assert.NotNull(parsed);
        }

        [Fact]
        public void KeyParity_MatchesCommittedBaseline()
        {
            var computed = ComputeCurrentDrift();

            if (Environment.GetEnvironmentVariable(TranslationParity.UpdateEnvironmentVariable) == "1")
            {
                Regenerate(computed);
                return;
            }

            string baselineText;
            try
            {
                baselineText = Fixtures.ReadText(TranslationParity.BaselineRelativePath);
            }
            catch (FileNotFoundException)
            {
                Assert.Fail($"Baseline {TranslationParity.BaselineRelativePath} is missing. Generate it with: {RegenerationCommand}");
                return;
            }

            var baseline = TranslationParity.ParseBaseline(baselineText);
            var comparison = TranslationParity.Compare(baseline, computed);

            Assert.True(comparison.IsClean, BuildFailureMessage(comparison, computed));
        }

        [Fact]
        public void Baseline_IsCanonical()
        {
            var text = Fixtures.ReadText(TranslationParity.BaselineRelativePath);

            var canonical = TranslationParity.SerializeBaseline(TranslationParity.ParseBaseline(text));

            Assert.Equal(canonical, text);
        }

        private static SortedDictionary<string, TranslationParity.DriftEntry> ComputeCurrentDrift()
        {
            var defaultKeys = TranslationParity.ReadKeys(File.ReadAllText(Path.Combine(I18nFolder, DefaultLanguage + ".json")));
            Assert.NotEmpty(defaultKeys);

            var result = new SortedDictionary<string, TranslationParity.DriftEntry>(StringComparer.Ordinal);
            foreach (var path in Directory.EnumerateFiles(I18nFolder, "*.json"))
            {
                var language = Path.GetFileNameWithoutExtension(path);
                if (string.Equals(language, DefaultLanguage, StringComparison.Ordinal))
                {
                    continue;
                }

                var drift = TranslationParity.ComputeDrift(defaultKeys, TranslationParity.ReadKeys(File.ReadAllText(path)));
                if (!drift.IsEmpty)
                {
                    result[language] = drift;
                }
            }

            return result;
        }

        private static string BuildFailureMessage(TranslationParity.ParityComparison comparison, IReadOnlyDictionary<string, TranslationParity.DriftEntry> computed)
        {
            var message = new StringBuilder();
            message.AppendLine("i18n key parity differs from the committed baseline.");

            if (comparison.NewDrift.Count > 0)
            {
                message.AppendLine($"New drift ({comparison.NewDrift.Count}), add the key to the language file or to the baseline:");
                foreach (var line in comparison.NewDrift)
                {
                    message.AppendLine($"  {line}");
                }
            }

            if (comparison.Stale.Count > 0)
            {
                message.AppendLine($"Stale baseline entries ({comparison.Stale.Count}), no longer drifting, remove them from {TranslationParity.BaselineRelativePath}:");
                foreach (var line in comparison.Stale)
                {
                    message.AppendLine($"  {line}");
                }
            }

            message.AppendLine("Baseline matching the current files:");
            message.AppendLine(TranslationParity.SerializeBaseline(computed));
            message.AppendLine($"Regenerate with: {RegenerationCommand}");
            return message.ToString();
        }

        private static void Regenerate(IReadOnlyDictionary<string, TranslationParity.DriftEntry> computed)
        {
            // Regeneration must never produce a green run, so it is refused where a green run would count (CI).
            if (string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase))
            {
                Assert.Fail($"{TranslationParity.UpdateEnvironmentVariable} regeneration is refused under CI (CI=true).");
            }

            var target = Fixtures.GetSourcePath(TranslationParity.BaselineRelativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(target) ?? throw new InvalidOperationException($"No directory for {target}"));

            // Temporary sibling plus move: an interrupted write leaves the previous baseline intact.
            var temp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(temp, TranslationParity.SerializeBaseline(computed), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(temp, target, overwrite: true);

            Assert.Fail($"baseline regenerated at {target}; review the diff, unset {TranslationParity.UpdateEnvironmentVariable} and run the tests again");
        }
    }
}
