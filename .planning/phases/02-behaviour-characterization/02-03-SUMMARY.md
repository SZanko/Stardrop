---
phase: 02-behaviour-characterization
plan: 03
subsystem: testing
tags: [xunit, manifest-parser, sharpcompress, bom, characterization, fix-01]
requires:
  - phase: 01-test-foundation-ci
    provides: Traits, test project, InternalsVisibleTo
provides:
  - ManifestParserTests (valid shapes, newline fallback, BOM over zip, unparseable cases)
  - ManifestParser fallback that returns null instead of throwing JsonException
affects: [phase-05]
tech-stack:
  added: []
  patterns: [pin commit then separate fix commit with the test flipped (FIX-01 convention), in-memory zip built with System.IO.Compression and opened with SharpCompress]
key-files:
  created:
    - Stardrop.Tests/ManifestParserTests.cs
  modified:
    - Stardrop/Utilities/Internal/ManifestParser.cs
key-decisions:
  - "Post-fix an unparseable manifest returns null with no logging (research A2); a leading U+FEFF in a string passed to GetData is not stripped and also returns null."
requirements-completed: [TEST-01]
status: complete
commits: 2
plan_head_before: 6f5ae1544028e3a5736105928b9c3771e7bc87b7
plan_head_after: pending orchestrator replay
actuals:
  tokens: 6500
  tasks: 2
  commits: 2
completed: 2026-12-22
---

# Phase 2 Plan 03: ManifestParser Characterization and FIX-01 Fix Summary

ManifestParser pinned (comments, trailing commas, any-case names, numeric update keys, AssumeTrue dependencies, raw-newline fallback, UTF-8 and UTF-16 BOM over a zip) and then fixed in a separate commit so an unparseable manifest returns null instead of an escaping JsonException.

## Accomplishments

- **Pin (28 tests):** 9 facts plus 8 theory rows (comment/trailing-comma, property case, raw newline) plus 11 unparseable rows. Valid shapes parse, `[541,"GitHub:a/b"]` becomes `["Nexus: 541","GitHub:a/b"]`, `UpdateKeys: null` stays null, `IsRequired` `"false"` is false and `"garbage"` is true, and a raw `\n` or `\r\n` inside a string parses through the fallback to `"AB"`. The literal `null` returns null and explicit null members reach the model.
- **Zip entries:** `GetDataAsync` over an in-memory zip parses both a UTF-8 BOM entry and a UTF-16 LE BOM entry (`StreamReader` strips the BOM).
- **Pinned bug:** the 11 malformed shapes (empty, whitespace, `not json`, truncated, single-quoted, unquoted property, array root, U+FEFF prefix, comment swallowed after newline stripping, wrong-typed `Version`, string `UpdateKeys`) and the `nope` zip entry threw `JsonException` out of the fallback.
- **Fix:** the second `Deserialize` in the `catch (JsonException)` branch is wrapped in its own try/catch that returns null. Only `ManifestParser.cs` changed in production; BOM, Allman braces, duplicated options and the existing comment are kept; no logging and no new using.
- **Flip:** `..._PinnedThrowsJsonException` became `GetData_UnparseableEvenAfterNewlineStripping_ReturnsNull` (11 rows) and `GetDataAsync_ZipEntryUnparseable_ReturnsNull`. Every other pin passed unchanged. This is the first use of the FIX-01 convention (FIX-01 itself stays owned by Phase 5).

## Task Commits

Commits were not made by the executor (see Commit note). The orchestrator replays them from the manifest, in this order:

1. Task 1 (tracer, pin): `test(02-03): pin ManifestParser behaviour on malformed manifests` (1 file, test only, snapshot of the pinned-buggy test file)
2. Task 2 (fix): `fix(02-03): ManifestParser returns null instead of throwing on unparseable manifest (FIX-01)` (2 files: ManifestParser.cs and the flipped ManifestParserTests.cs)

Commit note: commits are unsigned (the sandbox has no gpg-agent; the user approved this). The executor did not run `git commit` or stage anything.

## Verification

- .NET 8 confirmation: SDK 8.0.428 (the Nix-wrapped SDK) ran every test run below. The pre-commit hook will repeat the check on each replayed commit.
- Pin state (Task 1): `ManifestParserTests` 28 of 28 passed, 12 of them the pinned-throw cases. Full suite 163 total, 163 passed.
- Red state before the fix: after flipping the tests, 12 of 28 failed (the 11 unparseable rows plus the zip entry), as expected. Not committed.
- Fix state (Task 2): full suite 163 total, 163 passed, 0 failed (135 baseline plus 28 new). No `PinnedThrowsJsonException` name remains in the source, `catch (JsonException)` count is 2, `ManifestParser.cs` still begins with `ef bb bf`, and `git status --porcelain -- Stardrop/` shows only `ManifestParser.cs`.
- No `!` null-forgiving operators in the new test file; the build of the test project emits no new warnings.
- Not run: `nix develop`, which the sandbox cannot start.

### Catalogue deviations (.NET 8 vs research)

| Value | Research (.NET 10) | Observed on .NET 8 | Action |
|-------|--------------------|--------------------|--------|
| (none) | - | - | none; every pin from research section D passed unchanged on .NET 8.0.428. The one value the plan left open (a dependency with an absent `IsRequired`) reads as `true` (constructor default) and is pinned as such. |

## Deviations from Plan

### Auto-fixed Issues

None. The plan was executed as written.

**Total deviations:** none affecting scope or behaviour.

## Authentication Gates

None. Commit signing is the only environment limit: no gpg-agent in the sandbox, so commits are unsigned (user approved).

## Known Stubs

None.

## Threat Flags

None. Mitigations T-02-07 (malformed manifests no longer throw out of the parser) and T-02-08 (fix commit limited to two files and two catch clauses, no logging) are applied.

## Pending Human Checks

- Run `dotnet test Stardrop.Tests/Stardrop.Tests.csproj` from `nix develop` on SDK 8.0.x and confirm 163 passing (or confirm the pre-commit hook was green on each replayed commit).

## Self-Check: PASSED

`Stardrop.Tests/ManifestParserTests.cs` and the modified `Stardrop/Utilities/Internal/ManifestParser.cs` exist in the working tree, and the snapshot `snap-02-03-t1-ManifestParserTests.cs` exists in the scratchpad. The manifest has the 2 task entries and the final docs entry.
