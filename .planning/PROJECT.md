# Stardrop — Testability & Code Health

## What This Is

Stardrop is a cross-platform (Windows/Linux/macOS) Stardew Valley mod manager built on C#/.NET 8 and Avalonia 0.10.22: it manages mod profiles, installs mods and Nexus collections via NXM links, checks for updates, and launches SMAPI. This project makes the existing codebase properly unit-testable: break the oversized view/view-model files into small, focused services, add an xUnit test project that runs in Rider and `dotnet test`, minimize null usage across the models and services, and gate every PR/push on tests and coverage in GitHub CI.

## Core Value

Any developer can open the solution in Rider, run a real unit-test suite against Stardrop's business logic, and trust that CI blocks regressions — without changing what users see.

## Requirements

### Validated

<!-- Existing capabilities inferred from the codebase map (.planning/codebase/). -->

- ✓ Mod profiles: named sets of enabled mods, switching, editing, export — existing
- ✓ Mod discovery via SMAPI `manifest.json` parsing, grouping, filtering in the mod grid — existing
- ✓ Nexus Mods integration: API-key/SSO login, NXM "Download with Manager" links, endorsements, thumbnails — existing
- ✓ Nexus collections: browse, install, update planning, collection cache — existing
- ✓ Mod/SMAPI update checks via SMAPI web API and GitHub — existing
- ✓ Launching SMAPI (incl. `--start-smapi`), single-instance NXM forwarding — existing
- ✓ Themes and 17 UI translations — existing
- ✓ CI builds/packages for win/osx/linux x64+arm64 and release uploads — existing
- ✓ xUnit test project (`Stardrop.Tests`) added to the solution, discoverable and runnable in JetBrains Rider and via `dotnet test` — Phase 1
- ✓ GitHub Actions test stage running on every PR and on pushes to `development`/`stable`; build/package jobs depend on it passing — Phase 1
- ✓ Version-controlled git pre-commit hook runs the unit tests and blocks the commit on failure; skips when no C#/project files are staged (e.g. docs-only commits); one-step setup documented for contributors — Phase 1

### Active

- [ ] Non-UI logic extracted out of `MainWindow.axaml.cs` (~3,670 lines), `MainWindowCollections.cs` (~2,170 lines) and `MainWindowViewModel.cs` (~1,570 lines) into small, focused service classes; views keep only event wiring
- [ ] Extracted services receive dependencies (settings, HttpClient, paths, process launcher) via constructor injection behind interfaces; existing statics (`Program.settings`, `Nexus`, `SMAPI.Process`) become thin adapters
- [ ] Unit tests for pure utilities: `Pathing`, `ManifestParser`, NXM link parsing, `EnumParser`, JSON converters, version comparison
- [ ] Unit tests for collections logic: `CollectionReferenceMatcher`, collection update plans, `CollectionCache`
- [ ] Unit tests for view models: mod filtering/grouping, profile editing
- [ ] Unit tests for Nexus/SMAPI/GitHub clients against mocked HTTP responses
- [ ] Null minimized: nullable-reference warnings fixed; models use non-null defaults (empty strings/collections), Try-pattern or result types instead of returning null, and `?` only where absence is a genuine domain state
- [ ] Bugs surfaced by tests fixed as they're found (e.g. `async void` view-model methods, silently swallowed exceptions, per-call `HttpClient`)
- [ ] Coverlet coverage collected in CI with a hard gate: build fails below 60% line coverage on the tested code

### Out of Scope

- .NET 10 retarget — tracked separately; stay on `net8.0` to keep this refactor isolated
- Avalonia 11.x upgrade — large, risky API migration; its own future project
- DI container (Microsoft.Extensions.DependencyInjection) — constructor injection is enough; avoids reworking app bootstrap
- UI automation / headless Avalonia UI tests — focus is unit tests of extracted logic
- New user-facing features — this is a code-health project; behaviour stays the same except for bug fixes

## Context

- Brownfield: codebase mapped on 2026-12-21 in `.planning/codebase/` (ARCHITECTURE, STACK, CONCERNS, CONVENTIONS, TESTING, STRUCTURE, INTEGRATIONS).
- `Stardrop.Tests/` currently holds only stale `bin/`/`obj/` output — no `.csproj`, no sources, not in `Stardrop/Stardrop.sln`.
- Heavy process-wide static state (`Program.settings`, `Program.helper`, `Pathing` defaults, `Nexus` client, `SMAPI.Process`); `Utilities` depends upward on `Program`.
- `<Nullable>enable</Nullable>` is on, but lookups commonly return `null` (`ModFile?`, `ModDetails?`) and there are many broad `catch` sites (~88).
- `new HttpClient()` per call in GitHub/SMAPI/Nexus clients — needs injectable `HttpClient`/handler for mocking anyway.
- Existing CI: `.github/workflows/build.yml`, `package.yml`, `nightly-build.yml`, `version-build.yml`, etc., using `actions/setup-dotnet@v4` with `8.0.x`; no `dotnet test` step today.
- Uncommitted change in `Stardrop/ViewModels/FlexibleOptionWindowViewModel.cs` on `development` — should be resolved before refactoring touches it.

## Constraints

- **Tech stack**: Stay on `net8.0` + Avalonia 0.10.22 — upgrades are out of scope.
- **Test framework**: xUnit — chosen for Rider and `dotnet test` support.
- **Tooling**: Tests must be discoverable and runnable in JetBrains Rider (solution must include the test project).
- **Behaviour**: No user-visible behaviour change except deliberate bug fixes uncovered by tests.
- **Cross-platform**: Tests must pass on Linux CI runners (and not assume Windows paths/registry).
- **Coverage**: CI gate at 60% line coverage on tested code.

## Key Decisions

| Decision | Rationale | Outcome |
|----------|-----------|---------|
| xUnit as test framework | Modern .NET default, first-class Rider support | — Pending |
| Extract logic to services (not just partial-file split) | Only extracted logic is unit-testable | — Pending |
| Constructor injection, no DI container | Testability without reworking bootstrap; statics stay as adapters | — Pending |
| No .NET 10 / Avalonia 11 upgrade in this project | Keep refactor isolated and low-risk | — Pending |
| Fix bugs as tests uncover them | User preference over strict pure-refactor | — Pending |
| Minimize null: non-null defaults, Try/result patterns | User wants null as the exception, not the norm | — Pending |
| CI runs on PRs + pushes, coverage gate 60% | Block regressions early with a realistic threshold | — Pending |
| Pre-commit hook runs unit tests | Catch failures before they reach CI; skip for non-code commits to keep docs commits fast | — Pending |

## Evolution

This document evolves at phase transitions and milestone boundaries.

**After each phase transition** (via `/gsd-transition`):
1. Requirements invalidated? → Move to Out of Scope with reason
2. Requirements validated? → Move to Validated with phase reference
3. New requirements emerged? → Add to Active
4. Decisions to log? → Add to Key Decisions
5. "What This Is" still accurate? → Update if drifted

**After each milestone** (via `/gsd-complete-milestone`):
1. Full review of all sections
2. Core Value check — still the right priority?
3. Audit Out of Scope — reasons still valid?
4. Update Context with current state

---
*Last updated: 2026-12-22 after Phase 1*
