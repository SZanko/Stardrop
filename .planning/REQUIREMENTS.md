# Requirements: Stardrop — Testability & Code Health

**Defined:** 2026-12-21
**Core Value:** Any developer can open the solution in Rider, run a real unit-test suite against Stardrop's business logic, and trust that CI blocks regressions — without changing what users see.

## v1 Requirements

### Test Infrastructure

- [x] **TINF-01**: Developer can open `Stardrop/Stardrop.sln` in Rider and see the `Stardrop.Tests` xUnit (v2.9.3) project with its tests discovered
- [x] **TINF-02**: Developer can run all tests with `dotnet test Stardrop.Tests/Stardrop.Tests.csproj` inside the Nix flake devShell (`nix develop`, .NET 8 SDK pinned by `global.json`) and on CI's .NET 8 SDK; `RollForward=Major` in the test project only lets already-built test binaries run on a .NET 10-only runtime (e.g. Rider's runner)
- [x] **TINF-03**: Tests can access `internal` app types via `InternalsVisibleTo("Stardrop.Tests")` without widening accessibility to `public`
- [x] **TINF-04**: Tests that touch the file system run in an isolated per-test temp directory that is cleaned up, and destructive services refuse to operate outside a temp root under test
- [x] **TINF-05**: Tests that still touch legacy statics run in a serial `LegacyStatics` collection; all other tests run in parallel
- [x] **TINF-06**: Test output (`TestResults/`, coverage XML, report folders) is git-ignored and stale `Stardrop.Tests/bin|obj` are removed
- [x] **TINF-07**: A committed coverage scope includes Services/Utilities/Models/ViewModels and excludes Views, `App`, `Program`, `*.axaml.cs` and generated code
- [x] **TINF-08**: Tests are tagged with `Category` traits (Unit / Integration) so subsets can be run from Rider and CLI

### CI

- [x] **CI-01**: A test job runs `dotnet test` on every pull request and on pushes to `development` and `stable`
- [x] **CI-02**: The test job lives in (or is called from) `build.yml`, so `package-and-release.yml`, version and nightly builds cannot package or release when tests fail
- [ ] **CI-03**: CI fails when line coverage of the scoped code is below 60% (`coverlet.msbuild` threshold), and fails if coverage reports zero valid or zero covered lines
- [x] **CI-04**: The workflow run shows a ReportGenerator coverage summary in the GitHub job summary
- [x] **CI-05**: TRX test results are uploaded as artifacts on every run, including failed runs; the Cobertura coverage file is uploaded on every run whose tests pass, and the job summary states when a run produced no Cobertura (coverlet.msbuild writes none after a failing test run)
- [x] **CI-06**: Every CI build/publish command names an explicit project file (no ambiguous `dotnet build "Stardrop"`)

### Pre-commit Hook

- [x] **HOOK-01**: A version-controlled pre-commit hook runs the unit tests and blocks the commit when any test fails
- [x] **HOOK-02**: The hook skips the test run when no C#, `.csproj`, `.sln`, `.props` or `.axaml` files are staged (e.g. docs-only or `.planning/` commits)
- [x] **HOOK-03**: A contributor enables the hook with one documented command (`core.hooksPath` setup), described in CONTRIBUTING.md

### Seams

- [ ] **SEAM-01**: Logging goes through an `ILogger` abstraction; tests use a no-op/recording logger and never construct `Helper`
- [ ] **SEAM-02**: Services read settings through an `ISettingsAccessor` that always returns the current `Settings` instance (survives the Settings-dialog cancel swap)
- [ ] **SEAM-03**: Services get file locations through an `IAppPaths` abstraction; `Pathing` statics forward to it
- [ ] **SEAM-04**: OS-specific behaviour (platform detection, process launching, shell opening, NXM protocol registry) is behind `IPlatform`, `IProcessRunner`, `IShellLauncher` and `INxmProtocolRegistry`, so all OS branches are testable on Linux
- [ ] **SEAM-05**: UI-thread dispatch and Rx scheduling are injectable (`IUiDispatcher`, `IScheduler`), so view-model tests never hang on the Avalonia dispatcher
- [ ] **SEAM-06**: Time-dependent code uses `TimeProvider`; tests use `FakeTimeProvider`
- [ ] **SEAM-07**: HTTP clients receive an injected `HttpClient` per host; the Nexus API key is set per request and never sent to GitHub or smapi.io
- [ ] **SEAM-08**: All extracted services receive dependencies via constructor injection, composed in a single `AppServices` composition root (no DI container); `MainWindow` keeps a parameterless constructor for the Avalonia designer

