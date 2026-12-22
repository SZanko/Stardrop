---
phase: 01-test-foundation-ci
verified: 2026-12-22T09:00:00Z
status: passed
score: 5/5 must-haves verified
covered_files:
  - ".claude/settings.json"
  - ".config/dotnet-tools.json"
  - ".envrc"
  - ".gitattributes"
  - ".githooks/pre-commit"
  - ".githooks/tests/pre-commit.test.sh"
  - ".github/scripts/coverage-summary.sh"
  - ".github/workflows/actions.lock"
  - ".github/workflows/build.yml"
  - ".github/workflows/nexus-mods-upload.yml"
  - ".github/workflows/nightly-build.yml"
  - ".github/workflows/package-and-release.yml"
  - ".github/workflows/package-and-upload.yml"
  - ".github/workflows/package.yml"
  - ".github/workflows/validate-issue-logs.yml"
  - ".github/workflows/version-build.yml"
  - ".gitignore"
  - ".planning/phases/01-test-foundation-ci/01-01-PLAN.md"
  - ".planning/phases/01-test-foundation-ci/01-01-SUMMARY.md"
  - ".planning/phases/01-test-foundation-ci/01-02-PLAN.md"
  - ".planning/phases/01-test-foundation-ci/01-02-SUMMARY.md"
  - ".planning/phases/01-test-foundation-ci/01-03-PLAN.md"
  - ".planning/phases/01-test-foundation-ci/01-03-SUMMARY.md"
  - ".planning/phases/01-test-foundation-ci/01-04-PLAN.md"
  - ".planning/phases/01-test-foundation-ci/01-04-SUMMARY.md"
  - ".planning/phases/01-test-foundation-ci/01-05-PLAN.md"
  - ".planning/phases/01-test-foundation-ci/01-05-SUMMARY.md"
  - "CONTRIBUTING.md"
  - "Directory.Build.props"
  - "Stardrop.Tests/EnumParserTests.cs"
  - "Stardrop.Tests/Infrastructure/PathGuard.cs"
  - "Stardrop.Tests/Infrastructure/TempDirectory.cs"
  - "Stardrop.Tests/Infrastructure/Traits.cs"
  - "Stardrop.Tests/Infrastructure/UnsafePathException.cs"
  - "Stardrop.Tests/MetaTests.cs"
  - "Stardrop.Tests/PathGuardTests.cs"
  - "Stardrop.Tests/Stardrop.Tests.csproj"
  - "Stardrop.Tests/TempDirectoryTests.cs"
  - "Stardrop/Stardrop.csproj"
  - "Stardrop/Stardrop.sln"
  - "Stardrop/ViewModels/FlexibleOptionWindowViewModel.cs"
  - "flake.lock"
  - "flake.nix"
  - "global.json"
covered_digest: "v4:sha256:6c05f0dea2f2b82bd3f5d1d35c32c5356c75f6d327c97605b5ff046a8b22bace"
behavior_unverified: 0
overrides_applied: 0
re_verification:
  previous_status: human_needed
  previous_score: 4/5
  gaps_closed:
    - "SC4 / HARD-05 workflow lockfile enforcement at run time (UAT test 5 passed on GitHub Build run 50878780755 for 8d89cea)"
  gaps_remaining: []
  regressions: []
gaps: []
---

# Phase 1: Test Foundation & CI Verification Report

**Phase Goal:** Any developer can run a real xUnit suite from Rider or the CLI. A version-controlled hook blocks commits that fail tests, and every PR or push runs the tests in CI ahead of packaging. Coverage is collected over a committed scope and reported, but does not fail the build yet.
**Verified:** 2026-12-22
**Status:** passed
**Re-verification:** Yes. The previous report (status `human_needed`, one item) went stale because commit 8d89cea touched covered files.

## Summary

The phase goal is achieved and no human item is open.

The previous report's only open item was whether the workflow lockfile (`.github/workflows/actions.lock`) is enforced at run time. `01-UAT.md` test 5 is now `pass`, and the caller observed it on GitHub Build run 50878780755 for 8d89cea. I treat that item as satisfied by UAT test 5. I could not re-observe a GitHub run from this checkout. I rely on the UAT record, and it agrees with the static evidence below.

