using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace Stardrop.Tests.Infrastructure
{
    /// <summary>
    /// Key reading, invariant checks, drift computation and baseline handling for the i18n parity tests (D-01).
    /// Everything here is pure: callers pass text and dictionaries, nothing touches the file system.
    /// </summary>
    internal static class TranslationParity
    {
        public const string UpdateEnvironmentVariable = "STARDROP_UPDATE_I18N_BASELINE";

        public const string BaselineRelativePath = "i18n/parity-baseline.json";

        /// <summary>Keys a language lacks (<see cref="Missing"/>) and keys it has that default.json lacks (<see cref="Extra"/>).</summary>
        internal sealed record DriftEntry(IReadOnlyList<string> Missing, IReadOnlyList<string> Extra)
        {
            public bool IsEmpty => Missing.Count == 0 && Extra.Count == 0;
        }

        /// <summary>Differences between computed drift and the committed baseline, as "&lt;lang&gt; missing|extra &lt;key&gt;" lines.</summary>
        internal sealed record ParityComparison(IReadOnlyList<string> NewDrift, IReadOnlyList<string> Stale)
        {
            public bool IsClean => NewDrift.Count == 0 && Stale.Count == 0;
        }

        // Same leniency as Translation.LoadTranslations (comments and trailing commas), but JsonDocument keeps duplicate properties.
        private static readonly JsonDocumentOptions DocumentOptions = new JsonDocumentOptions
        {
            AllowTrailingCommas = true,
            CommentHandling = JsonCommentHandling.Skip
        };

        public static IReadOnlyList<string> ReadKeys(string jsonText)
        {
            using var document = JsonDocument.Parse(jsonText, DocumentOptions);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidOperationException($"Root element is {document.RootElement.ValueKind}, expected an object");
            }

            return document.RootElement.EnumerateObject().Select(property => property.Name).ToList();
        }

        public static IReadOnlyList<string> FindInvariantViolations(string jsonText)
        {
            var violations = new List<string>();
            using var document = JsonDocument.Parse(jsonText, DocumentOptions);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                violations.Add($"root is {document.RootElement.ValueKind}, expected an object");
                return violations;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var seenIgnoreCase = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (!seen.Add(property.Name))
                {
                    violations.Add($"duplicate key '{property.Name}'");
                }
                else if (seenIgnoreCase.TryGetValue(property.Name, out var other))
                {
                    violations.Add($"keys '{other}' and '{property.Name}' differ only in case");
                }
                else
                {
                    seenIgnoreCase[property.Name] = property.Name;
                }

                if (property.Value.ValueKind != JsonValueKind.String)
                {
                    violations.Add($"value of '{property.Name}' is {property.Value.ValueKind}, expected a string");
                }
                else if (string.IsNullOrWhiteSpace(property.Value.GetString()))
                {
                    violations.Add($"value of '{property.Name}' is empty");
                }
            }

            return violations;
        }

        public static DriftEntry ComputeDrift(IEnumerable<string> defaultKeys, IEnumerable<string> languageKeys)
        {
            var defaults = new HashSet<string>(defaultKeys, StringComparer.Ordinal);
            var language = new HashSet<string>(languageKeys, StringComparer.Ordinal);

            var missing = defaults.Where(key => !language.Contains(key)).OrderBy(key => key, StringComparer.Ordinal).ToList();
            var extra = language.Where(key => !defaults.Contains(key)).OrderBy(key => key, StringComparer.Ordinal).ToList();
            return new DriftEntry(missing, extra);
        }

        public static ParityComparison Compare(IReadOnlyDictionary<string, DriftEntry> baseline, IReadOnlyDictionary<string, DriftEntry> computed)
        {
            var baselineLines = Flatten(baseline);
            var computedLines = Flatten(computed);

            var newDrift = computedLines.Except(baselineLines, StringComparer.Ordinal).OrderBy(line => line, StringComparer.Ordinal).ToList();
            var stale = baselineLines.Except(computedLines, StringComparer.Ordinal).OrderBy(line => line, StringComparer.Ordinal).ToList();
            return new ParityComparison(newDrift, stale);
        }

        public static string SerializeBaseline(IReadOnlyDictionary<string, DriftEntry> drift)
        {
            using var stream = new System.IO.MemoryStream();
            using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
            {
                writer.WriteStartObject();
                foreach (var language in drift.Keys.OrderBy(key => key, StringComparer.Ordinal))
                {
                    var entry = drift[language];
                    if (entry.IsEmpty)
                    {
                        continue;
                    }

                    writer.WriteStartObject(language);
                    WriteSortedArray(writer, "missing", entry.Missing);
                    WriteSortedArray(writer, "extra", entry.Extra);
                    writer.WriteEndObject();
                }

                writer.WriteEndObject();
            }

            var text = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetString(stream.ToArray());
            return text.Replace("\r\n", "\n").TrimEnd('\n') + "\n";
        }

        public static SortedDictionary<string, DriftEntry> ParseBaseline(string text)
        {
            var result = new SortedDictionary<string, DriftEntry>(StringComparer.Ordinal);
            using var document = JsonDocument.Parse(text);
            foreach (var language in document.RootElement.EnumerateObject())
            {
                var missing = ReadStrings(language.Value, "missing");
                var extra = ReadStrings(language.Value, "extra");
                result[language.Name] = new DriftEntry(missing, extra);
            }

            return result;
        }

        private static void WriteSortedArray(Utf8JsonWriter writer, string name, IReadOnlyList<string> values)
        {
            writer.WriteStartArray(name);
            foreach (var value in values.OrderBy(item => item, StringComparer.Ordinal))
            {
                writer.WriteStringValue(value);
            }

            writer.WriteEndArray();
        }

        private static List<string> ReadStrings(JsonElement parent, string name)
        {
            if (!parent.TryGetProperty(name, out var array) || array.ValueKind != JsonValueKind.Array)
            {
                return new List<string>();
            }

            return array.EnumerateArray().Select(item => item.GetString() ?? string.Empty).ToList();
        }

        private static HashSet<string> Flatten(IReadOnlyDictionary<string, DriftEntry> drift)
        {
            var lines = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (language, entry) in drift)
            {
                foreach (var key in entry.Missing)
                {
                    lines.Add($"{language} missing {key}");
                }

                foreach (var key in entry.Extra)
                {
                    lines.Add($"{language} extra {key}");
                }
            }

            return lines;
        }
    }
}