### Extraction

- [ ] **EXTR-01**: Collection logic from `MainWindowCollections.cs` lives in `Stardrop.Services.Collections` services, and `MainWindowCollections.cs` is deleted
- [ ] **EXTR-02**: Each JSON file on disk (settings, client data, update cache, mod keys, profiles, collections cache, NXM links) is read/written by exactly one store with atomic updates
- [ ] **EXTR-03**: Mod discovery, requirement, enable/disable, config, ignore, deletion and update logic lives in domain services, and `Mod` construction goes through a `ModFactory` with no static reads
- [ ] **EXTR-04**: Mod install, NXM link processing, collection install, profile switch and SMAPI/Stardrop update flows live in workflow classes that prompt the user through `IUserInteraction`
- [ ] **EXTR-05**: `MainWindowViewModel` receives services in its constructor and performs no I/O there; filtering and grouping logic lives in testable classes
- [ ] **EXTR-06**: `MainWindow.axaml.cs` contains only event wiring and presentation (< 600 lines)
- [ ] **EXTR-07**: Version comparison is consolidated into a single comparer used by all call sites
- [ ] **EXTR-08**: User-visible behaviour is unchanged by extraction: each risky move is preceded by characterization tests and done as separate pin → extract → fix commits

### Unit Tests

- [x] **TEST-01**: Pure utilities are covered: `Pathing` pure functions, `ManifestParser` (BOM, comments, trailing commas), NXM link parsing, `EnumParser`, JSON converters, checksum, version comparison
- [x] **TEST-02**: Every `i18n/*.json` file has the same keys as `default.json` (key-parity test)
- [x] **TEST-03**: Every persisted type (`Settings`, `ClientData`, `Profile`, caches) round-trips, and loads safely from fixtures with explicit nulls, missing keys and older-release shapes
- [ ] **TEST-04**: Collections logic is covered: `CollectionReferenceMatcher`, collection update planning/reconciliation, collection store
- [ ] **TEST-05**: View models are covered: mod filtering/grouping/counts and profile editing
- [ ] **TEST-06**: Nexus, SMAPI and GitHub clients are covered against stubbed HTTP (success, 401/403/404/429/5xx, timeout, malformed body) using redacted fixtures
- [ ] **TEST-07**: Workflows are covered with a scripted fake user-interaction (e.g. user declines → no files written)

### Null Minimization

- [ ] **NULL-01**: Lookups use the Try-pattern with `[NotNullWhen]` or a `Result<T>` instead of returning `null`
- [ ] **NULL-02**: Models use non-null defaults (empty strings/collections) with coalescing setters or `Normalize()` on load, so explicit JSON nulls cannot reintroduce null; no `required` on persisted or external DTOs
- [ ] **NULL-03**: Nullable is kept only where absence is a genuine domain state (e.g. not logged in to Nexus), and each such case is documented
- [ ] **NULL-04**: No new `!`/`null!` suppressions; existing nullable warnings (baseline ~228) are reduced to zero

### Hardening

- [x] **HARD-01**: `global.json` pins the .NET 8 SDK (with roll-forward) and a minimal `Directory.Build.props` holds shared settings
- [ ] **HARD-02**: Nullable warnings are errors (`WarningsAsErrors=nullable`), ratcheted per folder until it applies project-wide
- [ ] **HARD-03**: An async-void analyzer (VSTHRD100) is enabled; `async void` remains only on UI event handlers
- [ ] **HARD-04**: An architecture test fails if `Stardrop.Services` references Avalonia, `Program`, Views, ViewModels or the composition root
- [x] **HARD-05**: GitHub Actions added or touched by this project are pinned to commit SHAs

### Bug Fixes

- [ ] **FIX-01**: Bugs uncovered by tests are fixed in dedicated commits with a test that flips from pinned to correct (known candidates: `ManifestParser` fallback throw, un-awaited NXM links write, settings reset on `JsonException`, `async void` VM methods, `bash -c` quoting, per-call `HttpClient`)

## v2 Requirements

### CI

- **CI-V2-01**: Tests also run on a `windows-latest` (and optionally macOS) matrix leg
- **CI-V2-02**: Coverage and test-result comments posted on PRs

### Quality

- **QUAL-V2-01**: Mutation testing on core services
- **QUAL-V2-02**: Migrate to xUnit v3 alongside a future .NET 10 / Avalonia 11 move
- **QUAL-V2-03**: Split logic into a `Stardrop.Core` library

