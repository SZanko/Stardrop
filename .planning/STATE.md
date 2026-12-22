---
gsd_state_version: "1.0"
current_phase: 2
current_phase_name: Behaviour Characterization
status: executing
stopped_at: Phase 01 complete, ready to plan Phase 2
last_updated: "2026-12-22T13:07:43.709Z"
last_activity: 2026-12-22
last_activity_desc: Phase 01 complete, transitioned to Phase 2
state_head: 033aad66a91ba994e18d9c4341eb62123535a479
progress:
  total_phases: 8
  completed_phases: 1
  total_plans: 12
  completed_plans: 5
  percent: 13
---

# Project State

## Project Reference

See: .planning/PROJECT.md (updated 2026-12-22)

**Core value:** Any developer can open the solution in Rider, run a real unit-test suite against Stardrop's business logic, and trust that CI blocks regressions — without changing what users see.
**Current focus:** Phase 2 — Behaviour Characterization

## Current Position

Phase: 2 (Behaviour Characterization) — READY TO EXECUTE
Plan: Not started
Status: Ready to execute
Last activity: 2026-12-22 — Phase 01 complete, transitioned to Phase 2

Progress: [█░░░░░░░░░] 13%

## Performance Metrics

**Velocity:**
- Total plans completed: 5
- Average duration: -
- Total execution time: 0.0 hours

**By Phase:**

| Phase | Plans | Total | Avg/Plan |
|-------|-------|-------|----------|
| 01 | 5 | - | - |

**Recent Trend:**
- Last 5 plans: -
- Trend: -

*Updated after each plan completion*

## Accumulated Context

### Decisions

Decisions are logged in PROJECT.md Key Decisions table.
Recent decisions affecting current work:

- [Roadmap]: Use xUnit 2.9.3 (not v3), because Coverlet's msbuild threshold works only under VSTest. Use `coverlet.msbuild` and never `coverlet.collector`.
- [Roadmap]: The coverage gate only reports in Phase 1 and starts failing builds in Phase 8 (CI-03). Test failures block packaging from Phase 1 on.
- [Roadmap]: Tests use real temp directories with no `System.IO.Abstractions`. Hand-written fakes are the default, with NSubstitute only where a fake would be repetitive.
- [Roadmap]: There is one `HttpClient` per host. The Nexus key is set per request and is never sent to GitHub or smapi.io.
- [Roadmap]: Cross-cutting rules have one owning phase each but apply from the start: pin → extract → fix (EXTR-08, Phase 4), bug-fix commits (FIX-01, Phase 5) and the per-folder nullable ratchet (HARD-02/NULL-04, Phase 8).

### Pending Todos

None yet.

### Blockers/Concerns

- [Pre-Phase 1]: `Stardrop/ViewModels/FlexibleOptionWindowViewModel.cs` has an uncommitted change on `development`. Commit or discard it before Phase 1 touches the tree.
- [Phase 1]: Spikes needed on Linux with SDK 8.0.x:
  - whether the Coverlet threshold correctly passes or fails the build, and whether the `ExcludeByFile` globs work
  - Test SDK 18.13.0 vs 17.14.1
  - whether Rider's testhost and test discovery work with `RollForward=Major`
  - the ambiguity in `dotnet build "Stardrop"`
  - the coverage baseline, and whether the zero-hit anomaly appears on the real net8 runtime
  - re-measuring the nullable baseline (~228 warnings)
- [Phase 3]: Check that Avalonia 0.10 / ReactiveUI objects can be constructed without a platform, and how the dispatcher behaves in tests.
- [Phase 6]: Confirm how the ReactiveUI 13.2.10 test scheduler behaves; set `RxApp.MainThreadScheduler` explicitly.
- [Phase 7]: Read each flow's dialog interleaving before fixing the shape of `IUserInteraction`.
- [Phase 8]: Possible PDB lock during parallel builds of the WinExe project reference.

## Deferred Items

Items acknowledged and deferred at milestone close, most recent first:

| Category | Item | Status | Deferred At | Milestone |
|----------|------|--------|-------------|-----------|
| *(none)* | | | | |

## Session Continuity

Last session: 2026-12-21T00:55:28.340Z
Stopped at: Phase 01 complete, ready to plan Phase 2
Resume file: .planning/phases/01-test-foundation-ci/01-CONTEXT.md
