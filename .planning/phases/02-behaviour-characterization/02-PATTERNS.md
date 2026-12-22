# Phase 2: Behaviour Characterization - Pattern Map

**Mapped:** 2026-12-22
**Files analyzed:** 27 (new/modified, plus 1 production fix)
**Analogs found:** 27 / 27 (test-side analogs are Phase 1 files; production-side expectations come from 02-RESEARCH.md catalogue)

All analogs below are git-tracked (`git ls-files Stardrop.Tests` verified). No gitignored mirror paths are used.

## File Classification

| New/Modified File | Role | Data Flow | Closest Analog | Match Quality |
|-------------------|------|-----------|----------------|---------------|
| `Stardrop.Tests/Infrastructure/LegacyStatics.cs` | test-infra (collection + scope + base) | lifecycle / snapshot-restore | `Stardrop.Tests/Infrastructure/TempDirectory.cs` | role-match (IDisposable owner) |
| `Stardrop.Tests/Infrastructure/PersistedJson.cs` | test-infra (options mirror) | transform | `Stardrop.Tests/Infrastructure/Traits.cs` | role-match (static const holder) |
| `Stardrop.Tests/Infrastructure/Fixtures.cs` | test-infra (loader) | file-I/O | `Stardrop.Tests/Infrastructure/TempDirectory.cs` | partial |
| `Stardrop.Tests/Infrastructure/CultureScope.cs` | test-infra (IDisposable scope) | lifecycle | `Stardrop.Tests/Infrastructure/TempDirectory.cs` | role-match |
| `Stardrop.Tests/Fixtures/**` (persisted/manifests/i18n baseline) | fixture data | file-I/O | none (new) | no analog |
| `Stardrop.Tests/Stardrop.Tests.csproj` (modify) | config | n/a | itself | exact |
| `.gitattributes` (modify) | config | n/a | itself (line 2 `* text=auto`) | exact |
| `Stardrop.Tests/PathingPureTests.cs` | test (pure, parallel) | transform | `Stardrop.Tests/EnumParserTests.cs` | exact |
| `Stardrop.Tests/PathingLegacyTests.cs` | test (LegacyStatics) | file-I/O | `Stardrop.Tests/TempDirectoryTests.cs` | role-match |
| `Stardrop.Tests/ToolkitTests.cs` | test (pure) | transform | `EnumParserTests.cs` | exact |
| `Stardrop.Tests/ToolkitLegacyTests.cs` | test (LegacyStatics) | file-I/O | `TempDirectoryTests.cs` | role-match |
| `Stardrop.Tests/ManifestParserTests.cs` | test (pure + zip) | transform | `EnumParserTests.cs` (+ RESEARCH Code Examples) | exact |
| `Stardrop.Tests/NxmLinkTests.cs` | test (pure) | transform | `EnumParserTests.cs` | exact |
| `Stardrop.Tests/JsonConverterTests.cs` | test (pure) | transform | `EnumParserTests.cs` | exact |
| `Stardrop.Tests/VersionComparisonTests.cs` | test (pure + legacy split) | transform | `EnumParserTests.cs` | exact |
| `Stardrop.Tests/SettingsPersistenceTests.cs` | test (fixtures) | CRUD/serialize | `EnumParserTests.cs` | role-match |
| `Stardrop.Tests/ClientDataPersistenceTests.cs` | test (fixtures) | serialize | same | role-match |
| `Stardrop.Tests/ProfilePersistenceTests.cs` | test (fixtures) | serialize | same | role-match |
| `Stardrop.Tests/CachePersistenceTests.cs` | test (fixtures) | serialize | same | role-match |
| `Stardrop.Tests/TranslationParityTests.cs` | test (file scan + baseline) | file-I/O | `Stardrop.Tests/MetaTests.cs` (scan-and-report-offenders) | role-match |
| `Stardrop.Tests/LegacyStaticsMetaTests.cs` | meta-test (reflection) | reflection | `Stardrop.Tests/MetaTests.cs` | exact |
| `Stardrop/Utilities/Internal/ManifestParser.cs` (modify, FIX-01) | utility | transform | itself, lines 23-35 | exact |

## Pattern Assignments

### Conventions common to every new test file (copy from `EnumParserTests.cs`, lines 1-10)

```csharp
using Stardrop.Models.Data.Enums;
using Stardrop.Tests.Infrastructure;
using Stardrop.Utilities.Internal;
using Xunit;

namespace Stardrop.Tests
{
    [Trait(Traits.Category, Traits.Unit)]
    public class EnumParserTests
    {
```

