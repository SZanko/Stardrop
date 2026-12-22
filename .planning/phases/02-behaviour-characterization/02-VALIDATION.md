---
phase: "2"
slug: "behaviour-characterization"
# status lifecycle: draft (seeded by plan-phase) → validated (set by validate-phase §6)
# audit-milestone §5.5 distinguishes NOT-VALIDATED (draft) from PARTIAL (validated + nyquist_compliant: false) (#2117)
status: draft
nyquist_compliant: false
wave_0_complete: false
created: "2026-12-22"
---

# Phase 2 — Validation Strategy

> Per-phase validation contract for feedback sampling during execution.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | xUnit 2.9.3 + Microsoft.NET.Test.Sdk 18.13.0 + xunit.runner.visualstudio 3.1.5 |
| **Config file** | `Stardrop.Tests/Stardrop.Tests.csproj` (no `xunit.runner.json`; one collection per class, collections parallel) |
| **Quick run command** | `dotnet test Stardrop.Tests/Stardrop.Tests.csproj --no-restore --filter "Category=Unit&FullyQualifiedName~<ClassName>"` |
| **Full suite command** | `dotnet test Stardrop.Tests/Stardrop.Tests.csproj` (CI) and `--filter "Category=Unit"` (pre-commit hook) |
| **Order / parallelism check** | `dotnet test Stardrop.Tests/Stardrop.Tests.csproj -- xUnit.ParallelizeTestCollections=false`, plus the full command 3 times in a row |
| **Environment** | `nix develop` (SDK 8.0.x per `global.json`); CI `build.yml` test job is the arbiter |
| **Estimated runtime** | ~15 seconds |

---

## Sampling Rate

- **After every task commit:** Run the quick command for the class touched
- **After every plan wave:** Run the full suite 3 times and once with `ParallelizeTestCollections=false`
- **Before `/gsd-verify-work`:** Full suite must be green, on CI as well
- **Max feedback latency:** 30 seconds

---

## Per-Task Verification Map

Filled in by the planner from the plans' `<automated>` verify commands. Every command runs `dotnet test Stardrop.Tests/Stardrop.Tests.csproj -p:EnableSourceControlManagerQueries=false` from `${TMPDIR:-/tmp}` with a TRX logger (full command text in each PLAN.md `<verify>`), and checks the TRX `Counters` element: `passed >= N` and `failed="0"`. Each runnable command has a `<fails_when>` in its plan.

