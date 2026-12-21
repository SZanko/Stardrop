---
phase: 01-test-foundation-ci
verified: 2026-12-21T03:40:00Z
status: human_needed
score: 3/5 must-haves verified
covered_files:
  - ".config/dotnet-tools.json"
  - ".envrc"
  - ".gitattributes"
  - ".githooks/pre-commit"
  - ".githooks/tests/pre-commit.test.sh"
  - ".github/scripts/coverage-summary.sh"
  - ".github/workflows/build.yml"
  - ".github/workflows/nexus-mods-upload.yml"
  - ".github/workflows/package-and-release.yml"
  - ".github/workflows/package-and-upload.yml"
  - ".github/workflows/package.yml"
  - ".github/workflows/validate-issue-logs.yml"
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
covered_digest: "v4:sha256:f4fc10e5bd2e6a6941b86f2f4fcac6de8c7d6e58c2c354ade181910d57a0ea2c"
behavior_unverified: 0
overrides_applied: 0
human_verification:
  - test: "Open Stardrop/Stardrop.sln in Rider (started from the nix develop shell or with its .NET CLI path set to the devShell SDK)"
    expected: "Stardrop.Tests appears in the Unit Tests window, all 40 tests are discovered and run green, and a Category=Unit trait filter selects them"
    why_human: "Rider discovery cannot be observed from the CLI. Only the CLI path (dotnet test) was run."
  - test: "Push the branch (or open a PR against development) and read the build.yml run"
    expected: "A test job runs before the build job; build only starts after test succeeds. The test-results artifact holds the TRX. A coverage summary from ReportGenerator appears in the job summary (heading 'Coverage (scope: Models, Utilities, ViewModels, Services)'), and the Cobertura file and TestResults/report are in the artifact. Line coverage is low (about 0.38 percent) and the job is still green."
    why_human: "Nothing has been pushed. No GitHub Actions run has been observed, and the dotnet tool restore of ReportGenerator 5.6.3 on the runner has never executed."
  - test: "On a throwaway branch, add a deliberately failing [Fact] with Category=Unit, push it, and also trigger package-and-release.yml (workflow_dispatch) on that branch"
    expected: "The test job fails, build is skipped, verify-build fails, and the package, release and upload jobs do not start. The test-results artifact is still uploaded (TRX with the failure). The job summary says no Cobertura was produced."
    why_human: "The CI-02 gate and the CI-05 failed-run behaviour are workflow wiring that only GitHub can execute. They are verified here by reading the YAML, not by running it."
  - test: "With the hook enabled (core.hooksPath=.githooks, already set in the user's clone), inside nix develop: stage a .cs change with a deliberately failing Unit test and run git commit"
    expected: "The commit is rejected with 'unit tests failed; commit blocked'. A docs-only commit succeeds without running dotnet. Outside nix develop (SDK 10 only) the hook rejects with the 'enter the dev shell' message."
    why_human: "The hook is verified against a stub dotnet (15/15 cases) and by reading the code. A run against the real SDK 8 test run was not observed by the verifier. The sandbox has only SDK 10, which global.json refuses."
gaps: []
---

# Phase 1: Test Foundation & CI Verification Report

**Phase Goal:** Any developer can run a real xUnit suite from Rider or the CLI. A version-controlled hook blocks commits that fail tests, and every PR or push runs the tests in CI ahead of packaging. Coverage is collected over a committed scope and reported, but does not fail the build yet.
**Verified:** 2026-12-21
**Status:** human_needed
**Re-verification:** No, initial verification

## Summary

The code, configuration and scripts that the phase promised exist, are substantive and are wired together. I ran the suite myself and it passed. The two things I could not observe are GitHub Actions behaviour and Rider discovery. Nothing has been pushed, so the CI gate (SC4) and the CI-05 artifact and summary behaviour (SC5) rest on reading the YAML. That is why the status is `human_needed` and not `passed`. No must-have is FAILED. There is one real but non-blocking defect in the hook (WR-01, reproduced below).

## Goal Achievement

### Observable Truths (ROADMAP Success Criteria)

