---
phase: 02-behaviour-characterization
plan: 05
subsystem: testing
tags: [xunit, semver, json-converters, characterization, legacy-statics]
requires:
  - phase: 02-behaviour-characterization
    provides: LegacyStatics collection and LegacyStaticsTestBase (plan 02-01)
provides:
  - VersionComparisonTests (GameDetails, changelog ordering, SemVersion library semantics)
  - ModVersionTests (Mod version members in LegacyStatics)
  - JsonConverterTests (every converter, nested holder types)
  - JsonToolsTests and SimpleObscureTests (pure top-ups)
affects: [phase-05, phase-06]
tech-stack:
  added: []
  patterns: [nested private holder types to reach attribute-bound converters, structural JSON comparison with JsonNode.DeepEquals]
key-files:
  created:
    - Stardrop.Tests/VersionComparisonTests.cs
    - Stardrop.Tests/ModVersionTests.cs
    - Stardrop.Tests/JsonConverterTests.cs
    - Stardrop.Tests/JsonToolsTests.cs
    - Stardrop.Tests/SimpleObscureTests.cs
  modified: []
key-decisions:
  - "All catalogue values from research held on .NET 8 unchanged; no production code changed."
requirements-completed: [TEST-01]
status: complete
commits: 3
plan_head_before: 6d390268e47732f3bd574006556cd7317e72eeb7
plan_head_after: pending orchestrator replay
actuals:
  tokens: 14000
  tasks: 3
  commits: 3
completed: 2026-12-22
---

# Phase 2 Plan 05: Version Comparison and JSON Converter Characterization Summary

Version comparison is pinned at every reachable call site (including the "differs, not newer" SMAPI check and the SemVersion library semantics EXTR-07 must keep), and every JSON converter's accept, coerce and throw behaviour is pinned through nested holder types.

## Accomplishments

- **VersionComparisonTests (20 cases, parallel, pure):** `GameDetails.HasSMAPIUpdated` against an installed 4.0.8 (8 rows; an older 3.9.0 still counts as updated, `4.0.8-beta`, `4.0.8+build1` and `4.0` all differ; empty is false), the unparseable-version throw (`v4.0.8`, `garbage`), `ChangelogWindowViewModel.SortNewestFirst` ordering (parsed newest first, `v` prefix stripped for ordering only, four-part and junk keys trailing in insertion order) and HTML decoding, and the SemVersion library semantics (1 == 1.0 == 1.0.0, prerelease below release, `beta.2` below `beta.10`, build-metadata-only difference non-zero under `CompareSortOrderTo` but zero under `ComparePrecedenceTo`, leading `v` only with `Any`, four-part versions do not parse).
- **ModVersionTests (12 cases, LegacyStatics):** `Mod.IsModOutdated` against 1.2.0 (7 rows), an unparseable candidate throws `FormatException`, an unparseable own version becomes `0.0.0-bad-version` (`HasValidVersion` false, never outdated), `HasNewerVersion` guards with TryParse, and `HasAvailableUpdate` turns false once the ignored version equals the suggestion while `HasNewerVersion` stays true. Mod folders live inside the scope's temp `Mods` directory.
- **JsonConverterTests (101 cases, parallel, pure):** `FlexibleEnumConverter<NXMPurpose>` (11 read rows, array throws, write), `FlexibleInt32Converter` (17 rows) and `FlexibleInt64Converter` (9 rows) with object-token throws, `FlexibleNumberReader.ParseInt64(null)`, `BooleanConverter` and `BooleanConverterAssumeTrue` (8 read rows each, missing property false for both, non-boolean tokens throw `JsonException`, write throws `InvalidOperationException`), `ModKeyConverter` (7 read rows, 7 invalid tokens, write throws) and `ModReferenceConverter` (9 read rows, 4 invalid, 3 write rows, case-insensitive equality, null versus empty SourceId differ). The out-of-range floating inputs are deliberately absent (a comment names why).
- **JsonToolsTests (8) and SimpleObscureTests (5):** `JsonTools.Merge` compared structurally; `SimpleObscure` uses a fixed fake key (bytes 0..31) and IV (bytes 100..115) only. The empty string round-trips (pinned as observed).
- EnumParser coverage for TEST-01 comes from the 17 Phase 1 `EnumParserTests` cases, re-run in Task 2 (filtered run: 118 passed with the converter tests).

## Task Commits

Commits are made by the orchestrator from the manifest, in this order. The tasks touch disjoint new files, so each commit builds and passes on its own, no snapshots are needed and no production file is involved.

1. Task 1 (tracer): `test(02-05): pin version comparison from SemVersion semantics to Mod`
2. Task 2: `test(02-05): pin every JSON converter's read and write behaviour`
3. Task 3: `test(02-05): pin JsonTools.Merge and the SimpleObscure round trip`
4. Docs: `docs(02-05): complete version comparison and JSON converter characterization plan`

Commits are unsigned (the sandbox has no gpg-agent; user approved).

## Verification

- **.NET 8 confirmation:** SDK 8.0.428 ran the full suite. Task 1 filter (plus the meta tests): 38 passed. Task 2 filter (converters plus EnumParser): 118 passed. Task 3 filter: 13 passed. Full suite: 422 passed, 0 failed in default parallel (twice), `Category=Unit`, and serial (`xUnit.ParallelizeTestCollections=false`), identical totals. Baseline 276 plus 146 equals 422.
- Source-scan meta test accepts `ModVersionTests` (derives the base) and does not flag the pure classes. `VersionComparisonTests` has no `new Mod(` or `Program.` reference; `SimpleObscureTests` has no `File.` or `Pathing` reference. No null-forgiving operators. `git status --porcelain -- Stardrop/` is empty.
- Nested private holder types worked as is; no internal holders were needed.

### Catalogue deviations (.NET 8 vs research)

| Value | Research (.NET 10) | Observed on .NET 8 | Action |
|-------|--------------------|--------------------|--------|
| (none) | - | - | none; every pin, including exception types, passed unchanged on .NET 8 |

## FIX-01 candidates (not fixed here)

- `version.Replace("v", String.Empty)` in `NexusClient.GetFileByVersion` (NexusClient.cs:286, 310) and `MainWindow.axaml.cs:1713` turns `1.0.0-dev` into `1.0.0-de`. It needs an HTTP stub (Phase 5) and is not pinned here.
- `GameDetails.HasSMAPIUpdated` means "differs", so an older SMAPI counts as an update (pinned, 3.9.0 against 4.0.8). Build metadata also counts as different. EXTR-07 decides whether to correct it.
- `HasSMAPIUpdated(string)` throws on a `v`-prefixed or garbage version instead of returning false; `Mod.IsModOutdated` likewise throws `FormatException` on garbage (callers guard with TryParse). Pinned.
- `BooleanConverterAssumeTrue` is bypassed when the property is missing, so the default is false, not the assumed true (pinned).

## Deviations from Plan

None - plan executed exactly as written. Every research-catalogue value matched on the first run.

## Authentication Gates

None.

## Known Stubs

None.

## Threat Flags

None. T-02-13 (converter coercion) is mitigated by the pinned accept, coerce and throw rows; T-02-15 by the fixed fake key and the absence of file or Pathing access in `SimpleObscureTests`.

## Pending Human Checks

- Run the suite from `nix develop` on SDK 8 at the commit boundary (research assumption A5); the executor ran SDK 8.0.428 directly with identical results.

## Self-Check: PASSED

All five files exist and the full suite is green (422/422) in default, `Category=Unit` and serial runs.
