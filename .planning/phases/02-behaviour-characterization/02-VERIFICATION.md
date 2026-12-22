---
phase: 02-behaviour-characterization
verified: 2026-12-22T16:00:00Z
status: passed
score: 5/5 must-haves verified
covered_files:
  - ".gitattributes"
  - ".planning/phases/02-behaviour-characterization/02-01-PLAN.md"
  - ".planning/phases/02-behaviour-characterization/02-01-SUMMARY.md"
  - ".planning/phases/02-behaviour-characterization/02-02-PLAN.md"
  - ".planning/phases/02-behaviour-characterization/02-02-SUMMARY.md"
  - ".planning/phases/02-behaviour-characterization/02-03-PLAN.md"
  - ".planning/phases/02-behaviour-characterization/02-03-SUMMARY.md"
  - ".planning/phases/02-behaviour-characterization/02-04-PLAN.md"
  - ".planning/phases/02-behaviour-characterization/02-04-SUMMARY.md"
  - ".planning/phases/02-behaviour-characterization/02-05-PLAN.md"
  - ".planning/phases/02-behaviour-characterization/02-05-SUMMARY.md"
  - ".planning/phases/02-behaviour-characterization/02-06-PLAN.md"
  - ".planning/phases/02-behaviour-characterization/02-06-SUMMARY.md"
  - ".planning/phases/02-behaviour-characterization/02-07-PLAN.md"
  - ".planning/phases/02-behaviour-characterization/02-07-SUMMARY.md"
  - "CONTRIBUTING.md"
  - "Stardrop.Tests/CachePersistenceTests.cs"
  - "Stardrop.Tests/ClientDataPersistenceTests.cs"
  - "Stardrop.Tests/EnumParserTests.cs"
  - "Stardrop.Tests/Fixtures/Persisted/client-data.current.json"
  - "Stardrop.Tests/Fixtures/Persisted/client-data.explicit-nulls.json"
  - "Stardrop.Tests/Fixtures/Persisted/client-data.v1.0.0.json"
  - "Stardrop.Tests/Fixtures/Persisted/client-data.v1.9.0.json"
  - "Stardrop.Tests/Fixtures/Persisted/collection-install.json"
  - "Stardrop.Tests/Fixtures/Persisted/links.json"
  - "Stardrop.Tests/Fixtures/Persisted/mod-keys.json"
  - "Stardrop.Tests/Fixtures/Persisted/notion.json"
  - "Stardrop.Tests/Fixtures/Persisted/profile-external.json"
  - "Stardrop.Tests/Fixtures/Persisted/profile.current.json"
  - "Stardrop.Tests/Fixtures/Persisted/profile.explicit-nulls.json"
  - "Stardrop.Tests/Fixtures/Persisted/profile.v1.0.0.json"
  - "Stardrop.Tests/Fixtures/Persisted/settings.current.json"
  - "Stardrop.Tests/Fixtures/Persisted/settings.explicit-nulls.json"
  - "Stardrop.Tests/Fixtures/Persisted/settings.v1.0.0.json"
  - "Stardrop.Tests/Fixtures/Persisted/settings.v1.10.0.json"
  - "Stardrop.Tests/Fixtures/Persisted/update-cache.json"
  - "Stardrop.Tests/Fixtures/i18n/parity-baseline.json"
  - "Stardrop.Tests/Infrastructure/CultureScope.cs"
  - "Stardrop.Tests/Infrastructure/Fixtures.cs"
  - "Stardrop.Tests/Infrastructure/LegacyStaticsCollection.cs"
  - "Stardrop.Tests/Infrastructure/LegacyStaticsScope.cs"
  - "Stardrop.Tests/Infrastructure/LegacyStaticsTestBase.cs"
  - "Stardrop.Tests/Infrastructure/PathGuard.cs"
  - "Stardrop.Tests/Infrastructure/PersistedJson.cs"
  - "Stardrop.Tests/Infrastructure/TempDirectory.cs"
  - "Stardrop.Tests/Infrastructure/Traits.cs"
  - "Stardrop.Tests/Infrastructure/TranslationParity.cs"
  - "Stardrop.Tests/Infrastructure/UnsafePathException.cs"
  - "Stardrop.Tests/JsonConverterTests.cs"
  - "Stardrop.Tests/JsonToolsTests.cs"
  - "Stardrop.Tests/LegacyStaticsMetaTests.cs"
  - "Stardrop.Tests/LegacyStaticsScopeTests.cs"
  - "Stardrop.Tests/ManifestParserTests.cs"
  - "Stardrop.Tests/MetaTests.cs"
  - "Stardrop.Tests/ModVersionTests.cs"
  - "Stardrop.Tests/NxmLinkTests.cs"
  - "Stardrop.Tests/PathGuardTests.cs"
  - "Stardrop.Tests/PathingLegacyTests.cs"
  - "Stardrop.Tests/PathingPureTests.cs"
  - "Stardrop.Tests/PersistedEnumTests.cs"
  - "Stardrop.Tests/ProfilePersistenceTests.cs"
  - "Stardrop.Tests/SettingsPersistenceTests.cs"
  - "Stardrop.Tests/SimpleObscureTests.cs"
  - "Stardrop.Tests/Stardrop.Tests.csproj"
  - "Stardrop.Tests/TempDirectoryTests.cs"
  - "Stardrop.Tests/ToolkitLegacyTests.cs"
  - "Stardrop.Tests/ToolkitTests.cs"
  - "Stardrop.Tests/TranslationParityRatchetTests.cs"
  - "Stardrop.Tests/TranslationParityTests.cs"
  - "Stardrop.Tests/VersionComparisonTests.cs"
  - "Stardrop/Utilities/Internal/ManifestParser.cs"
