---
phase: 02-behaviour-characterization
plan: 01
subsystem: testing
tags: [xunit, legacy-statics, pathing, test-infrastructure]
requires:
  - phase: 01-test-foundation-ci
    provides: TempDirectory, PathGuard, Traits, MetaTests
provides:
  - LegacyStatics serial xUnit collection (DisableParallelization)
  - LegacyStaticsScope (snapshot, redirect into temp dir, restore, live-scope tripwire)
  - LegacyStaticsTestBase abstract base
  - Pathing static-dependent builder pins
  - Permanent narrowed-statics guard (LegacyStaticsMetaTests)
affects: [02-02, 02-03, phase-03, phase-04, phase-05, phase-06]
tech-stack:
  added: []
  patterns: [serial collection plus per-test scope for process-wide statics, reflection and source-scan meta tests]
key-files:
  created:
    - Stardrop.Tests/Infrastructure/LegacyStaticsCollection.cs
    - Stardrop.Tests/Infrastructure/LegacyStaticsScope.cs
    - Stardrop.Tests/Infrastructure/LegacyStaticsTestBase.cs
    - Stardrop.Tests/PathingLegacyTests.cs
    - Stardrop.Tests/LegacyStaticsScopeTests.cs
    - Stardrop.Tests/LegacyStaticsMetaTests.cs
  modified: []
key-decisions:
  - "The Phase 1 blanket 'no app statics in Stardrop.Tests' grep is narrowed to 'statics only in LegacyStaticsScope.cs and LegacyStatics-collection classes', enforced by LegacyStaticsMetaTests."
requirements-completed: [TINF-05, TEST-01]
status: complete
commits: 2
plan_head_before: dc50b1a8ccdd30824b901f64ff450274b036e98d
plan_head_after: 6aff893c3e506db679427511b2279f39505d6c78
actuals:
  tokens: 0
  tasks: 2
  commits: 2
completed: 2026-12-22
---

# Phase 2 Plan 01: LegacyStatics Collection and Pathing Characterization Summary

Serial `LegacyStatics` xUnit collection with a snapshot/redirect/restore scope and live-scope tripwire, proven by 34 Pathing characterization tests and guarded permanently by scope and meta tests.

## Accomplishments

- `LegacyStaticsCollection` defines the serial collection (`DisableParallelization = true`). `LegacyStaticsTestBase` carries `[Collection]`, which derived classes inherit.
- `LegacyStaticsScope` redirects `Pathing` home/mod/game paths, `Program.settings`, `Program.translation` and `Program.helper` into a per-test `TempDirectory`. On dispose it closes the log listener and restores the exact previous references. An `Interlocked.CompareExchange` tripwire throws on a second live scope. Outside a scope the statics stay null, so a forgotten scope fails closed.
- `PathingLegacyTests` has 34 cases: 16 builder rows, collection path builders, `GetCollectionsFolderPath` (unset, blank, set), `GetCollectionSourceId` (first segment, folder itself, sibling prefix, null and empty input), `GetSmapiPath`, `SetSmapiPath` and `GetSmapiLogFolderPath`.
- `LegacyStaticsScopeTests` (6) and `LegacyStaticsMetaTests` (6) pin redirect, restore, tripwire and fail-closed behaviour. They also guard the parallelization flags and collection usage, and a source scan fails the suite if a test file that reaches an app static is outside the collection.

## Task Commits

1. Task 1 (tracer): `c4d3915` test(02-01): add LegacyStatics serial collection, scope and Pathing characterization
2. Task 2: `6aff893` test(02-01): add LegacyStatics scope behaviour tests and meta guards

Both task commits are unsigned. The sandbox could not reach `gpg-agent` (read-only GnuPG home), so the commit was made unsigned after the user approved that. The pre-commit hook (Category=Unit on SDK 8) ran and passed with 86/86 on the Task 2 commit.

## Verification

- .NET 8 confirmation: SDK 8.0.428 ran the full suite before the commits. The hook ran 74/74 for Task 1's staged state and 86/86 for the Task 2 commit.
- Four run totals (default parallel x3, Category=Unit, serial with `xUnit.ParallelizeTestCollections=false`): 86, 86, 86, 86, 86 (five runs, all failed=0, identical total). The baseline of 40 plus this plan's 46 equals 86.
- `PathingLegacyTests` filter: 34 passed. Scope and meta filter: 12 passed.
- Shell statics gate: no offenders. `PathingLegacyTests.cs` matches. No `DisableTestParallelization` and no `xunit.runner.json`. `git status` for `Stardrop/` is empty. No null-forgiving operators.

### Superseded Phase 1 rule

The literal Phase 1 (01-02 Task 1 verify) grep, "no `Program.helper`, `Program.settings`, `new Helper(` or `Pathing.` anywhere in Stardrop.Tests", is superseded by the narrower rule. App statics may appear only in `Infrastructure/LegacyStaticsScope.cs` and in classes in the LegacyStatics collection. The narrower rule is enforced permanently by `LegacyStaticsMetaTests.TestSources_ReachingLegacyStatics_AreInLegacyStaticsCollection`. Pure `Pathing` functions stay allowed everywhere.

### Catalogue deviations (.NET 8 vs research)

| Value | Research (.NET 10) | Observed on .NET 8 | Action |
|-------|--------------------|--------------------|--------|
| (none) | - | - | none; every Pathing pin passed unchanged on .NET 8 |

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] Hook environment**
- **Found during:** Task 1 commit
- **Issue:** The pre-commit hook runs `dotnet test` without the SourceLink-off properties, and SourceLink failed on the sandbox-masked `.gitmodules`.
- **Fix:** Exported `EnableSourceControlManagerQueries=false` and `EnableSourceLink=false` as environment variables for the commit, so the hook ran unmodified on SDK 8. No project file changed.

**2. [Rule 1 - Bug] Doc-comment wording tripped the plan's shell gate**
- **Found during:** Task 2 verify
- **Issue:** The doc comment in `LegacyStaticsCollection.cs` named the app statics, and the plan's shell gate (no comment skipping) flagged it.
- **Fix:** Reworded the comment. The C# meta scan skips comments and was unaffected.
- **Files modified:** `Stardrop.Tests/Infrastructure/LegacyStaticsCollection.cs`

**3. Nullable annotations.** The test project has nullable enabled, so the scope constructor uses `TempDirectory?` and the null-input theory parameter is `string?`. No `!` is used.

**Total deviations:** 2 auto-fixed, 1 note. **Impact:** none on scope or behaviour.

## Authentication Gates

None. One environment blocker: GPG signing failed because the sandbox cannot reach `gpg-agent`. The commits were handed to the coordinator and made unsigned with user approval.

## Known Stubs

None.

## Threat Flags

None.

## Pending Human Checks

- Run all tests in Rider twice (assumption A3: Rider honours `DisableParallelization`).
- Confirm the suite is green from `nix develop` on SDK 8.

## Self-Check: PASSED

All six files exist, both commits `c4d3915` and `6aff893` are ancestors of HEAD, and `git rev-list --count dc50b1a..HEAD` before this SUMMARY was 2.
