---
phase: 01-test-foundation-ci
plan: 05
subsystem: planning
tags: [requirements, roadmap, nix, flake-lock, dotnet-8, coverage]

requires:
  - phase: 01-test-foundation-ci
    provides: "Test project, harness, hook, devShell and CI gate (plans 01-04)"
provides:
  - "CI-05 / SC5 wording decision (option-narrow) recorded in 01-05-ci05-decision.txt"
  - "TINF-02 / SC1 reworded per D-03; CI-05 / SC5 narrowed to TRX-always, Cobertura-on-passing-runs"
  - "Committed flake.lock pinning nixos-26.11 (278fc09) via the channel tarball input"
  - "Recorded SDK 8 evidence: devShell runs the full suite on .NET 8.0.428"
affects: [phase-08]

actuals:
  tasks: 3
  commits: 3
plan_head_before: c40e34b
plan_head_after: 54a3163

key-files:
  created:
    - .planning/phases/01-test-foundation-ci/01-05-ci05-decision.txt
    - flake.lock
  modified:
    - .planning/REQUIREMENTS.md
    - .planning/ROADMAP.md
    - flake.nix

key-decisions:
  - "User chose option-narrow for CI-05 / SC5 (verbatim reply: option-narrow)"
  - "User accepted the channel-tarball nixpkgs input (https://channels.nixos.org/nixos-26.11/nixexprs.tar.zst) in place of github:NixOS/nixpkgs/nixos-26.11"

requirements-completed: [TINF-02, CI-05]

completed: 2026-12-21
status: complete
---

# Phase 1 Plan 05: Human Checkpoints Summary

**CI-05 narrowed by user decision, TINF-02 reworded per D-03, flake.lock committed, and the .NET 8 devShell proven to build and pass all 40 tests with non-zero coverage.**

## Decisions

- **Task 1 (CI-05 / SC5):** `option-narrow`. CI-05 and ROADMAP Phase 1 criterion 5 now promise TRX on every run and Cobertura plus the ReportGenerator summary on every run whose tests pass; the job summary states when a failing run produced no coverage.
- **flake input:** the user changed `flake.nix` to the nixos-26.11 channel tarball and accepted it for this plan. The lock pins rev `278fc0985ac9e8660f513971a9192699f0b63dd1` with a narHash.

## Commits

| SHA | Task | Files |
|-----|------|-------|
| d4b2785 | 2: reword TINF-02/SC1 and CI-05/SC5 | 01-05-ci05-decision.txt, REQUIREMENTS.md, ROADMAP.md |
| 170ea67 | 3: accepted flake input change | flake.nix |
| 54a3163 | 3: lock devShell nixpkgs | flake.lock |

## SDK 8 evidence

Run by the user in `nix develop` on their machine:

- SDK: `dotnet-sdk-8.0.428` (from the nix store path in the build output; feature band 400 satisfies `8.0.100` + `latestFeature`).
- `dotnet test ... -p:CollectCoverage=true`: `Bestanden! Fehler: 0, erfolgreich: 40, übersprungen: 0, gesamt: 40` on `net8.0` (VSTest 17.11.2). The test host started on SDK 8, so assumption A2 holds: no Microsoft.NET.Test.Sdk fallback needed.
- DOTNET_ROOT is exported by the devShell and the runtime was found (A3 holds).
- Coverage: module `Stardrop` Line 0.38%, Branch 0.32%, Method 0.19%. That is above 0, so A6 is closed: coverlet records hits on SDK 8, and the 0% seen in the sandbox was an SDK 10 sandbox artifact.

## Deviations

1. **Task 3 gate bug:** the plan's flake.lock check loads the file with `require()`, which node parses as JavaScript and fails on. The check was run with `JSON.parse(fs.readFileSync(...))`, and the ref test accepts the tarball `original.url` containing `nixos-26.11` since the input is now a tarball, not a github ref.
2. **Task 3 order:** the user's direnv generated `flake.lock` before the checkpoint, so `nix flake lock` was not run separately.
3. **Task 3 file list:** `flake.nix` was also committed (170ea67) because the user changed the input and accepted it.

## Open items

- **Threshold comment (from plan 04):** `Stardrop.Tests/Stardrop.Tests.csproj` line 10 has the comment "No Threshold in Phase 1.", which trips the literal plan-04 gate clause `! grep -qiE 'Threshold'`. No threshold setting exists. A one-line comment rewording, committed from the devShell, clears it.
- **Rider discovery:** whether Rider discovers the tests is a manual check for phase verification.
- **CI on GitHub:** the test job, the artifacts and the packaging gate have not run on GitHub yet; nothing has been pushed.