covered_digest: "v4:sha256:886d82fe39f443fb5892474edc88793c7a8dbd1e0e17226ae7e7a299e1514b06"
behavior_unverified: 0
overrides_applied: 0
---

# Phase 2: Behaviour Characterization Verification Report

**Phase Goal:** Tests pin the current behaviour of the pure utilities, the translation files and every persisted JSON format. Later refactors then have a safety net that shows any change in behaviour.
**Verified:** 2026-12-22
**Status:** passed
**Re-verification:** No, initial verification

## Goal Achievement

The goal is achieved. The suite builds with 0 errors and passes 562/562. I ran it five times (default, repeated, `xunit.parallelizeTestCollections=false`, and under `LC_ALL=tr_TR.UTF-8`), each time green. I also ran three mutation checks against production code, and the tests failed for each. The mutations were reverted with `git checkout`, and `git status` shows no tracked modifications.

### Observable Truths (ROADMAP Success Criteria)

| #   | Truth | Status | Evidence |
| --- | ----- | ------ | -------- |
| 1 | `[Theory]` tests pin Pathing pure functions, ManifestParser (BOM, comments, trailing commas), NXM parsing, EnumParser, JSON converters, checksum and version comparison, and pass on Linux | ✓ VERIFIED | `PathingPureTests` (10 Theory, 45 InlineData), `ManifestParserTests` (comments, trailing commas, `GetDataAsync` zip entries with UTF-8 and UTF-16LE BOM), `NxmLinkTests`, `EnumParserTests`, `JsonConverterTests` (12 Theory, 89 InlineData), `ToolkitTests` (checksum, URL allow-list, sizes), `VersionComparisonTests`, `ModVersionTests`. All run green on the Linux sandbox. Mutation M1 (remove the zip-slip `..` guard in `Pathing.GetSafeDestinationPath`) failed 5 `PathingPureTests` cases. M2 (drop the trailing separator in `IsSameOrUnder`) failed `IsSameOrUnder_Pairs(a/bc, a/b)`. |
| 2 | A key-parity test fails whenever an `i18n/*.json` file lacks a `default.json` key or has one `default.json` lacks | ✓ VERIFIED (per locked decision D-01, see note) | `TranslationParityTests.KeyParity_MatchesCommittedBaseline` compares every language against `default.json` and a committed baseline (`Fixtures/i18n/parity-baseline.json`, 16 languages, about 3,000 pre-existing gaps recorded). Any new missing or extra key fails, and so does any baseline entry that is no longer drifting. `TranslationParityRatchetTests` (15 facts) proves both failure directions on synthetic data. `LanguageFile_SatisfiesStrictInvariants` runs per file with no baseline (no duplicate keys, string values only, none empty, parses with production options). The `STARDROP_UPDATE_I18N_BASELINE=1` switch is refused under `CI=true`. CONTRIBUTING.md documents it. |
| 3 | `Settings`, `ClientData`, `Profile` and the cache types round-trip, and fixtures with explicit nulls, missing keys and older-release shapes load to today's outcome, pinned even where wrong | ✓ VERIFIED | 17 fixtures in `Fixtures/Persisted/`: settings v1.0.0, v1.10.0, current and explicit-nulls; client-data v1.0.0, v1.9.0, current and explicit-nulls; profile v1.0.0, current and explicit-nulls; profile-external; update-cache, mod-keys, links, notion and collection-install. `SettingsPersistenceTests` has RoundTrip, explicit-null and older-release tests. Wrong behaviour is pinned and tagged `PIN`, for example explicit null overwriting the "Stardrop" default, an explicit null on a value type throwing `JsonException`, and an undefined enum number accepted as is. Each such pin names its owner (NULL-02 or FIX-01 in Phase 5). `ClientDataPersistenceTests`, `ProfilePersistenceTests`, `CachePersistenceTests` and `PersistedEnumTests` cover the rest. `.gitattributes` `-text` protects the fixtures. The csproj copies them to the output. |
| 4 | Legacy-static tests run serially in the `LegacyStatics` collection, all other tests run in parallel, and repeated full runs pass independent of order | ✓ VERIFIED | `LegacyStaticsCollection` is a `[CollectionDefinition(..., DisableParallelization = true)]`. `LegacyStaticsTestBase` carries the `[Collection]` attribute. Derived classes are `PathingLegacyTests`, `ModVersionTests` and `ToolkitLegacyTests`. `LegacyStaticsScope` snapshots, redirects into a temp directory, restores, and trips on overlap. `LegacyStaticsMetaTests` guard that only this collection disables parallelism, that there is no assembly-level `CollectionBehavior`, that `[Collection]` is used only for this collection, and that source files reaching the statics sit in the collection. Five full runs (default x3, serial, `tr_TR`) were all 562/562. |
| 5 | The `ManifestParser` fallback `JsonException` is fixed in its own commit and its test flips from pinned-buggy to correct (first FIX-01 use) | ✓ VERIFIED | Pin commit `bd0d793` is test-only (`GetData_UnparseableEvenAfterNewlineStripping_PinnedThrowsJsonException`, `Assert.Throws<JsonException>`). Fix commit `681aff7` `fix(02-03)` touches only `ManifestParser.cs` (+8/-1, `try/catch (JsonException) { return null; }`) and `ManifestParserTests.cs`, where the same 11 shapes plus the zip entry now assert `Assert.Null`. It is the only production-source change in the phase (`git diff dc50b1a HEAD -- Stardrop/`). Mutation M3 (revert the catch) failed the flipped tests. |