What changed since the last report is commit 8d89cea. It touched five files:
- `flake.nix` added `act` and `gh` to the devShell. `dotnet-sdk_8` and its `DOTNET_ROOT` are unchanged, so the SDK pin holds.
- `Stardrop/ViewModels/FlexibleOptionWindowViewModel.cs` gained nullable annotations (`string?`, `double?`), with no logic change. It is the user's own change, outside this phase's plans, and it does not affect any must-have. The project builds and all 40 tests pass with it.
- `.gitignore` gained `out/`.
- `.claude/settings.json` is sandbox config.
- `.planning/config.json` is a planning artifact.

No workflow, hook, test or script file changed in 8d89cea, so the CI wiring I verified last time is unchanged. I re-confirmed it by reading the YAML.

I re-ran the suite, the hook test script and the lockfile check myself against HEAD.

## Goal Achievement

### Observable Truths (ROADMAP Success Criteria)

| # | Truth | Status | Evidence |
|---|-------|--------|----------|
| 1 | Solution lists `Stardrop.Tests`; tests run on pinned SDK 8 and on SDK 10 via `RollForward=Major`; tests reach `internal` types; `Category` filtering works in Rider and CLI | ✓ VERIFIED | `Stardrop/Stardrop.sln` has the project entry. `Stardrop/Stardrop.csproj` has `InternalsVisibleTo Include="Stardrop.Tests"`. `global.json` pins SDK 8. From a clean `git archive HEAD` copy (global.json removed because this box has only SDK 10.0.404): `dotnet test` restored, built `net8.0` binaries and ran **40 passed, 0 failed**. `--filter "Category=Unit"` also ran 40 of 40. UAT 1 (Rider discovers and runs the suite) passed. 01-05-SUMMARY records the SDK 8 run (40/40), and UAT 4 ran in the real SDK 8 shell. |
| 2 | `TempDirectory` writes only inside its own root and removes it; destructive operations outside the root are refused; `git status` is clean after a run | ✓ VERIFIED | `PathGuard` and `TempDirectory` exist in `Stardrop.Tests/Infrastructure/`, with 20 dedicated tests (10 each in `PathGuardTests` and `TempDirectoryTests`) inside the 40 passing. Unchanged since the last report. Test bin/obj/TestResults are untracked and covered by `.gitignore`. |
| 3 | One documented command enables the hook; a staged `.cs`/`.csproj` change with a failing test is rejected; docs-only and `.planning/`-only commits skip tests | ✓ VERIFIED | `CONTRIBUTING.md:77` documents `git config core.hooksPath .githooks` and line 92 the unset. `.githooks/pre-commit` is mode 100755 in the index. I ran `sh .githooks/tests/pre-commit.test.sh`: **16 passed, 0 failed**, including `sdk_unresolved`, `no_verify_bypass`, `from_subdirectory` and `read_only`. UAT 4 ran the hook against the real SDK 8: reject on a failing test, docs-only passes, outside-shell message shown. |
| 4 | Every PR and every push to `development`/`stable` runs a `test` job in `build.yml`; a failing test stops packaging, release, version and nightly builds; every build/publish names an explicit project; actions are immutably referenced | ✓ VERIFIED | `build.yml:55` has `needs: test` on the `build` job. `package-and-release.yml:64-73,132` and `package-and-upload.yml:31-40` call `build.yml` as `verify-build`, and package, release and upload all list it in `needs`. `version-build.yml:13` and `nightly-build.yml:13` call `package-and-release.yml`. `APP_PROJECT` and `TEST_PROJECT` are defined in `build.yml:22-23` and `package.yml:30`, and all six `dotnet publish` commands in `package.yml` use `${{ env.APP_PROJECT }}`. The immutable-refs clause: `gh actions-lock --verify-local` prints "All 9 workflows have complete lockfile coverage." Every `uses:` maps to a lock entry (checkout v7.0.1, setup-dotnet v6.1.0, upload-artifact v7.0.2, download-artifact v8.0.2, github-script v9.0.0, action-gh-release v3.1.0, `Nexus-Mods/upload-action@main`; the four callers are local reusable workflows). Run-time enforcement was observed in UAT 5 (Build run 50878780755). UAT 2 observed the `test` then `build` ordering on GitHub. UAT 3 (failing test blocks packaging) passed on the user's word, and its own note says no `package-and-release.yml` run was visible. I verified the gate chain in the YAML above. |
| 5 | Every run uploads TRX; passing runs also upload Cobertura and show a ReportGenerator summary; failing runs state no coverage was produced; summary is over the committed scope; below 60% does not fail | ✓ VERIFIED | `build.yml` runs the Test step with a TRX logger and coverlet collection, then a `Coverage summary` step (`if: always()`, `continue-on-error: true`) and an artifact upload (`if: always()`). `.github/scripts/coverage-summary.sh` writes a "no Cobertura file was produced" note when the file is missing and always exits 0. `.config/dotnet-tools.json` pins ReportGenerator. No `Threshold` is configured anywhere in the test csproj or workflows (only a "No Threshold in Phase 1" comment). The coverage scope is committed in `Stardrop.Tests.csproj` and was confirmed in the previous report (Models, Utilities and ViewModels only; no Views, Program or App). UAT 2 observed the artifact and summary with a green job. |

