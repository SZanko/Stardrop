# Phase 2: Behaviour Characterization - Research

**Researched:** 2026-12-22
**Domain:** Characterization (golden-master) testing of a .NET 8 / xUnit 2.9.3 codebase with process-wide statics; JSON wire-format pinning; i18n key parity
**Confidence:** HIGH for behaviour catalogue and test-infrastructure pattern (both probed by running code this session); MEDIUM for Rider behaviour and for the .NET 8 runtime (only the .NET 10 runtime was available locally)

<user_constraints>
## User Constraints (from CONTEXT.md)

No CONTEXT.md exists for this phase. The user chose to continue without `/gsd-discuss-phase`. The constraints below therefore come from REQUIREMENTS.md, ROADMAP.md (Phase 2), STATE.md and `.claude/CLAUDE.md`, and are treated as locked.

### Locked Decisions
- Phase 2 requirement IDs: TEST-01, TEST-02, TEST-03, TINF-05 (REQUIREMENTS.md, ROADMAP.md).
- xUnit 2.9.3 (not v3), `coverlet.msbuild` only, xUnit `Assert` only (no FluentAssertions), hand-written fakes by default, real temp directories (no `System.IO.Abstractions`), no live-API tests (STATE.md / REQUIREMENTS.md "Out of Scope").
- Stay on `net8.0` + Avalonia 0.10.22; no user-visible behaviour change except deliberate bug fixes uncovered by tests (CLAUDE.md Constraints).
- Pin -> extract -> fix convention (EXTR-08) and FIX-01: a bug is fixed in its own commit, and the test flips from pinned-buggy to correct in that commit.
- Tests must pass on a Linux runner and must not assume Windows paths or the registry.
- Coverage gate is report-only until Phase 8 (CI-03); do not add a threshold in this phase.

### Claude's Discretion
- Everything not listed above: file/class layout of the new tests, fixture naming, how the i18n parity test treats today's drift (see Open Question 1), and which extra pure utilities (`JsonTools.Merge`, `Toolkit.TryGetWebAddress`/`IsFromSite`, `SimpleObscure`) are pinned as coverage top-ups.

### Deferred Ideas (OUT OF SCOPE)
- Seams (`ILogger`, `ISettingsAccessor`, `IAppPaths`, ...) - Phase 3. Tests here must reach the legacy statics directly.
- Collections logic (`CollectionReferenceMatcher`, update plans, `CollectionCache` as a store) - Phase 4; Phase 5 owns stores, HTTP clients and the settings-reset / un-awaited NXM write fixes.
- Single version comparer (EXTR-07) and Try-pattern lookups - Phase 6. Phase 2 only pins today's comparison behaviour at the existing call sites.
- Making the 60% coverage gate blocking (Phase 8).
</user_constraints>

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|------------------|
| TEST-01 | Pure utilities covered: `Pathing` pure functions, `ManifestParser` (BOM, comments, trailing commas), NXM link parsing, `EnumParser`, JSON converters, checksum, version comparison | "Observed Behaviour Catalogue" sections A-G list every input/outcome pair already probed; "Test Seams per Target" says which targets are pure (parallel) and which need `LegacyStatics` |
| TEST-02 | Every `i18n/*.json` has the same keys as `default.json` | Section H: current drift measured (2,801 missing / 20 extra keys across 16 files), parity-with-baseline design, strict invariants that already hold |
| TEST-03 | Every persisted type round-trips and loads safely from fixtures with explicit nulls, missing keys and older-release shapes | Section I: exact options used by every production load/save site, release-shape matrix derived from git tags, observed outcomes for `{}`, `null`, explicit nulls, wrong types |
| TINF-05 | Tests that touch legacy statics run in a serial `LegacyStatics` collection; all others in parallel | "Pattern 1": `[CollectionDefinition(..., DisableParallelization = true)]` + inherited `[Collection]` on an abstract base, both proven by experiment; scope that snapshots/restores statics |
</phase_requirements>

## Summary

Phase 2 adds only test code, fixtures and one small production fix. No new NuGet package is needed: the Phase 1 stack (xUnit 2.9.3, Test SDK 18.13.0, runner 3.1.5, coverlet.msbuild 10.1.1) is enough, and archive fixtures can be built with in-box `System.IO.Compression`, which SharpCompress reads (probe-verified). Every production type in the success criteria is reachable through `InternalsVisibleTo`, and most of them are pure. The ones that are not pure fall into one pattern: they read `Program.settings`, `Program.translation`, `Program.helper` or the `Pathing.default*` fields. In a test process `Program.helper` is `null` and `Pathing.defaultHomePath` is `null`, so a forgotten scope fails closed with `NullReferenceException` or `ArgumentNullException` rather than touching a real user folder (verified).

Three findings change how the plan must be written. (1) **i18n parity is nowhere near true today**: 16 of 16 non-default files differ from `default.json` (2,801 keys missing in total, 20 stale extra keys), so a literal "fail whenever any key differs" test would go red on day one. The recommended design is a committed per-language baseline that ratchets: new drift fails, a filled gap forces the baseline entry to be removed. This needs user confirmation (Open Question 1). (2) **The `ManifestParser` fallback bug is wider than the roadmap wording suggests**: any manifest text that is malformed, empty, whitespace-only, non-object or carries a stray U+FEFF throws `JsonException` out of `GetData`/`GetDataAsync` instead of returning `null`, although the return type is `Manifest?` and every caller already handles `null`. (3) **Some outputs are environment-dependent** and must be pinned carefully: `Toolkit.ToHumanReadableSize` uses the current culture (German here: `"1,00"`), `DateTime` values with an offset convert to local time, `WriteIndented` uses `Environment.NewLine`, and the double-to-long casts inside `FlexibleNumberReader` differ between .NET 8 and .NET 9+.

**Primary recommendation:** Build a `LegacyStatics` collection first (abstract base class carrying `[Collection]`, definition with `DisableParallelization = true`, per-test scope that owns a `TempDirectory`, a real `Helper` and restores every static), then write golden-master `[Theory]` tests whose expected values come from the catalogue below; commit the `ManifestParser` pin and its fix as two separate commits.

## Project Constraints (from CLAUDE.md)

- Block-scoped `namespace Stardrop.X { ... }` and Allman braces in `.cs` files; `_camelCase` private fields; `is null` / `is not null`; no `String.Format` in new code; UTF-8 BOM preserved on files that have one (the production files edited in the fix commit have one: `ManifestParser.cs` starts with `EF BB BF`).
- Production non-UI logic belongs in `Stardrop/Utilities/Internal/` as `internal` types; tests access it through `InternalsVisibleTo("Stardrop.Tests")` (already in `Stardrop.csproj`).
- Test conventions (TESTING.md, Phase 1): flat test classes in namespace `Stardrop.Tests`, helpers in `Stardrop.Tests/Infrastructure/`, `Method_Scenario_ExpectedResult` names, `[Trait(Traits.Category, Traits.Unit)]` on every class (a MetaTest fails otherwise), xUnit `Assert` only, hand-written fakes.
- `Program.helper.Log(...)` is the production logging call; tests must never rely on it being non-null outside a `LegacyStatics` scope.
- All file changes go through a GSD workflow command (`/gsd-execute-phase`), not ad-hoc edits.
- Project skills (`.agents/skills/`): `migrate-xunit-to-xunit-v3` and the others are not applicable (xUnit v3 is out of scope); no skill changes this plan.

## Architectural Responsibility Map

This phase has no UI/server tiers. The "tiers" that matter are the test tiers, because they decide parallel versus serial execution.

| Capability | Primary Tier | Secondary Tier | Rationale |
|------------|-------------|----------------|-----------|
| Pure utility pinning (`Pathing` sanitizers, `IsSamePath`, `GetSafeDestinationPath`, converters, NXM regex, `EnumParser`, `ManifestParser`, `Toolkit` URL helpers, `GameDetails.HasSMAPIUpdated`, `ChangelogWindowViewModel.SortNewestFirst`) | Parallel unit tests | none | No statics read, so they stay in the default per-class collections and run in parallel |
| Static-dependent behaviour (`Pathing.Get*Path`, `GetCollectionSourceId`, `Mod` constructor and version members, `Toolkit.GetFileChecksum` failure path, `CollectionCache`) | `LegacyStatics` serial collection | `TempDirectory` | Reads/writes `Program.*` and `Pathing.default*`; must run alone, with statics restored afterwards |
| Wire-format pinning (`Settings`, `ClientData`, `Profile`, `ProfileExternal`, `UpdateCache`, `Keys.json`, `Links.json`, `PairedKeys`, `CollectionInstall`) | Parallel unit tests over committed fixtures | `PersistedJson` options mirror | Pure `JsonSerializer` calls with the exact production options; no statics |
| i18n key parity | Parallel unit test over the shipped `i18n/*.json` | committed baseline fixture | Files are copied to the test output by the existing `Content` item |
| Pin-then-fix of `ManifestParser` | Parallel unit test + one production edit | git history | Two commits: pin, then fix with the test flipped |

## Standard Stack

### Core (all already present, no change)
| Library | Version | Purpose | Why Standard |
|---------|---------|---------|--------------|
| xunit | 2.9.3 | Tests, `[Theory]`, collections | Chosen in Phase 1; v3 is out of scope. `[VERIFIED: Stardrop.Tests/Stardrop.Tests.csproj]` |
| Microsoft.NET.Test.Sdk | 18.13.0 | Test host | `[VERIFIED: Stardrop.Tests/Stardrop.Tests.csproj]` |
| xunit.runner.visualstudio | 3.1.5 | `dotnet test` / Rider discovery | `[VERIFIED: Stardrop.Tests/Stardrop.Tests.csproj]` |
| coverlet.msbuild | 10.1.1 | Coverage (report-only) | `[VERIFIED: Stardrop.Tests/Stardrop.Tests.csproj]` |
| semver | 2.3.0 | `SemVersion` used by the code under test | `[VERIFIED: Stardrop/Stardrop.csproj]` |

### Supporting (in-box, no install)
| Library | Purpose | When to Use |
|---------|---------|-------------|
| `System.IO.Compression.ZipArchive` | Build a zip containing `manifest.json` in memory | To drive `ManifestParser.GetDataAsync(IArchiveEntry)`; SharpCompress `ArchiveFactory.OpenArchive(Stream)` reads it (probe-verified, SharpCompress 0.48.1) |
| `System.Text.Json` | Same serializer and options as production | All persisted-format tests |

