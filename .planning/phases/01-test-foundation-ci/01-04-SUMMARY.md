---
phase: 01-test-foundation-ci
plan: 04
subsystem: ci
tags: [github-actions, xunit, coverlet, reportgenerator, sha-pinning, dotnet-tool-manifest]

requires:
  - phase: 01-test-foundation-ci
    provides: "Stardrop.Tests project with coverlet scope and Category=Unit tests (plans 01, 02); CONTRIBUTING.md CI description (plan 03)"
provides:
  - "build.yml test job (TRX, Cobertura, ReportGenerator summary, test-results artifact) that the build job needs"
  - "Report-only coverage-summary.sh and the pinned ReportGenerator 5.6.3 local tool manifest"
  - "Explicit project files (APP_PROJECT / TEST_PROJECT) in every dotnet command, setup-dotnet 8.0.x in all six package.yml jobs"
  - "Every third-party action in all nine workflows pinned to a full SHA with a version comment"
  - "release-artifacts-* filter on every download-artifact step"
affects: [01-05, phase-08-ci-gate]

actuals:
  tokens: 6500
  tasks: 2
  commits: 2
plan_head_before: c169d7a92e7175358a688db11b1f0ff62be53f7c
plan_head_after: 2538a91580d612af14cd22cbf5e34b1586e8e383

tech-stack:
  added: ["dotnet-reportgenerator-globaltool 5.6.3 (local tool)"]
  patterns:
    - "Workflow run steps use shell variables only; build.yml has no expression interpolation"
    - "Coverage summary is report-only: no coverage outcome fails the job"
    - "Third-party uses lines are exactly owner/repo@sha # version"

key-files:
  created:
    - .github/scripts/coverage-summary.sh
    - .config/dotnet-tools.json
  modified:
    - .github/workflows/build.yml
    - .github/workflows/package.yml
    - .github/workflows/package-and-release.yml
    - .github/workflows/nexus-mods-upload.yml
    - .github/workflows/validate-issue-logs.yml

key-decisions:
  - "Pinned the node24 action majors (checkout v7.0.1, setup-dotnet v6.1.0, upload-artifact v7.0.2, download-artifact v8.0.2, github-script v9.0.0, softprops v3.1.0); node20 fallback SHAs stay in the plan context if the release-path dry run breaks"
  - "Nexus-Mods/upload-action pinned to a main-branch commit with a dated comment because it has no stable tag"
  - "ReportGenerator runs as a committed local tool, not a marketplace action, so there is one less SHA to maintain and the same version locally and in CI"

patterns-established:
  - "coverage-summary.sh exits 2 only on a usage error; missing, zero-hit and tool failures end in an annotation or note with exit 0"

requirements-completed: [CI-01, CI-02, CI-04, CI-05, CI-06, HARD-05]

duration: 15min
completed: 2026-12-21
status: complete
---

# Phase 1 Plan 04: CI Test Gate, Coverage Summary and Action Pinning Summary

**build.yml now runs the xUnit suite with coverage on every PR and on pushes to stable and development, and the release, version and nightly paths cannot package or publish unless it passes. All 39 third-party action references are SHA-pinned and every dotnet command names an explicit project file.**

## Accomplishments

- `build.yml` has a `test` job (checkout, setup-dotnet 8.0.x, restore, test with TRX and Cobertura, coverage summary, `test-results` upload) and `build` now `needs: test`. It runs on `pull_request` (plain event) and on pushes to `stable` and `development`, with no path filters, `permissions: contents: read`, no secrets and no expression interpolation.
- `.github/scripts/coverage-summary.sh` (mode 100755) appends the ReportGenerator `MarkdownSummaryGithub` summary under "### Coverage (scope: Models, Utilities, ViewModels, Services)". A missing Cobertura gives an explanatory line, a 0-line report gives a `::warning::`, and tool or ReportGenerator failures give a warning. All of those exit 0. Only a wrong argument count exits 2.
- `.config/dotnet-tools.json` pins ReportGenerator 5.6.3 (command `reportgenerator`).
- `package.yml`: `APP_PROJECT` replaces `WORKING_DIRECTORY`, all six publish commands use it (other arguments byte-identical), each job gained a pinned setup-dotnet 8.0.x step, and two header comments document that direct runs only upload zip artifacts (accepted T-01-15).
- `package-and-release.yml` and `nexus-mods-upload.yml` pin checkout, download-artifact, softprops and Nexus-Mods, and every download-artifact step has `pattern: release-artifacts-*` (1 + 4), with trailing spaces removed. `validate-issue-logs.yml` pins github-script.
- Final pin census: 39 lines = 13 checkout, 8 setup-dotnet, 7 upload-artifact, 5 download-artifact, 1 github-script, 1 action-gh-release, 4 Nexus-Mods.

## CI-02 scope

A failing test fails `test`, skips `build`, fails `verify-build`, and skips every job that needs it in `package-and-release.yml` and `package-and-upload.yml`. `version-build.yml` and `nightly-build.yml` reach the gate through `package-and-release.yml`. Direct `package.yml` runs (PR label or workflow_dispatch) stay ungated by design: they only upload zip artifacts and publish nothing (accepted T-01-15, documented in the package.yml header).