**Score:** 5/5 truths verified. 0 failed, 0 uncertain.

### Plan-level must-haves (cross-check)

All rows from the previous report still hold. The only change is the action-pinning row.

| Plan | Must-have | Status | Evidence |
|------|-----------|--------|----------|
| 01 | EnumParser cases ported, tagged Unit; `MetaTests` enforces a trait on every test | ✓ | 40 tests pass; `Category=Unit` selects 40 of 40. |
| 01 | `Nullable` in `Directory.Build.props`; `RollForward=Major` only in the test project | ✓ | Unchanged. |
| 01 | Coverage scope committed in the test csproj, no gate | ✓ | Unchanged; no threshold. |
| 02 | No assembly-level parallelism disabling; every test has a trait | ✓ | `MetaTests` passes. |
| 03 | `flake.nix` devShell with `dotnet-sdk_8`; `.envrc` has `use flake`; `flake.lock` pinned | ✓ | `flake.nix` now also lists `act` and `gh`. The SDK 8 pin and `DOTNET_ROOT` are intact. The working-tree `flake.nix` matches HEAD. |
| 03 | Hook rejects when dotnet is missing or the SDK is unresolved, naming `nix develop` and `--no-verify` | ✓ | 16/16 hook cases pass. |
| 04 | `setup-dotnet` 8.0.x in each `package.yml` job and both `build.yml` jobs | ✓ | 8 `setup-dotnet` uses in the workflows (6 in `package.yml`, 2 in `build.yml`). |
| 04 | Actions pinned to a full 40-hex SHA with a version comment (as worded) | ✓ in intent, wording stale | Superseded by commit 8614dc6 (tags plus `actions.lock`). The lockfile pins every ref to a commit SHA, and enforcement was observed in UAT 5. See the wording note below. |
| 05 | REQUIREMENTS TINF-02 and CI-05, ROADMAP SC1 and SC5 carry the D-03 and narrow wording | ✓ | `01-05-ci05-decision.txt` is `option-narrow`; REQUIREMENTS.md lines 11 and 25 carry matching text. |

### Prohibitions (must_haves.prohibitions)

| Prohibition | Tier | Result |
|-------------|------|--------|
| No production behaviour change from this phase's plans | test | Phase commits touched only `Stardrop.csproj` (InternalsVisibleTo, Nullable line) and `Stardrop.sln`. The large `Stardrop/` diff from 76708e7 to HEAD comes from the merge of `development` (675e242) and the user's nullable-annotation commit 8d89cea, not from phase plans. |
| No test or harness code touches `Helper`, `Program.settings`, `Pathing` | test | Unchanged since the last grep (also T-01-06 in 01-SECURITY.md). |
| Hook never alters the index or working tree; nothing auto-enables it | test | `read_only` case passes; `core.hooksPath` appears only in `CONTRIBUTING.md`. |
| No requirement narrowed without the user's explicit choice | judgment | The decision file records `option-narrow`; wording matches. Non-authoritative verifier judgment, no flag raised. |

### Requirements Coverage

The union of PLAN `requirements:` frontmatter equals the 17 IDs requested. Each is present in REQUIREMENTS.md with "Phase 1" in the traceability table. TINF-05 maps to Phase 2 and CI-03 to Phase 8, so no orphans.