### Alternatives Considered
| Instead of | Could Use | Tradeoff |
|------------|-----------|----------|
| Hand-built zip via `System.IO.Compression` | `SharpCompress.Archives.Zip.ZipArchive.Create()` | The 0.48.1 API no longer has a parameterless `Create()` (compile error CS1501 in the probe); the in-box API avoids learning it |
| Per-test `Helper` in the scope | One `Helper` per collection via `ICollectionFixture` | PITFALLS.md prefers one listener; per-test is acceptable because the collection runs alone and `DisableTracing()` removes the listener, but a collection fixture is also fine. Both give the same result |

**Installation:** none.

**Version verification:** versions above were read from the committed project files this session; no registry lookup was needed because nothing is added. `npm`/`pip`/`cargo` commands do not apply.

## Package Legitimacy Audit

No external packages are added in this phase, so the legitimacy gate (`gsd_run query package-legitimacy check`) was not run. Zip fixtures use `System.IO.Compression` (in the base class library).

| Package | Registry | Age | Downloads | Source Repo | Verdict | Disposition |
|---------|----------|-----|-----------|-------------|---------|-------------|
| (none added) | - | - | - | - | - | - |

**Packages removed due to [SLOP] verdict:** none
**Packages flagged as suspicious [SUS]:** none

## Architecture Patterns

### System Architecture Diagram

```
                       committed fixtures (Stardrop.Tests/Fixtures/**)        inline [InlineData] / MemberData
                                   |                                                  |
                                   v                                                  v
                      Fixture loader (AppContext.BaseDirectory/Fixtures)        test arguments
                                   |                                                  |
        +--------------------------+-------------------+------------------------------+
        |                          |                   |
        v                          v                   v
 PersistedJson options      ManifestParser / NXM    i18n files copied to test output
 (mirror of production      regex / converters /    (Stardrop `Content Include=i18n\*`)
  JsonSerializerOptions)    Pathing pure fns / Toolkit          |
        |                          |                            v
        v                          v                   TranslationParity: JsonDocument keys
 JsonSerializer.Deserialize   production code via IVT   vs  default.json  vs  parity baseline
 / Serialize (production      (no statics read)                 |
  types: Settings, ...)              |                          v
        |                            v                  fail on NEW missing/extra, stale baseline,
        v                    parallel test collections          duplicates, non-string values
 outcome snapshot                    (default: one collection per class)
 (Assert.Equal on members)

 Static-dependent targets (Pathing.Get*Path, Mod ctor, Toolkit failure path, CollectionCache)
        |
        v
 LegacyStaticsTestBase  --[Collection("LegacyStatics")], DisableParallelization = true-->  runs alone
        |
        v
 LegacyStaticsScope: snapshot Program.helper/settings/translation + Pathing.default*  ->  TempDirectory
        -> Pathing.SetHomePath(temp) -> new Helper(log in temp) -> test body -> restore + DisableTracing + delete temp
```

### Recommended Project Structure
```
Stardrop.Tests/
├── Infrastructure/
│   ├── Traits.cs, TempDirectory.cs, PathGuard.cs ...        # Phase 1, unchanged
│   ├── LegacyStatics.cs         # collection name const + CollectionDefinition + scope + abstract base
│   ├── PersistedJson.cs         # Read/Write/Collection/Manifest option mirrors, with production line citations
│   ├── Fixtures.cs              # ReadText/ReadBytes from AppContext.BaseDirectory/Fixtures
│   └── CultureScope.cs          # IDisposable that sets Current(UI)Culture to Invariant
├── Fixtures/
│   ├── Persisted/               # settings.v1.0.0.json, ..., profile.v1.10.0.json, links.json, ...
│   ├── Manifests/               # manifest samples (comments, trailing commas, CRLF)
│   └── i18n/parity-baseline.json
├── PathingPureTests.cs, PathingLegacyTests.cs (LegacyStatics), ToolkitTests.cs, ToolkitLegacyTests.cs
├── ManifestParserTests.cs, NxmLinkTests.cs, JsonConverterTests.cs, VersionComparisonTests.cs
├── SettingsPersistenceTests.cs, ClientDataPersistenceTests.cs, ProfilePersistenceTests.cs, CachePersistenceTests.cs
├── TranslationParityTests.cs
└── LegacyStaticsMetaTests.cs    # collection definition + no assembly-level parallelism switch
```
Add to `Stardrop.Tests.csproj` exactly one item so fixtures are copied: `<None Update="Fixtures\**" CopyToOutputDirectory="PreserveNewest" />` (the SDK already includes them as `None`; `Update`, not `Include`, avoids a duplicate-item error). Add `Stardrop.Tests/Fixtures/** -text` to `.gitattributes`, because root `.gitattributes` has `*    text=auto` and would otherwise normalise CRLF/BOM fixtures.

### Pattern 1: `LegacyStatics` collection, base class and scope (TINF-05)
**What:** An abstract base class carries `[Collection("LegacyStatics")]`; the definition class sets `DisableParallelization = true`; each test gets a scope that owns a temp directory, a real `Helper` and a snapshot of every static it overwrites.
**When to use:** Any test that reads or writes `Program.settings`, `Program.translation`, `Program.helper`, or `Pathing.defaultHomePath/defaultModPath/defaultGamePath`, directly or through code that does (`Mod` constructor, `Pathing.Get*Path`, `Toolkit.GetFileChecksum` catch path, `CollectionCache`, `Translation.LoadTranslations`).
**Proven facts** (experiments in a scratch copy of HEAD, `Thread.Sleep` tests with an overlap counter):
- With `[CollectionDefinition("X", DisableParallelization = true)]` the legacy tests never overlapped another test (overlap count 0) while three ordinary classes ran concurrently (max 3). Without the flag the same set overlapped. `[VERIFIED: probe run, xunit 2.9.3]` `[CITED: xunit.net/docs/running-tests-in-parallel]` ("Any test which is opted out of parallelism will be guaranteed not to run in parallel against any other test").
- `[Collection]` on an **abstract base class is inherited** by derived test classes (derived classes were serialized with zero overlap; `CollectionAttribute` has `Inherited = true`). `[VERIFIED: probe run]`
- `dotnet test ... -- xUnit.ParallelizeTestCollections=false` serialises the whole suite (three 1.5 s classes: 1 s parallel vs 4 s serial). `[VERIFIED: probe run]` This is the order/parallelism sanity switch for Validation.
**Example (compiled and run green in the scratch copy, 45/45 tests, three repeated runs):**
```csharp
// Stardrop.Tests/Infrastructure/LegacyStatics.cs  (block namespace, Allman, usings explicit)
namespace Stardrop.Tests.Infrastructure
{
    public static class LegacyStaticsCollection { public const string Name = "LegacyStatics"; }

    [CollectionDefinition(LegacyStaticsCollection.Name, DisableParallelization = true)]
    public sealed class LegacyStaticsCollectionDefinition { }

    internal sealed class LegacyStaticsScope : IDisposable
    {
        private static int _active;   // tripwire: two live scopes means a test is outside the collection
        private readonly Helper? _previousHelper; private readonly Settings _previousSettings;
        private readonly Translation _previousTranslation;
        private readonly string? _previousHome, _previousMod, _previousGame;
        private bool _disposed;
        public TempDirectory Temp { get; }

        public LegacyStaticsScope()
        {
            if (Interlocked.Exchange(ref _active, 1) == 1)
            {
                throw new InvalidOperationException("Two LegacyStaticsScope instances are alive at once.");
            }
            _previousHelper = Program.helper;  _previousSettings = Program.settings;  _previousTranslation = Program.translation;
            _previousHome = Pathing.defaultHomePath; _previousMod = Pathing.defaultModPath; _previousGame = Pathing.defaultGamePath;

            Temp = new TempDirectory();
            Pathing.SetHomePath(Temp.Root);                       // -> <temp>/Stardrop/Data
            Pathing.defaultModPath = Temp.CreateDirectory("Mods");
            Pathing.defaultGamePath = Temp.CreateDirectory("Game");
            Program.settings = new Settings { ModFolderPath = Pathing.defaultModPath };
            Program.translation = new Translation();
            Directory.CreateDirectory(Pathing.GetLogFolderPath());
            Program.helper = new Helper("log", ".txt", Pathing.GetLogFolderPath());
        }

        public void Dispose()
        {
            if (_disposed) { return; }
            _disposed = true;
            Program.helper?.DisableTracing();       // closes the log file BEFORE the temp dir is deleted (Windows locks)
            Program.helper = _previousHelper!;  Program.settings = _previousSettings;  Program.translation = _previousTranslation;
            Pathing.defaultHomePath = _previousHome!; Pathing.defaultModPath = _previousMod!; Pathing.defaultGamePath = _previousGame!;
            Temp.Dispose();
            Interlocked.Exchange(ref _active, 0);
        }
    }

    [Collection(LegacyStaticsCollection.Name)]
    public abstract class LegacyStaticsTestBase : IDisposable
    {
        internal LegacyStaticsScope Scope { get; }
        internal TempDirectory Temp => Scope.Temp;
        protected LegacyStaticsTestBase() { Scope = new LegacyStaticsScope(); }
        public void Dispose() { Scope.Dispose(); }
    }
}
```
Test classes must be `public` (xUnit v2) and members using internal types must be `internal`, otherwise CS0050/CS0053. Tests using the scope look like `public class PathingLegacyTests : LegacyStaticsTestBase`.
**Source for the statics being reset:** `internal static Helper helper;`, `internal static Settings settings = new Settings();`, `internal static Translation translation = new Translation();` `[VERIFIED: Stardrop/Program.cs:29-31]`; `internal static string defaultGamePath; internal static string defaultModPath; internal static string defaultHomePath;` `[VERIFIED: Stardrop/Utilities/Pathing.cs:14-16]`.

### Pattern 2: `PersistedJson` options mirror (TEST-03)
Production builds options inline at every site, and the reads and writes are consistent. The test project must use exactly these, because case-sensitivity and trailing-comma tolerance are part of the observable behaviour:

