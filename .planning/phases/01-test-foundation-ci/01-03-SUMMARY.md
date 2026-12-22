---
phase: 01-test-foundation-ci
plan: 03
subsystem: tooling
tags: [git-hooks, pre-commit, posix-sh, nix, flake, direnv, contributing]

requires:
  - phase: 01-test-foundation-ci
    provides: "Stardrop.Tests project and Category=Unit trait contract (plans 01, 02)"
provides:
  - "Opt-in POSIX sh pre-commit hook that runs the Category=Unit tests when relevant files are staged"
  - "Throwaway-repo test script (15 cases, stub dotnet) pinning every hook behaviour"
  - ".gitattributes LF rule for .githooks/**"
  - "CONTRIBUTING.md: devShell, test commands, hook enable/bypass, CI description"
  - "flake.nix devShell with dotnet-sdk_8 and .envrc (use flake)"
affects: [01-04, 01-05]

actuals:
  tokens: 4320
  tasks: 2
  commits: 3
plan_head_before: 64bf6a685e287a8685acb17bb9c1f50b0c11154e
plan_head_after: 8aa94eeb8e266b97630d7cc8a7bfc5ea8096ffef

tech-stack:
  added: []
  patterns:
    - "Hook behaviour is tested with a stub dotnet in throwaway repos; core.hooksPath is only ever set inside them"
    - "Dotnet presence and the global.json SDK pin are both probed before tests run, so devShell problems never look like test failures"

key-files:
  created:
    - .githooks/pre-commit
    - .githooks/tests/pre-commit.test.sh
    - flake.nix
    - .envrc
  modified:
    - .gitattributes
    - CONTRIBUTING.md

key-decisions:
  - "Hook is never enabled by any repo file; enabling is the contributor's one command (git config core.hooksPath .githooks)"
  - "The SDK probe (dotnet --version) runs after the command -v check so a machine with only SDK 10 gets the devShell hint instead of a generic failure"

patterns-established:
  - "Test script reports 'ok - <case>' / 'not ok - <case>' and '# N passed, M failed'; absent hook is itself a failing case (hook_present)"

requirements-completed: [HOOK-01, HOOK-02, HOOK-03, TINF-02]

duration: 12min
completed: 2026-12-21
status: complete
---

# Phase 1 Plan 03: Pre-commit Hook, Contributor Docs and Nix devShell Summary

**An opt-in POSIX sh pre-commit hook blocks commits whose Category=Unit tests fail, proven by 15 stub-dotnet cases, with CONTRIBUTING.md and a .NET 8 Nix devShell to run it in.**

## Accomplishments

- `.githooks/pre-commit` changes to the repo root, skips unless the staged set (including deletions, read with `-z` so non-ASCII names survive `core.quotePath`) contains `.cs/.csproj/.sln/.props/.axaml`, then requires `dotnet` on PATH, probes `dotnet --version` for the global.json pin, and runs `dotnet test Stardrop.Tests/Stardrop.Tests.csproj --filter "Category=Unit" --nologo --verbosity minimal`. Both preflight failures print the `nix develop` / `direnv allow` / `--no-verify` hint. It never touches the index or working tree.
- `.githooks/tests/pre-commit.test.sh` covers docs_only, planning_only, cs_failing, cs_passing, csproj/sln/props/axaml_failing, cs_deleted_failing, non_ascii_failing, dotnet_missing, sdk_unresolved, no_verify_bypass, from_subdirectory and read_only. git config is isolated (own HOME, GIT_CONFIG_GLOBAL, no system config). A symlink-only bin directory stands in for "no dotnet" because the NixOS system bin also holds dotnet.
- `.gitattributes` gained `.githooks/** text eol=lf`; both scripts are committed with mode 100755.
- `CONTRIBUTING.md` keeps the original log-file note verbatim and adds Development environment, Running tests, Pre-commit hook and Continuous integration sections.
- `flake.nix` (nixos-26.11, four systems, `pkgs.dotnet-sdk_8`, DOTNET_ROOT/NOLOGO/TELEMETRY env) and `.envrc` (`use flake`). No `flake.lock` (Plan 05 checkpoint).

## Task Commits

1. **Task 1 RED: failing hook test script** - `109fb44` (test) - script exits 1 (`not ok - hook_present`, `# 0 passed, 1 failed`)
2. **Task 1 GREEN: hook and LF rule** - `c032407` (feat) - 15 passed, 0 failed
3. **Task 2: CONTRIBUTING.md, flake.nix, .envrc** - `8aa94ee` (docs)

All on `gsd/phase-01-test-foundation-ci`, unsigned by user approval. `commits:` measured with `git rev-list --count 64bf6a6..HEAD` = 3.

## Verification Results

| Check | Result |
|---|---|
| RED: test script with hook absent | exits 1, `not ok - hook_present` |
| Task 1 gate 1: script exit 0, `# 15 passed, 0 failed`, no `not ok`, `ok - sdk_unresolved`, `ok - dotnet_missing` | PASS |
| Task 1 gate 2: eol=lf for both scripts, executable, `#!/bin/sh`, no CR, no pipefail/eval/index-mutating git, index mode 100755 for both, `core.hooksPath` unset | PASS |
| Mutation sanity check (temp copies only): hook without SDK probe, without `-z`, without `D` in diff-filter | `sdk_unresolved`, `non_ascii_failing`, `cs_deleted_failing` fail respectively, so the cases are not vacuous |
| Task 2 gate 1: all documented commands present, original log sentence kept, flake.nix tokens, `.envrc` exactly `use flake`, no hooksPath in build files/workflows | PASS |
| Task 2 gate 2: balanced braces in flake.nix, flake.nix/.envrc/CONTRIBUTING.md git-tracked | PASS |
| Extra: `nix-instantiate --parse flake.nix` | PARSE_OK (no daemon needed) |
| No plan commit contains `Stardrop/ViewModels/FlexibleOptionWindowViewModel.cs` | PASS (file lists checked per commit) |
| `git config --get core.hooksPath` in this repo | prints nothing |

## Deviations from Plan

None - plan executed exactly as written.

## Environment Notes

- Neither task builds the real test project; the hook is exercised only against a stub dotnet, so no dotnet invocation or `EnableSourceControlManagerQueries` workaround was needed in this plan.
- The hook was not activated in this repository (no `core.hooksPath` set); it was tested only inside throwaway repos, and via the committed test script. Activation stays the documented contributor step.
- `nix-instantiate --parse` worked in the sandbox; evaluating the flake and generating `flake.lock` were not attempted (Plan 05 human checkpoint, which also verifies assumption A3: `dotnet-sdk_8` shared runtime and `share/dotnet` as DOTNET_ROOT).
- CONTRIBUTING.md describes the CI gate and the ReportGenerator local tool as the plan specifies; `build.yml` and `.config/dotnet-tools.json` are produced by Plan 04, so those statements become true when it lands.

## Known Stubs

None.

## Threat Flags

None. T-01-07 (no auto-enable), T-01-08 (names only matched, `-z`, non-ASCII case pinned), T-01-09 (LF rule, CR-free gate) and T-01-10 (pinned nixpkgs branch; lock at Plan 05) are mitigated as planned; no packages were installed (T-01-SC).

## Self-Check: PASSED

All created files exist (.githooks/pre-commit, .githooks/tests/pre-commit.test.sh, flake.nix, .envrc); commits 109fb44, c032407 and 8aa94ee are ancestors of HEAD.