| # | Truth | Status | Evidence |
|---|-------|--------|----------|
| 1 | Solution lists `Stardrop.Tests`; `dotnet test` runs the tests on the pinned SDK 8 and on SDK 10 via `RollForward=Major`; tests reach `internal` types; `Category` trait filtering works | ✓ VERIFIED for everything the CLI can show. Rider discovery is a human item (H1). | `Stardrop.sln` has the project entry plus 4 config lines (diff vs `cb68ead`). `Stardrop.csproj:55` has `<InternalsVisibleTo Include="Stardrop.Tests" />`, and `EnumParserTests` compile against `internal static class EnumParser`. `global.json` pins 8.0.100/`latestFeature`. In the repo, `dotnet --version` fails with "A compatible .NET SDK was not found" on this SDK-10-only box (the pin works). From a clean `git archive HEAD` copy (global.json removed): `dotnet test` gave 40 passed, 0 failed on a .NET 10 SDK, so `RollForward=Major` works. `--filter Category=Unit` selects 40 of 40. User-run SDK 8 evidence (01-05-SUMMARY): `dotnet-sdk-8.0.428`, 40/40. `Category=Integration` currently selects 0 tests because no integration tests exist yet. The trait constant and the `MetaTests` guard are in place. |
| 2 | `TempDirectory` writes only inside its own root and removes it; destructive ops outside the root are refused; `git status` is clean after a run | ✓ VERIFIED | `PathGuard.EnsureInside` handles traversal, shared-prefix siblings, absolute paths, the root itself and symlink escapes. `TempDirectory` routes every Resolve/Create/Write/Delete through it, and `Dispose` deletes only roots that contain the sentinel file. There are 10 PathGuard tests and 10 TempDirectory tests (concurrency of 16, sibling-root deletion refused, symlink-to-outside kept intact). All pass. `git status --short` after a local build and test run shows no `Stardrop.Tests/bin`, `obj` or `TestResults` entries. `git check-ignore` attributes them to `.gitignore` lines 24, 25 and 37. `obj/project.assets.json` references `xunit/2.9.3`. No test code touches `Program`, `Helper` or `Pathing` (grep is empty). |
| 3 | One documented command enables the hook; a staged `.cs`/`.csproj` change with a failing test is rejected; docs-only and `.planning/`-only commits skip tests | ✓ VERIFIED (stub dotnet, plus code reading). Real end-to-end is human item H4. | `CONTRIBUTING.md` documents `git config core.hooksPath .githooks`. `.githooks/pre-commit` is mode 100755 in the index, with `eol=lf` in `.gitattributes`. I ran `sh .githooks/tests/pre-commit.test.sh`: 15 passed, 0 failed (docs_only, planning_only, cs/csproj/sln/props/axaml failing, deleted .cs, non-ASCII name, dotnet missing, SDK unresolved, `--no-verify`, subdirectory, read-only). `grep` shows no file sets `core.hooksPath` except the contributor docs, so the hook is not auto-enabled. See warning WR-01 for the rename hole. |
| 4 | Every PR and every push to `development`/`stable` runs a test job in `build.yml`; a failing test stops packaging, release, version and nightly builds; every build/publish names an explicit project; every touched action is SHA-pinned | ? UNCERTAIN: structure verified in YAML, never run on GitHub (H2, H3) | `build.yml` triggers: `push` to `stable`/`development`, `pull_request` (opened/edited/reopened/synchronize), `workflow_call`, no path filters. `test` job runs `dotnet test "$TEST_PROJECT"`; `build` has `needs: test`. `package-and-release.yml` and `package-and-upload.yml` both have `verify-build` (`uses: build.yml`); `package` and `release`/`upload-to-nexusmods` need it. `version-build.yml` and `nightly-build.yml` call `package-and-release.yml`. All 8 dotnet commands use `$APP_PROJECT` or `$TEST_PROJECT` (workflow-level env); no `dotnet ... Stardrop` directory form remains. Every `uses:` in all workflows is a 40-hex SHA with a version comment or a local `./` path. I checked the 7 distinct SHAs against upstream with `git ls-remote` and each matches the tag in its comment (Nexus-Mods/upload-action is main HEAD, as its comment says). Not observed: an actual run. |
| 5 | Every CI run uploads TRX; passing runs also upload Cobertura and show a ReportGenerator summary; failing runs state that no coverage was produced; summary is over the committed scope; coverage below 60% does not fail | ? UNCERTAIN: wiring verified, never run on GitHub (H2, H3). Scope verified locally. | `build.yml`: the upload step has `if: always()`, `name: test-results`, `path: TestResults`, so the TRX is uploaded on failed runs. The Coverage-summary step has `if: always()`, `continue-on-error: true`. `.github/scripts/coverage-summary.sh` writes "No Cobertura file was produced ..." when the file is missing and exits 0, warns on 0 covered or 0 valid lines, and otherwise runs ReportGenerator `MarkdownSummaryGithub` into `$GITHUB_STEP_SUMMARY`. No threshold or gate anywhere (`grep Threshold` is empty). Scope, from my own coverage run: the Cobertura file lists only `Models/`, `Utilities/` and `ViewModels/` classes (91 files). The only "Converters" hits are `Models/*/Converters/*`, which belong in scope. No Views, `Program.cs`, `App.axaml.cs` or `ViewLocator.cs`. `lines-valid=4873`. `.config/dotnet-tools.json` pins ReportGenerator 5.6.3. The narrowed CI-05 wording (option-narrow) matches `REQUIREMENTS.md` and `ROADMAP.md`. |