- Block-scoped namespace `Stardrop.Tests`, Allman braces, 4 spaces, `public class` (xUnit v2 needs public test classes), `using` sorted, `[Trait(Traits.Category, Traits.Unit)]` on every class (MetaTests fails otherwise; it also walks base types, so a trait on the abstract `LegacyStaticsTestBase` would cover derived classes, but put it on each concrete class anyway).
- Naming `Method_Scenario_ExpectedResult`; section banners `// --- heading ---` (EnumParserTests lines 11, 20, 30).
- `[Theory]` + `[InlineData(...)]` stacked, expected value as last parameter (lines 22-28):

```csharp
[Theory]
[InlineData(NexusServers.NexusCDN, "Nexus CDN")]
[InlineData(NexusServers.LosAngeles, "Los Angeles")]
public void GetDescription_NexusServers_WithDescription_ReturnsAttributeText(NexusServers server, string expected)
{
    Assert.Equal(expected, server.GetDescription());
}
```

- Plain xUnit `Assert` only. Helpers in `Stardrop.Tests.Infrastructure` are `internal`; a public test class must not expose internal types in public member signatures (CS0050/CS0053), so keep helper-typed members `internal`/`private`.

---

### `Stardrop.Tests/Infrastructure/LegacyStatics.cs` (test-infra, snapshot/restore lifecycle)

**Analog:** `Stardrop.Tests/Infrastructure/TempDirectory.cs`; full class body is specified in 02-RESEARCH.md "Pattern 1" (compiled and run green there). Use that code verbatim; the analog supplies house style.

**Class shape to copy** (TempDirectory.cs lines 1-21, `internal sealed`, usings, `_disposed` flag):
```csharp
using System;
using System.IO;
using System.Threading;

namespace Stardrop.Tests.Infrastructure
{
    internal sealed class TempDirectory : IDisposable
    {
        public const string Prefix = "stardrop-tests-";
        public const string SentinelFileName = ".stardrop-test-root";

        private bool _disposed;

        public string Root { get; }

        public TempDirectory()
        {
            Root = Directory.CreateTempSubdirectory(Prefix).FullName;
            File.WriteAllText(Path.Combine(Root, SentinelFileName), "created by Stardrop.Tests");
        }
```

**Idempotent Dispose pattern** (lines 57-65):
```csharp
public void Dispose()
{
    if (_disposed)
    {
        return;
    }

    _disposed = true;
```
Scope `Dispose` must: `Program.helper?.DisableTracing()` first, restore statics, then `Temp.Dispose()` (retry-on-IOException already lives in TempDirectory lines 71-88, do not duplicate).

**Temp API the scope/tests use:** `Temp.Root`, `Temp.CreateDirectory("Mods")` (returns full path, guarded by `PathGuard.EnsureInside`), `Temp.WriteFile(relative, contents)` (lines 34-45), `Temp.Resolve(...)`.

**Static targets to snapshot/restore** (source lines): `Program.cs:29-31` (`helper`, `settings`, `translation`), `Pathing.cs:14-16` (`defaultGamePath`, `defaultModPath`, `defaultHomePath`); `Pathing.SetHomePath(home)` sets `defaultHomePath = Path.Combine(homePath, "Stardrop", "Data")` (Pathing.cs:18-20).

**Required xUnit wiring:**
- `[CollectionDefinition(Name, DisableParallelization = true)] public sealed class LegacyStaticsCollectionDefinition { }`
- `[Collection(Name)] public abstract class LegacyStaticsTestBase : IDisposable`
- Derived: `[Trait(Traits.Category, Traits.Unit)] public class PathingLegacyTests : LegacyStaticsTestBase`
- Tripwire `Interlocked.Exchange(ref _active, 1)` in scope ctor (RESEARCH Pattern 1).

---

### `Stardrop.Tests/Infrastructure/PersistedJson.cs` (options mirror)

**Analog:** `Stardrop.Tests/Infrastructure/Traits.cs` (static constants holder, `internal static class`, block namespace).
```csharp
namespace Stardrop.Tests.Infrastructure
{
    internal static class Traits
    {
        public const string Category = "Category";
```
Expose `internal static readonly JsonSerializerOptions Read/Write/Collection/Manifest`. Values and production citations: RESEARCH Pattern 2 table (`Read = AllowTrailingCommas`, `Write = WriteIndented`, `Collection = WriteIndented + PropertyNameCaseInsensitive`, `Manifest = AllowTrailingCommas + ReadCommentHandling.Skip + PropertyNameCaseInsensitive`, the last copied from `ManifestParser.cs:27`). One comment per option naming production file:line. Beware `JsonSerializerOptions` instances become immutable after first use; that is fine for shared static readonly.