| Use | Production options | Sites |
|-----|--------------------|-------|
| Read `Settings`, `ClientData`, `Profile`, `ProfileExternal`, `UpdateCache`, `List<ModKeyInfo>`, `List<NXM>`, `PairedKeys` | `new JsonSerializerOptions { AllowTrailingCommas = true }` (case-sensitive, comments not allowed) | `Program.cs:109`, `MainWindowViewModel.cs:192,272,639,653`, `MainWindow.axaml.cs:113,2466`, `ProfileEditorViewModel.cs:48`, `ProfileEditor.axaml.cs:94`, `NexusClient.cs:43` `[VERIFIED: grep this session]` |
| Write the same types | `new JsonSerializerOptions() { WriteIndented = true }` | `SettingsWindow.axaml.cs:539`, `MainWindow.axaml.cs:345,2724`, `ProfileEditorViewModel.cs:200` `[VERIFIED: grep this session]` |
| `CollectionInstall` | `new JsonSerializerOptions() { WriteIndented = true, PropertyNameCaseInsensitive = true }` for both | `CollectionCache.cs:15` `[VERIFIED: Stardrop/Utilities/Internal/CollectionCache.cs:15]` |
| `Manifest` | `AllowTrailingCommas = true, ReadCommentHandling = JsonCommentHandling.Skip, PropertyNameCaseInsensitive = true` | `ManifestParser.cs:27,33` `[VERIFIED: Stardrop/Utilities/Internal/ManifestParser.cs:27]` |
| i18n | same as Manifest, deserialised to `Dictionary<string,string>` | `Translation.cs:113` |

Put the four option sets in `Infrastructure/PersistedJson.cs` with a comment per option naming the production file and line. Phase 5 replaces the inline sites with stores; at that point these tests are rewired to the stores, which is exactly the safety net the phase is for. Drift risk (the mirror and production diverging) is accepted and documented.

### Pattern 3: Pinned-buggy naming and the FIX-01 flip
- Pin commit: test named `GetData_<Scenario>_PinnedThrowsJsonException` with a comment `// PIN: current behaviour, see FIX-01. Flipped in the fix commit.`
- Fix commit: production edit **and** the same tests renamed to `GetData_<Scenario>_ReturnsNull` with the assertion flipped, in one commit, so the diff shows the behaviour change deliberately (PITFALLS.md Pitfall 7).
- Commit subjects: `test(02): pin ManifestParser behaviour on malformed manifests` then `fix(02): ManifestParser returns null instead of throwing on unparseable manifest (FIX-01)`.

### Pattern 4: parity with a ratcheting baseline (TEST-02)
Strict invariants (no baseline, already true today and probe-verified): every file parses with the production options; the root is an object; every value is a string and non-empty; no duplicate key within a file; no two keys that differ only by case. Ratcheted check (baseline `Fixtures/i18n/parity-baseline.json`, shape `{ "de": { "missing": [..], "extra": [..] }, ... }`): fail when a language has a missing/extra key that is not in the baseline (new drift), and also fail when the baseline lists a key that is no longer drifting (stale entry, forces the baseline to shrink). The failure message prints the offending keys as a JSON snippet to paste. Optional regeneration: when env var `STARDROP_UPDATE_I18N_BASELINE=1` is set, rewrite the baseline at `[CallerFilePath]`-derived source path instead of asserting.
```csharp
static IReadOnlyList<string> ReadKeys(string path)
{
    using var doc = JsonDocument.Parse(File.ReadAllText(path),
        new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip }); // probe-verified on all 17 files
    return doc.RootElement.EnumerateObject().Select(p => p.Name).ToList();   // JsonDocument keeps duplicates; Dictionary<,> would hide them
}
```

### Anti-Patterns to Avoid
- **Constructing `Helper` in an ordinary (parallel) test.** Its constructor deletes the previous log file and registers a global `Trace` listener (`Helper.cs`, PITFALLS.md Pitfall 4); only the `LegacyStatics` scope may do it.
- **Disabling parallelism assembly-wide** (`[assembly: CollectionBehavior(DisableTestParallelization = true)]`). TINF-05 requires everything outside `LegacyStatics` to run in parallel; add a MetaTest that fails if that attribute appears.
- **Asserting on exception messages** from System.Text.Json or Regex: they differ by runtime version. Assert the exception type (`JsonException`, `ArgumentException`/`RegexParseException`).
- **Asserting `Local`-kind `DateTime` values or offsets.** Use `Z`/offset-less timestamps in fixtures and compare `ToUniversalTime()`.
- **Pinning "correct" behaviour where today's is wrong.** Pin what happens (SC3), mark it, and leave fixing to the owning phase (Phase 5 for the settings reset on `JsonException`).

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| Temp directories and containment | New temp helper | `Stardrop.Tests.Infrastructure.TempDirectory` + `PathGuard` | Already guarded, sentinel-protected, symlink-aware (Phase 1) |
| Zip with a `manifest.json` | A custom archive writer | `System.IO.Compression.ZipArchive` into a `MemoryStream`, then `SharpCompress.Archives.ArchiveFactory.OpenArchive(stream)` | Drives the real `GetDataAsync(IArchiveEntry)` including BOM detection by `StreamReader` |
| Serial isolation of legacy statics | `lock` blocks or per-test mutexes | xUnit collection with `DisableParallelization` | Also keeps other collections out; proven |
| Test-order randomisation | A bespoke runner | `-- xUnit.ParallelizeTestCollections=false` run plus repeated runs (Validation); a seeded `TestCollectionOrderer` is optional | Keeps scope small; xUnit v2 has no built-in shuffle |
| JSON key comparison | Regex over the i18n text | `JsonDocument` enumerate | Files contain `//` comment lines, trailing commas and a BOM (default.json) that a regex mishandles |

**Key insight:** this phase should contain no new production abstractions. If a test needs a seam that does not exist, that is Phase 3's job; write the test through the static and put it in `LegacyStatics`.

## Observed Behaviour Catalogue (what to pin)

All values below were observed by running the real code in a scratch copy of HEAD (033aad6) with the .NET 10.0.15 runtime via `RollForward=Major`. `[VERIFIED: probe run]` unless noted. They are the expected values for the golden-master tests. The CI job runs the .NET 8 runtime; differences are called out where known, and Assumption A5 covers the rest.

### A. Process statics in a test host
| Item | Observed |
|------|----------|
| `Program.helper` | `null` |
| `Program.settings`, `Program.translation`, `Program.assetLoader` | non-null (constructible without an Avalonia platform) |
| `Program.ApplicationVersion` | `"1.11.0"` (the csproj `Version`; changes at release - do not pin the literal) |
| `Pathing.defaultHomePath` | `null`; `Pathing.GetLogFolderPath()`, `GetSmapiPath()`, `GetCollectionsFolderPath()` throw `ArgumentNullException` |
| `Program.translation.Get("internal.unknown")` before `LoadTranslations` | `"(No translation provided for key internal.unknown)"` |
| `Toolkit.GetFileChecksum(<missing file>)` with `helper == null` | throws `NullReferenceException` (the `catch` logs through `Program.helper`) - **do not pin**; it is a test-host artifact. With a scope installed it returns `null` and logs a Warning |
| `new Mod(...)` with no statics | `ArgumentNullException` (`Pathing.defaultHomePath` null) |

