# Roadmap: Stardrop — Testability & Code Health

## Overview

The project starts by giving every developer a working xUnit suite: it runs in Rider and via `dotnet test`, a pre-commit hook runs it, and CI runs it on every PR and gates packaging. Coverage is collected but only reported at this stage. Next, tests pin the current behaviour of the pure utilities and the persisted file formats. Seams then go in behind the process-wide statics, with no behaviour change. With those in place, logic moves out of the three oversized view and view-model files one layer at a time: collections first, then persistence stores, HTTP clients and SMAPI process code, then the mod domain services and view model, and finally the user-facing workflows. Each risky move is pinned first, then extracted, then fixed. The last phase reduces the views to wiring over one composition root, makes nullable and async-void warnings into errors, and makes the 60% scoped coverage gate blocking, so CI stops any regression from reaching a release.

## Phases

**Phase Numbering:**
- Integer phases (1, 2, 3): Planned milestone work
- Decimal phases (2.1, 2.2): Urgent insertions (marked with INSERTED)

Decimal phases appear between their surrounding integers in numeric order.

- [x] **Phase 1: Test Foundation & CI** - xUnit project in the solution, isolated test harness, pre-commit hook, CI test job gating packaging (coverage report-only) (completed 2026-12-22)
- [x] **Phase 2: Behaviour Characterization** - Pin current behaviour of pure utilities, translations and persisted JSON formats (completed 2026-12-22)
- [ ] **Phase 3: Testability Seams** - Injectable logging, settings, paths, OS, dispatcher, time and per-host HTTP behind interfaces; layering test
- [ ] **Phase 4: Collections Extraction** - Collection matching, planning, reconciliation and store moved into tested `Stardrop.Services.Collections`
- [ ] **Phase 5: Stores, Clients & Process** - One null-safe atomic store per JSON file; Nexus/SMAPI/GitHub clients tested against stubbed HTTP
- [ ] **Phase 6: Mod Services & View Model** - Mod domain services, single version comparer, slim `MainWindowViewModel`, Try-pattern lookups
- [ ] **Phase 7: User Workflows** - Install, NXM, collection install, profile switch and update flows as workflows tested with a scripted fake user
- [ ] **Phase 8: Thin Shell & Blocking Gate** - Views reduced to wiring over `AppServices`, zero nullable warnings as errors, 60% coverage gate blocking

## Phase Details

### Phase 1: Test Foundation & CI
**Goal**: Any developer can run a real xUnit suite from Rider or the CLI. A version-controlled hook blocks commits that fail tests, and every PR or push runs the tests in CI ahead of packaging. Coverage is collected over a committed scope and reported, but does not fail the build yet.
**Depends on**: Nothing (first phase)
**Requirements**: TINF-01, TINF-02, TINF-03, TINF-04, TINF-06, TINF-07, TINF-08, CI-01, CI-02, CI-04, CI-05, CI-06, HOOK-01, HOOK-02, HOOK-03, HARD-01, HARD-05
**Success Criteria** (what must be TRUE):
  1. A developer who opens `Stardrop/Stardrop.sln` in Rider sees `Stardrop.Tests` with its tests discovered. `dotnet test Stardrop.Tests/Stardrop.Tests.csproj` runs the same tests inside the Nix flake devShell (`nix develop`) on the `global.json`-pinned .NET 8 SDK and on CI's .NET 8 SDK; already-built test binaries also run on a .NET 10-only runtime through `RollForward=Major` in the test project. Tests can reach `internal` types and can be filtered by `Category` trait (Unit / Integration) in both Rider and the CLI.
  2. A test using the shared temp-directory fixture writes only inside its own per-test temp root, which is removed afterwards. Any destructive operation aimed at a path outside the temp root is refused. After a full local test run, `git status` is clean: `TestResults/` and coverage output are ignored, and the stale `Stardrop.Tests/bin|obj` are gone.
  3. A contributor enables the hook with the one command documented in CONTRIBUTING.md. After that, a commit with staged `.cs`/`.csproj` changes and a failing test is rejected, while a docs-only or `.planning/`-only commit goes through without running tests.
  4. Every PR, and every push to `development` or `stable`, runs a test job from `build.yml`. A deliberately failing test stops `package-and-release.yml`, version and nightly builds from packaging or releasing. Every build or publish command names an explicit project file, and every added or touched action is pinned to a commit SHA.
  5. Every CI run, including failed ones, uploads the TRX artifact. Every run whose tests pass also uploads the Cobertura artifact and shows a ReportGenerator coverage summary in the job summary; a run with failing tests states in the job summary that no coverage was produced. The summary is computed over the committed scope: Services, Utilities, Models and ViewModels, excluding Views, `App`, `Program`, `*.axaml.cs` and generated code. Coverage below 60% does not yet fail the build.