**Score:** 3/5 truths verified. 2 are UNCERTAIN and need a real GitHub run. 0 failed.

### Plan-level must-haves (cross-check)

| Plan | Must-have | Status | Evidence |
|------|-----------|--------|----------|
| 01 | 17 ported EnumParser cases pass, tagged Unit | ✓ | 40 total tests pass; `EnumParserTests` carries the Unit trait; `MetaTests` enforces it. |
| 01 | `Nullable` moved to `Directory.Build.props`; `RollForward=Major` only in the test project | ✓ | `Directory.Build.props` has only `Nullable`; `Stardrop.csproj` diff removes only that line and adds `InternalsVisibleTo`; `Stardrop.Tests.csproj` sets `RollForward Major`. |
| 01 | Coverage scope committed in the test csproj, no gate | ✓ | `Include`, `ExcludeByFile`, `ExcludeByAttribute`, `CoverletOutput` present; no `Threshold`. |
| 02 | No assembly-level parallelism disabling; two consecutive full runs pass | ✓ | `grep Parallel` in tests: none; I ran the full suite twice: 40/40 both times. |
| 02 | Every test has a Unit or Integration trait | ✓ | `MetaTests.AllTestMethods_HaveUnitOrIntegrationCategoryTrait` passes; `Category=Unit` selects 40/40. |
| 03 | `flake.nix` devShell with `dotnet-sdk_8`; `.envrc` has `use flake` | ✓ | Both files read; `flake.lock` pins nixos-26.11 (rev 278fc09..., narHash present). |
| 03 | Hook rejects when dotnet missing or SDK unresolved, naming `nix develop` and `--no-verify` | ✓ | Hook code lines for both cases; `dotnet_missing` and `sdk_unresolved` test cases pass. |
| 04 | `package.yml` has a pinned `setup-dotnet` 8.0.x step in each of its 6 jobs | ✓ | 6 `setup-dotnet@0f4a354...` uses lines (lines 46, 81, 116, 153, 190, 214). |
| 04 | Release-side downloads filter with `pattern: release-artifacts-*` | ✓ | Present in `package-and-release.yml`; `nexus-mods-upload.yml` has 4 download steps. |
| 05 | REQUIREMENTS TINF-02 and CI-05, and ROADMAP SC1 and SC5, carry the D-03 and option-narrow wording | ✓ | `01-05-ci05-decision.txt` = `option-narrow`; both documents carry matching text. |
| 05 | SDK 8 run: all tests pass, non-zero coverage | ✓ (user evidence, not re-run by verifier) | 01-05-SUMMARY: `dotnet-sdk-8.0.428`, 40/40, Stardrop module Line 0.38%. My own SDK 10 run shows 0% line coverage, which matches the known SDK 10 artifact (A6). |

### Prohibitions (must_haves.prohibitions)

| Prohibition | Tier | Result |
|-------------|------|--------|
| No production behaviour change (01) | test | Verified by `git diff cb68ead HEAD -- Stardrop`: only `Stardrop.csproj` (InternalsVisibleTo added, Nullable line moved) and `Stardrop.sln` changed. OutputType, TargetFramework, Version unchanged. |
| No commit stages the user's `FlexibleOptionWindowViewModel.cs` change (01, 02, 03, 05) | test | Verified: no commit in `cb68ead..HEAD` touches that path; the file is still the only ` M` source file in `git status`. |
| No test or harness code touches `Helper`, `Program.settings`, `Pathing` (02) | test | Verified: grep over `Stardrop.Tests/*.cs` returns nothing. |
| Hook never alters index or working tree; nothing auto-enables the hook (03) | test | Verified: the hook has no `git add`/`stash`/`checkout`/`reset`; the `read_only` test case passes; no workflow or build file sets `core.hooksPath`. |
| No requirement narrowed without the user's explicit choice (05) | judgment | Consistent: the decision file records `option-narrow` and the wording matches it. This is the verifier's judgment, not an authoritative LLM-judge verdict. |

