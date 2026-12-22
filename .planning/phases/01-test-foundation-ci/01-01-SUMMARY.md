---
phase: 01-test-foundation-ci
plan: 01
subsystem: testing
tags: [xunit, dotnet, coverlet, global-json, directory-build-props, internalsvisibleto]

requires: []
provides:
  - "Stardrop.Tests xUnit 2.9.3 project (net8.0) registered in Stardrop/Stardrop.sln"
  - "Category/Unit/Integration trait constants (filter contract for hook and CI)"
  - "17 ported EnumParserTests cases running as Category=Unit"
  - "InternalsVisibleTo access from Stardrop.Tests to Stardrop internals"
  - "global.json strict .NET 8 SDK pin (8.0.100, latestFeature)"
  - "Directory.Build.props with shared Nullable=enable"
  - "Committed coverlet.msbuild scope properties (no gate)"
affects: [01-02, 01-03, 01-04, 01-05, phase-08-ci-gate]

actuals:
  tokens: 1600
  tasks: 2
  commits: 2
plan_head_before: cb68ead4b23bae7c819b09e3552ce552b3a5373c
plan_head_after: c182ba203b91a6ee1d0d2298f2275ba8a2734073

tech-stack:
  added: [xunit 2.9.3, Microsoft.NET.Test.Sdk 18.13.0, xunit.runner.visualstudio 3.1.5, coverlet.msbuild 10.1.1]
  patterns:
    - "Trait constants (Traits.Category/Unit/Integration) used as the dotnet test --filter contract"
    - "Test access to internal types via InternalsVisibleTo item, never by widening to public"
    - "Hand-edited .sln to keep the diff deterministic (no dotnet sln add)"

key-files:
  created:
    - Stardrop.Tests/Stardrop.Tests.csproj
    - Stardrop.Tests/Infrastructure/Traits.cs
    - Stardrop.Tests/EnumParserTests.cs
    - global.json
    - Directory.Build.props
  modified:
    - Stardrop/Stardrop.csproj
    - Stardrop/Stardrop.sln

key-decisions:
  - "global.json uses 8.0.100 + rollForward latestFeature instead of the literal 8.0.x (see Deviations)"
  - "RollForward Major lives only in Stardrop.Tests.csproj (D-03), never in the app project"
  - "Directory.Build.props carries Nullable only; no TreatWarningsAsErrors, LangVersion or ContinuousIntegrationBuild"
  - "Coverage scope is committed but inert (CollectCoverage not set) and has no threshold; the gate belongs to Phase 8"

patterns-established:
  - "Test classes carry [Trait(Traits.Category, Traits.Unit)] on the class"
  - "New test files use block-scoped namespaces and Allman braces"

requirements-completed: [TINF-01, TINF-02, TINF-03, TINF-06, TINF-07, TINF-08, HARD-01]

coverage:
  - id: D1
    description: "17 EnumParser unit tests pass through a solution-registered xUnit project reaching internal code via InternalsVisibleTo"
    requirement: "TINF-01"
    verification:
      - kind: unit
        ref: "dotnet test Stardrop.Tests/Stardrop.Tests.csproj --filter Category=Unit (TRX Counters passed=17 failed=0)"
        status: pass
    human_judgment: false
  - id: D2
    description: "Stardrop.Tests is listed in Stardrop/Stardrop.sln and the solution builds with 0 errors"
    requirement: "TINF-01"
    verification:
      - kind: other
        ref: "dotnet sln Stardrop/Stardrop.sln list; dotnet build Stardrop/Stardrop.sln"
        status: pass
    human_judgment: true
    rationale: "Rider test discovery cannot be scripted; it is confirmed by the human check in Plan 02 Task 2"
  - id: D3
    description: "global.json pin refuses SDK 10 inside the repo (dotnet --version fails and names 8.0.100)"
    requirement: "TINF-02"
    verification:
      - kind: other
        ref: "Task 2 automated gate 1 (dotnet --version in repo root, SDK 10 only machine)"
        status: pass
    human_judgment: false
  - id: D4
    description: "Nullable enabled for both projects via Directory.Build.props, removed from Stardrop.csproj; publish properties unchanged"
    requirement: "HARD-01"
    verification:
      - kind: other
        ref: "Task 2 automated gate 2 (msbuild -getProperty checks, ImportDirectoryBuildProps=false empty)"
        status: pass
    human_judgment: false

duration: 3min
completed: 2026-12-21
status: complete
---

# Phase 1 Plan 01: Test Toolchain Tracer and SDK Pin Summary

**A hand-written xUnit 2.9.3 project registered in Stardrop.sln runs 17 ported EnumParser cases (Category=Unit) against the internal EnumParser through InternalsVisibleTo, plus a strict global.json (8.0.100, latestFeature) and a Nullable-only Directory.Build.props.**

## Performance

- **Duration:** about 3 min of active execution (the run was paused once on the protected-branch guard)
- **Started:** 2026-12-21T02:01:01Z
- **Completed:** 2026-12-21T02:03:56Z
- **Tasks:** 2
- **Files modified:** 7 (5 created, 2 modified)

## Accomplishments