### B. `Pathing` pure functions (Linux observed; expectations must be built from `Path.GetInvalidFileNameChars()` / `Path.DirectorySeparatorChar`, not literals, where the platform differs)
Source: `GetSafePathSegment`, `ReplaceInvalidFileNameCharacters`, `GetSafeDestinationPath`, `IsSamePath`, `IsSameOrUnder` `[VERIFIED: Stardrop/Utilities/Pathing.cs]`.
- `GetSafePathSegment`: `null`, `""`, `"  "`, `"..."`, `".."`, `"."` -> `"unnamed"`; `" a "` -> `"a"`; `"a."` -> `"a"`; `"a b."` -> `"a b"`; `"a/b"` -> `"a_b"`; `"a\0b"` -> `"a_b"`; custom replacement `('a/b','-')` -> `"a-b"`. **Platform-dependent:** on Linux `\`, `:`, `*`, `?` are *not* invalid (`"a\b"` and `"a:b*c?"` unchanged); on Windows they become `_`. Build the expected string from `Path.GetInvalidFileNameChars()`. Invalid chars on Linux are exactly `0` and `47` (`/`).
- `ReplaceInvalidFileNameCharacters`: replaces only invalid chars, no trimming (`" a. "` unchanged); `null` argument throws `NullReferenceException`.
- `GetSafeDestinationPath("/tmp/dest", x)` (use a `TempDirectory` root in the real test): `null`/`""`/`"  "` -> destination unchanged; `"a/b.txt"` and `"a\b.txt"` -> `<dest>/a/b.txt` (both separators split); `"./a"`, `"a/./b"` skipped dots; `"../x"`, `"a/../b"`, `"a/.."` -> `null` (any `..` segment, even one that stays inside); `"/abs/x"` -> `<dest>/abs/x`; `"a//b"` -> `<dest>/a/b`; `"..."` -> `<dest>/unnamed`; `"a/.../b"` -> `<dest>/a/unnamed/b`; trailing slash on destination is tolerated. This is the zip-slip guard: keep every traversal row.
- `IsSamePath`: case-insensitive on every platform (`"/a/b"` vs `"/a/B"` -> `True`, wrong on a case-sensitive file system, pinned); trailing separator ignored; `..` resolved; `null`/`""` on either side -> `False`; both `null` -> `False`.
- `IsSameOrUnder`: `("/a/b/c","/a/b")` True; `("/a/bc","/a/b")` False (sibling-prefix guard); equal paths True; `("/a/b/../c","/a/b")` False; `("/a","/a/b")` False; any `null` False.

### C. `Pathing` path builders and statics (put in `LegacyStatics`; expectations relative to the temp home)
With `Pathing.SetHomePath(root)` the home is `<root>/Stardrop/Data` and the builders return: `Logs`, `Settings.json`, `Profiles`, `Selected Mods`, `Cache`, `Cache/Versions.json`, `Cache/Keys.json`, `Cache/Data.json`, `Cache/Notion.json`, `Cache/Links.json`, `Nexus`, `Thumbnails/Nexus`, `SMAPI`, `Collections`, `Collections/Mods`, `Collections/Cache`, `Collections/Cache/<id>.json`, `Collections/Cache/Overlays/<id>`, `Collections/Cache/Overlays/<id>/<name>` `[VERIFIED: Stardrop/Utilities/Pathing.cs:44-127 and probe]`. Further:
- `GetCollectionsFolderPath()`: default `<home>/Collections/Mods`; with `Program.settings.CollectionInstallPath` set it returns that value; whitespace counts as unset.
- `GetCollectionSourceId(dir)`: first path segment under the collections folder (`CI/src/Mod` -> `"src"`, `CI/src` -> `"src"`, `CI/../CI/s` -> `"s"`); `CI` itself, `CI2/src` (sibling prefix), `null` -> `null` (the probe log shows blanks only because it concatenated a null; assert `Assert.Null`).
- `GetSmapiPath()` with `defaultGamePath` null throws `ArgumentNullException`; after `SetSmapiPath("/game")` -> `/game/StardewModdingAPI.dll` on non-Windows, `.exe` on Windows. `SetSmapiPath(null)`/`SetModPath(null)` are no-ops; `SetSmapiPath(p, true)` also sets `defaultModPath = p/Mods`.
- `GetSmapiLogFolderPath()` depends on the user profile; assert only the suffix (`StardewValley/ErrorLogs`) and that macOS uses `.config` under the profile (OS branch cannot be exercised on Linux until Phase 3's `IPlatform`).

### D. `ManifestParser` (all parallel, no statics)
`GetData(string)` options: `AllowTrailingCommas`, comment skip, case-insensitive names `[VERIFIED: Stardrop/Utilities/Internal/ManifestParser.cs:27]`.

| Input | Outcome today |
|-------|---------------|
| plain valid object | parsed `Manifest` |
| `// line` and `/* block */` comments, trailing comma in object and in `UpdateKeys` array | parsed |
| property names in other case (`"name"`, `"UNIQUEID"`) | parsed |
| `UpdateKeys: [541, "GitHub:a/b"]` | `["Nexus: 541","GitHub:a/b"]` (note the space after the colon: `ModKeyConverter` writes `$"Nexus: {n}"`) |
| `UpdateKeys: null` | `null` array |
| `UpdateKeys: "Nexus:1"` (string, not array) | `JsonException` from both attempts |
| `Dependencies` with `IsRequired` `"false"`, `"garbage"`, missing | 3 entries; `"garbage"` -> `true` (AssumeTrue converter) |
| raw `\n` or `\r\n` inside a string value | **parsed via the fallback**, newline removed (`"A\nB"` -> `"AB"`) |
| `null` literal | returns `null` (no exception) |
| `{"Name":null,"Version":null}` | parsed, members `null` (explicit nulls reach the model) |
| `{"Version":1}` (number for string) | `JsonException` |
| empty string, whitespace, `not json`, truncated object, single-quoted, unquoted property, array root `[1,2]` | **`JsonException` escapes** (the bug) |
| string beginning with U+FEFF | **`JsonException` escapes** (the bug) |
| `// comment` on a line whose string also contains a raw newline (`"{\"Name\":\"A\n\", // c\n\"Version\":\"1.0.0\"}"`) | **`JsonException` escapes**: the fallback removes newlines, so the `//` comment swallows the rest of the document |
| `GetDataAsync` over a zip entry holding UTF-8 BOM bytes + valid JSON | parsed (`StreamReader` strips the BOM) |
| `GetDataAsync` over UTF-16 LE with BOM | parsed |
| `GetDataAsync` over `nope` | `JsonException` escapes (the bug) |

**The bug, precisely:** the `catch (JsonException)` branch re-parses without a try/catch (`ManifestParser.cs:29-34`), so every manifest that is unparseable even after newline stripping throws `JsonException`, while the signature is `Manifest?` and the three callers treat `null` as "no usable manifest": `MainWindowViewModel.cs:509-513` (`parsedManifest is null ... continue`), `MainWindowViewModel.cs:720-725` (logs "empty or not deserializable" and continues; the enclosing `try` already has a `catch (Exception ex)` at about line 790 that logs "Unable to load the manifest.json ..."), `MainWindow.axaml.cs:3159` (stores `null`, later filtered by `m is not null`). The fix is: wrap the second `Deserialize` in `try { ... } catch (JsonException) { return null; }`, adding no logging (the static class has no logger and `Program.helper` is `null` in tests). Keep the BOM (`ManifestParser.cs` begins with `EF BB BF`), Allman braces and the duplicated options as they are; do not refactor in the fix commit. Behaviour change for users: a corrupt manifest is now reported as "empty or not deserializable" / "no manifest" rather than as a generic exception log line; no data is lost either way.

### E. NXM link parsing (pure, parallel)
Patterns `[VERIFIED: Stardrop/Utilities/External/NexusClient.cs:105-106]`:
```
NxmModPattern        = @"nxm:\/\/(?<domain>stardewvalley)\/mods\/(?<mod>[0-9]+)\/files\/(?<file>[0-9]+)\?key=(?<key>.*)&expires=(?<expiry>[0-9]+)&user_id=(?<user>[0-9]+)"
NxmCollectionPattern = @"nxm:\/\/(?<domain>[a-z0-9]+)\/collections\/(?<slug>[a-z0-9]+)\/revisions\/(?<revision>[0-9]+)"
```
Entry points: `NexusClient.TryParseModNxmLink(string, out domainName, out modId, out fileId)` (public static, `NexusClient.cs:360`) and `NXM.CalculatePurpose(NXM)` / `NXM.ResolvePurpose()` (public, `Models/Nexus/Web/NXM.cs:23`). Both call `Regex.Unescape(link)` first and use a case-sensitive, **unanchored** regex.

| Link | `TryParseModNxmLink` | `CalculatePurpose` |
|------|----------------------|--------------------|
| `nxm://stardewvalley/mods/541/files/1234?key=abc123&expires=1700000000&user_id=99` | `True`, domain `stardewvalley`, mod 541, file 1234 | `Mod` |
| same with `NXM://` or `nxm://StardewValley/...` or domain `skyrim` | `False`, `""`, 0, 0 | `Unknown` |
| missing `key`/`expires`/`user_id` query | `False` | `Unknown` |
| non-numeric mod id (`abc`) | `False` | `Unknown` |
| mod id `99999999999` (int overflow) | `False` but `domain` already set to `stardewvalley`, mod 0, file 0 | `Mod` |
| `nxm://stardewvalley/collections/abc123/revisions/7` (with or without `?user_id=3`) | `False` | `Collection` |
| collection slug with `-` or revision `x` | `False` | `Unknown` |
| leading whitespace or `prefix ... suffix` around a valid link | `True` (unanchored) | `Mod` |
| JSON-escaped slashes (`nxm:\/\/stardewvalley\/mods\/...`) | `True` (that is what `Regex.Unescape` is for) | `Mod` |
| `%20` in key, extra `&extra=1` | `True` | `Mod` |
| `https://www.nexusmods.com/...`, `""`, `bad\` | `False` | `Unknown` |
| `bad\u12`, `\q` (malformed escape) | throws `RegexParseException` (an `ArgumentException`); assert `ThrowsAny<ArgumentException>` | same |
| `null` link | `False` | `Unknown` (`NXM.Link == null`) |
`ResolvePurpose()` caches in `Purpose` and does not recompute when `Purpose` is preset (preset `Mod` stays `Mod` for a collection link). `NXMPurpose` numeric values: `Mod=0, Collection=1, Unknown=2`.

### F. JSON converters (pure, parallel)
| Converter | Observed |
|-----------|----------|
| `FlexibleEnumConverter<NXMPurpose>` | `"Mod"`/`"mod"` -> Mod; `"Collection"` -> Collection; `"bogus"`, `7`, `-1`, `null`, `true`, `1.5` -> `default` (Mod); `1` and `"1"` -> Collection; `[]` -> `JsonException`; writes the name as a string |
| `FlexibleInt32Converter` (`int?`) | `5`, `"5"`, `" 5 "` -> 5; `"5.9"` -> 5 (truncated); `"abc"`, `""`, `null`, `true`, `1.5`, `1e3` (number), `"1,5"`, `"0x10"`, `3000000000`, `"3000000000"`, `"-3000000000"` -> `null`; `"1e3"` (string) -> 1000; `-0` -> 0; `{}` -> `JsonException` |
| `FlexibleInt64Converter` (`long?`) | same, except values up to the long range parse (`3000000000`, `"-3000000000"` succeed); `{}` -> `JsonException` |
| **Do not pin** | `"NaN"` (0), `"9223372036854775808"`, `"99999999999999999999"`, `"1E+400"` (long.MaxValue here): they come from `(long)doubleValue` casts, whose out-of-range result changed in .NET 9 (saturating). The suite runs on .NET 8 in CI and .NET 10 locally |
| `FlexibleNumberReader.ParseInt64(null)` | `null` (internal class, reachable via IVT) |
| `BooleanConverter` | `true`/`false`/`"true"`/`"TRUE"`/`"false"` honoured; `"garbage"`, `""`, JSON `null` -> `false`; number, array, object -> `JsonException`; missing property -> `false`; `Write` throws `InvalidOperationException` |
| `BooleanConverterAssumeTrue` | same but `"garbage"`, `""`, JSON `null` -> `true`; **missing property -> `false`** (converter is not invoked) |
| `ModKeyConverter` (`string[]`) | `[]` -> empty; `["a"]`; `[1]` -> `["Nexus: 1"]`; `[541,"b"]` -> `["Nexus: 541","b"]`; `[null]` -> `[null]`; trailing comma tolerated with `AllowTrailingCommas`; `null` -> `null`; `[true]`, `[1.5]`, `[3000000000]`, `"a"`, `5`, `{}`, `[[]]` -> `JsonException`; `Write` throws |
| `ModReferenceConverter` | `"a.b"` -> `a.b`; `""`, `null`, `{}`, `{"SourceId":"x"}`, `{"UniqueId":""}` -> `null`; object with `UniqueId` (+`SourceId`) parsed, property names case-insensitive, unknown properties skipped; `5`, `true`, `[]` -> `JsonException`; `{"UniqueId":5}` -> `JsonException`. Writes the bare string when `SourceId` is null **or empty**, otherwise `{"UniqueId":...,"SourceId":...}`. `ModReference` equality and hash ignore case; `new ModReference("a", null).Equals(new ModReference("a", ""))` is `False` |

### G. Checksum and version comparison
- `Toolkit.GetFileChecksum(path)` `[VERIFIED: Stardrop/Utilities/Toolkit.cs:38]`: MD5, lowercase hex: `"hello"` bytes -> `5d41402abc4b2a76b9719d911017c592`; empty file -> `d41d8cd98f00b204e9800998ecf8427e`. Failure path (missing file or directory) returns `null` and logs a Warning, **only testable inside the `LegacyStatics` scope** (checks `Program.helper.HasWarning()`).
- `Toolkit.ToHumanReadableSize` formats with `N2`/`N0` using the **current culture** and `Program.translation` suffixes; run it under `CultureScope` (invariant) inside `LegacyStatics`. Observed thresholds: `<1024` bytes, `>=1024` KB, `>=1024^2` MB, `>=1024^3` GB; negative values fall into the bytes branch. Unloaded translation gives the `"(No translation provided for key ...)"` suffix.
- `Toolkit.TryGetWebAddress`: `null`/`""`/`"  "` False; `www.x.com` -> True `https://www.x.com/`; `http://x.com` True; `HTTPS://X.COM` -> `https://x.com/`; trimmed; `ftp://x`, `javascript:alert(1)`, `x.com` False; `https://x.com/a b` -> `https://x.com/a%20b`. `Toolkit.IsFromSite`: `www.` prefix ignored on both sides; `evilnexusmods.com` and `nexusmods.com.evil.com` False; non-http(s) and scheme-less False; case-insensitive.
- Version comparison today is **spread over call sites** (EXTR-07 consolidates it in Phase 6). Pin the reachable ones, all via `SemVersion.TryParse(..., SemVersionStyles.Any)` + `CompareSortOrderTo`:
  - `Mod.IsModOutdated(v)` (needs a `Mod`, so `LegacyStatics`): `"1.2.1"`, `"1.10.0"`, `"v1.3.0"`, `"1.3"` newer than 1.2.0 -> True; `"1.2.0"`, `"1.2.0-beta"`, `""` -> False; `"garbage"` -> throws `FormatException`. A mod whose own version is unparseable becomes `0.0.0-bad-version`, `HasValidVersion()` is False and `IsModOutdated` is False. `HasNewerVersion` guards with `TryParse` first (`"garbage"` -> False). `HasAvailableUpdate` is False once `IgnoredVersion` equals `SuggestedVersion`.
  - `GameDetails.HasSMAPIUpdated(string)` with SMAPI `4.0.8` (pure): `"4.0.8"` False; `"4.0.9"`, `"4.1.0"`, `"3.9.0"` True (it is "differs", not "newer"); `"4.0.8-beta"`, `"4.0.8+build1"`, `"4.0"` True; `""` False; `"v4.0.8"` and `"garbage"` throw `ArgumentException`; `HasSMAPIUpdated((SemVersion)null)` False.
  - `ChangelogWindowViewModel.SortNewestFirst` (pure, `public static`): keys `1.2.3, v1.10.0, 1.9.0, 1.10.0-beta.1, 2.8.35, 2.8.9, 1.0.0.1, junk` -> order `2.8.35, 2.8.9, v1.10.0, 1.10.0-beta.1, 1.9.0, 1.2.3, 1.0.0.1, junk` (leading `v` stripped for ordering only; four-part and junk keys trail in insertion order).
  - Library semantics worth one `[Theory]`: `1.0` == `1.0.0` == `1`; `v1.0.0` parses with `Any` but not with the default style; `1.0.0.1` does not parse with `Any`; prerelease sorts below release; `1.0.0-beta.2` < `1.0.0-beta.10`; `1.0.0+a` vs `1.0.0+b` differ under `CompareSortOrderTo` (-1) but not `ComparePrecedenceTo` (0), so a build-metadata-only change reads as an update.
  - **Latent bug to record, not fix here:** `NexusClient.GetFileByVersion` (`NexusClient.cs:286,310`) and `MainWindow.axaml.cs:1713` use `version.Replace("v", String.Empty)`, which turns `1.0.0-dev` into `1.0.0-de`. `ChangelogWindowViewModel` comment already notes a leading-`v` strip is the correct form. Needs an HTTP stub (Phase 5); log it as a FIX-01 candidate.

