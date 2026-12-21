---
phase: 01-test-foundation-ci
verified: 2026-12-21T20:40:00Z
status: human_needed
score: 4/5 must-haves verified
covered_files:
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
  - "flake.lock"
  - "flake.nix"
  - "global.json"
covered_digest: "v4:sha256:426edaf234b508b12a2f6cf68e07121aa7302f4462672194e396a77c5410be1d"
behavior_unverified: 0
overrides_applied: 0
re_verification:
  previous_status: human_needed
  previous_score: 3/5
  gaps_closed: []
  gaps_remaining: []
  regressions: []
human_verification:
  - test: "Push 8614dc6 (Lock workflows) and check that the workflow dependency lockfile is enforced: open any run of build.yml or package-and-release.yml and read the 'Download action repository' lines in the job setup log, and check the repository's Actions settings for the lockfile enforcement toggle."
    expected: "Each action resolves to the commit recorded in .github/workflows/actions.lock (for example actions/checkout@v7.0.1 resolves to 3d3c42e5aac5ba805825da76410c181273ba90b1). Enforcement is on, so the tag and branch refs in the workflow files cannot float."
    why_human: "HARD-05 and ROADMAP SC4 require immutable action refs. After 8614dc6 the workflow files contain mutable tag and branch refs, and immutability rests entirely on GitHub enforcing actions.lock. 01-SECURITY.md says GitHub enforces it per its documentation. 01-REVIEW.md says enforcement depends on a repository Actions setting that could not be seen from the checkout. The two repo artifacts disagree, nothing in the repo can settle it, and 8614dc6 is not pushed (branch is 3 commits ahead of myfork). UAT test 2 ran the earlier SHA-pinned workflows."
gaps: []
---

# Phase 1: Test Foundation & CI Verification Report

**Phase Goal:** Any developer can run a real xUnit suite from Rider or the CLI. A version-controlled hook blocks commits that fail tests, and every PR or push runs the tests in CI ahead of packaging. Coverage is collected over a committed scope and reported, but does not fail the build yet.
**Verified:** 2026-12-21
**Status:** human_needed
**Re-verification:** Yes. The previous report went stale because covered files changed after it ran (76708e7, a9bd9c7, 8614dc6, plus the UAT and security docs).

## Summary

The phase goal is achieved. Every code, configuration and script artifact exists, is substantive and is wired. I re-ran the suite, the hook test script and the lockfile check myself against the committed HEAD. The four runtime items that kept the earlier report at `human_needed` (Rider discovery, first GitHub run, failing-test gate, hook against SDK 8) are now closed by `01-UAT.md` (4/4 pass). I did not re-request them.

One new item keeps the status at `human_needed`, and it comes from the user's commit 8614dc6 (see "HARD-05 and the lockfile" below). The workflow files no longer pin actions to 40-hex SHAs. They use tag and branch refs plus `.github/workflows/actions.lock`. I judge the requirement's intent to be met on paper (every ref resolves to a recorded commit, `gh actions-lock --verify-local` passes, the locked SHAs match upstream tags). The runtime enforcement has not been observed, and two repo documents disagree on whether it needs a repository setting. This is a WARNING with one cheap check, not a gap. If you accept the security audit's reading, treat this as passed with that warning.

No must-have is FAILED. Both earlier hook and injection defects (old WR-01, WR-02, WR-03) are fixed and I confirmed each in the code.

## Goal Achievement

### Observable Truths (ROADMAP Success Criteria)

