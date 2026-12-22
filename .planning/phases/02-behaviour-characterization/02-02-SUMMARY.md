---
phase: 02-behaviour-characterization
plan: 02
subsystem: testing
tags: [xunit, fixtures, system-text-json, settings, client-data, characterization]
requires:
  - phase: 01-test-foundation-ci
    provides: PathGuard, Traits, test project
provides:
  - Fixtures loader (PathGuard-confined, copied to the test output)
  - PersistedJson mirror of the production read and write JsonSerializerOptions
  - Settings.json wire-format pins (current, v1.0.0, v1.10.0, explicit nulls)
  - ClientData (Cache/Data.json) wire-format pins (current, v1.0.0, v1.9.0, explicit nulls)
  - .gitattributes -text protection for fixture bytes
affects: [02-06, 02-07, phase-05]
tech-stack:
  added: []
  patterns: [committed fixtures read via Fixtures.ReadText, production options mirrored in PersistedJson, PIN comments for wrong-but-current behaviour]
key-files:
  created:
    - Stardrop.Tests/Infrastructure/Fixtures.cs
    - Stardrop.Tests/Infrastructure/PersistedJson.cs
    - Stardrop.Tests/SettingsPersistenceTests.cs
    - Stardrop.Tests/ClientDataPersistenceTests.cs
    - Stardrop.Tests/Fixtures/Persisted/settings.current.json
    - Stardrop.Tests/Fixtures/Persisted/settings.v1.0.0.json
    - Stardrop.Tests/Fixtures/Persisted/settings.v1.10.0.json
    - Stardrop.Tests/Fixtures/Persisted/settings.explicit-nulls.json
    - Stardrop.Tests/Fixtures/Persisted/client-data.current.json
    - Stardrop.Tests/Fixtures/Persisted/client-data.v1.0.0.json
    - Stardrop.Tests/Fixtures/Persisted/client-data.v1.9.0.json
    - Stardrop.Tests/Fixtures/Persisted/client-data.explicit-nulls.json
  modified:
    - Stardrop.Tests/Stardrop.Tests.csproj
    - .gitattributes
key-decisions:
  - "Fixtures are copied with <None Update=\"Fixtures\\**\" CopyToOutputDirectory=\"PreserveNewest\" /> and read from AppContext.BaseDirectory, so tests never depend on the working directory."
  - "PersistedJson duplicates the production option sets (Read, Write, Collection) with a file:line citation each, instead of touching production code."
requirements-completed: [TEST-03]
status: complete
commits: 3
plan_head_before: 9994af0bd5c100629746793b0c49f83cf8e7ff29
plan_head_after: pending orchestrator replay
actuals:
  tokens: 8800
  tasks: 3
  commits: 3
completed: 2026-12-22
---

# Phase 2 Plan 02: Persisted-Format Fixtures, Settings and ClientData Pins Summary

Fixture loader plus production-options mirror, with 49 tests pinning the Settings.json and Cache/Data.json wire formats (round-trip, older-release shapes, explicit nulls, enum numbers, timestamps) against committed fake-value fixtures.

## Accomplishments

- **Tracer:** `settings.current.json` travels through the csproj copy, `Fixtures.ReadText`, `PersistedJson.Read` into `Settings`, then back out through `PersistedJson.Write` with every member preserved. The test project had no fixture support before this.
- **Settings (34 tests):**
  - Current shape: reads every one of the 23 members and round-trips them, and a default `Settings` writes exactly the 23 wire keys in the pinned order with `Language` written as JSON null.
  - Release shapes: the v1.0.0 and v1.10.0 reconstructions keep initializer defaults for the keys those releases lacked.
  - Degenerate input: `{}`, the literal `null` and six unparseable inputs (empty, array root, comments, truncated, BOM) are pinned.
  - Explicit nulls: reference members become null, and a null on a bool or enum member throws `JsonException` (PIN, Phase 5).
  - Enums: `PreferredNexusServer` numbers 0 and 7 map to named servers, 8, 99 and -1 are accepted as undefined values, and string enums throw.
  - Key handling: wrong-case and unknown keys are ignored, trailing commas are accepted, the legacy `Language` name is kept verbatim, and the Nexus key is base64 with `!!` throwing.