### H. i18n state (measured with `JsonDocument`, same options as `Translation.cs:113`)
17 files; `default.json` has 395 keys and the only BOM. No file has duplicate keys, case-variant duplicates, non-string values or empty values. Every literal key used in `*.cs`/`*.axaml` exists in `default.json` (369 found, 0 missing; 26 default keys are not referenced by a literal and may be dynamic).

| File | missing | extra | | File | missing | extra |
|------|--------|-------|-|------|--------|-------|
| bg | 15 | 0 | | nl | 148 | 6 |
| de | 288 | 3 | | pl | 172 | 0 |
| es | 165 | 0 | | pt | 186 | 0 |
| fr | 287 | 3 | | ru | 216 | 3 |
| hu | 174 | 1 | | th | 173 | 0 |
| it | 148 | 0 | | tr | 296 | 4 |
| ja | 172 | 0 | | uk | 173 | 0 |
| ko | 173 | 0 | | zh | 15 | 0 |

Total: 2,801 missing, 20 extra. Extras are stale keys (for example `ui.main_window.buttons.hide_disabled_mods`, `ui.main_window.combobox.hide_enabled_mods`, `ui.main_window.menu_items.context.show_requirements` in de/fr/ru/tr; six unrelated ones in nl). Runtime is unaffected by missing keys: `Translation.Get` falls back to `default` and then to `"(No translation provided for key X)"` `[VERIFIED: Stardrop/Utilities/Translation.cs, Get]`. Side finding (not a TEST-02 requirement, offer as optional): 2 keys per language (`confirm_bulk_change_mod_states_enable/_disable`) and 1-2 others carry different `{n}` placeholders than English; a placeholder-parity check with its own baseline is a cheap follow-up.

### I. Persisted formats (TEST-03)
Observed outcomes of `Deserialize` with the production read options (`AllowTrailingCommas`, case-sensitive). "explicit null" means the key is present with value `null`.

**`Settings`** (`Models/Settings.cs`):
- `{}` -> all defaults (`Theme="Stardrop"`, `IgnoreHiddenFolders=true`, `AlwaysAskToDelete=true`, `ShouldAutomaticallySaveProfileChanges=true`, `PreferredNexusServer=NexusCDN`, `IsAskingBeforeAcceptingNXM=true`, `AlwaysAskForCollectionInstallTarget=true`, `UseNXMLinks=true`, `CollectionsSkipSMAPIUpdateCheck=true`, `ModGroupingMethod=None`); reference members `Language`, `Version`, `ModFolderPath`, `CollectionInstallPath`, `GameDetails`, `NexusDetails` are `null`.
- literal file content `null` -> the deserializer returns `null` (`Program.cs:109` would assign it to `Program.settings`); empty file, array root, BOM-prefixed string, comments (`/*x*/`, `//`) -> `JsonException` (comments are **not** allowed for settings).
- explicit null on reference members (`Theme`, `Language`, ... ) -> `null` (default overwritten, `Theme` becomes `null`); explicit null on `bool` (`IgnoreHiddenFolders`) or on the enum `PreferredNexusServer` -> `JsonException` (which `Program.cs:111-114` answers by replacing **all** settings with defaults: the Phase 5 fix, pin only).
- enums are numbers: `PreferredNexusServer: 2` -> Paris; `99` accepted (value 99); string `"Paris"` -> `JsonException`; `GameDetails.System` numeric (`3` -> Windows), string -> `JsonException`.
- wrong-case key (`theme`) ignored (default kept); unknown key ignored; trailing comma accepted; legacy `Language: "English"` retained verbatim (normalised later by `Translation.NormalizeLanguage`).
- `NexusDetails.Key` is base64 (`"AQID"` -> `01 02 03`); invalid base64 -> `JsonException`; `null` -> `null`.
- Serialised default (indented) key order `[VERIFIED: probe]`: `Theme, Language, ModGroupingMethod, Version, LastSelectedProfileName, SMAPIFolderPath, ModFolderPath, ModInstallPath, CollectionInstallPath, IgnoreHiddenFolders, EnableProfileSpecificModConfigs, ShouldWriteToModConfigs, EnableModsOnAdd, AlwaysAskToDelete, ShouldAutomaticallySaveProfileChanges, ShowModThumbnails, PreferredNexusServer, IsAskingBeforeAcceptingNXM, AlwaysAskForCollectionInstallTarget, UseNXMLinks, CollectionsSkipSMAPIUpdateCheck, GameDetails, NexusDetails`; nulls are written as `null`. Pin the key list as the wire contract (property rename = file-format break).

**`ClientData`**: `{}` -> `ModInstallData = null` (no initializer!), `ColumnActiveStates`/`ColumnOrder`/`IgnoredUpdates` empty dictionaries, `LastSessionData = null`; `null` literal -> `null`; explicit null on the three dictionaries -> `null` (later `localDataCache.ColumnActiveStates[header] = ...` at `MainWindowViewModel.cs` would throw); `ModInstallData:[null]` keeps a null element; missing timestamp -> `0001-01-01`; wrong-typed bool or bad timestamp -> `JsonException`; `LastSessionData` defaults `Width 1430, Height 800, PositionX/Y 0` when only some keys exist. Default serialisation: `ModInstallData:null, ColumnActiveStates:{}, ColumnOrder:{}, LastSessionData:null, IgnoredUpdates:{}`.

**`Profile` / `ProfileExternal`**: `{}` -> `Name="Unknown"`, empty `EnabledModIds`/`PreservedModConfigs`/`Notes` (constructor defaults kept); explicit nulls -> `Name`, `EnabledModIds`, `PreservedModConfigs`, `Notes` all `null`; `EnabledModIds:[null,"","a"]` -> list of 3 with two `null` elements; legacy bare strings and the object form mix freely; `PreservedModConfigs:{"a":null}` -> entry with a `null` `JsonDocument`; `Notes:[{}]` and `[{ "UniqueId":null ...}]` -> note with null `UniqueId`/`Note`; computed members `IsFromCollection`, `IsFirstCollectionProfile` are `[JsonIgnore]` and ignored on read; `EnabledModIds:"a"` -> `JsonException`. `ProfileExternal` adds `ModData` (`null` when explicit null). Serialised `Profile` order: `Name, IsProtected, SourceId, EnabledModIds, PreservedModConfigs, Notes` (`ProfileExternal` writes `ModData` first). Dispose every `JsonDocument` a test creates.