**Score:** 5/5 truths verified (0 present but behaviour-unverified)

**Note on SC2.** Read literally, "fails whenever any file is missing a key" would turn today's suite red, because 15 of 16 languages carry pre-existing gaps (for example `de` is missing 288 keys). The phase pins that state with a committed per-language ratchet. This was the user's locked decision D-01 (02-RESEARCH.md open question 1, marked RESOLVED: "user decision D-01 captured during planning"). It matches the phase goal of pinning current behaviour. Any new drift, or any filled gap left in the baseline, fails. ROADMAP.md still carries the literal wording. You may want to reword SC2 to mention the baseline, so the roadmap text and the shipped behaviour agree.

### Required Artifacts

| Artifact | Expected | Status | Details |
| -------- | -------- | ------ | ------- |
| `Stardrop.Tests/Infrastructure/LegacyStaticsCollection.cs`, `LegacyStaticsScope.cs`, `LegacyStaticsTestBase.cs` | Serial collection, scope, base | ✓ VERIFIED | Substantive and used by 3 derived classes plus `LegacyStaticsScopeTests` |
| `Stardrop.Tests/Infrastructure/Fixtures.cs`, `PersistedJson.cs`, `CultureScope.cs` | Fixture loader, option mirror, culture helper | ✓ VERIFIED | Used by the persistence tests |
| `Stardrop.Tests/Infrastructure/TranslationParity.cs` | Parity helper (drift, ratchet, baseline serialisation) | ✓ VERIFIED | Used by both parity test classes |
| `Stardrop.Tests/Fixtures/Persisted/*.json` (17), `Fixtures/i18n/parity-baseline.json` | Committed fixtures | ✓ VERIFIED | Present, copied to the output, read by tests |
| 18 test classes (Pathing, Manifest, Nxm, Toolkit, Version, Converters, JsonTools, SimpleObscure, Settings, ClientData, Profile, Cache, PersistedEnum, parity x2, legacy x2, etc.) | Characterization tests | ✓ VERIFIED | Substantive: 562 tests, mutation-sensitive (see above) |
| `Stardrop/Utilities/Internal/ManifestParser.cs` | FIX-01 fix | ✓ VERIFIED | `try/catch (JsonException)` returns null |
| `CONTRIBUTING.md` Translations section, `.gitattributes` | Workflow doc, fixture protection | ✓ VERIFIED | Present |