| Task ID | Plan | Wave | Requirement | Behaviour | Test Type | Automated Command (filter, threshold, extra gates) | File Exists | Status |
|---------|------|------|-------------|-----------|-----------|----------------------------------------------------|-------------|--------|
| 02-01-T1 | 02-01 | 1 | TINF-05, TEST-01 | LegacyStatics tracer: definition, scope, base; Pathing builders, `GetCollectionSourceId`, `GetSmapiPath` | unit (LegacyStatics) | `--filter "FullyQualifiedName~Stardrop.Tests.PathingLegacyTests"` passed >= 28; structure greps; `git status -- Stardrop/` empty | ❌ W0 (created by task) | ⬜ pending |
| 02-01-T2 | 02-01 | 1 | TINF-05 | Scope redirect/restore/tripwire/fail-closed nulls; meta guards; narrowed Phase 1 statics rule | unit + meta | `--filter "...LegacyStaticsScopeTests\|...LegacyStaticsMetaTests"` passed >= 12; full suite 3x default + Unit filter + `-- xUnit.ParallelizeTestCollections=false`, all failed=0, one identical total >= 80; statics shell gate; no assembly-wide opt-out | ❌ W0 | ⬜ pending |
| 02-02-T1 | 02-02 | 1 | TEST-03 | Fixture copy + loader + PersistedJson; Settings current shape, round trip, key order, degenerate input | unit | `--filter "FullyQualifiedName~Stardrop.Tests.SettingsPersistenceTests"` passed >= 11; fixture present in bin/Debug/net8.0/Fixtures | ❌ W0 | ⬜ pending |
| 02-02-T2 | 02-02 | 1 | TEST-03 | Settings v1.0.0/v1.10.0/explicit-null shapes, enum boundaries, key handling; `-text` | unit | same filter, passed >= 32; `git check-attr text` = unset; fixture shape greps | ❌ W0 | ⬜ pending |
| 02-02-T3 | 02-02 | 1 | TEST-03 | ClientData shapes, nulls, whole-object round trip, UTC tick-exact round trip | unit | `--filter "FullyQualifiedName~Stardrop.Tests.ClientDataPersistenceTests"` passed >= 14 with `RoundTrip_CurrentFixture_PreservesEveryMember` in the TRX; full suite total >= 85 and Unit passed == total; fixture secret gate | ❌ W0 | ⬜ pending |
| 02-03-T1 | 02-03 | 1 | TEST-01 (SC5 pin) | ManifestParser catalogue incl. today's JsonException throws; BOM over zip | unit | `--filter "FullyQualifiedName~Stardrop.Tests.ManifestParserTests"` passed >= 28 with pinned-throw names in TRX; no production change; BOM kept | ❌ W0 | ⬜ pending |
| 02-03-T2 | 02-03 | 1 | TEST-01 (SC5 fix, FIX-01 convention) | Unparseable manifest returns null; tests flipped in the fix commit | unit + git history | same filter passed >= 28 with `_ReturnsNull` names; pin commit precedes fix commit; fix commit touches exactly ManifestParser.cs and ManifestParserTests.cs | ❌ W0 | ⬜ pending |
| 02-04-T1 | 02-04 | 2 | TEST-01 | Pathing pure functions incl. zip-slip rows | unit `[Theory]` | `--filter "...PathingPureTests\|...LegacyStaticsMetaTests"` passed >= 50 | ❌ W0 | ⬜ pending |
| 02-04-T2 | 02-04 | 2 | TEST-01 | NXM link parsing and purpose | unit `[Theory]` | `--filter "FullyQualifiedName~Stardrop.Tests.NxmLinkTests"` passed >= 32 | ❌ W0 | ⬜ pending |
| 02-04-T3 | 02-04 | 2 | TEST-01 | Checksum, URL allow-list (parallel); sizes and failure logging (LegacyStatics, invariant culture) | unit | `--filter "...ToolkitTests\|...ToolkitLegacyTests"` passed >= 31; full default + serial equal totals >= 190 | ❌ W0 | ⬜ pending |
| 02-05-T1 | 02-05 | 2 | TEST-01 | Version comparison (GameDetails, changelog, SemVersion, Mod in LegacyStatics) | unit | `--filter "...VersionComparisonTests\|...ModVersionTests\|...LegacyStaticsMetaTests"` passed >= 36 | ❌ W0 | ⬜ pending |
| 02-05-T2 | 02-05 | 2 | TEST-01 | JSON converters; EnumParser (Phase 1 tests) | unit `[Theory]` | `--filter "...JsonConverterTests\|...EnumParserTests"` passed >= 105 | ✅ EnumParserTests / ❌ W0 converters | ⬜ pending |
| 02-05-T3 | 02-05 | 2 | TEST-01 (top-up) | JsonTools.Merge, SimpleObscure | unit | `--filter "...JsonToolsTests\|...SimpleObscureTests"` passed >= 12; full default + serial equal totals >= 240 | ❌ W0 | ⬜ pending |
| 02-06-T1 | 02-06 | 2 | TEST-03 | Profile / ProfileExternal shapes, nulls, duplicates, key order | unit | `--filter "FullyQualifiedName~Stardrop.Tests.ProfilePersistenceTests"` passed >= 17 | ❌ W0 | ⬜ pending |
| 02-06-T2 | 02-06 | 2 | TEST-03 | Versions.json, Keys.json, Links.json incl. write-read-equal round trips | unit | `--filter "FullyQualifiedName~Stardrop.Tests.CachePersistenceTests"` passed >= 17 with `ModKeys_RoundTrip_PreservesEveryEntry` and `Links_RoundTrip_PreservesEveryEntry` in the TRX | ❌ W0 | ⬜ pending |
| 02-06-T3 | 02-06 | 2 | TEST-03 | Notion.json, collection cache (both with round trips), persisted enum numbers | unit `[Theory]` | `--filter "...CachePersistenceTests\|...PersistedEnumTests"` passed >= 80 with `PairedKeys_RoundTrip_PreservesBytes` and `CollectionInstall_RoundTrip_PreservesMembers` in the TRX; full total >= 240, Unit passed == total; fixture secret gate | ❌ W0 | ⬜ pending |
| 02-07-T1 | 02-07 | 2 | TEST-02 (D-01) | Strict invariants per file; ratchet against committed baseline | unit | `--filter "FullyQualifiedName~Stardrop.Tests.TranslationParityTests"` passed >= 20 (switch unset); node check: baseline = 16 languages, 2801 missing, 20 extra | ❌ W0 | ⬜ pending |
| 02-07-T2 | 02-07 | 2 | TEST-02 (D-01) | Ratchet failure directions on synthetic data; CONTRIBUTING note | unit | `--filter "FullyQualifiedName~Stardrop.Tests.TranslationParityRatchetTests"` passed >= 20; full total >= 195, Unit passed == total; CONTRIBUTING greps | ❌ W0 | ⬜ pending |