**Caches:** `UpdateCache` (`Versions.json`) has only a parameterised constructor `(DateTime lastRuntime)`, which System.Text.Json uses: `{}` -> `LastRuntime = 0001-01-01`, `Mods = []`; `Mods:null` -> `null`; a lowercase `lastruntime` key is not read (`LastRuntime` stays `0001-01-01`); `ModUpdateInfo.Status` is numeric (`1` = Ok) and a string status -> `JsonException`. `List<ModKeyInfo>` (`Keys.json`): `[]`, `null` literal -> `null`, `[null]` -> one null element, object root -> `JsonException`. `List<NXM>` (`Links.json`): `Purpose` numeric nullable (`42` accepted), string `"Mod"` -> `JsonException`, `Timestamp` default `0001-01-01`. `PairedKeys` (`Notion.json`): byte arrays as base64, `{}`/explicit null -> `null` arrays, invalid base64 or array form -> `JsonException`. `CollectionInstall`: parsed with case-insensitive names (`sourceid` works), `{}` -> defaults (`DomainName="stardewvalley"`, `Mods`/`Rules` empty), explicit null `Mods`/`Rules`/`Name` -> `null`, string `Status` -> `JsonException`, numeric `Status 3` -> Installed.

**Persisted enum numbers (wire contract, pin them):** `ModGrouping: None=0, Folder=1, ContentPack=2, FolderCondensed=3`; `NexusServers: NexusCDN=0 ... Singapore=7`; `CollectionModStatus: Pending=0, AwaitingManualDownload=1, Downloading=2, Installed=3, Failed=4, Skipped=5, AppliedAsOverlay=6, AwaitingTargets=7` `[VERIFIED: Stardrop/Models/Data/Enums/CollectionModStatus.cs:3-21]`; `GameDetails.OS: Unknown=0, Linux=1, Mac=2, Windows=3`; `NXMPurpose: Mod=0, Collection=1, Unknown=2`; `WikiCompatibilityStatus: Unknown=0, Ok=1, Optional=2, Unofficial=3, Workaround=4, Broken=5, Abandoned=6, Obsolete=7`; `CollectionModSourceType: Nexus=0, Direct=1, Browse=2, Bundle=3`; `CollectionModRuleType: Unknown=0, Before=1, After=2, Conflicts=3, Requires=4, Recommends=5, Provides=6`.

**Older-release shapes (derive fixtures from these; they are reconstructions from the model at each tag, not user captures):** found with `git show <tag>:Stardrop/<file>`.

| Type | Shape change | First release |
|------|--------------|---------------|
| `Settings` | base shape (no `ShowModThumbnails`) | v1.0.0 |
| `Settings` | `+ShowModThumbnails` | v1.7.0 |
| `Settings` | `+CollectionInstallPath, UseNXMLinks, CollectionsSkipSMAPIUpdateCheck` | v1.10.0 |
| `Settings` | `+AlwaysAskForCollectionInstallTarget` (= current) | v1.10.2 |
| `ClientData` | `ModInstallData, ColumnActiveStates` | v1.0.0 |
| `ClientData` | `+LastSessionData` | v1.1.0 |
| `ClientData` | `+ColumnOrder` | v1.9.0 |
| `ClientData` | `+IgnoredUpdates` (= current) | v1.10.0 |
| `ModInstallData` | `+SourceId` | v1.10.0 |
| `Profile` | `EnabledModIds` was `List<string>` | v1.0.0 |
| `Profile` | `+Notes` | v1.9.0 |
| `Profile` | `+SourceId`, `EnabledModIds` became `List<ModReference>` (legacy strings still read via the converter) | v1.10.0 |
| `UpdateCache` | unchanged since | v1.0.0 |

