---
phase: 02-behaviour-characterization
plan: 06
subsystem: testing
tags: [xunit, fixtures, system-text-json, profiles, caches, enums, characterization]
requires:
  - phase: 02-behaviour-characterization
    provides: Fixtures loader and PersistedJson options mirror (plan 02-02)
provides:
  - Profile and ProfileExternal wire-format pins (v1.0.0, current, explicit nulls, export)
  - Versions.json, Keys.json, Links.json, Notion.json and collection cache wire-format pins
  - Persisted enum numbers as a tested wire contract
affects: [02-07, phase-05]
tech-stack:
  added: []
  patterns: [committed fixtures read via Fixtures.ReadText, PIN comments naming NULL-02 for wrong-but-current behaviour]
key-files:
  created:
    - Stardrop.Tests/ProfilePersistenceTests.cs
    - Stardrop.Tests/CachePersistenceTests.cs
    - Stardrop.Tests/PersistedEnumTests.cs
    - Stardrop.Tests/Fixtures/Persisted/profile.v1.0.0.json
    - Stardrop.Tests/Fixtures/Persisted/profile.current.json
    - Stardrop.Tests/Fixtures/Persisted/profile.explicit-nulls.json
    - Stardrop.Tests/Fixtures/Persisted/profile-external.json
    - Stardrop.Tests/Fixtures/Persisted/update-cache.json
    - Stardrop.Tests/Fixtures/Persisted/mod-keys.json
    - Stardrop.Tests/Fixtures/Persisted/links.json
    - Stardrop.Tests/Fixtures/Persisted/notion.json
    - Stardrop.Tests/Fixtures/Persisted/collection-install.json
  modified: []
key-decisions:
  - "Pins follow the observed .NET 8 behaviour; the one disagreement with research (null JsonDocument value) is re-pinned and listed below."
requirements-completed: [TEST-03]
status: complete
commits: 3
plan_head_before: b4ebed4deb892fd029fd71b67b6b30c776375e64
plan_head_after: pending orchestrator replay
actuals:
  tokens: 21000
  tasks: 3
  commits: 3
completed: 2026-12-22
---

# Phase 2 Plan 06: Profile, Cache and Persisted Enum Pins Summary

100 new tests pin the wire format of profiles, the export format, every cache file and the numeric value of every enum written to disk, against committed fake-value fixtures, with no production file touched.

## Accomplishments

- **Tracer (17 tests, ProfilePersistenceTests):** `profile.current.json` goes through `Fixtures.ReadText`, `PersistedJson.Read` into `Profile` and back out through `PersistedJson.Write`. Bare-string references are written back as bare strings and references with a SourceId as objects.
  - Older and current shapes: the v1.0.0 reconstruction (plain string ids, no Notes, no SourceId) loads with constructor defaults, and the current shape reads every member.
  - Degenerate input: `{}` keeps constructor defaults, the literal `null` returns null, and explicit nulls overwrite Name, SourceId, EnabledModIds, PreservedModConfigs and Notes (PIN NULL-02).
  - Lists: `[null, "", "a"]` keeps 3 elements of which two are null (PIN). The same id as a bare string, as an object and in different case keeps all three entries, with entries 0 and 1 equal and hashing equal. A null and an empty SourceId are not equal.
  - Smaller pins: `{"a": null}` in PreservedModConfigs, a note with missing members, JsonIgnore members not being read, a string where the list belongs throwing, and the serialised key order for `Profile` and for `ProfileExternal` (ModData first).
- **Caches (18 tests, Task 2):**
  - `UpdateCache`: its parameterised constructor means `{}` gives LastRuntime 0001-01-01 and empty Mods, `Mods:null` gives null, a lowercase key is not read, a string Status throws, and LastRuntime round-trips tick-exact as Utc.
  - Keys.json: `[]`, `null` and `[null]` are pinned, an object root throws, and the fixture round-trips entry by entry.
  - Links.json: Purpose 0, 1 and absent are read, undefined 42 is accepted (`Enum.IsDefined` false), a string Purpose throws, a missing Timestamp is 0001-01-01, and the fixture round-trips with equal ticks and Kind and a null Purpose staying null.
- **Notion and collection caches (Task 3):**
  - `PairedKeys`: base64 `AQID` and `BAUG` read as 1,2,3 and 4,5,6 and round-trip byte-exact. `{}` and explicit nulls give null arrays (PIN), and invalid base64 `!!` and the array form throw.
  - `CollectionInstall`: the lowercase `sourceid` key is read, `{}` keeps defaults, explicit nulls overwrite Mods, Rules and Name (PIN), a string Status throws, and the fixture round-trips through `PersistedJson.Collection`. The round trip also pins that the entry Status is a number on disk while SourceType and rule Type are names.
- **PersistedEnumTests (46 rows plus 8 member-count facts):** ModGrouping, NexusServers, CollectionModStatus, GameDetails.OS, NXMPurpose, WikiCompatibilityStatus, CollectionModSourceType and CollectionModRuleType.

## Task Commits

Commits were not made by the executor (see Commit note). The orchestrator replays them from the manifest, in this order:

1. Task 1 (tracer): `test(02-06): pin Profile and ProfileExternal wire format from v1.0.0 to today` (5 files)
2. Task 2: `test(02-06): pin update, key and link cache wire formats` (4 files)
3. Task 3: `test(02-06): pin Notion and collection caches and persisted enum numbers` (4 files)

