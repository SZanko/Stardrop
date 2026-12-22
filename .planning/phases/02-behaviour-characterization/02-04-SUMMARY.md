---
phase: 02-behaviour-characterization
plan: 04
subsystem: testing
tags: [xunit, pathing, zip-slip, nxm, toolkit, characterization, culture-scope]
requires:
  - phase: 02-behaviour-characterization
    provides: LegacyStatics collection, LegacyStaticsTestBase, source-scan meta test (plan 02-01)
provides:
  - PathingPureTests (sanitizers, path comparison, zip-slip guard)
  - NxmLinkTests (TryParseModNxmLink, CalculatePurpose, ResolvePurpose)
  - ToolkitTests (checksum, URL allow-list, parallel) and ToolkitLegacyTests (checksum failure log, sizes, LegacyStatics)
  - CultureScope test helper (invariant culture, restored on dispose)
affects: [phase-03, phase-05, phase-07]
tech-stack:
  added: []
  patterns: [pure tests parallel, static-dependent Toolkit cases in LegacyStatics under CultureScope, TheoryData<string> rows assembled from one valid link]
key-files:
  created:
    - Stardrop.Tests/PathingPureTests.cs
    - Stardrop.Tests/NxmLinkTests.cs
    - Stardrop.Tests/ToolkitTests.cs
    - Stardrop.Tests/ToolkitLegacyTests.cs
    - Stardrop.Tests/Infrastructure/CultureScope.cs
  modified: []
key-decisions:
  - "All catalogue values from research held on .NET 8 unchanged; no production code changed."
requirements-completed: [TEST-01]
status: complete
commits: 4
plan_head_before: 594dfc00a629f895765083b691614b645e936124
plan_head_after: pending orchestrator replay
actuals:
  tokens: 4800
  tasks: 3
  commits: 4
completed: 2026-12-22
---

# Phase 2 Plan 04: Pathing, NXM and Toolkit Characterization Summary

The pure input-validation utilities are pinned: the archive-entry zip-slip guard, nxm:// link parsing with its unanchored and exception-throwing quirks, the Toolkit checksum, the http(s) URL allow-list with look-alike host rejection, and culture-stable size formatting.

## Accomplishments

- **PathingPureTests (47 rows, parallel):** `GetSafePathSegment` (unnamed fallback for null, blank and dot-only names, edge trimming, slash and NUL replacement built from char codes, platform characters derived from `Path.GetInvalidFileNameChars()`, custom replacement), `ReplaceInvalidFileNameCharacters` (no trimming), `GetSafeDestinationPath` (blank returns destination, eight combine rows, trailing separator tolerated) and `IsSamePath` / `IsSameOrUnder` (7 rows each, sibling-prefix guard). All five `..` rows return null, including `a/../b`, which would stay inside.
- **NxmLinkTests (34 tests, parallel):** six valid shapes (surrounding text, JSON-escaped slashes, `%20`, extra parameter), eleven non-matching shapes returning false with default outs, overflow keeping the domain, malformed escapes throwing, ten `CalculatePurpose` rows, null link, `ResolvePurpose` caching and preset behaviour.
- **ToolkitTests (20 rows, parallel):** MD5 of `hello` and empty content, five accepted and six rejected `TryGetWebAddress` inputs (rejections assert an empty out value), seven `IsFromSite` rows including both look-alike host spoofing guards.
- **ToolkitLegacyTests (12 cases, LegacyStatics):** missing file and directory both return null and log a Warning in the scope's Helper; `ToHumanReadableSize` at every threshold and one step either side under `CultureScope` with the default translation loaded; unloaded translation yields the missing-key text.
- **CultureScope:** sets `CurrentCulture` and `CurrentUICulture` to invariant and restores both in an idempotent Dispose.

## Task Commits

Commits are made by the orchestrator from the manifest, in this order. Each task's commit builds and passes on its own because the tasks touch disjoint new files. No snapshots are needed and no production file is involved.

1. Task 1 (tracer): `test(02-04): pin pure Pathing sanitizers, path comparison and zip-slip guard`
2. Task 2: `test(02-04): pin nxm link parsing and purpose resolution`
3. Task 3: `test(02-04): pin Toolkit checksum, URL allow-list and human-readable sizes`
4. Docs: `docs(02-04): complete Pathing, NXM and Toolkit characterization plan`

Commits are unsigned (the sandbox has no gpg-agent; user approved).

## Verification

- **.NET 8 confirmation:** SDK 8.0.428 ran the full suite. Task 1 filter: 53 passed (47 pathing rows + 6 meta). Task 2 filter: 34 passed. Task 3 filter: 32 passed (20 + 12). Full suite: 276 passed, 0 failed in default parallel (three runs) and serial (`xUnit.ParallelizeTestCollections=false`), identical totals. Baseline 163 plus 47, 34 and 32 equals 276.
- The source-scan meta test accepts `ToolkitLegacyTests` (in the collection) and does not flag the pure classes. `grep -cE 'ToHumanReadableSize|Program\.' Stardrop.Tests/ToolkitTests.cs` prints 0; no `!` null-forgiving operators; `git status --porcelain -- Stardrop/` is empty.
- The final 276 run was green after a clean rebuild (`dotnet build --no-incremental`). An earlier run on an incrementally built `Stardrop.dll` showed 12 ManifestParserTests failures from a stale binary predating the 02-03 fix; unrelated to this plan and gone after the rebuild.

### Catalogue deviations (.NET 8 vs research)

| Value | Research (.NET 10) | Observed on .NET 8 | Action |
|-------|--------------------|--------------------|--------|
| (none) | - | - | none; every pin passed unchanged on .NET 8 |

## FIX-01 candidates (not fixed here)

- `Regex.Unescape` on a malformed escape (`bad\u12`, `\q`) makes `TryParseModNxmLink` and `NXM.CalculatePurpose` throw an `ArgumentException` instead of returning false / Unknown. Pinned with `Assert.ThrowsAny<ArgumentException>`. Phase 5/7.
- `TryParseModNxmLink` assigns `domainName` before parsing the ids, so an overflowing mod id returns false with the domain already set. Pinned. Phase 5/7.
- `Pathing.IsSamePath` ignores case on case-sensitive file systems. Pinned.

## Deviations from Plan

None - plan executed exactly as written. The behaviours in the plan's task lists were implemented as given; every research-catalogue value matched on the first run.

## Authentication Gates

None.

## Known Stubs

None.

## Threat Flags

None. T-02-09 (zip-slip) and T-02-10 (URL spoofing) mitigations are pinned: five `..` rows return null, ftp / javascript / scheme-less input and both look-alike hosts are rejected.

## Pending Human Checks

- Run the suite from `nix develop` on SDK 8 at the commit boundary (research assumption A5); the executor ran SDK 8.0.428 directly with identical results.

## Self-Check: PASSED

All five files exist and the full suite is green (276/276) in default and serial runs.