**Plans**: 5/5 plans complete
Plans:
**Wave 1**
- [x] 01-01-PLAN.md — Tracer: xUnit 2.9.3 test project in Stardrop.sln runs EnumParserTests via InternalsVisibleTo (Category=Unit); global.json SDK 8 pin + Directory.Build.props

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 01-02-PLAN.md — TempDirectory/PathGuard harness with destructive-path guard, trait MetaTests, coverage-scope and git-ignore proof
- [x] 01-03-PLAN.md — POSIX pre-commit hook (Category=Unit) with throwaway-repo test script, CONTRIBUTING.md, Nix flake devShell
- [x] 01-04-PLAN.md — CI: build.yml test job gating build, report-only coverage summary, explicit project paths, SHA pins in all workflows

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 01-05-PLAN.md — Decision on Cobertura-on-failure wording, TINF-02/SC1 (D-03) and CI-05/SC5 rewording, flake.lock + SDK 8 devShell proof

### Phase 2: Behaviour Characterization
**Goal**: Tests pin the current behaviour of the pure utilities, the translation files and every persisted JSON format. Later refactors then have a safety net that shows any change in behaviour.
**Depends on**: Phase 1
**Requirements**: TEST-01, TEST-02, TEST-03, TINF-05
**Success Criteria** (what must be TRUE):
  1. `[Theory]` tests pin the following, and pass on a Linux runner without assuming Windows paths: `Pathing` pure functions, `ManifestParser` (BOM, comments, trailing commas), NXM link parsing, `EnumParser`, the JSON converters, file checksum and version comparison.
  2. A key-parity test fails whenever any `i18n/*.json` file is missing a key that `default.json` has, or has a key that `default.json` lacks.
  3. `Settings`, `ClientData`, `Profile` and the cache types round-trip. Loading them from committed fixtures with explicit `null`s, missing keys and older-release shapes produces today's outcome, which the tests pin even where it is wrong rather than quietly correcting it.
  4. Tests that touch legacy statics (`Program.settings`, `Pathing` defaults) run serially in the `LegacyStatics` collection, and all other tests run in parallel. Repeated full runs pass with no dependence on test order.
  5. The `ManifestParser` fallback `JsonException` is fixed in its own commit, and its test flips from pinned-buggy to correct. This is the first use of the FIX-01 convention.
**Plans**: 7/7 plans complete
Plans:
**Wave 1**
- [x] 02-01-PLAN.md — Tracer: LegacyStatics serial collection (definition, scope, base) proven by PathingLegacyTests; scope/meta guards narrowing the Phase 1 statics rule; 3x + serial full runs (TINF-05, TEST-01)
- [x] 02-02-PLAN.md — Tracer: fixture loader, PersistedJson option mirror, csproj copy and -text; Settings and ClientData persisted-format pins (TEST-03)
- [x] 02-03-PLAN.md — Tracer: ManifestParser pin commit, then separate FIX-01-convention fix commit returning null for unparseable manifests (TEST-01, SC5)

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 02-04-PLAN.md — Tracer: Pathing pure functions incl. zip-slip guard; NXM link parsing; Toolkit checksum, URL allow-list and sizes (TEST-01)
- [x] 02-05-PLAN.md — Tracer: version comparison incl. Mod in LegacyStatics; JSON converters; JsonTools/SimpleObscure top-ups (TEST-01)
- [x] 02-06-PLAN.md — Tracer: Profile/ProfileExternal, cache files and persisted enum numbers (TEST-03)
- [x] 02-07-PLAN.md — Tracer: i18n key parity with committed ratcheting baseline (D-01), strict invariants, regeneration switch, CONTRIBUTING note (TEST-02)