---

### `Stardrop.Tests/Infrastructure/Fixtures.cs` and `CultureScope.cs`

**Analog:** `TempDirectory.cs` (internal sealed IDisposable; `CultureScope` saves `CultureInfo.CurrentCulture/CurrentUICulture`, sets `InvariantCulture`, restores in idempotent `Dispose`). `Fixtures` is `internal static class` with `ReadText(string rel)`/`ReadBytes(string rel)` rooted at `Path.Combine(AppContext.BaseDirectory, "Fixtures", rel)`; may route traversal checks through `PathGuard.EnsureInside(root, candidate)` (PathGuard.cs line 10) to keep the "no path outside root" invariant. Fixtures are read-only, so they do not need `TempDirectory`.

---

### `Stardrop.Tests/Stardrop.Tests.csproj` (modify)

**Analog:** itself (lines 26-28 ItemGroup style). Add one item (RESEARCH structure note):
```xml
<ItemGroup>
  <None Update="Fixtures\**" CopyToOutputDirectory="PreserveNewest" />
</ItemGroup>
```
`Update`, not `Include` (SDK already globs them as `None`). Do NOT add a coverage `Threshold` (lines 10-17 stay as is; gate is Phase 8). No new PackageReference.

### `.gitattributes` (modify)

Root file has `*    text=auto` (line 2). Append `Stardrop.Tests/Fixtures/** -text` so BOM/CRLF fixtures are not normalised.

---

### `Stardrop.Tests/PathingPureTests.cs`, `ToolkitTests.cs`, `NxmLinkTests.cs`, `JsonConverterTests.cs`, `VersionComparisonTests.cs` (pure, parallel)

**Analog:** `EnumParserTests.cs` (above). Parallel (no collection attribute), must not touch `Program.*` / `Pathing.default*`.

Expected values: 02-RESEARCH.md sections B, E, F, G (Theory rows ready to transcribe). Production entry points verified:
- `Pathing.GetSafePathSegment(string? name, char replacement = '_')` Pathing.cs:186; `GetSafeDestinationPath(string, string?)` :222; `IsSamePath(string?, string?)` :291; `IsSameOrUnder` ~:309.
- `NexusClient.TryParseModNxmLink(string link, out string domainName, out int modId, out int fileId)` NexusClient.cs:360; `NexusClient.NxmModPattern` internal const :105; `NXM.CalculatePurpose(NXM)` NXM.cs:23-.
- Converters in `Stardrop/Models/Nexus/Converters/` (`FlexibleEnumConverter.cs`, `FlexibleNumberConverter.cs`) and `Stardrop/Models/SMAPI/Converters/` (`BooleanConverter.cs`, `BooleanConverterAssumeTrue.cs`, `ModKeyConverter.cs`).

Rules: platform-dependent expectations built from `Path.GetInvalidFileNameChars()`/`Path.DirectorySeparatorChar`; `GetSafeDestinationPath` tests use a real `TempDirectory` root (declare `: IDisposable`, copy the `private readonly TempDirectory _temp = new TempDirectory(); public void Dispose() { _temp.Dispose(); }` shape from TempDirectoryTests.cs lines 11-18). Assert exception types only (`Assert.Throws<JsonException>`, `Assert.ThrowsAny<ArgumentException>`), never messages. Do not pin the out-of-range double casts (RESEARCH F "Do not pin").

---

### `Stardrop.Tests/PathingLegacyTests.cs`, `ToolkitLegacyTests.cs` and the `Mod`-based part of `VersionComparisonTests.cs`

**Analog:** `TempDirectoryTests.cs` (IDisposable temp owner, lines 10-27) combined with `LegacyStaticsTestBase`:
```csharp
[Trait(Traits.Category, Traits.Unit)]
public class PathingLegacyTests : LegacyStaticsTestBase
{
    [Fact]
    public void GetSettingsPath_AfterSetHomePath_IsUnderTempHome()
    {
        Assert.Equal(Temp.Resolve("Stardrop", "Data", "Settings.json"), Pathing.GetSettingsPath()); // name per Pathing.cs
    }
}
```
(Verify the exact `Pathing.Get*` method names at Pathing.cs:44-127 before writing; the scope already called `SetHomePath(Temp.Root)`.) Rule: any test reaching `Program.helper.Log` (Mod ctor, `Toolkit.GetFileChecksum` failure path, `CollectionCache`, `Translation.LoadTranslations`) derives from the base. Wrap culture-sensitive `Toolkit.ToHumanReadableSize` in `using var _ = new CultureScope();`.

