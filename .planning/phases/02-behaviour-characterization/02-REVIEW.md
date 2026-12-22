---
phase: 02-behaviour-characterization
reviewed: 2026-12-22T00:00:00Z
depth: standard
files_reviewed: 31
files_reviewed_list:
  - Stardrop/Utilities/Internal/ManifestParser.cs
  - Stardrop.Tests/Infrastructure/CultureScope.cs
  - Stardrop.Tests/Infrastructure/Fixtures.cs
  - Stardrop.Tests/Infrastructure/LegacyStaticsCollection.cs
  - Stardrop.Tests/Infrastructure/LegacyStaticsScope.cs
  - Stardrop.Tests/Infrastructure/LegacyStaticsTestBase.cs
  - Stardrop.Tests/Infrastructure/PersistedJson.cs
  - Stardrop.Tests/Infrastructure/TranslationParity.cs
  - Stardrop.Tests/CachePersistenceTests.cs
  - Stardrop.Tests/ClientDataPersistenceTests.cs
  - Stardrop.Tests/JsonConverterTests.cs
  - Stardrop.Tests/JsonToolsTests.cs
  - Stardrop.Tests/LegacyStaticsMetaTests.cs
  - Stardrop.Tests/LegacyStaticsScopeTests.cs
  - Stardrop.Tests/ManifestParserTests.cs
  - Stardrop.Tests/ModVersionTests.cs
  - Stardrop.Tests/NxmLinkTests.cs
  - Stardrop.Tests/PathingLegacyTests.cs
  - Stardrop.Tests/PathingPureTests.cs
  - Stardrop.Tests/PersistedEnumTests.cs
  - Stardrop.Tests/ProfilePersistenceTests.cs
  - Stardrop.Tests/SettingsPersistenceTests.cs
  - Stardrop.Tests/SimpleObscureTests.cs
  - Stardrop.Tests/Stardrop.Tests.csproj
  - Stardrop.Tests/ToolkitLegacyTests.cs
  - Stardrop.Tests/ToolkitTests.cs
  - Stardrop.Tests/TranslationParityRatchetTests.cs
  - Stardrop.Tests/TranslationParityTests.cs
  - Stardrop.Tests/VersionComparisonTests.cs
  - .gitattributes
  - CONTRIBUTING.md
findings:
  critical: 0
  warning: 2
  info: 4
  total: 6
status: issues_found
---

# Phase 2: Code Review Report

**Reviewed:** 2026-12-22
**Depth:** standard
**Files Reviewed:** 31 (the config list, plus `TempDirectory.cs`, `PathGuard.cs` and `Traits.cs`, which the reviewed files depend on)
**Status:** issues_found

## Summary

The suite builds and passes (562/562) under the default culture. I also ran it under `tr_TR` and `ar_SA` and with `TZ=Pacific/Auckland`, and repeated the default run to look for flakiness. Only `ar_SA` and `sv_SE` produce a failure; that is WR-01.

The static isolation holds up. `LegacyStaticsScope` snapshots and restores exact references and releases its tripwire on every exit path. The serial collection is wired correctly, and xUnit's inherited `[Collection]` on `LegacyStaticsTestBase` is honoured. `CultureScope` flows through the async-local culture and restores correctly. `TempDirectory` is per-test, has a sentinel guard, and cleans up with retries. Fixtures are protected by `-text` in `.gitattributes`, and the ratchet and canonical-baseline logic behaves correctly in both directions.

**ManifestParser fix (FIX-01):** the fix is correct and complete for the shapes that matter. I invoked `GetData` by reflection on inputs where the custom converters throw from inside `Read`:
- `UpdateKeys` of `[1.5]`, `[99999999999]`, `[true]` and `[{}]`
- `IsRequired` of `{}`, `5` and `[1]`
- a non-object element in `Dependencies`