### Phase 3: Testability Seams
**Goal**: Services reach logging, settings, file locations, OS-specific behaviour, UI dispatch, time and HTTP through small injectable abstractions. The legacy statics become thin forwarders, and nothing changes for users.
**Depends on**: Phase 2
**Requirements**: SEAM-01, SEAM-02, SEAM-03, SEAM-04, SEAM-05, SEAM-06, SEAM-07, HARD-04
**Success Criteria** (what must be TRUE):
  1. Tests build services with a no-op or recording `ILogger`, a temp-directory `IAppPaths` and an `ISettingsAccessor`. They never construct `Helper` or touch real user folders, and `Pathing.Get*` forwards to `IAppPaths`. A settings-swap test, mimicking cancel in the Settings dialog, shows services reading the current `Settings` instance rather than a stale copy.
  2. Tests on a Linux runner exercise the Windows, macOS and Linux branches of platform detection, process launching, shell opening and NXM protocol registration. They use fakes for `IPlatform`, `IProcessRunner`, `IShellLauncher` and `INxmProtocolRegistry`, and check the built `ProcessStartInfo` instead of starting real processes.
  3. Tests that need UI dispatch, Rx scheduling or time use an injected `IUiDispatcher`/`IScheduler` and `FakeTimeProvider`. They finish without hanging on the Avalonia dispatcher or waiting on the wall clock.
  4. The GitHub, smapi.io and Nexus clients receive injected per-host `HttpClient`s, so there is no `new HttpClient()` per call. A test shows that GitHub and smapi.io requests never carry the Nexus `apiKey` header, and that the Nexus key is set per request.
  5. An architecture test fails the build if anything under `Stardrop.Services` references Avalonia, `Program`, Views, ViewModels or the composition root. All tests pinned in Phase 2 still pass unchanged.
**Plans**: TBD

### Phase 4: Collections Extraction
**Goal**: Collection reference matching, update planning, reconciliation and the collection store run as unit-tested services in `Stardrop.Services.Collections`. They are moved out of `MainWindowCollections.cs` using separate pin, extract and fix commits.
**Depends on**: Phase 3
**Requirements**: TEST-04, EXTR-08
**Success Criteria** (what must be TRUE):
  1. Characterization tests pin today's matching, update-plan and reconciliation outcomes before any collection code moves. Git history shows separate pin, extract and, where needed, fix commits, and `git diff --color-moved` shows the extract commits as moves. Phases 5–8 follow the same pattern for every risky move.
  2. Tests cover `CollectionReferenceMatcher`, collection update planning and reconciliation, and the collection store. Update planning is a pure function that can be tested without file I/O.
  3. Reconciliation, overlay, bundled-entry lookup and collection-profile logic live in `Stardrop.Services.Collections`. `MainWindowCollections.cs` only calls into them and keeps just the UI and install orchestration, which moves out in Phase 7.
  4. In the running app, browsing, installing and updating a collection gives the same plan and the same files on disk as before the extraction.
**Plans**: TBD

### Phase 5: Stores, Clients & Process
**Goal**: Each JSON file on disk is owned by exactly one store that updates it atomically and loads it null-safely. The Nexus, SMAPI and GitHub clients and the SMAPI launch code are tested against stubbed HTTP and fake processes, and the bugs these tests uncover are fixed.
**Depends on**: Phase 3, Phase 4
**Requirements**: EXTR-02, TEST-06, NULL-02, FIX-01
**Success Criteria** (what must be TRUE):
  1. Each of these files is read and written by exactly one store: settings, client data, update cache, mod keys, profiles, collections cache and NXM links. The scattered read-modify-write sites go through an atomic `Update`, and a failed write leaves the previous file intact.
  2. Loading any persisted or external type from a fixture with explicit `null`s or missing keys gives non-null defaults (empty strings or collections). No persisted or external DTO uses `required`.
  3. The Nexus, SMAPI and GitHub client tests cover success, 401/403/404/429/5xx, timeout and malformed bodies, using redacted committed fixtures. The stubs match absolute URIs and fail on any unknown URL.
  4. Each of these bugs is fixed in its own commit, with a test that flips from pinned to correct: settings reset on `JsonException`, the un-awaited NXM links write, and `bash -c` quoting in the SMAPI launch. FIX-01 applies the same way to any bug that tests uncover in later phases.
**Plans**: TBD

