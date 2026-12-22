---
phase: 01-test-foundation-ci
plan: 02
subsystem: testing
tags: [xunit, tempdirectory, pathguard, symlink, coverlet, traits, gitignore]

requires:
  - phase: 01-test-foundation-ci
    provides: "Stardrop.Tests project, Traits constants, coverlet scope (plan 01)"
provides:
  - "TempDirectory: per-test stardrop-tests-* root with sentinel-guarded Dispose and guarded write/delete helpers"
  - "PathGuard.EnsureInside: containment check refusing traversal, prefix siblings, absolute paths, the root, and symlink escapes"
  - "MetaTests: suite fails if any test lacks a Unit/Integration Category trait"
  - ".gitignore rules for .direnv/ and stray coverage output"
  - "Proof that the coverage scope covers Models/Utilities/ViewModels and excludes Views, Program, App, ViewLocator and Converters"
affects: [01-03, 01-04, 01-05, phase-03-seams, phase-08-ci-gate]

actuals:
  tokens: 4300
  tasks: 2
  commits: 3
plan_head_before: 3f66505d2afac3c045d7c79ae9f65e58b3ecb014
plan_head_after: 0664800017373f161259ce680bab92ba2c8b9c28

tech-stack:
  added: []
  patterns:
    - "Every file-system test owns a TempDirectory; all harness writes/deletes go through PathGuard.EnsureInside"
    - "Trait values read via CustomAttributeData (xUnit v2 TraitAttribute keeps no readable members)"

key-files:
  created:
    - Stardrop.Tests/Infrastructure/UnsafePathException.cs
    - Stardrop.Tests/Infrastructure/PathGuard.cs
    - Stardrop.Tests/Infrastructure/TempDirectory.cs
    - Stardrop.Tests/PathGuardTests.cs
    - Stardrop.Tests/TempDirectoryTests.cs
    - Stardrop.Tests/MetaTests.cs
  modified:
    - .gitignore

key-decisions:
  - "Test files carry explicit using directives (no ImplicitUsings in the test project), matching EnumParserTests"
  - "No production code changed; the guard is a test-harness guarantee (assumption A1)"

patterns-established:
  - "Symlink tests return early on Windows (xUnit v2 has no dynamic skip) and only link to another TempDirectory root"

requirements-completed: [TINF-04, TINF-06, TINF-07, TINF-08]

duration: 10min
completed: 2026-12-21
status: complete
---

# Phase 1 Plan 02: Temp Directory Harness, Trait Meta-Test and Coverage Scope Proof Summary

**A symlink-aware PathGuard and sentinel-guarded TempDirectory give every later test a safe sandbox, MetaTests enforces the Unit/Integration trait contract, and a real Cobertura run proves the coverage scope. 40 tests pass, all tagged Unit.**

## Performance

- **Duration:** about 10 min
- **Tasks:** 2 (Task 1 as TDD RED then GREEN)
- **Files:** 6 created, 1 modified

## Accomplishments

- `PathGuard.EnsureInside(root, candidate, allowRoot)` resolves relative candidates against the root, uses separator-aware containment (no bare `StartsWith`), refuses the root itself unless `allowRoot`, and walks every component between candidate and root checking `LinkTarget`, failing closed on dangling or escaping links.
- `TempDirectory` creates its root with `Directory.CreateTempSubdirectory("stardrop-tests-")`, writes a sentinel file, routes `Resolve/CreateDirectory/WriteFile/DeleteFile/DeleteDirectory` through the guard, and `Dispose` deletes only sentinel-marked roots (3 retries, links not followed).
- 21 harness test cases (11 PathGuard cases, 10 TempDirectory cases) pin traversal, sibling-prefix, absolute-outside, root, symlink-to-outside, path-through-symlink, 16-way parallel uniqueness, dispose, sentinel-less dispose, symlink-safe dispose, and guarded helper refusals.
- `MetaTests` asserts every `[Fact]`/`[Theory]` carries a Category of Unit or Integration (non-vacuous via `Assert.NotEmpty`) and pins the trait literals.
- `.gitignore` gained `.direnv/`, `coverage.cobertura.xml`, `coveragereport/`.

## Task Commits

1. **Task 1 RED: failing PathGuard/TempDirectory tests** - `82e4183` (test) - build fails, types missing
2. **Task 1 GREEN: TempDirectory, PathGuard, UnsafePathException** - `a9390cb` (feat)
3. **Task 2: MetaTests and .gitignore rules** - `0664800` (test)

All on branch `gsd/phase-01-test-foundation-ci`, unsigned by user approval. `commits:` measured with `git rev-list --count 3f66505..HEAD` = 3.

## Verification Results