All test-tier prohibitions were checked directly by the verifier against git history and the code. None rests on the unwired-enforcement default.

### Required Artifacts

| Artifact | Status | Details |
|----------|--------|---------|
| `Stardrop.Tests/Stardrop.Tests.csproj` | ✓ VERIFIED | xunit 2.9.3, Test.Sdk 18.13.0, runner 3.1.5, coverlet.msbuild 10.1.1, ProjectReference to app. Builds and runs. |
| `Stardrop.Tests/Infrastructure/{Traits,PathGuard,TempDirectory,UnsafePathException}.cs` | ✓ VERIFIED | Substantive, used by the tests, exercised by 20 tests. |
| `Stardrop.Tests/{EnumParser,PathGuard,TempDirectory,Meta}Tests.cs` | ✓ VERIFIED | 40 tests in total, all passing. |
| `Stardrop/Stardrop.sln` | ✓ VERIFIED | Includes the test project with Debug and Release configs. |
| `global.json`, `Directory.Build.props` | ✓ VERIFIED | Pin refuses SDK 10 in the repo; shared Nullable. |
| `.githooks/pre-commit`, `.githooks/tests/pre-commit.test.sh` | ✓ VERIFIED | Mode 100755, 15/15 stub cases pass. |
| `CONTRIBUTING.md`, `flake.nix`, `flake.lock`, `.envrc`, `.gitattributes` | ✓ VERIFIED | Content matches the plan; lock pins nixos-26.11. |
| `.github/workflows/*.yml`, `.github/scripts/coverage-summary.sh`, `.config/dotnet-tools.json` | ✓ VERIFIED (static) | Wired as described; not executed on GitHub. |

### Key Link Verification

| From | To | Via | Status |
|------|----|-----|--------|
| `Stardrop.Tests.csproj` | `Stardrop.csproj` | ProjectReference | WIRED |
| `Stardrop.csproj` | `Stardrop.Tests` assembly | `InternalsVisibleTo` | WIRED (tests compile against internals) |
| `Stardrop.sln` | `Stardrop.Tests.csproj` | Project entry | WIRED |
| `TempDirectory` | `PathGuard` | `PathGuard.EnsureInside` on every path operation | WIRED |
| `MetaTests` | `Traits` | trait constants | WIRED |
| `.githooks/pre-commit` | `Stardrop.Tests.csproj` | `dotnet test ... --filter "Category=Unit"` | WIRED |
| `build.yml` `test` | `build` | `needs: test` | WIRED |
| `package-and-release.yml`, `package-and-upload.yml` | `build.yml` | `verify-build` + `needs` on package/release/upload | WIRED |
| `build.yml` | `coverage-summary.sh` | step with `if: always()` | WIRED |
| `flake.lock` | `flake.nix` | nixpkgs input | WIRED |

### Data-Flow Trace (Level 4)

Not applicable. This phase produces no UI or rendered dynamic data.

### Behavioral Spot-Checks

| Behavior | Command | Result | Status |
|----------|---------|--------|--------|
| In-repo pin refuses SDK 10 | `dotnet --version` in repo | "A compatible .NET SDK was not found" | ✓ PASS (pin works as designed) |
| Full suite (SDK 10 runtime via RollForward, clean `git archive HEAD` copy without global.json) | `dotnet test Stardrop.Tests/Stardrop.Tests.csproj` | 40 passed, 0 failed (twice) | ✓ PASS |
| Unit filter selects everything | `--filter Category=Unit` | 40 passed | ✓ PASS |
| Integration filter | `--filter Category=Integration` | 0 tests (none exist yet) | Info |
| Coverage scope | `-p:CollectCoverage=true` | Cobertura has only Models/Utilities/ViewModels; no Views/Program/App | ✓ PASS |
| Hook behaviour | `sh .githooks/tests/pre-commit.test.sh` | 15 passed, 0 failed | ✓ PASS |
| Action SHAs exist upstream | `git ls-remote` for 7 repos | All 7 pinned SHAs match their commented tags | ✓ PASS |

### Probe Execution

SKIPPED: the phase declares no `probe-*.sh` probes.

### Requirements Coverage