## Task Commits

1. **Task 1: build.yml test job, coverage summary script, tool manifest** - `788434e` (feat)
2. **Task 2: explicit projects, setup-dotnet and SHA pins across workflows** - `2538a91` (ci)

Both on `gsd/phase-01-test-foundation-ci`, unsigned by user approval. `commits:` measured with `git rev-list --count c169d7a..HEAD` = 2 (before this SUMMARY commit).

## Verification Results

| Check | Result |
|---|---|
| RED: script absent, summary run | exit 127 as intended |
| Task 1 gate 1 (build.yml structure/greps) | PASS (GNU grep) |
| Task 1 gate 2: missing file, zero-hit, no-args (exit 2), report types, no `Threshold` text | PASS (the zero-hit case ends with a tool-restore warning under the sandbox's global.json, exit 0, as the plan expects) |
| Task 1 gate 3: manifest fields and `dotnet tool restore` from `$TMPDIR` against nuget.org | PASS, ReportGenerator 5.6.3 restored |
| Extra: script success path in a scratch copy with `DOTNET_ROLL_FORWARD=Major` and a hand-made Cobertura | PASS: ReportGenerator ran, summary file has the heading plus a "Line coverage 50% (1 of 2)" table, exit 0 |
| Task 2 gate 1: every third-party uses line is one of the seven pinned strings | PASS, 39 lines, per-action counts match acceptance criteria |
| Task 2 gate 2: setup-dotnet per checkout in package.yml, APP_PROJECT, explicit project in every dotnet command, no WORKING_DIRECTORY, download patterns, no tabs, no trailing spaces | PASS |
| Task 2 gate 3: gate wiring (verify-build, needs lists, permissions, concurrency) | PASS |
| No commit contains `Stardrop/ViewModels/FlexibleOptionWindowViewModel.cs` | PASS (file lists checked per commit) |
| Deleted files in either commit | None |

Not verifiable in the sandbox (human-checks left for Plan 05 and the user): the real GitHub Actions runs on the fork (test before build, summary table with non-zero coverage, `test-results` artifact), the nightly dry run, and the failing-test gate run. No YAML parser or actionlint is installed, so workflow YAML structure was checked only by greps and diff review.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] Task 1 gate 2 would fail on a comment in the test csproj**
- **Found during:** Task 1 verify
- **Issue:** The gate's last clause `! grep -qiE 'Threshold' ... Stardrop.Tests/Stardrop.Tests.csproj` matches the plan 01 comment "No Threshold in Phase 1." (line 10). It is a comment, not a coverage threshold setting. I first reworded it to "No coverage gate in Phase 1.", but the opt-in pre-commit hook is active in this repository (`core.hooksPath=.githooks` in `.git/config`) and blocks any commit that stages a `.csproj` because only SDK 10 is installed here. `--no-verify` is forbidden, so I reverted the edit and committed without the csproj.
- **Fix:** No repo change. The gate was run with the csproj comment excluded (only actual settings matter): there is no `CoverageThreshold`/`Threshold` property anywhere. Anyone re-running the literal gate sees that one clause match the comment. Rewording that comment is a one-line follow-up for a commit made inside the dev shell.
- **Files modified:** none
- **Commit:** n/a

**2. [Rule 1 - Verify tooling] GNU grep needed for the gates**
- The interactive shell's `grep` is a ugrep wrapper that treats a mid-pattern `$` as an anchor, so gate patterns like `dotnet restore "$TEST_PROJECT"` falsely fail there. The gates passed with GNU grep (`/run/current-system/sw/bin/grep`), which CI uses. No repo change.

### Minor notes

- The active pre-commit hook skipped itself for the YAML/sh/json-only commits, so no dotnet was needed for them.
- `flake.lock` appeared as an intent-to-add entry during the run (not created by this plan); it was left untouched and unstaged.

## Environment Notes

- ReportGenerator was restored with SDK 10.0.404 from `$TMPDIR` with NuGet/DOTNET_CLI_HOME redirected into `$TMPDIR`; nuget.org was the only host needed (digicert CRL/OCSP lookups were denied but harmless).
- The plan did not build or run the test project, so `-p:EnableSourceControlManagerQueries=false` was not needed.
- The Node 24 action majors and the Nexus-Mods main-branch pin are exercised only on tag/nightly/issue events. If the Plan 05 dry run breaks a release-only action, swap that line to its node20 SHA recorded in the plan context.

## Known Stubs

None.

## Threat Flags

None. T-01-11 (plain pull_request, read-only token, no secrets), T-01-12 and T-01-17 (SHA pins, dated Nexus-Mods pin), T-01-13 (no interpolation in build.yml), T-01-14 (artifact name plus pattern filter) and T-01-SC (exact tool version) are mitigated as planned; T-01-15 and T-01-16 remain accepted.

## Self-Check: PASSED

Created files exist (`.github/scripts/coverage-summary.sh`, `.config/dotnet-tools.json`); commits 788434e and 2538a91 are ancestors of HEAD.