| Check | Result |
|---|---|
| RED: build of tests before implementation | FAIL as intended (CS0246 TempDirectory not found) |
| Task 1 gate 1: PathGuard+TempDirectory filter, TRX Counters | PASS: total=21 passed=21 failed=0; `stardrop-tests-*` dirs under TMPDIR before 0, after 0 |
| Task 1 gate 2: prohibition grep (no Program.helper/settings, new Helper(, Pathing.), PathGuard/CreateTempSubdirectory/SentinelFileName/LinkTarget present, block namespace | PASS |
| Task 2 gate 1: full run with `CollectCoverage=true` and `Category=Unit` run, TRX Counters | PASS: unfiltered total=40 passed=40 failed=0; Unit passed=40 failed=0 (equal); no `DisableTestParallelization` |
| Task 2 gate 2: Cobertura scope | PASS with anchored regex (see Deviations): 57 files, includes `Utilities/Internal/EnumParser.cs`, `Models/...`, `ViewModels/...`; none from Views, Program.cs, App.axaml.cs, ViewLocator.cs or top-level `Converters/`; lines-valid=4873 |
| Task 2 gate 3: ignore rules and git status | PASS: `.direnv/x`, `coverage.cobertura.xml`, `Stardrop.Tests/TestResults/coverage/coverage.cobertura.xml` ignored; no TestResults/coverage/bin/obj entries in `git status` |
| No commit contains `Stardrop/ViewModels/FlexibleOptionWindowViewModel.cs` | PASS (each commit's file list checked) |
| Two consecutive default-parallel runs green | PASS (full run, then Unit-filtered run, both 40/40) |

lines-covered reads 0% in the agent sandbox on SDK 10 (RESEARCH Pitfall 1, A6); not asserted here, as the plan states.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug in verify gate] Coverage-scope regex `Converters/` is too broad**
- **Found during:** Task 2, Cobertura scope check
- **Issue:** The plan's gate regex `Converters/` also matches in-scope JSON converters `Models/Nexus/Converters/*` and `Models/SMAPI/Converters/*` (legitimate Models code). The intent (RESEARCH/TINF-07) is to exclude the XAML value converters in top-level `Stardrop/Converters/`.
- **Fix:** Ran the same gate with `filename="Converters/` anchored to the top-level directory. It passes, and `Stardrop/Converters/EnumConverter.cs` and `EnumEqualsConverter.cs` do not appear in the report. No repo file changed. Plan 04/05 gates reusing this regex should be anchored the same way.
- **Files modified:** none
- **Commit:** n/a

### Minor notes

- The new test files use explicit `using System;` etc., since the test project does not enable ImplicitUsings.
- The ledger file from protocol 0c was not created; `plan_head_before` was taken from the parent of the first plan commit (`3f66505`), which is identical.

## Environment Notes

- Runs used SDK 10.0.404 from `$TMPDIR` (global.json pin), NuGet/DOTNET_CLI_HOME redirected into `$TMPDIR`, and `-p:EnableSourceControlManagerQueries=false` on every `dotnet test` because SourceLink cannot read the sandbox-denied untracked `.gitmodules` (same as plan 01). No repo change was made for this.
- The Rider discovery human-check (Task 2, Unit Tests window grouped by Category) is not scriptable and remains open for the Plan 05 / phase checkpoint.

## Requirement disposition

| Requirement clause | Phase 1 status | Where it is met | Remaining part and owner |
|---|---|---|---|
| TINF-04 (a): tests that touch the file system run in an isolated per-test temp directory that is cleaned up | Satisfied | `TempDirectory` (per-test `stardrop-tests-*` root, sentinel-guarded Dispose), proven by TempDirectoryTests | none |
| TINF-04 (b): destructive services refuse to operate outside a temp root under test | Satisfied at harness level | `PathGuard.EnsureInside` guards every write and delete the harness performs, proven by PathGuardTests (traversal, prefix sibling, absolute path, root deletion, symlink escape). No production destructive service is under test in Phase 1, and production code is unchanged (CONTEXT, Claude's Discretion) | Service level traced to Phase 3: SEAM-03 introduces `IAppPaths`, and Phase 3 success criterion 1 requires tests to build services with a temp-directory `IAppPaths` that never touches real user folders. The Phase 3 planner builds every such `IAppPaths` from a `TempDirectory` root, and decides there whether a production-visible guard is wanted (A1) |

## Known Stubs

None.

## Threat Flags

None. T-01-04 and T-01-05 are mitigated by PathGuard and its tests, T-01-06 by the prohibition grep gate; no packages were added (T-01-SC).

## Self-Check: PASSED

All six created files exist; commits 82e4183, a9390cb and 0664800 are ancestors of HEAD.