`Stardrop.Tests/CachePersistenceTests.cs` is changed by Tasks 2 and 3. The Task 2 manifest entry carries a snapshot (`snap-02-06-t2-CachePersistenceTests.cs`) of the file as it stood at the end of Task 2, so each commit builds and passes on its own. No production (`Stardrop/`) file is involved in any commit.

Commit note: commits are unsigned (the sandbox has no gpg-agent; the user approved this). The executor did not run `git commit` or stage anything.

## Verification

- .NET 8 confirmation: SDK 8.0.428 (Nix-wrapped, not .NET 10) ran every run below. The pre-commit hook will repeat the check on each replayed commit; `nix develop` could not be started in the sandbox.
- `ProfilePersistenceTests`: 17 of 17 passed. At the end of Task 2, `CachePersistenceTests` was 18 of 18.
- `CachePersistenceTests` plus `PersistedEnumTests`: 83 of 83 passed (plan minimum 80).
- Full suite on SDK 8.0.428 after `dotnet build --no-incremental`: 522 total, 522 passed, 0 failed. The `Category=Unit` run is also 522 of 522, so no class is untagged. The baseline of 422 plus 17, 18 and 65 new tests equals 522.
- Gates: `git status --porcelain -- Stardrop/` is empty, no 9+ character Key/Lock/Vector value in any fixture, no fixture timestamp has an offset, no real paths in fixtures, no `!` null-forgiving operator in the new files, the v1.0.0 fixture contains neither `Notes` nor `SourceId`, and PIN markers are present.

### Catalogue deviations (.NET 8 vs research)

| Value | Research (.NET 10) | Observed on .NET 8 | Action |
|-------|--------------------|--------------------|--------|
| `PreservedModConfigs` entry `{"a":null}` | entry with a null `JsonDocument` | entry with a non-null `JsonDocument` whose root has `ValueKind.Null` (the JsonDocument converter handles null itself) | re-pinned to the observed value in `Load_PreservedConfigNullValue_KeepsEntryWithNullKindDocument` (PIN NULL-02) |

Every other pin from research section I passed unchanged. The .NET 10 observation of the value above was not re-run, so whether it is a version difference or a research error is unknown. Neither matters for CI, which runs .NET 8.

## Deviations from Plan

### Auto-fixed Issues

None. Small notes:

- The plan's behaviour list for Task 2 has 14 facts and 3 theory rows (17). The class has 18 because `UpdateCache_RoundTrip_PreservesFixtureMods` was added, so the `update-cache.json` fixture also round-trips (the plan's `LastRuntime` tick test uses an inline string).
- Enum comment accuracy: the plan says all of the listed enums are stored as numbers. In the collection cache, `CollectionModSourceType` (JsonStringEnumConverter) and `CollectionModRuleType` (FlexibleEnumConverter) are written by name, and `WikiCompatibilityStatus` is a name only in the SMAPI web response but a number in Versions.json. The class comment in `PersistedEnumTests` says this. Their numbers are pinned anyway, as the plan asks.
- The `collection-install.json` fixture therefore carries `"SourceType": "Nexus"` and rule `"Type": "Requires"` as names and the entry `"Status": 3` as a number, as `CollectionCache` writes them.
- Exception assertions use `Assert.ThrowsAny<JsonException>`, as in 02-02.
- The `profile.explicit-nulls.json` fixture has Name, SourceId, EnabledModIds, PreservedModConfigs and Notes as null (IsProtected is omitted, since a null on a bool throws).

**Total deviations:** none affecting scope or behaviour.

## FIX-01 / NULL-02 candidates noticed

- Explicit nulls reach the models: `Profile.Name`, `EnabledModIds`, `PreservedModConfigs` and `Notes`, `ProfileExternal.ModData`, `UpdateCache.Mods`, `PairedKeys.Lock` and `Vector`, and `CollectionInstall.Mods`, `Rules` and `Name` all become null while their types are non-nullable.
- `ModReferenceConverter` returns null for a null or empty id, so `EnabledModIds` can hold null elements, which `List<ModReference>` does not declare. Keys.json can also hold null elements.
- `ModNote` is a record with non-nullable `UniqueId` and `Note`, which are null when the file omits them.
- `Links.json` accepts an undefined `Purpose` number (42).

All are pinned with PIN comments naming NULL-02 / Phase 5; none was changed.

## Authentication Gates

None. Commit signing is the only environment limit: no gpg-agent in the sandbox, so commits are unsigned (user approved).

## Known Stubs

None.

## Threat Flags

None. The fixtures contain only fake values (ids `Fixture.ModA`, key `fixturekey`, Notion bytes `AQID` and `BAUG`, author `Fixture Author`, Nexus URLs under `/stardewvalley/mods/1`). T-02-16 is mitigated by the 9+ character gate over every Key/Lock/Vector fixture value.

## Pending Human Checks

- Run `dotnet test Stardrop.Tests/Stardrop.Tests.csproj` from `nix develop` on SDK 8.0.x and confirm 522 passing (or confirm the pre-commit hook was green at each replayed commit).

## Self-Check: PASSED

All 3 test classes and 9 fixtures exist in the working tree, `git status --porcelain -- Stardrop/` is empty, and the manifest has the 3 task entries (Task 2 with its snapshot) plus the final docs entry.