### Key Link Verification

| From | To | Via | Status | Details |
| ---- | -- | --- | ------ | ------- |
| `Stardrop.Tests.csproj` | `Fixtures/**` | `<None Update CopyToOutputDirectory>` | ✓ WIRED | Fixtures resolve at run time (tests pass) |
| `Stardrop.Tests.csproj` | `Stardrop/i18n/*.json` | project reference content copy to `bin/.../i18n` | ✓ WIRED | `TranslationParityTests.I18nFolder_ContainsDefaultAndTranslations` passes |
| `PathingLegacyTests`, `ModVersionTests`, `ToolkitLegacyTests` | `LegacyStatics` collection | inheriting `LegacyStaticsTestBase` | ✓ WIRED | Checked by `LegacyStaticsMetaTests.LegacyStaticsTestBase_DerivedClasses_ResolveToLegacyStaticsCollection` |
| `InternalsVisibleTo Stardrop.Tests` | internal types under test | `Stardrop.csproj:56` | ✓ WIRED | Tests reach `ManifestParser`, `Pathing` and others |

### Data-Flow Trace (Level 4)

Not applicable. The phase delivers tests and fixtures, with no dynamic-data rendering artifacts.

### Behavioral Spot-Checks

| Behavior | Command | Result | Status |
| -------- | ------- | ------ | ------ |
| Build | `dotnet build --no-incremental Stardrop.Tests/Stardrop.Tests.csproj` | 0 errors | ✓ PASS |
| Full suite | `dotnet test Stardrop.Tests/Stardrop.Tests.csproj` | 562 passed, 0 failed | ✓ PASS |
| Repeat and serial runs (x4) | `dotnet test --no-build` (default x2, `xunit.parallelizeTestCollections=false`, `xunit.parallelizeAssembly=true`) | 562/562 each | ✓ PASS |
| Locale robustness | `LC_ALL=tr_TR.UTF-8 dotnet test --no-build` | 562/562 | ✓ PASS |
| Mutation M1: delete zip-slip guard | edit then test | 5 `PathingPureTests` fail | ✓ DETECTED |
| Mutation M2: drop separator in `IsSameOrUnder` | edit then test | `IsSameOrUnder_Pairs(a/bc, a/b)` fails | ✓ DETECTED |
| Mutation M3: revert FIX-01 catch | edit then test | 8+ `ManifestParserTests` fail | ✓ DETECTED |
| Working tree clean after mutations | `git status --short \| grep -v '^??'` | empty | ✓ PASS |

### Probe Execution

No probes are declared for this phase. Step 7c is skipped.

### Requirements Coverage