- **ClientData (15 tests):**
  - Round trip: the current fixture round-trips with tick-exact UTC timestamps (`.1234567Z` keeps ticks and Kind Utc), and an offset timestamp equals the UTC instant after `ToUniversalTime`.
  - Release shapes: the v1.0.0 shape loads with null `LastSessionData` and empty `ColumnOrder` and `IgnoredUpdates`, and the v1.9.0 shape loads with session and order data.
  - Degenerate input: `{}` leaves `ModInstallData` null (PIN), the literal `null` returns null, explicit nulls overwrite all five members (PIN), and `[null]` keeps a null list element (PIN).
  - Other pins: a missing timestamp reads as `DateTime.MinValue`, a partial `LastSessionData` keeps its defaults, wrong-typed values throw, and default serialisation writes the five wire keys in order.
- **Infrastructure:** `.gitattributes` has `Stardrop.Tests/Fixtures/** -text` (`git check-attr text` reports `unset`).

## Task Commits

Commits were not made by the executor (see Commit note). The orchestrator replays them from the manifest, in this order:

1. Task 1 (tracer): `test(02-02): add fixture loader, persisted JSON options and Settings tracer pins` (5 files)
2. Task 2: `test(02-02): pin Settings release shapes, explicit nulls, enums and key handling` (5 files)
3. Task 3: `test(02-02): pin ClientData round-trip, release shapes, nulls and timestamps` (5 files)

Commit note: commits are unsigned (the sandbox has no gpg-agent; the user approved this). The executor did not run `git commit` or stage anything.

## Verification

- .NET 8 confirmation: SDK 8.0.428 (the Nix-wrapped SDK, not .NET 10) ran every test run below. The pre-commit hook will repeat the check on each replayed commit.
- SettingsPersistenceTests: Task 1 state 11 of 11 passed, Task 2 state 34 of 34 passed.
- ClientDataPersistenceTests: 15 of 15 passed.
- Full suite on SDK 8.0.428: 135 total, 135 passed, 0 failed. The `Category=Unit` run is also 135 of 135, so no test is untagged. The baseline of 86 plus 11, 23 and 15 new tests equals 135.
- Gates: `git status --porcelain -- Stardrop/` is empty, no 9+ character Key/Lock/Vector value in any fixture, no fixture timestamp has an offset, no `!` null-forgiving operator in the new files.
- Not run: `nix develop`, which the sandbox cannot start. The SDK 8 runs above used the wrapped SDK directly.

### Catalogue deviations (.NET 8 vs research)

| Value | Research (.NET 10) | Observed on .NET 8 | Action |
|-------|--------------------|--------------------|--------|
| (none) | - | - | none; every pin from research section I passed unchanged on .NET 8.0.428 |

## Deviations from Plan

### Auto-fixed Issues

None. The plan was executed as written. Small notes:

- Exception assertions use `Assert.ThrowsAny<JsonException>` rather than an exact type, so a more derived `JsonException` also passes. The plan only asks for the exception type.
- The ClientData collection-entry timestamp `2024-07-08T09:10:11.5Z` is asserted to the millisecond.
- The `Load_PreferredNexusServerNumber` test is split into two theories (named values, undefined values). This keeps the five rows the plan asks for and makes the "undefined but accepted" outcome explicit with `Enum.IsDefined`.
- The Settings test count (34) is above the plan's minimum of 32 because of those split rows and the extra v1.0.0/v1.10.0 member checks.

**Total deviations:** none affecting scope or behaviour.

## Authentication Gates

None. Commit signing is the only environment limit: no gpg-agent in the sandbox, so commits are unsigned (user approved).

## Known Stubs

None.

## Threat Flags

None. The fixtures contain only fake values (user "fixture-user", key "AQID", paths under /fixture). `Fixtures.ReadText`, `ReadBytes` and `GetSourcePath` all resolve through `PathGuard.EnsureInside`.

## Pending Human Checks

- Run `dotnet test Stardrop.Tests/Stardrop.Tests.csproj` from `nix develop` on SDK 8.0.x and confirm 135 passing (or confirm the pre-commit hook was green at each commit).

## Self-Check: PASSED

All 12 new files and the two modified files (`Stardrop.Tests/Stardrop.Tests.csproj`, `.gitattributes`) exist in the working tree. The manifest has the 3 task entries and the final docs entry.