Union of PLAN `requirements:` frontmatter: TINF-01, TINF-02, TINF-03, TINF-04, TINF-06, TINF-07, TINF-08, HARD-01 (01); TINF-01, TINF-04, TINF-06, TINF-07, TINF-08 (02); HOOK-01, HOOK-02, HOOK-03, TINF-02 (03); CI-01, CI-02, CI-04, CI-05, CI-06, HARD-05 (04); TINF-02, CI-05 (05). That is exactly the 17 IDs requested, each present in REQUIREMENTS.md, with no orphans. TINF-05 and CI-03 are mapped to Phases 2 and 8, not Phase 1.

| Requirement | Source Plan | Description | Status | Evidence |
|-------------|-------------|-------------|--------|----------|
| TINF-01 | 01, 02 | xUnit 2.9.3 project in the sln, tests discovered in Rider | ? NEEDS HUMAN | In the sln, tests discovered by the CLI runner; Rider unobserved (H1) |
| TINF-02 | 01, 03, 05 | `dotnet test` in devShell on SDK 8 and CI SDK 8; RollForward=Major for built binaries | ✓ SATISFIED | User-run SDK 8 evidence; my SDK 10 RollForward run; CI SDK 8 is a workflow `setup-dotnet 8.0.x` step (unobserved) |
| TINF-03 | 01 | `InternalsVisibleTo`, no widening | ✓ SATISFIED | csproj item; `EnumParser` still `internal` |
| TINF-04 | 02 | Per-test temp dir, cleaned; destructive operations refused outside the temp root | ✓ SATISFIED | `TempDirectory` and `PathGuard` with 20 tests. See note 1. |
| TINF-06 | 01, 02 | Test output ignored, stale bin/obj removed | ✓ SATISFIED | `git check-ignore`, clean `git status` |
| TINF-07 | 01, 02 | Committed coverage scope | ✓ SATISFIED | csproj properties; my Cobertura confirms the scope |
| TINF-08 | 01, 02 | Category traits | ✓ SATISFIED | `Traits`, `MetaTests`, filter run |
| CI-01 | 04 | Test job on every PR and on pushes to development/stable | ? NEEDS HUMAN | Triggers read from YAML; not run (H2) |
| CI-02 | 04 | Test job gates package-and-release, version and nightly | ? NEEDS HUMAN | `needs` chain verified in YAML; not run (H3) |
| CI-04 | 04 | ReportGenerator summary in the job summary | ? NEEDS HUMAN | Script and tool manifest present; never run on a runner (H2) |
| CI-05 | 04, 05 | TRX on every run; Cobertura on passing runs; summary notes absent Cobertura (narrowed wording) | ? NEEDS HUMAN | `if: always()` wiring and script verified; not run (H2, H3) |
| CI-06 | 04 | Explicit project file in every build/publish | ✓ SATISFIED | All dotnet commands use `$APP_PROJECT`/`$TEST_PROJECT` |
| HOOK-01 | 03 | Version-controlled hook runs unit tests, blocks on failure | ✓ SATISFIED | Hook + 15-case test (stub dotnet). Real SDK 8 run: H4 |
| HOOK-02 | 03 | Skips when no relevant files staged | ✓ SATISFIED | `docs_only`, `planning_only` cases. See WR-01 for the rename edge. |
| HOOK-03 | 03 | One documented enable command in CONTRIBUTING.md | ✓ SATISFIED | `git config core.hooksPath .githooks` documented |
| HARD-01 | 01 | global.json SDK 8 pin plus Directory.Build.props | ✓ SATISFIED | Both files; pin demonstrated to refuse SDK 10 |
| HARD-05 | 04 | Actions pinned to commit SHAs | ✓ SATISFIED | All `uses:` pinned; SHAs checked upstream |

Note 1: TINF-04 says "destructive services refuse to operate outside a temp root under test". There are no destructive app services in Phase 1, so the requirement is met at the harness level. The test fixture refuses paths outside its root. Guarding real app services (via `IAppPaths` and similar) arrives with the Phase 3 seams. Nothing in this phase can be blocked on it.

### Anti-Patterns Found