Phase gate (after Wave 2 merges, run by the verifier): unfiltered suite 3 times in a row plus once with `-- xUnit.ParallelizeTestCollections=false`, all failed=0 with one identical total (about 555 tests by the plan estimates); `git log` shows `test(02-03): pin ...` before `fix(02-03): ... (FIX-01)`; CI `build.yml` test job green on .NET 8.

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

- [ ] `Stardrop.Tests/Infrastructure/LegacyStaticsCollection.cs`, `LegacyStaticsScope.cs`, `LegacyStaticsTestBase.cs` — collection definition (`DisableParallelization = true`), scope, abstract base (TINF-05) → plan 02-01 Task 1 (split into three files for the one-public-type-per-file convention)
- [ ] `Stardrop.Tests/Infrastructure/PersistedJson.cs`, `Fixtures.cs` → plan 02-02 Task 1; `CultureScope.cs` → plan 02-04 Task 3
- [ ] `Stardrop.Tests/Stardrop.Tests.csproj` — `<None Update="Fixtures\**" CopyToOutputDirectory="PreserveNewest" />` → plan 02-02 Task 1
- [ ] `.gitattributes` — `Stardrop.Tests/Fixtures/** -text` → plan 02-02 Task 2
- [ ] `Stardrop.Tests/LegacyStaticsMetaTests.cs` and `LegacyStaticsScopeTests.cs` — collection disables parallelization, no assembly-level opt-out, scope restores statics, statics null outside a scope, source scan narrowing the Phase 1 statics rule → plan 02-01 Task 2
- [ ] `Stardrop.Tests/Fixtures/Persisted/**` → plans 02-02 and 02-06; `Fixtures/i18n/parity-baseline.json` → plan 02-07 Task 1 (generated by `STARDROP_UPDATE_I18N_BASELINE=1`)
- [ ] Every new test class carries `[Trait(Traits.Category, Traits.Unit)]` (Phase 1 MetaTests; every plan's full-suite gate checks Unit passed == total)

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| Rider discovers the `LegacyStatics` collection and runs it serially (assumption A3) | TINF-05 | IDE behaviour cannot be checked from the CLI | `<human-check>` in plan 02-01 Task 2: open the solution in Rider from the dev shell, run all tests twice, confirm the LegacyStatics classes pass under Category Unit with the same count as `dotnet test` and no tripwire failure |
| Full suite green on the .NET 8 SDK before each commit lands (research assumption A5) | TEST-01..03, TINF-05 | The sandbox cannot start `nix develop`; the executors' automated runs use SDK 10 with RollForward | Commit-boundary rule in every plan plus a `<human-check>` in each plan's last task: commit from `nix develop` (the pre-commit hook runs the whole suite on SDK 8) or run `nix develop -c dotnet test Stardrop.Tests/Stardrop.Tests.csproj`; re-pin any .NET 8-only difference and list it in the SUMMARY "Catalogue deviations (.NET 8 vs research)" table |
| Line coverage number for the phase | TEST-01..03 | coverlet reads 0% on the local .NET 10 runtime | Read the coverage summary on the first CI run of `build.yml` |

---

## Validation Sign-Off

- [x] All tasks have `<automated>` verify or Wave 0 dependencies (planner: 18 tasks, each with at least one automated command and `<fails_when>`)
- [x] Sampling continuity: no 3 consecutive tasks without automated verify
- [x] Wave 0 covers all MISSING references (each new file is created by the task that first verifies it)
- [x] No watch-mode flags
- [ ] Feedback latency < 30s
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