Every ID in the PLAN frontmatter was cross-referenced against REQUIREMENTS.md. Each of the four IDs the phase owns (TEST-01, TEST-02, TEST-03, TINF-05) is claimed by at least one plan. REQUIREMENTS.md maps no other requirement to Phase 2, so there are no orphans.

| Requirement | Source Plan | Description | Status | Evidence |
| ----------- | ----------- | ----------- | ------ | -------- |
| TEST-01 | 02-01, 02-03, 02-04, 02-05 | Pure utilities covered: Pathing, ManifestParser, NXM parsing, EnumParser, converters, checksum, version comparison | ✓ SATISFIED | SC1 evidence above. Mutation-checked. |
| TEST-02 | 02-07 | Every `i18n/*.json` has the same keys as `default.json` (parity test) | ✓ SATISFIED (ratcheted per D-01) | SC2 evidence and note above |
| TEST-03 | 02-02, 02-06 | Persisted types round-trip and load safely from fixtures with nulls, missing keys, older shapes | ✓ SATISFIED | SC3 evidence above |
| TINF-05 | 02-01 | Legacy-static tests run in a serial `LegacyStatics` collection, all others in parallel | ✓ SATISFIED | SC4 evidence above |

REQUIREMENTS.md still shows these four as `[ ]` / "Pending". The orchestrator should tick them when it commits.

### Anti-Patterns Found

No `TBD`, `FIXME` or `XXX` markers, and no TODO or HACK, in any phase-modified file. The two open review warnings are advisory and are not must-have failures.

| File | Line | Pattern | Severity | Impact |
| ---- | ---- | ------- | -------- | ------ |
| `Stardrop.Tests/SettingsPersistenceTests.cs` | 275, 288 | WR-01: `int` interpolated into JSON under `CurrentCulture`, so `sv_SE` and `ar_SA` turn `-1` into invalid JSON | ⚠️ Warning | A test-harness defect on non-English machines. The suite passes under `en`, `de` and `tr_TR`. It does not affect the phase goal. Fix with `number.ToString(CultureInfo.InvariantCulture)`. |
| `Stardrop.Tests/LegacyStaticsMetaTests.cs` | 22-30, 129-151 | WR-02: the guard is a file-level text heuristic that misses `Toolkit.GetFileChecksum`, `Program.nxmLink`, `Nexus.*` and `SMAPI.*` | ⚠️ Warning | No test misbehaves today. `ToolkitTests` uses only the happy path. The guard can miss a future parallel test that reaches those statics. |
| `Stardrop.Tests/ManifestParserTests.cs`, `SettingsPersistenceTests.cs` | 140, 181 | IN-01: literal invisible U+FEFF in test rows | ℹ️ Info | A BOM-stripping editor would break the rows loudly. |
| `Stardrop.Tests/Infrastructure/LegacyStaticsTestBase.cs` | 17-25 | IN-02: non-virtual `Dispose` | ℹ️ Info | Latent only, since no derived constructor exists. |
| `Stardrop.Tests/Infrastructure/PersistedJson.cs` | 12-22 | IN-03: file:line comments will rot | ℹ️ Info | Documentation only. |
| `Stardrop/Utilities/Internal/ManifestParser.cs` | n/a | IN-04: builds `JsonSerializerOptions` twice per call | ℹ️ Info | Performance only. |

All six items in `02-REVIEW-DISPOSITION.md` are still `open`. None blocks goal achievement. Fix WR-01 (a one-line change) before a contributor on a non-English locale hits it.

### Human Verification Required

None. The environment notes already scope the following out as separate items, not gaps: running the suite in Rider, running it from `nix develop`, and the unsigned commits (user-approved).

### Gaps Summary

No gaps. All five ROADMAP success criteria hold in the code and under execution. The phase made a single production change (the FIX-01 fix) and pinned the rest. The one wording mismatch, SC2's "fails whenever" against the committed ratchet baseline, follows the user's locked decision D-01 and is called out above. WR-01 and WR-02 are worth closing, but neither blocks the phase.

---

_Verified: 2026-12-22_
_Verifier: Claude (gsd-verifier)_