| File | Line | Pattern | Severity | Impact |
|------|------|---------|----------|--------|
| `.githooks/pre-commit` | 19 | Rename detection hides the old `.cs` path (WR-01) | Warning | **Reproduced.** In a scratch repo, `git mv src/A.cs src/A.txt` made the hook's file listing print only `src/A.txt`, and the match failed, so the hook skipped. Code was removed from the build with no tests run. The same applies to `.csproj`/`.axaml` renamed to other extensions. The header comment and CONTRIBUTING say deletions count. CI is still the real gate, and the hook has an opt-in role, so this is not a goal blocker. Fix: add `--no-renames` to the `git diff --cached` call and add a `cs_renamed_away_failing` test case. |
| `.github/workflows/nexus-mods-upload.yml` | 31, 58, 85, 112 | `${{ env.CLEANED_VERSION }}` inlined into `run` (WR-02) | Warning | Pre-existing lines in a file this phase touched. The value derives from a dispatch input or ref name, so exploitation needs write access. |
| `.github/workflows/package-and-release.yml` | 93, 127-128 | `${{ env.TAG }}` and `${{ inputs.is-prerelease }}` inlined into `run` (WR-03) | Warning | Same class as WR-02. Pre-existing, touched file. |
| `.githooks/tests/pre-commit.test.sh` | n/a | Not run in CI (IN-02) | Info | The 15-case script needs no .NET and takes seconds, but it can drift (WR-01 is a case it missed). |
| `CONTRIBUTING.md` | 61 | Stale "tool manifest is added by the CI plan" (IN-01) | Info | The manifest is already committed. Wording only. |
| `Stardrop.Tests/PathGuardTests.cs`, `TempDirectoryTests.cs` | 81-100, 83-87 | Symlink tests return early on Windows (IN-03) | Info | They report green without asserting. Cosmetic for a Linux-targeted gate. |
| `Stardrop.Tests/Infrastructure/PathGuard.cs`, `TempDirectory.cs` | 74; 16-20 | Narrow exception handling (IN-04) | Info | Not reachable from the current tests. |

No `TBD`/`FIXME`/`XXX` markers were found in the files this phase added or modified, so the debt-marker gate does not fire.

### Human Verification Required

#### 1. Rider discovery (H1)

**Test:** Open `Stardrop/Stardrop.sln` in Rider, started from the `nix develop` shell or with its .NET CLI path pointed at the devShell SDK.
**Expected:** `Stardrop.Tests` shows its 40 tests in the Unit Tests window, they run green, and filtering by the `Category` trait works.
**Why human:** Rider's discovery cannot be observed from the CLI.

#### 2. First real CI run (H2)

**Test:** Push the branch or open a PR against `development` and open the `Build` run.
**Expected:** The `test` job runs first and `build` starts only after it passes. The `test-results` artifact holds the TRX, `coverage/coverage.cobertura.xml` and `report/`. The job summary shows the ReportGenerator table under "Coverage (scope: Models, Utilities, ViewModels, Services)". Coverage is low, there is no failure, and no `::warning::` for 0 lines.
**Why human:** Nothing has been pushed. The ReportGenerator tool restore on a runner, and the coverlet `CoverletOutput` path with `--results-directory`, have only been checked statically.

#### 3. Failing-test gate and failed-run artifacts (H3)

**Test:** On a throwaway branch add a failing `[Fact]` with the Unit trait, push it, then dispatch `package-and-release.yml` (or `package-and-upload.yml`) on that branch.
**Expected:** `test` fails, `build` is skipped, `verify-build` fails, and package, release and upload do not run. The TRX is still uploaded, and the job summary states that no Cobertura was produced.
**Why human:** The CI-02 gate and the CI-05 failed-run behaviour exist only as workflow wiring until GitHub runs them.

#### 4. Real-SDK hook run (H4)

**Test:** In `nix develop`, with the hook enabled, commit a staged `.cs` change alongside a failing Unit test, then a docs-only commit. Repeat the first outside the dev shell.
**Expected:** The first commit is rejected, the docs-only commit goes through without running dotnet, and the outside-shell attempt prints the dev-shell hint.
**Why human:** The hook has only been run against a stub `dotnet`. The sandbox cannot run the real SDK 8.

### Gaps Summary

No must-have failed. The remaining uncertainty is limited to runtime behaviour on GitHub Actions and in Rider, which no amount of static checking can settle. After H2 and H3 are observed, SC4 and SC5 become VERIFIED and the phase can be marked complete.

Recommended before or alongside the first push (none of these blocks the goal):
1. Fix WR-01: use `--no-renames` in the hook's staged-file listing and add a rename-away test case.
2. Fix the inline-expression injection sinks WR-02 and WR-03 by passing values through `env:`.
3. Add `sh .githooks/tests/pre-commit.test.sh` to the `test` job (IN-02).
4. Edit the stale sentence in `CONTRIBUTING.md` (IN-01).
5. The phase checkboxes in `ROADMAP.md` and the traceability table in `REQUIREMENTS.md` still read "Pending". The orchestrator can update them when the phase is closed.

---

_Verified: 2026-12-21_
_Verifier: Claude (gsd-verifier)_