## Out of Scope

| Feature | Reason |
|---------|--------|
| .NET 10 retarget | Tracked separately; keeps this refactor isolated |
| Avalonia 11.x upgrade | Large, risky API migration; its own project |
| DI container | Constructor injection + composition root is enough |
| Headless / UI-automation tests | Focus is unit tests of extracted logic; Avalonia.Headless not viable on 0.10 |
| Coverage gate above 60% or on branches | Encourages low-value tests; 60% on scoped code is the agreed bar |
| Coverage over Views/code-behind | Unreachable denominator; Views keep only wiring |
| Live-API tests in the default suite | Flaky, needs secrets; use recorded fixtures |
| `System.IO.Abstractions` in the app | Real temp directories instead; add only if a specific need arises |
| FluentAssertions 8+ | Commercial licence; use xUnit `Assert` |
| New user-facing features | Code-health project; behaviour unchanged except bug fixes |

## Traceability

| Requirement | Phase | Status |
|-------------|-------|--------|
| TINF-01 | Phase 1 | Complete |
| TINF-02 | Phase 1 | Complete |
| TINF-03 | Phase 1 | Complete |
| TINF-04 | Phase 1 | Complete |
| TINF-05 | Phase 2 | Complete |
| TINF-06 | Phase 1 | Complete |
| TINF-07 | Phase 1 | Complete |
| TINF-08 | Phase 1 | Complete |
| CI-01 | Phase 1 | Complete |
| CI-02 | Phase 1 | Complete |
| CI-03 | Phase 8 | Pending |
| CI-04 | Phase 1 | Complete |
| CI-05 | Phase 1 | Complete |
| CI-06 | Phase 1 | Complete |
| HOOK-01 | Phase 1 | Complete |
| HOOK-02 | Phase 1 | Complete |
| HOOK-03 | Phase 1 | Complete |
| SEAM-01 | Phase 3 | Pending |
| SEAM-02 | Phase 3 | Pending |
| SEAM-03 | Phase 3 | Pending |
| SEAM-04 | Phase 3 | Pending |
| SEAM-05 | Phase 3 | Pending |
| SEAM-06 | Phase 3 | Pending |
| SEAM-07 | Phase 3 | Pending |
| SEAM-08 | Phase 8 | Pending |
| EXTR-01 | Phase 8 | Pending |
| EXTR-02 | Phase 5 | Pending |
| EXTR-03 | Phase 6 | Pending |
| EXTR-04 | Phase 7 | Pending |
| EXTR-05 | Phase 6 | Pending |
| EXTR-06 | Phase 8 | Pending |
| EXTR-07 | Phase 6 | Pending |
| EXTR-08 | Phase 4 | Pending |
| TEST-01 | Phase 2 | Complete |
| TEST-02 | Phase 2 | Complete |
| TEST-03 | Phase 2 | Complete |
| TEST-04 | Phase 4 | Pending |
| TEST-05 | Phase 6 | Pending |
| TEST-06 | Phase 5 | Pending |
| TEST-07 | Phase 7 | Pending |
| NULL-01 | Phase 6 | Pending |
| NULL-02 | Phase 5 | Pending |
| NULL-03 | Phase 6 | Pending |
| NULL-04 | Phase 8 | Pending |
| HARD-01 | Phase 1 | Complete |
| HARD-02 | Phase 8 | Pending |
| HARD-03 | Phase 8 | Pending |
| HARD-04 | Phase 3 | Pending |
| HARD-05 | Phase 1 | Complete |
| FIX-01 | Phase 5 | Pending |

**Coverage:**
- v1 requirements: 50 total
- Mapped to phases: 50
- Unmapped: 0 ✓

**Cross-cutting requirements:** each one has a single owning phase, but its rule applies from the start:
- EXTR-08 (pin → extract → fix): owned by Phase 4, applied in Phases 4–8.
- FIX-01 (bug-fix commits with flipping tests): owned by Phase 5. The first fixes land in Phases 2–3 and the async-void fixes in Phase 6.
- HARD-02 / NULL-04 (nullable ratchet): owned by Phase 8, ratcheted folder by folder as each area is cleaned.

---
*Requirements defined: 2026-12-21*
*Last updated: 2026-12-21 after Phase 1 planning (TINF-02 reworded per D-03; CI-05 per the Phase 1 coverage decision)*