| # | Truth | Status | Evidence |
|---|-------|--------|----------|
| 1 | Solution lists `Stardrop.Tests`; tests run on pinned SDK 8 and on SDK 10 via `RollForward=Major`; tests reach `internal` types; `Category` filtering works in Rider and CLI | ✓ VERIFIED | `Stardrop/Stardrop.sln:8` has the project entry. `Stardrop/Stardrop.csproj:55` has `<InternalsVisibleTo Include="Stardrop.Tests" />`. `global.json` pins 8.0.100 with `latestFeature`, `allowPrerelease: false`. `Stardrop.Tests.csproj` sets `RollForward` Major, xunit 2.9.3. From a clean `git archive HEAD` copy (global.json removed because this box has only SDK 10): `dotnet test` built and ran 40 passed, 0 failed on net8.0 binaries under the SDK 10 runtime. `--filter "Category=Unit"` selects 40 of 40. UAT test 1 (Rider discovers and runs the suite) passed, and 01-05-SUMMARY records the SDK 8 run (`dotnet-sdk-8.0.428`, 40/40). |
| 2 | `TempDirectory` writes only inside its own root and removes it; destructive ops outside the root are refused; `git status` clean after a run | ✓ VERIFIED | `PathGuard.EnsureInside` and `TempDirectory` exist in `Stardrop.Tests/Infrastructure/`, with 20 dedicated tests (PathGuard and TempDirectory, including symlink-to-outside and sibling-root cases), all in the 40 passing. `git ls-files` shows no tracked `Stardrop.Tests/bin`, `obj` or `TestResults`. `git check-ignore -v` attributes `Stardrop.Tests/bin`, `obj` and `TestResults/**` to `.gitignore` lines 24, 25 and 37. No test file references `Program`, `Helper` or `Pathing` (also T-01-06 in 01-SECURITY.md). |
| 3 | One documented command enables the hook; staged `.cs`/`.csproj` change with a failing test is rejected; docs-only and `.planning/`-only commits skip tests | ✓ VERIFIED | `CONTRIBUTING.md:77` documents `git config core.hooksPath .githooks` and line 92 the unset. `.githooks/pre-commit` is mode 100755 in the index. The hook now lists staged files with `--no-renames --diff-filter=ACDMT` (line 20), which closes the earlier rename hole. I ran `sh .githooks/tests/pre-commit.test.sh`: 16 passed, 0 failed, including the new `cs_renamed_away_failing` case plus docs_only, planning_only, sln, props, axaml, deleted .cs, non-ASCII name, dotnet missing, SDK unresolved, `--no-verify`, subdirectory and read-only. UAT test 4 ran the hook against the real SDK 8: reject on failing test, docs-only passes, outside-shell message shown. |
| 4 | Every PR and every push to `development`/`stable` runs a `test` job in `build.yml`; a failing test stops packaging, release, version and nightly builds; every build/publish names an explicit project; every added or touched action is pinned to a commit SHA | ? UNCERTAIN (one clause) | Verified: `build.yml` triggers on push to `stable`/`development`, `pull_request` (opened/edited/reopened/synchronize), `workflow_call`, `workflow_dispatch`, no path filters; `test` job has `build` depending on it (`needs: test`). `package-and-release.yml:64-73,132` and `package-and-upload.yml:31-39` have `verify-build` calling `build.yml`, and package, release and upload `needs` it. `version-build.yml:13` and `nightly-build.yml:13` call `package-and-release.yml`. All 8 `dotnet restore/test/build/publish` commands use `$TEST_PROJECT` or `$APP_PROJECT` (`APP_PROJECT` is defined in both `build.yml:22` and `package.yml:30`). UAT tests 2 and 3 passed (UAT test 3 on the user's word, see its note). Uncertain: the "pinned to a commit SHA" clause. After 8614dc6 all `uses:` refs are tags or `@main`, with immutability delegated to `actions.lock`. See "HARD-05 and the lockfile". |
| 5 | Every run uploads TRX; passing runs also upload Cobertura and show a ReportGenerator summary; failing runs state no coverage was produced; summary is over the committed scope; below 60% does not fail | ✓ VERIFIED | `build.yml`: Test step writes TRX with `--logger "trx;..."` and `-p:CollectCoverage=true`. The `Coverage summary` step has `if: always()` and `continue-on-error: true`, and the upload step has `if: always()`, `name: test-results`, `path: TestResults`. `.github/scripts/coverage-summary.sh` writes "No Cobertura file was produced..." when the file is missing and always exits 0, warns on 0 covered or 0 valid lines, and otherwise runs ReportGenerator `MarkdownSummaryGithub` into `$GITHUB_STEP_SUMMARY`. `grep -i Threshold` over the test csproj and `.github` finds only the comment "No Threshold in Phase 1". Scope check from my own coverage run: the Cobertura file lists only `Models/` (30 files), `Utilities/` (44) and `ViewModels/` (17), `lines-valid=4873`, and zero matches for `Views/`, `Program.cs` or `App.axaml`. `.config/dotnet-tools.json` pins ReportGenerator 5.6.3. UAT test 2 observed the artifact and summary with about 0.38% coverage and a green job. Local SDK 10 shows 0% line coverage, a known SDK 10 artifact; the SDK 8 figure comes from UAT and 01-05-SUMMARY. |

**Score:** 4/5 truths verified. 1 UNCERTAIN (a single clause of SC4). 0 failed.

### HARD-05 and the lockfile (judgment requested)

What changed: commit 8614dc6 replaced the 40-hex inline SHA pins with `tag@vX.Y.Z` refs (and `Nexus-Mods/upload-action@main`) and added `.github/workflows/actions.lock`, GitHub's native workflow dependency lockfile.

What I verified:
- `gh actions-lock --verify-local` reports "All 9 workflows have complete lockfile coverage."
- Every `uses:` in the workflows maps to a lock entry (7 external actions; the four reusable-workflow callers are listed with `[]`).
- Six of the seven locked commits match the upstream tag they name (checked with `git ls-remote` on github.com: checkout v7.0.1, setup-dotnet v6.1.0, upload-artifact v7.0.2, download-artifact v8.0.2, github-script v9.0.0, action-gh-release v3.1.0). The seventh, `nexus-mods/upload-action@main` locked to 63b8e776..., has no tag, so I did not check it. These are the same SHAs the previous report found in the inline pins, so the locked code is the code already reviewed.

Does the intent hold? HARD-05's intent is that the code a workflow runs cannot change underneath the project. The lockfile records commit SHAs with owner and repo IDs, and per the documentation the security audit cites, GitHub runs the locked commit and fails closed if it disappears. On that reading the intent is met, and arguably better than inline pins, since a dropped commit fails instead of running something else. The audit (01-SECURITY.md, T-01-12, T-01-17, `threats_open: 0`) accepted it.

What I could not establish: whether enforcement is on. 01-SECURITY.md says GitHub enforces the lock at run time. 01-REVIEW.md says "The lock does not do anything on its own. Whether it is enforced depends on the repository's Actions setting." 8614dc6 has not been pushed, so no run has exercised it (`git status -sb`: branch is 3 commits ahead of `myfork`). If enforcement were off, every action would float on a mutable tag and HARD-05 would be unmet in effect. That is the single human item above.

Wording needs updating either way. The following still describe inline 40-hex SHA pins, which no longer exist in the workflow files:
- `01-04-PLAN.md` must_have and Task 2 gate ("pinned to a full 40-hex SHA with a version comment"), and `01-04-SUMMARY.md` (already noted in 01-SECURITY.md).
- `REQUIREMENTS.md` HARD-05: "pinned to commit SHAs".
- `ROADMAP.md` SC4: "every added or touched action is pinned to a commit SHA".

Suggested replacement: "GitHub Actions used by the workflows are locked to commit SHAs, either inline or through `.github/workflows/actions.lock`, and the lockfile verifies clean (`gh actions-lock --verify-local`)." Per project rules I did not edit those documents; the wording change is the user's call.

### Plan-level must-haves (cross-check)

| Plan | Must-have | Status | Evidence |
|------|-----------|--------|----------|
| 01 | EnumParser cases ported, tagged Unit | ✓ | 40 tests pass; `MetaTests` enforces a trait on every test method. |
| 01 | `Nullable` in `Directory.Build.props`; `RollForward=Major` only in test project | ✓ | `Directory.Build.props` contains only `Nullable`; `RollForward` appears only in `Stardrop.Tests.csproj`. |
| 01 | Coverage scope committed in the test csproj, no gate | ✓ | `Include`, `ExcludeByFile`, `ExcludeByAttribute`, `CoverletOutput` present; no threshold. |
| 02 | No assembly-level parallelism disabling | ✓ | No `Parallel` attributes in tests (unchanged since the earlier report; suite runs 40/40 repeatedly). |
| 02 | Every test has a Unit or Integration trait | ✓ | `MetaTests` passes; `Category=Unit` selects 40 of 40. |
| 03 | `flake.nix` devShell with `dotnet-sdk_8`; `.envrc` has `use flake`; `flake.lock` pinned | ✓ | Committed `flake.nix` has `packages = [ pkgs.dotnet-sdk_8 ]`. See "Dirty working tree". |
| 03 | Hook rejects when dotnet missing or SDK unresolved, naming `nix develop` and `--no-verify` | ✓ | Hook lines 25-38; `dotnet_missing` and `sdk_unresolved` cases pass. |
| 04 | `setup-dotnet` 8.0.x step in each `package.yml` job and both `build.yml` jobs | ✓ | 6 uses in `package.yml` (lines 46, 81, 116, 153, 190, 214) and 2 in `build.yml`, all with the same locked version. |
| 04 | Release-side downloads filter with `pattern: release-artifacts-*` | ✓ | Present on the download steps in `package-and-release.yml` and `nexus-mods-upload.yml` (T-01-14). |
| 04 | Actions pinned to a full 40-hex SHA with a version comment | ✗ as worded, ? in intent | Superseded by 8614dc6; see "HARD-05 and the lockfile". |
| 05 | REQUIREMENTS TINF-02 and CI-05, ROADMAP SC1 and SC5 carry the D-03 and option-narrow wording | ✓ | `01-05-ci05-decision.txt` = `option-narrow`; REQUIREMENTS.md lines 11 and 25 and ROADMAP SC1 and SC5 carry matching text. |
| 05 | SDK 8 run: all tests pass | ✓ (user evidence) | 01-05-SUMMARY and UAT tests 1, 4. |

### Prohibitions (must_haves.prohibitions)

| Prohibition | Tier | Result |
|-------------|------|--------|
| No production behaviour change (plan 01) | test | `git diff cb68ead HEAD -- Stardrop` is limited to `Stardrop.csproj` (InternalsVisibleTo added, Nullable line moved) and `Stardrop.sln` (checked in the earlier report; no `Stardrop/` source changed in commits since, and `git diff 76708e7 HEAD --stat` over `Stardrop` shows nothing). |
| No commit stages the user's `FlexibleOptionWindowViewModel.cs` change | test | `git log cb68ead..HEAD -- Stardrop/ViewModels/FlexibleOptionWindowViewModel.cs` is empty; the file is still ` M` in the working tree only. |
| No test or harness code touches `Helper`, `Program.settings`, `Pathing` | test | grep over `Stardrop.Tests` is empty (also T-01-06). |
| Hook never alters index or working tree; nothing auto-enables it | test | No `git add/stash/checkout/reset` in the hook; `read_only` case passes; `core.hooksPath` appears only in `CONTRIBUTING.md` (T-01-07). |
| No requirement narrowed without the user's explicit choice | judgment | Decision file records `option-narrow`; wording matches. Non-authoritative verifier judgment. |

All test-tier prohibitions were checked directly by the verifier. None rests on the unwired-enforcement default.

### Dirty working tree

Uncommitted files at verification time: `flake.nix` (modified), `Stardrop/ViewModels/FlexibleOptionWindowViewModel.cs` (modified, the user's own change, never part of this phase), `.planning/config.json`, `.planning/phases/01-test-foundation-ci/01-REVIEW.md` and `01-REVIEW-DISPOSITION.md`, plus untracked `.claude/*`, dotfiles, `.mcp.json`, `out/` and `.planning/state.json`.

I verified `flake.nix` against HEAD. HEAD declares `packages = [ pkgs.dotnet-sdk_8 ];`. The working copy changes that to `packages = with pkgs; [ dotnet-sdk_8 act gh ]`, adding `act` and `gh` to the devShell. That is additive, keeps the SDK 8 pin, and does not affect any must-have. Note that `covered_digest` below was computed over the working-tree `flake.nix`, so it will change when that file is committed or reverted; the other covered files are unmodified relative to HEAD.

### Required Artifacts

| Artifact | Status | Details |
|----------|--------|---------|
| `Stardrop.Tests/Stardrop.Tests.csproj` | ✓ VERIFIED | xunit 2.9.3, Test.Sdk 18.13.0, runner 3.1.5, coverlet.msbuild 10.1.1, ProjectReference to app. Builds and runs. |
| `Stardrop.Tests/Infrastructure/{Traits,PathGuard,TempDirectory,UnsafePathException}.cs` | ✓ VERIFIED | Substantive, exercised by the tests. |
| `Stardrop.Tests/{EnumParser,PathGuard,TempDirectory,Meta}Tests.cs` | ✓ VERIFIED | 40 tests, all pass. |
| `Stardrop/Stardrop.sln` | ✓ VERIFIED | Includes the test project. |
| `global.json`, `Directory.Build.props` | ✓ VERIFIED | Pin and shared Nullable. |
| `.githooks/pre-commit`, `.githooks/tests/pre-commit.test.sh` | ✓ VERIFIED | Mode 100755; 16/16 cases pass. |
| `CONTRIBUTING.md`, `flake.nix`, `flake.lock`, `.envrc`, `.gitattributes` | ✓ VERIFIED | Content matches the plans (see dirty-tree note for `flake.nix`). |
| `.github/workflows/*.yml`, `.github/scripts/coverage-summary.sh`, `.config/dotnet-tools.json` | ✓ VERIFIED | Wired as described; UAT observed `build.yml` on GitHub (pre-lock revision). |
| `.github/workflows/actions.lock` | ✓ VERIFIED (static) | Complete coverage of all 9 workflows; `--verify-local` clean; enforcement unobserved. |

### Key Link Verification

| From | To | Via | Status |
|------|----|-----|--------|
| `Stardrop.Tests.csproj` | `Stardrop.csproj` | ProjectReference | WIRED |
| `Stardrop.csproj` | `Stardrop.Tests` | `InternalsVisibleTo` | WIRED (tests compile against internals) |
| `Stardrop.sln` | `Stardrop.Tests.csproj` | Project entry | WIRED |
| `TempDirectory` | `PathGuard` | `EnsureInside` on every path operation | WIRED |
| `MetaTests` | `Traits` | trait constants | WIRED |
| `.githooks/pre-commit` | `Stardrop.Tests.csproj` | `dotnet test ... --filter "Category=Unit"` | WIRED |
| `build.yml` `test` | `build` | `needs: test` | WIRED |
| `package-and-release.yml`, `package-and-upload.yml` | `build.yml` | `verify-build` and `needs` | WIRED |
| `build.yml` | `coverage-summary.sh` | step with `if: always()` | WIRED |
| `flake.lock` | `flake.nix` | nixpkgs input | WIRED |
| workflow `uses:` refs | `actions.lock` | lockfile entries | WIRED (verify-local clean); enforcement unobserved |

### Data-Flow Trace (Level 4)

Not applicable. This phase produces no UI or rendered dynamic data.

### Behavioral Spot-Checks

| Behavior | Command | Result | Status |
|----------|---------|--------|--------|
| Full suite on SDK 10 runtime via RollForward (clean `git archive HEAD`, no global.json) | `dotnet test Stardrop.Tests/Stardrop.Tests.csproj` | 40 passed, 0 failed | ✓ PASS |
| Unit filter selects everything | `--filter "Category=Unit"` | 40 passed | ✓ PASS |
| Coverage scope | `-p:CollectCoverage=true` | Cobertura has Models 30, Utilities 44, ViewModels 17 files; no Views, Program or App; lines-valid 4873 | ✓ PASS |
| Hook behaviour | `sh .githooks/tests/pre-commit.test.sh` | 16 passed, 0 failed | ✓ PASS |
| Lockfile integrity | `gh actions-lock --verify-local` | "All 9 workflows have complete lockfile coverage." | ✓ PASS |
| Locked SHAs match upstream tags | `git ls-remote` for 6 tagged actions | 6 of 6 match | ✓ PASS |
| Injection fix | `grep '\${{' ` on `run:` bodies of nexus-mods-upload.yml and package-and-release.yml | `TAG="${CLEANED_VERSION}"`, `${TAG}` and `IS_PRERELEASE` now come from `env:`; no `${{ }}` left inside the touched run scripts | ✓ PASS |

### Probe Execution

SKIPPED: the phase declares no `probe-*.sh` probes.

### Requirements Coverage

Union of PLAN `requirements:` frontmatter equals the 17 IDs requested (TINF-01, TINF-02, TINF-03, TINF-04, TINF-06, TINF-07, TINF-08, CI-01, CI-02, CI-04, CI-05, CI-06, HOOK-01, HOOK-02, HOOK-03, HARD-01, HARD-05). Each is present in REQUIREMENTS.md and in the ROADMAP phase entry. No orphans: TINF-05 maps to Phase 2 and CI-03 to Phase 8.

| Requirement | Source Plan | Description | Status | Evidence |
|-------------|-------------|-------------|--------|----------|
| TINF-01 | 01, 02 | xUnit 2.9.3 project in the sln, tests discovered in Rider | ✓ SATISFIED | In the sln; CLI discovery by me; Rider by UAT 1 |
| TINF-02 | 01, 03, 05 | `dotnet test` on devShell SDK 8 and CI SDK 8; `RollForward=Major` for built binaries | ✓ SATISFIED | SDK 8 run (01-05-SUMMARY, UAT 4), my SDK 10 RollForward run, CI `setup-dotnet 8.0.x` observed in UAT 2 |
| TINF-03 | 01 | `InternalsVisibleTo`, no widening | ✓ SATISFIED | `Stardrop.csproj:55`; `EnumParser` still `internal` |
| TINF-04 | 02 | Per-test temp dir, cleaned; destructive operations refused outside root | ✓ SATISFIED | `TempDirectory` and `PathGuard`, 20 tests. No destructive app services exist in Phase 1; guarding real services arrives with Phase 3 seams. |
| TINF-06 | 01, 02 | Test output ignored, stale bin/obj removed | ✓ SATISFIED | `git check-ignore`, nothing tracked |
| TINF-07 | 01, 02 | Committed coverage scope | ✓ SATISFIED | csproj properties; my Cobertura confirms scope |
| TINF-08 | 01, 02 | Category traits | ✓ SATISFIED | `Traits`, `MetaTests`, filter run |
| CI-01 | 04 | Test job on every PR and on pushes to development/stable | ✓ SATISFIED | Triggers in YAML; UAT 2 observed the run |
| CI-02 | 04 | Test job gates package-and-release, version and nightly | ✓ SATISFIED | `needs` chain in YAML; UAT 3 passed (on the user's word; note recorded in UAT) |
| CI-04 | 04 | ReportGenerator summary in job summary | ✓ SATISFIED | Script and tool manifest; UAT 2 observed the summary |
| CI-05 | 04, 05 | TRX on every run; Cobertura on passing runs; summary notes absent Cobertura (narrowed wording) | ✓ SATISFIED | `if: always()` wiring and script; UAT 2 and 3 |
| CI-06 | 04 | Explicit project file in every build/publish | ✓ SATISFIED | All 8 dotnet commands use `$APP_PROJECT` or `$TEST_PROJECT` |
| HOOK-01 | 03 | Version-controlled hook runs unit tests and blocks on failure | ✓ SATISFIED | Hook, 16-case script, UAT 4 on SDK 8 |
| HOOK-02 | 03 | Skips when no relevant files staged | ✓ SATISFIED | `docs_only`, `planning_only`; rename edge now covered |
| HOOK-03 | 03 | One documented enable command in CONTRIBUTING.md | ✓ SATISFIED | `CONTRIBUTING.md:77` |
| HARD-01 | 01 | `global.json` SDK 8 pin plus `Directory.Build.props` | ✓ SATISFIED | Both files present and effective |
| HARD-05 | 04 | Actions pinned to commit SHAs | ? NEEDS HUMAN | Intent met on paper via `actions.lock`; literal wording and the plan must-have are stale; enforcement unobserved (human item) |

### Anti-Patterns Found

No `TBD`, `FIXME` or `XXX` markers in files this phase added or modified (the one `XXXXXX` hit is the `mktemp` template in the hook test script). The debt-marker gate does not fire.

The open items from the incremental code review (`01-REVIEW.md`: 0 critical, 2 warning, 8 info, all recorded as `open` in `01-REVIEW-DISPOSITION.md`) are advisory and none blocks a must-have:

| File | Finding | Severity | Impact |
|------|---------|----------|--------|
| `.github/workflows/nexus-mods-upload.yml:13-17,34-37` | Review WR-01: standalone `workflow_dispatch` cannot find artifacts | Warning | Pre-existing; only the `workflow_call` path works, and that is the path the release flow uses. |
| `.github/workflows/package-and-release.yml:128-129` | Review WR-02: rolling-release refresh is not atomic | Warning | Only the nightly path uses it; fragile, not a goal blocker. |
| `.github/workflows/build.yml` | Review IN-01: hook test script not run in CI | Info | Drift risk; the earlier rename bug was one it missed. |
| `.githooks/pre-commit:20` | Review IN-02: filter misses `global.json`, `.targets`, `.xaml`, `.resx` | Info | Matches HOOK-02's stated list exactly; CI is the real gate. |
| `.github/workflows/nexus-mods-upload.yml:31-32` | Review IN-03: `GITHUB_ENV` write accepts a multi-line tag | Info | Dispatch needs write access. |
| `.github/workflows/validate-issue-logs.yml` | Review IN-04: no concurrency guard | Info | Pre-existing. |
| `CONTRIBUTING.md` | Review IN-05: stale tool-manifest sentence | Info | Wording. |
| `Stardrop.Tests/*` | Review IN-06, IN-07: symlink tests silently pass on Windows; narrow exception handling | Info | Cosmetic for a Linux-targeted gate. |
| `flake.nix` | Review IN-08: depends on `pkgs.dotnet-sdk_8` surviving in nixos-26.11 | Info | UAT 4 ran in this shell and it works today. |

### Human Verification Required

#### 1. Confirm the workflow lockfile is enforced (HARD-05, SC4 pin clause)

**Test:** Push 8614dc6 (the branch is 3 commits ahead of `myfork`). Open any resulting run of `build.yml` and read the "Download action repository" lines in the job setup log. Also check the repository's Actions settings for a workflow-dependency-lockfile enforcement option.
**Expected:** Each action resolves to the commit recorded in `.github/workflows/actions.lock`, for example `actions/checkout@v7.0.1` to `3d3c42e5aac5ba805825da76410c181273ba90b1`. Enforcement is on.
**Why human:** 01-SECURITY.md and 01-REVIEW.md disagree on whether enforcement needs a repository setting, and no run has used the lockfile yet. Nothing in the checkout can settle it.

The four items from the earlier report (Rider, first GitHub run, failing-test gate, hook on SDK 8) are closed by `01-UAT.md` and are not repeated here. One caveat on UAT test 3: its own note says it passed on the user's word, that no `package-and-release.yml` run was visible, and that the local `act` attempt could not exercise the gate. The gate wiring itself is verified in the YAML above.

### Gaps Summary

No must-have failed and no gap is open. One clause of SC4 (immutable action refs) is UNCERTAIN until the lockfile enforcement is observed once.

Recommended, none blocking:
1. Update the HARD-05 wording in `REQUIREMENTS.md`, SC4 in `ROADMAP.md`, and the plan 01-04 must_have and SUMMARY so they describe the lockfile control instead of inline 40-hex SHAs (suggested text above).
2. Optional hardening from 01-SECURITY.md: add a `gh actions-lock --verify` workflow and a CODEOWNERS entry for `actions.lock`, so a new workflow cannot silently leave the lock.
3. Add `sh .githooks/tests/pre-commit.test.sh` to the `test` job (review IN-01).
4. Fix the stale `CONTRIBUTING.md` sentence (review IN-05).
5. The phase checkboxes in `ROADMAP.md` and the traceability table in `REQUIREMENTS.md` still read "Pending"; the orchestrator can update them when the phase is closed.

---

_Verified: 2026-12-21_
_Verifier: Claude (gsd-verifier)_