Recommended fixture set (about 18 small files): `settings.v1.0.0/v1.7.0/v1.10.0/current.json`, `settings.empty-object.json`, `settings.explicit-nulls.json`, `settings.trailing-comma.json`, `client-data.v1.0.0/v1.1.0/v1.9.0/current.json`, `client-data.explicit-nulls.json`, `profile.v1.0.0/v1.9.0/current.json`, `profile.explicit-nulls.json`, `profile-external.json`, `update-cache.json`, `mod-keys.json`, `links.json`, `notion.json`, `collection-install.json`. Cases that depend on exact bytes (UTF-8 BOM, CRLF, literal `null`, empty file) are built from bytes in code, so no `.gitattributes` rule is needed for them; still add `-text` for the fixture folder. Use only fake secrets (`"AQID"`-style bytes); never copy a real `Settings.json`, `Notion.json` or Nexus key (`Settings.NexusDetails.Key` and `PairedKeys` are the user's obfuscated API key).

### J. Optional pure-utility top-ups (Claude's discretion, cheap, probe-observed)
`JsonTools.Merge(original, new, includeMissing)` (`Utilities/JsonTools.cs`): new value wins unless it is `null`; objects merge recursively; arrays are **replaced** by the new array; with `includeMissing=false` keys only in the new document are dropped; scalar root throws `InvalidOperationException`; root kind mismatch returns the original unchanged. `CollectionInstall.CreateSourceId("stardewvalley","my.slug x")` -> `stardewvalley-my-slug-x`; `("a/b","c:d")` -> `a-b-c:d` on Linux (platform-dependent: build expectation from `Path.GetInvalidFileNameChars()`). `SimpleObscure.Encrypt/Decrypt` round-trip with a fixed key/IV. `Program.Options` parsing of `--nxm <link>` and `--start-smapi` via `CommandLine.Parser`.

## Common Pitfalls

### Pitfall 1: `Program.helper` is `null` in a test process
**What goes wrong:** any code path that logs throws `NullReferenceException`, including **inside a `catch` block** (`Toolkit.GetFileChecksum`), which masks the real error.
**Why it happens:** `internal static Helper helper;` is assigned only in `Program.Main`.
**How to avoid:** every test that can reach a `Program.helper.Log` call (`Mod` constructor, `Toolkit` failure paths, `CollectionCache`, `Translation.LoadTranslations`) derives from `LegacyStaticsTestBase`; do not pin the `NullReferenceException`.
**Warning signs:** `NullReferenceException` whose top frame is `Helper.Log` caller; a test that passes alone and fails in the full run.

### Pitfall 2: `Pathing.default*` are `null`
**What goes wrong:** `Path.Combine(null, ...)` -> `ArgumentNullException` in any `Pathing.Get*Path`, `Mod` constructor, `Pathing.GetCollectionsFolderPath`.
**How to avoid:** the scope calls `Pathing.SetHomePath(temp)` and sets `defaultModPath`/`defaultGamePath`. The null default is also the safety net: an unscoped test cannot write to a real home folder.

### Pitfall 3: parallel tests silently reading statics
**What goes wrong:** a non-legacy test reads `Program.translation` (for example through `Toolkit.ToHumanReadableSize`) while the legacy collection mutates it. Because `DisableParallelization` keeps legacy tests alone, this only bites if a test is wrongly placed.
**How to avoid:** the `_active` tripwire in the scope, the inherited `[Collection]`, and a MetaTest asserting the collection definition has `DisableParallelization == true` and no `CollectionBehavior(DisableTestParallelization = true)` exists on the assembly. Keep the rule "no `Program.`/`Pathing.default` reference in a class that does not derive from the base" in code review.

### Pitfall 4: platform- and culture-dependent expectations
**What goes wrong:** the suite is green on Linux CI and red on a developer machine (or later on Windows). Observed locally: `Toolkit.ToHumanReadableSize(1024)` printed `1,00` under a German culture; `"a:b*c?"` is unchanged on Linux but sanitised on Windows; `DateTime` with an offset deserialises to local time; `WriteIndented` output uses `Environment.NewLine`.
**How to avoid:** wrap culture-sensitive calls in `CultureScope`; derive expectations from `Path.GetInvalidFileNameChars()`/`Path.DirectorySeparatorChar`/`Path.Combine`; use `Z` timestamps and assert on `ToUniversalTime()`; normalise `\r\n` -> `\n` before comparing serialised JSON.

### Pitfall 5: .NET 8 versus .NET 10 runtime differences
**What goes wrong:** locally the tests run on .NET 10.0.15 (via `RollForward=Major`), in CI on the .NET 8 runtime. Out-of-range `double`->`long` casts, exception message texts and some `Regex`/JSON diagnostics differ.
**How to avoid:** assert exception *types*; skip the `FlexibleNumberReader` overflow inputs listed in section F; CI is the arbiter for everything else (Assumption A5).

### Pitfall 6: i18n parity test that is red on day one
**What goes wrong:** a literal "keys equal" assertion fails for all 16 files (2,801 missing keys).
**How to avoid:** the baseline design in Pattern 4, after the user confirms Open Question 1. Note the contributor cost: adding a key to `default.json` now needs a baseline edit unless the regeneration switch exists; document it in CONTRIBUTING.md.

### Pitfall 7: fixtures corrupted by git line-ending normalisation
**What goes wrong:** root `.gitattributes` is `*    text=auto`; a CRLF fixture is committed as LF and a "CRLF manifest" test silently stops testing CRLF.
**How to avoid:** build CRLF/BOM cases in code from bytes, and add `Stardrop.Tests/Fixtures/** -text`.

### Pitfall 8: pinning wrong behaviour as if it were right
**What goes wrong:** a later refactor "fixes" a pinned quirk (`IsSamePath` ignoring case on Linux, `HasSMAPIUpdated` meaning "differs", `+metadata` counting as an update) and the pin blocks it, or a reviewer reads the pin as endorsement.
**How to avoid:** a `// PIN:` comment on each quirk and a short quirk list in the test class summary; the owning phase changes the pin together with the code (Pattern 3).

### Pitfall 9: the dev machine cannot run `dotnet` inside the repo
**What goes wrong:** `global.json` pins SDK 8.0.100 (`latestFeature`) and only SDK 10.0.404 is installed locally, so `dotnet test` in the repo root fails with "A compatible .NET SDK was not found" (observed).
**How to avoid:** run inside `nix develop` (Phase 1 devShell), or, for research probes, from a copy outside the pin with `-p:EnableSourceControlManagerQueries=false` as Phase 1 did.

## Code Examples

### `ManifestParser` pin, then flip (FIX-01)
```csharp
// Commit 1 (pin)
[Trait(Traits.Category, Traits.Unit)]
public class ManifestParserTests
{
    public static TheoryData<string> UnparseableManifests => new TheoryData<string>
    {
        "", "   ", "not json", "{\"Name\":\"A\"", "{'Name':'A'}", "[1,2]", "﻿{\"Name\":\"A\"}",
        "{\"Name\":\"A\n\", // c\n\"Version\":\"1.0.0\"}"   // newline stripping makes the // comment swallow the rest
    };

    // PIN: current behaviour, see FIX-01. Flipped in the fix commit.
    [Theory]
    [MemberData(nameof(UnparseableManifests))]
    public void GetData_UnparseableEvenAfterNewlineStripping_PinnedThrowsJsonException(string text)
    {
        Assert.Throws<JsonException>(() => ManifestParser.GetData(text));
    }
}

// Commit 2 (fix): production
//     catch (JsonException)
//     {
//         manifestText = manifestText.Replace("\r", String.Empty).Replace("\n", String.Empty);
//         try { return JsonSerializer.Deserialize<Manifest>(manifestText, new JsonSerializerOptions() { ... same options ... }); }
//         catch (JsonException) { return null; }
//     }
// and the test above becomes GetData_UnparseableEvenAfterNewlineStripping_ReturnsNull with Assert.Null(...).
```

### Driving `GetDataAsync` with a BOM
```csharp
using var ms = new MemoryStream();
using (var zip = new System.IO.Compression.ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
{
    var entry = zip.CreateEntry("mod/manifest.json");
    using var es = entry.Open();
    var bytes = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(Encoding.UTF8.GetBytes("{\"Name\":\"A\",\"UniqueID\":\"x\",\"Version\":\"1.0.0\"}")).ToArray();
    es.Write(bytes, 0, bytes.Length);
}
ms.Position = 0;
using var archive = SharpCompress.Archives.ArchiveFactory.OpenArchive(ms);   // probe-verified, parsed Name=A UniqueID=x
var manifest = await ManifestParser.GetDataAsync(archive.Entries.First(e => e.Key!.EndsWith("manifest.json")));
```

### Persisted load outcome as a `[Theory]` over fixtures
```csharp
[Theory]
[InlineData("settings.v1.0.0.json")] [InlineData("settings.v1.7.0.json")] [InlineData("settings.v1.10.0.json")]
public void Load_OlderReleaseShape_KeepsDefaultsForMissingKeys(string fixture)
{
    var settings = JsonSerializer.Deserialize<Settings>(Fixtures.ReadText($"Persisted/{fixture}"), PersistedJson.Read);
    Assert.NotNull(settings);
    Assert.True(settings!.UseNXMLinks);                         // key absent in these releases -> initializer kept
    Assert.Null(settings.CollectionInstallPath);                // no initializer -> null today (NULL-02 changes this in Phase 5)
}

[Fact]
public void Load_ExplicitNullTheme_OverwritesDefaultWithNull() // PIN: wrong, owned by NULL-02 (Phase 5)
{
    var settings = JsonSerializer.Deserialize<Settings>("{\"Theme\":null}", PersistedJson.Read);
    Assert.Null(settings!.Theme);
}
```

## State of the Art

| Old Approach | Current Approach | When Changed | Impact |
|--------------|------------------|--------------|--------|
| `DisableTestParallelization` for the whole assembly (earlier `claude-refactor` branch, STACK.md "transitional") | Collection with `DisableParallelization = true` | Phase 2 (this plan) | Only legacy-static tests are serial; everything else keeps parallelism |
| xUnit v3 `[assembly: Parallelization]` | xUnit 2.9.3 `[CollectionDefinition(DisableParallelization)]` | n/a (v3 deferred, QUAL-V2-02) | Do not use v3 attributes |

**Deprecated/outdated:** `JsonSerializerOptions.IgnoreNullValues` (used in `SMAPI.cs:124`) is obsolete; not touched in this phase.

## Assumptions Log

| # | Claim | Section | Risk if Wrong |
|---|-------|---------|---------------|
| A1 | The user accepts a ratcheting baseline for i18n parity instead of a literally strict test, because 2,801 keys are missing today | Pattern 4, Section H, Open Question 1 | If the user wants strict parity, the phase also needs a translation-fill decision (English fallback text copied into 16 files, behaviour-neutral) before TEST-02 can be green |
| A2 | The correct post-fix behaviour for an unparseable manifest is `return null` with no logging | Section D, Code Examples | If the owner wants a logged warning or a different result type, only the fix commit changes |
| A3 | Rider's runner honours `DisableParallelization` on the collection definition the way `dotnet test` does (Rider was not available) | Pattern 1 | Legacy tests could interleave in Rider only; the `_active` tripwire turns that into a loud failure rather than a silent one |
| A4 | Phase 2 raises scoped line coverage by a single-digit to low-double-digit percentage; the local coverage number is not measurable (coverlet reads 0% on the .NET 10 runtime, Phase 1 Pitfall 1) | Validation Architecture | Only matters for planning Phase 8's gate; no threshold exists yet |
| A5 | Behaviour observed on the .NET 10.0.15 runtime equals behaviour on the .NET 8 runtime except the `double`->`long` casts, which are excluded from pins | Section F, Pitfall 5 | A first CI run could show a mismatch on message-independent behaviour; fix the expectation after the run |
| A6 | Fixtures for older releases are reconstructed from the model definitions at git tags, not captured from real user files | Section I | A real file from an older release could hold an extra key or format; the pinned behaviour for unknown keys (ignored) covers extras |

## Open Questions (RESOLVED)

1. **How should the i18n parity test treat today's 2,801 gaps?**
   - What we know: 16/16 files drift; the app falls back to English, so it is invisible to users; contributors are told to "add new keys to default.json first" (CLAUDE.md), so strict parity would force a 16-file edit per new key.
   - What's unclear: whether the user wants a baseline ratchet (recommended), a one-time mechanical fill of English text into every file (behaviour-neutral but hides untranslated strings), or a strict red test.
   - Recommendation: baseline ratchet with an env-var regeneration switch; ask the user to confirm before plan execution (checkpoint on the TEST-02 plan).
   - RESOLVED: user decision D-01 (captured during planning): committed per-language ratcheting baseline with the `STARDROP_UPDATE_I18N_BASELINE=1` regeneration switch and a CONTRIBUTING.md note, plus the strict invariants that already hold. Implemented in plan 02-07; no checkpoint needed.
2. **Should the fix also strip a leading U+FEFF in `GetData(string)`?**
   - What we know: real callers never pass a BOM string (`File.ReadAllText` and `StreamReader` strip it), so it does not occur in production.
   - Recommendation: no; the fix stays minimal (return `null`) and the BOM-string case is pinned as `null` after the flip.
   - RESOLVED: assumption A2 accepted by the user: the fix returns `null` with no logging. A leading U+FEFF in a string passed to `GetData` is NOT stripped; that input returns `null` after the fix (plan 02-03).
3. **Does the pre-commit hook's runtime budget matter?**
   - What we know: all new tests are `Category=Unit` and run in well under a second locally (the scratch suite of 45 tests ran in ~0.3 s); the hook runs `--filter "Category=Unit"`.
   - Recommendation: keep every test free of sleeps and network; no action.
   - RESOLVED: no action needed; all Phase 2 tests are sleep-free and network-free `Category=Unit` tests.
4. **Coverage baseline**: cannot be measured on this machine (coverlet reads 0% on the .NET 10 runtime); the first CI run after Phase 2 provides the number for the Phase 8 planning.
   - RESOLVED: deferred to the first CI run of `build.yml` after Phase 2 (manual-only row in 02-VALIDATION.md); no threshold is added in this phase.

## Runtime State Inventory

Not applicable: Phase 2 is not a rename, refactor or migration phase. The only production edit is the `ManifestParser` fix. No stored data, service config, OS registration, secret or build artifact carries a renamed string. (Category answers: stored data none, live service config none, OS-registered state none, secrets/env vars none, build artifacts none.)

## Environment Availability

| Dependency | Required By | Available | Version | Fallback |
|------------|------------|-----------|---------|----------|
| .NET SDK 8.0.x | `dotnet test` inside the repo (`global.json` pin) | not installed locally | only 10.0.404 | `nix develop` (flake devShell, Phase 1) or CI; research ran from a scratch copy outside the pin |
| .NET 8 runtime | executing `net8.0` tests as built | not installed locally | only 10.0.15 | `RollForward=Major` in the test csproj lets the test host run on 10.0.15; CI uses 8.0.x |
| NuGet (nuget.org) | restore | yes (sandbox allowed it) | - | - |
| git (history for older-release shapes) | fixture derivation | yes | tags v1.0.0 ... v1.10.4 present | - |
| Rider | discovery of the new collection | not testable here | - | Manual check at phase end (Phase 1 left Rider discovery as a human check) |
| coverlet line numbers | coverage report | reads 0% on .NET 10 runtime | - | CI (.NET 8) is authoritative; non-blocking until Phase 8 |
| python3 `xml.etree` | scripted Cobertura parsing | broken (`pyexpat` import error) | - | not needed |

**Missing dependencies with no fallback:** none.
**Missing dependencies with fallback:** SDK 8 / runtime 8 (devShell or CI); Rider (human check).

## Validation Architecture

### Test Framework
| Property | Value |
|----------|-------|
| Framework | xUnit 2.9.3 + Microsoft.NET.Test.Sdk 18.13.0 + xunit.runner.visualstudio 3.1.5 |
| Config file | `Stardrop.Tests/Stardrop.Tests.csproj` (no `xunit.runner.json`; defaults give one collection per class, collections parallel) |
| Quick run command | `dotnet test Stardrop.Tests/Stardrop.Tests.csproj --no-restore --filter "Category=Unit&FullyQualifiedName~<ClassName>"` |
| Full suite command | `dotnet test Stardrop.Tests/Stardrop.Tests.csproj --filter "Category=Unit"` (the hook's filter) and unfiltered `dotnet test Stardrop.Tests/Stardrop.Tests.csproj` (CI) |
| Order / parallelism sanity | `dotnet test Stardrop.Tests/Stardrop.Tests.csproj -- xUnit.ParallelizeTestCollections=false` (serial run must pass too); repeat the full command 3 times |
| Environment | run inside `nix develop` (SDK 8.0.x per `global.json`); outside it only with a copy outside the pin and `-p:EnableSourceControlManagerQueries=false` |

### Phase Requirements -> Test Map
| Req ID | Behaviour | Test Type | Automated Command | File Exists? |
|--------|-----------|-----------|-------------------|-------------|
| TEST-01 | `Pathing` pure functions (sanitisers, `GetSafeDestinationPath`, `IsSamePath`, `IsSameOrUnder`) | unit `[Theory]` | `dotnet test ... --filter "FullyQualifiedName~PathingPureTests"` | Wave 0 |
| TEST-01 | `Pathing` builders, `GetCollectionSourceId`, `GetSmapiPath` | unit (LegacyStatics) | `... --filter "FullyQualifiedName~PathingLegacyTests"` | Wave 0 |
| TEST-01 | `ManifestParser` BOM, comments, trailing commas, async over zip | unit | `... --filter "FullyQualifiedName~ManifestParserTests"` | Wave 0 |
| TEST-01 | NXM link parsing (`TryParseModNxmLink`, `CalculatePurpose`) | unit `[Theory]` | `... --filter "FullyQualifiedName~NxmLinkTests"` | Wave 0 |
| TEST-01 | `EnumParser` | unit | `... --filter "FullyQualifiedName~EnumParserTests"` | exists (17 cases) |
| TEST-01 | JSON converters (`Flexible*`, `Boolean*`, `ModKeyConverter`, `ModReferenceConverter`) | unit `[Theory]` | `... --filter "FullyQualifiedName~JsonConverterTests"` | Wave 0 |
| TEST-01 | `Toolkit.GetFileChecksum` (happy path parallel; failure path LegacyStatics), `TryGetWebAddress`, `IsFromSite` | unit | `... --filter "FullyQualifiedName~ToolkitTests"` | Wave 0 |
| TEST-01 | Version comparison (`Mod.IsModOutdated` etc., `HasSMAPIUpdated`, `SortNewestFirst`) | unit | `... --filter "FullyQualifiedName~VersionComparisonTests"` | Wave 0 |
| TEST-02 | i18n key parity with baseline + strict invariants | unit | `... --filter "FullyQualifiedName~TranslationParityTests"` | Wave 0 |
| TEST-03 | Round-trip and fixture loads for `Settings`, `ClientData`, `Profile`, `ProfileExternal`, caches, `CollectionInstall` | unit | `... --filter "FullyQualifiedName~PersistenceTests"` | Wave 0 |
| TINF-05 | Legacy tests serial and isolated; others parallel; statics restored | unit + MetaTest | `... --filter "FullyQualifiedName~LegacyStatics"`; plus the `ParallelizeTestCollections=false` and 3x-repeat runs | Wave 0 |
| FIX-01 (SC5) | `ManifestParser` pin flips to `null` | unit | `... --filter "FullyQualifiedName~ManifestParserTests"` (red/green across the two commits) | Wave 0 + fix commit |

### Sampling Rate
- **Per task commit:** the quick command for the class touched (seconds), plus `dotnet test ... --filter "Category=Unit"` before the final commit of a plan (the pre-commit hook runs this).
- **Per wave merge:** unfiltered `dotnet test Stardrop.Tests/Stardrop.Tests.csproj` three times in a row, and once with `-- xUnit.ParallelizeTestCollections=false`.
- **Phase gate:** full suite green on CI (`build.yml` test job, SDK 8.0.x), plus `git log` showing the pin commit and the fix commit separately, plus `git diff <pin>..<fix> -- Stardrop/` limited to `ManifestParser.cs`.

### Wave 0 Gaps
- [ ] `Stardrop.Tests/Infrastructure/LegacyStatics.cs` - collection definition, scope, abstract base (TINF-05)
- [ ] `Stardrop.Tests/Infrastructure/PersistedJson.cs`, `Fixtures.cs`, `CultureScope.cs`
- [ ] `Stardrop.Tests/Stardrop.Tests.csproj` - `<None Update="Fixtures\**" CopyToOutputDirectory="PreserveNewest" />`
- [ ] `.gitattributes` - `Stardrop.Tests/Fixtures/** -text`
- [ ] `Stardrop.Tests/LegacyStaticsMetaTests.cs` - collection has `DisableParallelization`, no assembly-level `DisableTestParallelization`, scope restores statics, `Program.helper` is `null` outside a scope
- [ ] `Stardrop.Tests/Fixtures/**` - persisted-format fixtures and `i18n/parity-baseline.json`
- [ ] All new classes carry `[Trait(Traits.Category, Traits.Unit)]` (the existing MetaTest enforces it)

Framework install: none (already installed in Phase 1).

## Security Domain

`security_enforcement` is enabled in `.planning/config.json` (ASVS level 1, block on high).

### Applicable ASVS Categories

| ASVS Category | Applies | Standard Control |
|---------------|---------|-----------------|
| V2 Authentication | no | - |
| V3 Session Management | no | - |
| V4 Access Control | no | - |
| V5 Input Validation | yes | Pin the existing validators: `Pathing.GetSafeDestinationPath` (archive path traversal), `Toolkit.TryGetWebAddress` / `IsFromSite` (scheme and host allow-list), NXM regexes, JSON parsing of untrusted manifests with `System.Text.Json` |
| V6 Cryptography | yes (read-only) | `SimpleObscure` (AES) already exists; do not change it, optionally pin the round trip with a fixed key and IV; never hand-roll |
| V7 Error Handling / Logging | yes | Tests and fixtures must not contain real API keys, and no test may log or serialise a real Nexus key; redact `Settings.NexusDetails.Key` / `PairedKeys` in fixtures |
| V12 Files | yes | Tests that write must stay inside a `TempDirectory`; `PathGuard` refuses anything else |

### Known Threat Patterns for this stack

| Pattern | STRIDE | Standard Mitigation |
|---------|--------|---------------------|
| Zip-slip / path traversal in archive entry names | Tampering | `Pathing.GetSafeDestinationPath` returns `null` for any `..` segment; keep every traversal row in the `[Theory]` |
| `file:`/`javascript:`/`ftp:` URL opened through `Toolkit.OpenBrowser` | Spoofing / EoP | `TryGetWebAddress` allow-lists `http`/`https`; pin all rejections |
| Look-alike hosts (`nexusmods.com.evil.com`, `evilnexusmods.com`) | Spoofing | `IsFromSite` compares the cleaned host exactly; pin both look-alikes |
| Malformed `Regex.Unescape` input from an `nxm://` link | DoS (exception) | Today it throws `RegexParseException` out of the parser; pin it as `ThrowsAny<ArgumentException>` and record as a FIX candidate for Phase 5/7 (callers' `try` blocks decide the impact) |
| Test touching a developer's real data folder | Tampering / Information disclosure | Statics default to `null` (fail-closed) and the scope redirects them to `TempDirectory`; `PathGuard` refuses deletes outside the temp root |
| Committed fixture containing a real secret | Information disclosure | Hand-written fake values only; review diff for the base64 key fields |

## Sources

### Primary (HIGH confidence)
- Repository source read this session: `Stardrop/Utilities/Pathing.cs`, `Utilities/Internal/ManifestParser.cs`, `Utilities/Internal/EnumParser.cs`, `Utilities/Toolkit.cs`, `Utilities/JsonTools.cs`, `Utilities/Translation.cs`, `Utilities/Helper.cs`, `Utilities/External/NexusClient.cs` (lines 100-135, 350-400), `Utilities/Internal/CollectionCache.cs`, `Models/**` (Settings, ClientData, Profile, ProfileExternal, UpdateCache, ModKeyInfo, PairedKeys, LastSessionData, ModUpdateInfo, ModReference, CollectionInstall, GameDetails, Manifest*, converters, NXM, Mod), `Program.cs`, `ViewModels/ChangelogWindowViewModel.cs`, `Stardrop.Tests/**`, `Stardrop.csproj`, `Stardrop.Tests.csproj`.
- Probe runs (scratch copy of HEAD 033aad6, not committed, .NET 10.0.15 runtime via RollForward=Major): behaviour catalogue sections A-I, i18n measurement, `DisableParallelization` isolation experiment, `[Collection]` inheritance experiment, `-- xUnit.ParallelizeTestCollections=false` experiment, a green run of the proposed `LegacyStatics` infrastructure (45/45, three repeats).
- git history: `git show <tag>:Stardrop/Models/...` for v1.0.0, v1.1.0, v1.7.0, v1.9.0, v1.10.0, v1.10.2.
- `https://xunit.net/docs/running-tests-in-parallel` (CollectionDefinition DisableParallelization guarantee; `CollectionBehavior` attribute).

### Secondary (MEDIUM confidence)
- `.planning/research/PITFALLS.md` Pitfalls 4, 5, 7, 8 (Helper listener leak, static state, pin/extract/fix order, JSON wire contracts).
- Phase 1 summaries (01-01, 01-02, 01-03): Traits contract, TempDirectory/PathGuard, hook filter, coverlet scope, SDK-pin workaround.

### Tertiary (LOW confidence)
- xUnit runsettings documentation page returned empty content; the `xUnit.ParallelizeTestCollections` switch was therefore verified by experiment only.

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH - nothing new; versions read from the project files.
- Architecture (LegacyStatics, fixtures, parity): HIGH for mechanics (all proven by running code); MEDIUM for Rider.
- Behaviour catalogue: HIGH for what was probed; MEDIUM for transfer to the .NET 8 runtime (A5).
- Pitfalls: HIGH - each was observed (null helper, null paths, culture output, git `text=auto`, SDK pin) or documented in repo research.
- i18n approach: MEDIUM - measured precisely, but the policy choice needs the user (A1).

**Research date:** 2026-12-22
**Valid until:** 2027-01-21 (30 days) for the infrastructure pattern; the behaviour catalogue is valid until the pinned production files change (re-run the golden values if `Pathing.cs`, `ManifestParser.cs`, the converters or the persisted models are edited before execution).