---

### `Stardrop.Tests/ManifestParserTests.cs` (pin, then flip) and `Stardrop/Utilities/Internal/ManifestParser.cs` (FIX-01)

**Test analog:** `EnumParserTests.cs` plus RESEARCH "Code Examples" (lines 488-532 of 02-RESEARCH.md): `[MemberData]` `TheoryData<string>` of unparseable manifests, and the in-memory zip + `SharpCompress.Archives.ArchiveFactory.OpenArchive(ms)` recipe for `GetDataAsync` (BOM, UTF-16 LE, `nope`).

Pin commit naming: `GetData_<Scenario>_PinnedThrowsJsonException` with `// PIN: current behaviour, see FIX-01. Flipped in the fix commit.`

**Production fix target** (`ManifestParser.cs` lines 23-35, file starts with UTF-8 BOM, preserve it; Allman; no logging, static class has none):
```csharp
public static Manifest? GetData(string manifestText)
{
    try
    {
        return JsonSerializer.Deserialize<Manifest>(manifestText, new JsonSerializerOptions() { AllowTrailingCommas = true, ReadCommentHandling = JsonCommentHandling.Skip, PropertyNameCaseInsensitive = true });
    }
    catch (JsonException)
    {
        // Attempt to parse out illegal JSON characters, ...
        manifestText = manifestText.Replace("\r", String.Empty).Replace("\n", String.Empty);
        return JsonSerializer.Deserialize<Manifest>(manifestText, new JsonSerializerOptions() { ... same ... });   // <- line 33: wrap in try/catch (JsonException) { return null; }
    }
}
```
Two commits: `test(02): pin ManifestParser behaviour on malformed manifests`, then `fix(02): ManifestParser returns null instead of throwing on unparseable manifest (FIX-01)` which edits line 33 AND renames/flips the tests to `..._ReturnsNull` with `Assert.Null`.

---

### `Stardrop.Tests/SettingsPersistenceTests.cs`, `ClientDataPersistenceTests.cs`, `ProfilePersistenceTests.cs`, `CachePersistenceTests.cs` (TEST-03)

**Analog:** `EnumParserTests.cs` structure (Theory per fixture) + RESEARCH "Persisted load outcome as a [Theory] over fixtures" (lines 534-552 of 02-RESEARCH.md):
```csharp
var settings = JsonSerializer.Deserialize<Settings>(Fixtures.ReadText($"Persisted/{fixture}"), PersistedJson.Read);
Assert.NotNull(settings);
```
Pin wrong behaviour with a `// PIN: wrong, owned by NULL-02 (Phase 5)` comment. Expected outcomes: RESEARCH section I. Types under test: `Stardrop/Models/Settings.cs` (tracked), plus `ClientData`, `Profile`, `ProfileExternal`, `UpdateCache`, `ModKeyInfo`, `NXM`, `PairedKeys`, `CollectionInstall`. Byte-exact cases (BOM, CRLF, empty file, literal `null`) built from bytes in code. Fake secrets only (`"AQID"`). Dispose every `JsonDocument`. Pure and parallel (no statics).

---

### `Stardrop.Tests/TranslationParityTests.cs` (TEST-02)

**Analog:** `MetaTests.cs` lines 14-30, the "scan everything, collect offenders, single `Assert.True(offenders.Count == 0, message)`" shape:
```csharp
var offenders = testMethods
    .Where(method => !GetCategoryValues(method).Any(value => value == Traits.Unit || value == Traits.Integration))
    .Select(method => $"{method.DeclaringType?.FullName}.{method.Name}")
    .ToList();

Assert.True(offenders.Count == 0, $"Tests without a Category trait of Unit or Integration: {string.Join(", ", offenders)}");
```
Also copy its `Assert.NotEmpty(...)` guard (line 22) so an empty glob cannot pass vacuously. Use `JsonDocument` key enumeration (RESEARCH Pattern 4 snippet; options `AllowTrailingCommas`, `CommentHandling = Skip`), i18n files from `AppContext.BaseDirectory/i18n/*.json` (copied by the existing `<Content Include="i18n\*">` in Stardrop.csproj, so confirm the test output actually contains them, else add a `Content`/link in the test csproj). Baseline: `Fixtures/i18n/parity-baseline.json` shape `{ "de": { "missing": [..], "extra": [..] } }`; fail on new drift AND on stale baseline entries; failure message prints a pasteable JSON snippet; regeneration only when `STARDROP_UPDATE_I18N_BASELINE=1`. Strict invariants with no baseline: parses, object root, string and non-empty values, no duplicate or case-variant keys.

