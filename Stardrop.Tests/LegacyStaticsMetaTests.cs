using Stardrop.Tests.Infrastructure;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Xunit;

namespace Stardrop.Tests
{
    /// <summary>
    /// Keeps TINF-05 true: tests that reach the app's process-wide statics run in the serial LegacyStatics
    /// collection, and nothing else opts out of parallelism. Reads reflection data and source files only.
    /// </summary>
    [Trait(Traits.Category, Traits.Unit)]
    public sealed class LegacyStaticsMetaTests
    {
        private const string ProjectFileName = "Stardrop.Tests.csproj";

        // Dots are escaped so this file's own text can never match the pattern.
        private static readonly Regex _legacyStaticReference = new Regex(
            @"Program\.(helper|settings|translation)\b"
            + @"|new\s+Helper\("
            + @"|new\s+Mod\("
            + @"|Pathing\.(default|Set|Get(Log|Settings|Profiles|SelectedMods|Smapi|Cache|Version|Key|Data|Notion|Links|Nexus|Thumbnails|Collection|DefaultCollections))"
            + @"|Toolkit\.ToHumanReadableSize"
            + @"|CollectionCache\."
            + @"|\.LoadTranslations\(",
            RegexOptions.Compiled);

        private static Assembly TestAssembly => typeof(LegacyStaticsMetaTests).Assembly;

        [Fact]
        public void LegacyStaticsCollection_DisablesParallelization()
        {
            var definition = GetCollectionDefinitions()
                .SingleOrDefault(item => item.Name == LegacyStaticsCollection.Name);

            Assert.NotNull(definition.Type);
            Assert.True(definition.DisablesParallelization, "The LegacyStatics collection definition must set DisableParallelization = true.");
        }

        [Fact]
        public void OnlyLegacyStaticsCollection_DisablesParallelization()
        {
            var disabling = GetCollectionDefinitions()
                .Where(item => item.DisablesParallelization)
                .Select(item => item.Name)
                .ToList();

            Assert.Equal(new[] { LegacyStaticsCollection.Name }, disabling);
        }

        [Fact]
        public void Assembly_HasNoCollectionBehaviorAttribute()
        {
            var offenders = TestAssembly.GetCustomAttributesData()
                .Where(data => data.AttributeType == typeof(CollectionBehaviorAttribute))
                .ToList();

            Assert.True(offenders.Count == 0, "An assembly-level CollectionBehavior attribute changes parallelism for the whole suite; use the LegacyStatics collection instead.");
        }

        [Fact]
        public void CollectionAttribute_IsUsedOnlyForLegacyStatics()
        {
            var offenders = new List<string>();
            foreach (var type in TestAssembly.GetTypes())
            {
                foreach (var name in GetCollectionNames(type))
                {
                    if (name != LegacyStaticsCollection.Name)
                    {
                        offenders.Add($"{type.FullName} -> {name ?? "(non-string argument)"}");
                    }
                }
            }

            Assert.True(offenders.Count == 0, $"Classes outside the LegacyStatics collection carry a Collection attribute: {string.Join(", ", offenders)}");
        }

        [Fact]
        public void LegacyStaticsTestBase_DerivedClasses_ResolveToLegacyStaticsCollection()
        {
            var derived = TestAssembly.GetTypes()
                .Where(type => !type.IsAbstract && typeof(LegacyStaticsTestBase).IsAssignableFrom(type))
                .ToList();

            Assert.NotEmpty(derived);

            var offenders = derived
                .Where(type => !GetCollectionNames(type).Contains(LegacyStaticsCollection.Name))
                .Select(type => type.FullName)
                .ToList();

            Assert.True(offenders.Count == 0, $"Classes deriving LegacyStaticsTestBase that do not resolve to the LegacyStatics collection: {string.Join(", ", offenders)}");
        }

        [Fact]
        public void TestSources_ReachingLegacyStatics_AreInLegacyStaticsCollection()
        {
            var projectDirectory = FindProjectDirectory();
            Assert.True(projectDirectory is not null, $"Could not find {ProjectFileName} walking up from {AppContext.BaseDirectory}.");

            var scanned = Directory.EnumerateFiles(projectDirectory, "*.cs", SearchOption.AllDirectories)
                .Select(path => Path.GetRelativePath(projectDirectory, path).Replace('\\', '/'))
                .Where(relative => !relative.Split('/').Any(segment => segment == "bin" || segment == "obj"))
                .Where(relative => relative != "Infrastructure/LegacyStaticsScope.cs" && relative != "LegacyStaticsMetaTests.cs")
                .ToList();

            Assert.NotEmpty(scanned);

            var matching = scanned
                .Where(relative => ReachesLegacyStatic(File.ReadAllText(Path.Combine(projectDirectory, relative))))
                .ToList();

            Assert.Contains("PathingLegacyTests.cs", matching);

            var offenders = matching
                .Where(relative => !IsInLegacyStaticsCollection(File.ReadAllText(Path.Combine(projectDirectory, relative))))
                .ToList();

            Assert.True(
                offenders.Count == 0,
                $"Test sources reaching Program/Pathing statics must derive LegacyStaticsTestBase or carry the LegacyStatics collection attribute: {string.Join(", ", offenders)}");
        }

        private static bool ReachesLegacyStatic(string source)
        {
            foreach (var line in source.Split('\n'))
            {
                var trimmed = line.Trim();
                if (trimmed.StartsWith("//") || trimmed.StartsWith("/*") || trimmed.StartsWith("*"))
                {
                    continue;
                }

                if (_legacyStaticReference.IsMatch(trimmed))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsInLegacyStaticsCollection(string source)
        {
            return source.Contains("LegacyStaticsTestBase") || source.Contains("[Collection(LegacyStaticsCollection.Name)]");
        }

        private static string? FindProjectDirectory()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null)
            {
                if (File.Exists(Path.Combine(directory.FullName, ProjectFileName)))
                {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }

            return null;
        }

        private static List<(Type? Type, string? Name, bool DisablesParallelization)> GetCollectionDefinitions()
        {
            var definitions = new List<(Type? Type, string? Name, bool DisablesParallelization)>();
            foreach (var type in TestAssembly.GetTypes())
            {
                foreach (var data in type.GetCustomAttributesData().Where(item => item.AttributeType == typeof(CollectionDefinitionAttribute)))
                {
                    var name = data.ConstructorArguments.Count > 0 ? data.ConstructorArguments[0].Value as string : null;
                    var disables = data.NamedArguments.Any(argument => argument.MemberName == nameof(CollectionDefinitionAttribute.DisableParallelization) && argument.TypedValue.Value is true);
                    definitions.Add((type, name, disables));
                }
            }

            return definitions;
        }

        private static List<string?> GetCollectionNames(Type type)
        {
            // xUnit v2 attributes expose no readable name, so read the constructor arguments and walk the base types
            // for the inherited attribute.
            var names = new List<string?>();
            for (var current = type; current is not null; current = current.BaseType)
            {
                foreach (var data in current.GetCustomAttributesData().Where(item => item.AttributeType == typeof(CollectionAttribute)))
                {
                    names.Add(data.ConstructorArguments.Count > 0 ? data.ConstructorArguments[0].Value as string : null);
                }
            }

            return names;
        }
    }
}