| Requirement | Source Plan | Status | Evidence |
|-------------|------------|--------|----------|
| TINF-01 | 01, 02 | ✓ SATISFIED | In the sln; 40 tests discovered via CLI; Rider by UAT 1 |
| TINF-02 | 01, 03, 05 | ✓ SATISFIED | SDK 8 run (01-05-SUMMARY, UAT 4); my SDK 10 RollForward run; CI `setup-dotnet 8.0.x` |
| TINF-03 | 01 | ✓ SATISFIED | `InternalsVisibleTo` in `Stardrop.csproj`; tests compile against `internal` `EnumParser` |
| TINF-04 | 02 | ✓ SATISFIED | `TempDirectory` and `PathGuard`, 20 tests |
| TINF-06 | 01, 02 | ✓ SATISFIED | Output paths ignored; none tracked |
| TINF-07 | 01, 02 | ✓ SATISFIED | Scope in the test csproj |
| TINF-08 | 01, 02 | ✓ SATISFIED | `Traits`, `MetaTests`, `Category=Unit` run |
| CI-01 | 04 | ✓ SATISFIED | Triggers in `build.yml`; UAT 2 observed the run |
| CI-02 | 04 | ✓ SATISFIED | `needs` chain; UAT 3 (on the user's word) plus YAML check |
| CI-04 | 04 | ✓ SATISFIED | Summary script and tool manifest; UAT 2 observed it |
| CI-05 | 04, 05 | ✓ SATISFIED | `if: always()` wiring and script (narrowed wording) |
| CI-06 | 04 | ✓ SATISFIED | All dotnet commands use `APP_PROJECT` or `TEST_PROJECT` |
| HOOK-01 | 03 | ✓ SATISFIED | Hook, 16/16 script, UAT 4 |
| HOOK-02 | 03 | ✓ SATISFIED | `docs_only` and `planning_only` cases |
| HOOK-03 | 03 | ✓ SATISFIED | `CONTRIBUTING.md:77` |
| HARD-01 | 01 | ✓ SATISFIED | `global.json` and `Directory.Build.props` present and effective |
| HARD-05 | 04 | ✓ SATISFIED | Every action ref is locked to a commit SHA in `actions.lock`; `--verify-local` is clean; run-time enforcement observed in UAT 5 |

### Behavioral Spot-Checks and Probes

| Behavior | Command | Result | Status |
|----------|---------|--------|--------|
| Full suite, clean checkout of HEAD, SDK 10 runtime via RollForward | `dotnet test Stardrop.Tests/Stardrop.Tests.csproj` | 40 passed, 0 failed | ✓ PASS |
| Unit filter selects everything | `--filter "Category=Unit"` | 40 passed | ✓ PASS |
| Hook behaviour | `sh .githooks/tests/pre-commit.test.sh` | 16 passed, 0 failed | ✓ PASS |
| Lockfile integrity | `gh actions-lock --verify-local` | "All 9 workflows have complete lockfile coverage." | ✓ PASS |

The nuget restore in the sandbox needed `api.nuget.org`. The signature revocation lookups (symantec hosts) were blocked and did not affect the result. The phase declares no `probe-*.sh` probes, so probe execution was skipped.

### Anti-Patterns Found

No `TBD`, `FIXME` or `XXX` markers were found in files this phase added or modified, so the debt-marker gate does not fire. `01-REVIEW.md` (incremental) reports 0 critical, 3 warning and 11 info findings. All are advisory and none blocks a must-have. `01-SECURITY.md` has `threats_open: 0`.

### Human Verification Required

None. The single item from the previous report (lockfile enforcement at run time) is satisfied by UAT test 5, which passed. All five UAT tests passed (5/5, 0 issues).

Residual caveat: UAT test 3 (a failing test blocks packaging) passed on the user's word, with no visible `package-and-release.yml` run behind it. I verified the gate wiring statically in the YAML, so I do not count this as an open item. Treat it as a low-risk confirmation to make the next time a `package-and-release.yml` run is visible.

### Gaps Summary

No gaps. All five roadmap success criteria and all 17 requirement IDs are verified.

Recommended follow-ups, none blocking:
1. Reword HARD-05 in `REQUIREMENTS.md`, SC4 in `ROADMAP.md`, and the plan 01-04 must-have and SUMMARY. They still say "pinned to commit SHAs" or "40-hex SHA", but the repo now uses tag refs plus `actions.lock`. Suggested text: "GitHub Actions used by the workflows are locked to commit SHAs through `.github/workflows/actions.lock`, and the lockfile verifies clean." I did not edit those files.
2. Optional hardening from 01-SECURITY.md: add a `gh actions-lock --verify` CI check and a CODEOWNERS entry for `actions.lock`.
3. Add `sh .githooks/tests/pre-commit.test.sh` to the `test` job (review IN-01).
4. Update the `ROADMAP.md` phase checkboxes and the REQUIREMENTS.md traceability table ("Pending") when the orchestrator closes the phase.

---

_Verified: 2026-12-22_
_Verifier: Claude (gsd-verifier)_