### Phase 6: Mod Services & View Model
**Goal**: Mod discovery, requirements, enable/disable, config, ignore, deletion and update logic, along with mod-list filtering and grouping, become null-safe services that tests can reach. `MainWindowViewModel` becomes a thin consumer that receives those services in its constructor.
**Depends on**: Phase 5
**Requirements**: EXTR-03, EXTR-05, EXTR-07, TEST-05, NULL-01, NULL-03
**Success Criteria** (what must be TRUE):
  1. `Mod` instances are created only through a `ModFactory` that reads no statics. Discovery, requirement, enable/disable, config, ignore, deletion and update logic run as services tested against mod folders in temp directories.
  2. `MainWindowViewModel` receives its services in the constructor and does no I/O there. Tests cover mod filtering, grouping and counts, and profile editing, without touching the Avalonia dispatcher. View-model methods return `Task` instead of being `async void`.
  3. Every call site compares versions through one comparer, and its ordering matches the version-comparison behaviour pinned in Phase 2.
  4. Mod and details lookups use the Try-pattern with `[NotNullWhen]` or a `Result<T>` instead of returning `null`. Each remaining nullable member in Models and Services is a documented case where absence is a real domain state (e.g. not logged in to Nexus, no `SourceId`, no `LastSessionData`).
**Plans**: TBD

### Phase 7: User Workflows
**Goal**: Mod install, NXM link processing, collection install, profile switch and the SMAPI/Stardrop update flows run as workflow classes. They prompt the user only through `IUserInteraction` and are tested end to end with a scripted fake user.
**Depends on**: Phase 6
**Requirements**: EXTR-04, TEST-07
**Success Criteria** (what must be TRUE):
  1. These flows live in workflow classes that ask the user only through `IUserInteraction`: mod install (with the duplicate direct-install path removed), NXM link processing, collection install and update, profile switch, and the SMAPI and Stardrop updates.
  2. Workflow tests drive a scripted `FakeUserInteraction`. When the user declines, no files are written; when the user confirms, the expected mods and profile changes appear in the temp directory.
  3. A test shows that an NXM link or second operation arriving during an install is serialized the same way the app handles it today.
  4. In the running app, these behave as before: installing a mod from an archive, from an `nxm://` link and from a collection; switching profiles; and updating SMAPI.
**Plans**: TBD

### Phase 8: Thin Shell & Blocking Gate
**Goal**: The views are reduced to event wiring and presentation over one composition root. Nullable and async-void rules are enforced as build errors, and CI blocks any change that drops scoped line coverage below 60%.
**Depends on**: Phase 7
**Requirements**: EXTR-01, EXTR-06, SEAM-08, CI-03, HARD-02, HARD-03, NULL-04
**Success Criteria** (what must be TRUE):
  1. `MainWindowCollections.cs` is deleted and all collection logic lives in `Stardrop.Services.Collections`. `MainWindow.axaml.cs` holds only event wiring and presentation, in under 600 lines.
  2. All services are constructed in a single `AppServices` composition root, with no DI container. `MainWindow` keeps a parameterless constructor and still opens in the Avalonia designer.
  3. The project builds with zero nullable warnings under `WarningsAsErrors=nullable` project-wide, and with no new `!`/`null!` suppressions. VSTHRD100 is enabled, and `async void` remains only on UI event handlers.
  4. The CI test job fails if scoped line coverage is below 60%, or if the coverage report has zero valid or zero covered lines. That failure stops `package-and-release.yml` from packaging.
  5. A manual smoke test of the running app shows no user-visible change from the pre-project behaviour apart from the deliberate bug fixes: browse and filter mods, switch profiles, install from an NXM link and launch SMAPI.
**Plans**: TBD

## Progress

**Execution Order:**
Phases execute in numeric order: 1 → 2 → 3 → 4 → 5 → 6 → 7 → 8

| Phase | Plans Complete | Status | Completed |
|-------|----------------|--------|-----------|
| 1. Test Foundation & CI | 5/5 | Complete    | 2026-12-22 |
| 2. Behaviour Characterization | 7/7 | Complete    | 2026-12-22 |
| 3. Testability Seams | 0/TBD | Not started | - |
| 4. Collections Extraction | 0/TBD | Not started | - |
| 5. Stores, Clients & Process | 0/TBD | Not started | - |
| 6. Mod Services & View Model | 0/TBD | Not started | - |
| 7. User Workflows | 0/TBD | Not started | - |
| 8. Thin Shell & Blocking Gate | 0/TBD | Not started | - |