- Tracer: `Stardrop.Tests` (net8.0, xunit 2.9.3, Microsoft.NET.Test.Sdk 18.13.0, xunit.runner.visualstudio 3.1.5, coverlet.msbuild 10.1.1) restores, builds and passes 17/17 Unit tests, proving package set, WinExe project reference and solution layout in one commit.
- `Traits` constants fix the `Category=Unit|Integration` filter strings that the hook and CI will consume.
- `Stardrop.sln` gained the test project by hand-edit (GUID {16040C99-6DF1-4962-8744-2BC237BB1E02}) with BOM and LF preserved.
- Stale `Stardrop.Tests/bin`, `obj` and `.idea` (xunit 2.7.0 leftovers) removed; fresh restore references xunit 2.9.3.
- `global.json` makes SDK 9/10 fail loudly inside the repo; `Directory.Build.props` shares Nullable; coverlet scope (Models/Utilities/ViewModels/Services, Views and `*.axaml.cs` excluded, cobertura into `Stardrop.Tests/TestResults/coverage/`) is committed without a threshold.

## Task Commits

1. **Task 1 (tracer): xUnit test project, traits, ported EnumParserTests, IVT, solution entry** - `0305dd9` (test)
2. **Task 2: global.json pin, Directory.Build.props, Nullable moved out of Stardrop.csproj** - `c182ba2` (chore)

Both commits are on branch `gsd/phase-01-test-foundation-ci` (created from cb68ead by the orchestrator at the user's choice after the executor's protected-branch guard halted on `development`). Commits are unsigned by user approval.

## Verification Results

| Check | Result |
|---|---|
| Task 1 gate 1: `dotnet sln list` has Stardrop.Tests.csproj; `--filter Category=Unit` TRX | PASS: Counters total=17 passed=17 failed=0 |
| Task 1 gate 2: IVT present, EnumParser still internal, BOMs intact, `.idea` gone, assets reference `xunit/2.9.3`, RollForward only in test csproj, class trait, block namespace | PASS (exit 0) |
| No `xunit.v3` package; coverlet.msbuild 10.1.1 pinned | PASS |
| Task 2 gate 1: global.json fields; repo-root `dotnet --version` fails on an SDK-10-only machine and names 8.0.100 | PASS (exit 0) |
| Task 2 gate 2: Nullable `enable` for both projects, RollForward `Major` (test only), PublishSingleFile `true`, OutputType `WinExe`, Nullable empty with `ImportDirectoryBuildProps=false`, solution build 0 errors, Unit tests, csproj BOM | PASS: Counters passed=17 failed=0 |
| `git diff --cached` on Stardrop.csproj for Task 2 | one line removed (Nullable), nothing else |
| `git status` shows no `Stardrop.Tests/bin`, `obj` or `TestResults` entries | PASS |
| No commit contains `FlexibleOptionWindowViewModel.cs` | PASS |
| `git diff --name-only fa2443e HEAD -- Stardrop/` outside csproj/sln | empty (no other production file touched) |
| `commits:` measured `git rev-list --count cb68ead..HEAD` | 2 |

## Decisions Made

- Followed the plan's csproj/solution/props shape exactly; the only judgement call was keeping `Nullable` out of the test csproj in Task 1, because Task 2 supplies it for both projects (the ported tests compile without a nullable context).

## Deviations from Plan

### From CONTEXT (as required by the plan)

| Decision | Literal text | Implemented as | Why |
|---|---|---|---|
| D-02 | `global.json` pins "`8.0.x` with `rollForward: latestFeature`" | `sdk.version` = `8.0.100`, `rollForward` = `latestFeature`, `allowPrerelease` = false (Task 2) | `8.0.x` is not a valid `sdk.version`, and the SDK 10 muxer silently ignores it, so it would not fail loudly (RESEARCH Pitfall 2, probed). `8.0.100` + `latestFeature` accepts every installed 8.0.x SDK at feature band 100 or above (CI's setup-dotnet 8.0.x, nixpkgs `dotnet-sdk_8`) and refuses SDK 9 and 10, which is D-02's stated intent. `latestMajor` is still not used |

### Auto-fixed Issues

None. The plan's code and config were applied as written.

## Environment Notes

- **Sandbox `.gitmodules` read denial.** In the agent sandbox the SDK's `Microsoft.Build.Tasks.Git` (SourceLink) target failed with `Access to the path '.../Stardrop/.gitmodules' is denied` (an untracked, sandbox-denied file). All `dotnet build` and `dotnet test` verify runs therefore added `-p:EnableSourceControlManagerQueries=false` on the command line. No repo file was changed for this; it only skips SourceLink's git query. Outside the sandbox the plan's commands run as written.
- Verification ran on SDK 10.0.404 from `$TMPDIR` (outside `global.json` scope), with NuGet/DOTNET_CLI_HOME redirected into `$TMPDIR`, as the plan prescribes. The authoritative SDK 8 runs remain Plan 05's devShell checkpoint and Plan 04's CI job (assumption A2: if the test host fails on SDK 8, fall back to Microsoft.NET.Test.Sdk 17.14.1).
- The first commit attempt was halted by the executor's protected-branch guard (HEAD on `development`); the orchestrator moved the working tree to `gsd/phase-01-test-foundation-ci` and the run continued.

## Known Stubs

None.

## Threat Flags

None. InternalsVisibleTo is granted only to `Stardrop.Tests`; no type was widened to public (T-01-01), the SDK pin refuses SDK 10 (T-01-02), stale restore files were deleted (T-01-03), and package versions are pinned exactly (T-01-SC).

## Issues Encountered

None beyond the environment notes above.

## Next Plan Readiness

Plan 02 and later can rely on the path `Stardrop.Tests/Stardrop.Tests.csproj`, the trait strings in `Stardrop.Tests.Infrastructure.Traits`, and the SDK pin. Rider discovery of the tests is still a human check (Plan 02 Task 2). Running dotnet inside the repo now requires an 8.0.x SDK (devShell or CI).

## Self-Check: PASSED

All created files exist on disk; commits 0305dd9 and c182ba2 are ancestors of HEAD.