All of them come back as `null`. The reader's `FormatException` and `InvalidOperationException` are re-wrapped as `JsonException` by System.Text.Json, so catching only `JsonException` is sufficient. The three call sites (`MainWindow.axaml.cs:3159`, `MainWindowViewModel.cs:509` and `:720`) all handle a null result.

No blockers. The concerns are one real culture-dependence flake in the test data and a weaker-than-advertised static-isolation guard.

## Warnings

### WR-01: Test JSON is built with culture-sensitive number formatting, so the suite fails on some locales

**File:** `Stardrop.Tests/SettingsPersistenceTests.cs:275` and `:288`
**Issue:** `Load($"{{\"PreferredNexusServer\":{number}}}")` interpolates an `int` using `CurrentCulture`. For the `-1` row of `Load_PreferredNexusServerNumber_UndefinedValueIsAcceptedAsIs`, cultures whose negative sign is not ASCII `-` produce invalid JSON. Reproduced:
- `LANG=sv_SE.UTF-8` gives U+2212 and `JsonReaderException`, so the test fails.
- `LANG=ar_SA.UTF-8` gives a U+061C prefix and the same failure.

`CultureScope` exists for exactly this class of problem but is applied only in `ToolkitLegacyTests`. The failure is a pure test-harness defect: the production read path is not involved. It would show up on a contributor's machine or a non-English CI runner as a failure unrelated to the change under test.
**Fix:**
```csharp
using System.Globalization;
...
var settings = Load($"{{\"PreferredNexusServer\":{number.ToString(CultureInfo.InvariantCulture)}}}");
```
Apply the same fix to line 275 (the positive-only theory, harmless today but the same pattern). Also consider putting a `CultureScope` in a shared base or `IDisposable` for every parallel test class that builds text from numbers.

### WR-02: `LegacyStaticsMetaTests` guard is a file-level text heuristic and is easy to defeat or evade silently

**File:** `Stardrop.Tests/LegacyStaticsMetaTests.cs:22-30`, `:129-151`
**Issue:** `TestSources_ReachingLegacyStatics_AreInLegacyStaticsCollection` is advertised as keeping TINF-05 true, but it has these gaps:
1. `IsInLegacyStaticsCollection` is `source.Contains("LegacyStaticsTestBase") || source.Contains("[Collection(LegacyStaticsCollection.Name)]")` over the whole file.
   - A file with two classes passes if only one is in the collection.
   - A comment or XML doc that merely mentions `LegacyStaticsTestBase` also passes.
2. The reference regex covers only `Program.(helper|settings|translation)`, `new Helper(`, `new Mod(`, some `Pathing.*`, `Toolkit.ToHumanReadableSize`, `CollectionCache.` and `.LoadTranslations(`.
   - `Toolkit.GetFileChecksum` is not matched, although its failure path dereferences `Program.helper`. `ToolkitTests` calls it today and only avoids the statics because it uses the happy path.
   - `Program.nxmLink`, `Program.assetLoader`, `Program.onBootStartSMAPI`, `Nexus.*` and `SMAPI.*` are not matched.
   - The scope also does not snapshot these statics.
3. Per-line matching of `//`, `/*` and `*` lines skips genuine code on a line that begins with `*`, for example a continued multiplication expression. This is unlikely and low impact.

The tripwire in `LegacyStaticsScope` is the real backstop, but it only fires if two scopes overlap in time, which is non-deterministic. A parallel test that mutates a static outside any scope is not detected at all.
**Fix:**
- Make the meta test per type, not per file. Use reflection to find the test classes, then use `Type.GetCustomAttributesData` (already available in the test) to assert that each class whose *own* source text matches the regex resolves to the LegacyStatics collection.
- Add `Toolkit\.GetFileChecksum` and the other static members to the regex, or invert the check: list the pure helpers that are allowed in parallel classes, and treat everything else as legacy.
- Add a test that asserts `Program.helper`, `Pathing.defaultHomePath` and the other statics are null when a parallel test class runs. This is only meaningful if it runs in the parallel phase, so a `[Fact]` outside the collection with a pre-scope snapshot is not enough; a note in the docs is the realistic fix.