---

### `Stardrop.Tests/LegacyStaticsMetaTests.cs` (TINF-05 guard)

**Analog:** `MetaTests.cs` (reflection over `typeof(...).Assembly`, lines 16-20 and `GetCategoryValues` helper using `GetCustomAttributesData()` because xUnit v2 `TraitAttribute` hides its fields, lines 41-54). Assertions:
1. The `CollectionDefinition` for `"LegacyStatics"` has `DisableParallelization == true` (read via `CustomAttributeData` named arguments or `CollectionDefinitionAttribute`).
2. No `[assembly: CollectionBehavior(DisableTestParallelization = true)]` exists (`Assembly.GetCustomAttributesData()`).
3. Optionally: every test class whose base chain reaches `LegacyStaticsTestBase` carries the collection (inherited, trivially true) and any class referencing `Program.settings` is in it (hard to detect; skip).

Remember `MetaTests` line 19 only matches methods with `FactAttribute` (inherit true, so `[Theory]` counts); new tests need the class-level Trait.

---

## Shared Patterns

### Test class header and trait
**Source:** `Stardrop.Tests/EnumParserTests.cs` lines 6-10, `Stardrop.Tests/Infrastructure/Traits.cs`
**Apply to:** every new test class. Missing trait fails `MetaTests.AllTestMethods_HaveUnitOrIntegrationCategoryTrait`.

### Temp filesystem
**Source:** `TempDirectory.cs` (public API lines 14-55), `PathGuard.EnsureInside` (PathGuard.cs:10-39)
**Apply to:** anything writing files (`GetSafeDestinationPath`, `GetFileChecksum`, LegacyStatics scope). Never write outside `Temp.Root`; use `Temp.WriteFile/CreateDirectory/Resolve`. Dispose in `Dispose()`.

### IDisposable fixture on a test class
**Source:** `TempDirectoryTests.cs` lines 11-18
```csharp
public sealed class TempDirectoryTests : IDisposable
{
    private readonly TempDirectory _temp = new TempDirectory();

    public void Dispose()
    {
        _temp.Dispose();
    }
```

### Reflection-based meta guard
**Source:** `MetaTests.cs` lines 14-30 and 41-54
**Apply to:** `LegacyStaticsMetaTests`, `TranslationParityTests` (offender-list failure message).

### Production-code edit rules (only FIX-01 touches production)
Keep UTF-8 BOM, Allman braces, `is null`, no new refactors in the fix commit. Pin commit and fix commit are separate; the test flips in the fix commit.

### Platform and runtime independence
Build expectations from `Path.GetInvalidFileNameChars()` / `Path.DirectorySeparatorChar`; use `CultureScope`; avoid message assertions; avoid `Local`-kind `DateTime`; skip the out-of-range double-cast cases (.NET 8 vs 9+ differ).

## No Analog Found

| File | Role | Data Flow | Reason |
|------|------|-----------|--------|
| `Stardrop.Tests/Fixtures/Persisted/*.json`, `Manifests/*`, `i18n/parity-baseline.json` | fixture data | file-I/O | No fixtures exist in Phase 1; derive older-release shapes with `git show <tag>:Stardrop/<file>` (RESEARCH section I table), fake secrets only |
| `LegacyStaticsCollectionDefinition` / `[Collection]` wiring | xUnit collection | n/a | Phase 1 has no collections; use RESEARCH Pattern 1 (probe-verified) |
| In-memory zip driver for `GetDataAsync` | test helper | stream | No archive tests exist; use RESEARCH Code Examples (`System.IO.Compression` + `ArchiveFactory.OpenArchive`) |

## Metadata

**Analog search scope:** `Stardrop.Tests/` (all 9 tracked files), `Stardrop/Utilities/Internal/ManifestParser.cs`, `Stardrop/Utilities/Pathing.cs` (statics, signatures), `Stardrop/Utilities/External/NexusClient.cs` and `Stardrop/Models/Nexus/Web/NXM.cs` (signatures), converter directories
**Files scanned:** about 14 read, 6 grep'd
**Pattern extraction date:** 2026-12-22
**Caveat:** RESEARCH.md lines 452-704 (pitfalls, validation, open questions) were only partially read; Pitfall and Open Question 1 detail not re-extracted here. Confirm exact `Pathing.Get*` method names against Pathing.cs:44-127 when writing plans.