## Info

### IN-01: Invisible U+FEFF literals embedded in test source

**File:** `Stardrop.Tests/ManifestParserTests.cs:140`, `Stardrop.Tests/SettingsPersistenceTests.cs:181`
**Issue:** The BOM test cases contain a literal zero-width U+FEFF character in the string. Rider, VS or a formatter that strips BOMs or invisible characters turns these rows into plain `{...}`. For `ManifestParserTests` that makes the row parse and the assertion `Assert.Null` fail. For `SettingsPersistenceTests` the row fails `ThrowsAny<JsonException>`. The failure is loud rather than silent, but the cause is invisible in the diff.
**Fix:** write the escape: `"﻿{\"Name\":\"A\"}"` and `"﻿{}"`.

### IN-02: `LegacyStaticsTestBase.Dispose` is non-virtual, and a throwing derived constructor leaks the tripwire

**File:** `Stardrop.Tests/Infrastructure/LegacyStaticsTestBase.cs:17-25`
**Issue:**
- The `Scope` is created in the base constructor and released in a plain public `Dispose()`.
- xUnit does not call `Dispose` when a derived constructor (or field initialiser) throws after the base constructor has run. `_active` then stays at 1 for the rest of the process, and every later legacy test fails with the misleading "Two LegacyStaticsScope instances are alive at once" message instead of the original error.
- A derived class that declares its own `Dispose()` hides the base one (CS0108), which leaks the scope in the same way.
- No derived class has a constructor today, so this is latent.

**Fix:** use the standard pattern and keep construction trivial.
```csharp
public void Dispose() { Dispose(true); GC.SuppressFinalize(this); }
protected virtual void Dispose(bool disposing) { if (disposing) Scope.Dispose(); }
```
Document that derived classes must not do fallible work in their constructors, or use `IAsyncLifetime.InitializeAsync` for setup.

### IN-03: `PersistedJson` source-location comments are incomplete and will rot

**File:** `Stardrop.Tests/Infrastructure/PersistedJson.cs:12-22`
**Issue:**
- The comments cite file:line pairs for the production option literals.
- The list is already incomplete: `Program.cs:205`, `Program.cs:224`, `MainWindow.axaml.cs:538`, `:550`, `:2466`, `:2730`, `:2749` and `MainWindowViewModel.cs:639`, `:908` also use these options.
- Line numbers drift on the next edit to those very large files.
- The drift risk is acknowledged in the type summary, but the line numbers add noise without protection.

**Fix:** drop the line numbers and describe the pattern (`new JsonSerializerOptions { AllowTrailingCommas = true }` inline at each read site). Better, add a test that greps `Stardrop/**/*.cs` for `new JsonSerializerOptions` literals and fails when a new variant (a different option set) appears. That makes the "copy by hand" contract enforceable until Phase 5.

### IN-04: `ManifestParser` rebuilds `JsonSerializerOptions` on every call, and the fallback is lossy by design

**File:** `Stardrop/Utilities/Internal/ManifestParser.cs:27`, `:32`, `:35`
**Issue:**
- The identical options object is constructed twice per call. A single `static readonly` field would remove the duplication, and also the chance of the two literals diverging (for example if comment handling changes in one only).
- The fallback strips every `\r` and `\n`, not just those inside string values. A manifest that has both a raw newline inside a string and a `//` line comment is therefore rejected, because the comment swallows the rest of the document. This is documented and pinned in `ManifestParserTests` (the `// c` row) and is acceptable for now, but it means "unparseable" means "unparseable after lossy normalisation".

**Fix:**
```csharp
private static readonly JsonSerializerOptions _options = new JsonSerializerOptions
{
    AllowTrailingCommas = true,
    ReadCommentHandling = JsonCommentHandling.Skip,
    PropertyNameCaseInsensitive = true
};
```
A newline-in-string-only repair needs a small tokenizer and can wait for the Phase 5 parser work.

---

_Reviewed: 2026-12-22_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
