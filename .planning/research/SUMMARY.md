# Project Research Summary

**Project:** Stardrop - testability and code-health milestone
**Domain:** Unit-test retrofit, service extraction, null minimization and CI coverage gate for an existing C# / .NET 8 + Avalonia 0.10.22 + ReactiveUI 13.2.10 desktop app (Stardew Valley mod manager). No DI container.
**Researched:** 2026-12-21
**Confidence:** MEDIUM-HIGH overall (package facts HIGH; Avalonia/ReactiveUI scheduler behaviour, Rider runner behaviour and the real coverage baseline MEDIUM or unverified)

## Executive Summary

Stardrop is a brownfield mod manager whose logic is trapped in three oversized files: `Views/MainWindow.axaml.cs` (~3,670 lines), `Views/MainWindowCollections.cs` (~2,170) and `ViewModels/MainWindowViewModel.cs` (~1,570). Process-wide statics (`Program.helper`, `Program.settings`, `Program.translation`, `Pathing` defaults, `Nexus.Client`, `SMAPI.Process`) and per-call `new HttpClient()` make almost all of it untestable. The experts' approach for this situation is conventional: one xUnit test project inside the existing solution, constructor injection behind small interfaces with the statics kept as thin adapters, extraction seam-by-seam with characterization tests written before each move, and a coverage gate scoped to the logic namespaces rather than the whole assembly. Real temp directories and hand-written fakes are preferred over mocking frameworks and file-system abstractions.

The recommended stack is xUnit 2.9.3 (not v3, because Coverlet's threshold gate is VSTest-only), `Microsoft.NET.Test.Sdk` 18.13.0 with `xunit.runner.visualstudio` 3.1.5, `coverlet.msbuild` 10.1.1 (threshold enforcement lives only in msbuild, not collector), NSubstitute 6.2.0 for the few interface mocks, `RichardSzalay.MockHttp` 7.1.0 or a hand-written stub handler for HTTP, and `TimeProvider` (in-box on net8.0) with `FakeTimeProvider` for time. Keep the classic `.sln` (CI pins SDK 8.0.x, which cannot read `.slnx`). Add nothing to the shipped app except `InternalsVisibleTo`. Work is sequenced so that a first real, CI-gated suite of pure-utility tests ships before any production refactor, then seams, then extraction, with null cleanup interleaved per file rather than as a sweep.

The main risks are: (1) the coverage gate passing vacuously or measuring the wrong denominator (Views and the whole code-behind must be excluded by a committed scope file, with sanity assertions that lines-valid and lines-covered are non-zero); (2) behaviour drift during extraction (pin current behaviour first, extract in a separate commit); (3) JSON compatibility: explicit `null`s in user files and `required` members would reset user settings, so persisted models need fixture tests from older releases and no `required`; (4) a shared `HttpClient` would leak the Nexus `apiKey` header to GitHub and smapi.io, so clients are per host and the key is set per request; (5) local dev machines have only the .NET 10 runtime, so the test project needs `RollForward=Major` (or a documented SDK/runtime install) before anyone can run tests in Rider or `dotnet test`.

## Resolved Conflicts Between Research Files

| Topic | STACK.md said | ARCHITECTURE / FEATURES / PITFALLS said | Decision |
|-------|---------------|------------------------------------------|----------|
| File-system abstraction | Add `TestableIO.System.IO.Abstractions` 23.1.1 to new services that do file work | No abstraction; real temp directories. `Mod` holds a `FileInfo`, SharpCompress needs real streams, mock file systems diverge on case, separators and locking | **Real temp directories are the default.** No `System.IO.Abstractions` in the app project in this milestone. Use an `IFileSystem` only as a deliberate exception for destructive-operation guards or failure injection, added only in the phase that needs it. |
| Shared HttpClient | Inject one `HttpClient` per client service; one app-lifetime instance | ARCHITECTURE allows one client for GitHub and smapi.io plus one per Nexus key; PITFALLS requires one per host, because a shared client with `apiKey` as a default header leaks the key | **Never share a client that carries the Nexus key.** Nexus gets its own client; the key is set per request. GitHub and smapi.io may share a key-less client. Add a test that a GitHub or smapi.io request carries no `apiKey` header. |
| Branch names | PROJECT.md (earlier draft) said `development`/`main` | Repo uses `development` and `stable` (no `main`) | Triggers use `development` and `stable`. |
| Solution location | Keep classic `Stardrop/Stardrop.sln`, add the test project by relative path | FEATURES suggested a root `Stardrop.sln`; ARCHITECTURE noted CI's `dotnet build "Stardrop"` ambiguity | Keep `Stardrop/Stardrop.sln` and add `..\Stardrop.Tests\Stardrop.Tests.csproj`. Make every CI and publish command name an explicit project file. |
| Global parallelism | `DisableTestParallelization` as a transitional measure | Only a serial `[Collection("LegacyStatics")]` for tests touching statics | Use the named collection, not a global switch. Remove it when the statics are gone. |

## Key Findings

### Recommended Stack

Test project `Stardrop.Tests`, `net8.0`, classic solution.

**Core technologies:**
- `xunit` 2.9.3: last v2 release, VSTest-native, so Coverlet works unchanged. v3 deferred.
- `coverlet.msbuild` 10.1.1: coverage and the only enforcing gate (`Threshold=60`, `ThresholdType=line`, `ThresholdStat=total`). Never combine with `coverlet.collector`.
- `Microsoft.NET.Test.Sdk` 18.13.0 (fallback 17.14.1) and `xunit.runner.visualstudio` 3.1.5.
- `NSubstitute` 6.2.0 only where a hand fake is repetitive. Hand-written fakes are the convention.
- `RichardSzalay.MockHttp` 7.1.0, or a small hand-written `StubHttpMessageHandler`.
- `System.TimeProvider` (BCL) with `Microsoft.Extensions.TimeProvider.Testing` 10.1.0 in tests.
- `ReactiveUI.Testing` 13.2.10 (exact pin) only if VM tests need virtual time. Never 28.x.
- Assertions: xUnit `Assert` only (FluentAssertions 8+ is commercially licensed).
- Null tooling in-box: `[NotNullWhen(true)]` Try-pattern, `[MemberNotNull]`, `ArgumentNullException.ThrowIfNull`, non-null initializers, coalescing setters, `.editorconfig` severities, later `WarningsAsErrors=nullable`.
- `RollForward=Major` in the test csproj only.

**Explicitly avoid:** `Avalonia.Headless`; registry code paths on Linux; `IHttpClientFactory` and any DI container; `Directory.Packages.props` this milestone; global `TreatWarningsAsErrors`; `.slnx`; the MSTest project from `stardrop-test-support`; salvaged tests that don't compile against `development`.

### Expected Features

**Must have (table stakes):**
- T1/T2: test project in the solution, discoverable in Rider and `dotnet test`; `InternalsVisibleTo("Stardrop.Tests")`.
- T3/T4/T9/T14: `[Theory]` tests for pure utilities; `TempDirectory` fixture; `Category` traits; cross-platform-safe paths.
- T10/T13: test job in `build.yml` (consumed as `verify-build` by `package-and-release.yml`, so it gates packaging, release and nightly), TRX artifact, triggers on PR and push to `development` and `stable`.
- T11/T12: Cobertura coverage + ReportGenerator summary in `$GITHUB_STEP_SUMMARY`; 60% line gate on a scoped surface.
- T5–T8: injectable HTTP, paths, settings, time; service extraction.
- T15/T16: nullable cleanup per area; removal of the parallelism stopgap.
- Pre-commit hook: version-controlled, runs unit tests, blocks on failure, skips commits with no C#/project files staged, one-step setup documented in CONTRIBUTING.md.

**Should have:** D1 `global.json` + minimal `Directory.Build.props`; D2 nullable ratchet; D3 small analyzer set (VSTHRD100); D4 characterization tests; D5 builders; D6 real JSON fixtures (redacted); D12 SHA-pinned actions.

**Defer:** OS matrix, PR comment actions, mutation testing, `Stardrop.Core` split. Anti-features: 80–100%/branch gates, global coverage incl. code-behind, live-API tests in default suite, snapshot-everything, reflection on privates, a `MainWindowService` god class.

### Architecture Approach

One assembly, layered by namespace (Views -> ViewModels -> Services -> Models), enforced by a reflection-based architecture test that fails if `Stardrop.Services` references Avalonia, `Program`, `Views`, `ViewModels` or `AppServices`.

**Major components:**
1. **Composition root** `Stardrop/Composition/AppServices.cs` (only place services are `new`ed; `CreateForDesigner()`).
2. **Abstractions/adapters:** `ILogger` (retype `Program.helper` with `NullLogger` default — unblocks 282 call sites), `ITranslator`, `ISettingsAccessor` (accessor, because `SettingsWindow` swaps `Program.settings` on cancel), `IAppPaths`, `IPlatform`, `IProcessRunner`, `IShellLauncher`, `IUiDispatcher`, `IUserInteraction`, `IWindowGate`.
3. **Persistence stores** (one per file, atomic `Update`, normalized load): `SettingsStore`, `ClientDataStore` (replaces 23 read-modify-write sites), `UpdateCacheStore`, `ModKeyStore`, `ProfileStore`, `CollectionStore`, `NxmLinkQueue`.
4. **Session state:** `ModCatalog`, `ProfileSession`, `OperationLock`, `SmapiRunState`, `NexusSession`.
5. **Domain services** (return results, never prompt): `ModFactory`, `ModDiscoveryService`, `ModRequirementService`, `ModStateService`, `ModConfigService`, `IgnoredUpdateService`, `ModUpdateService`, `GameDetailsReader`, `CollectionUpdateReconciler`, `CollectionOverlayService`, `ModFolderLinker`, `SmapiLauncher`, `StardropUpdateService`.
6. **Workflows** (prompt through `IUserInteraction`): `ModInstallWorkflow` (delete duplicate `DirectModInstallAsync`), `NxmLinkProcessor`, `CollectionInstallWorkflow`, `ProfileSwitchService`, `SmapiUpdateService`.
7. **Shell:** `MainWindow` / `MainWindowViewModel` keep event wiring and presentation state only; `MainWindow.axaml.cs` target < 600 lines.

**Hard ordering:** `ILogger` -> `IAppPaths` + `ISettingsAccessor` -> stores -> `ModFactory` -> `OperationLock` + `IUserInteraction`.

### Critical Pitfalls

1. Test project can't run on dev machine (.NET 10 only) — `RollForward=Major` in test csproj; verify Rider testhost.
2. Coverage gate measures the wrong thing or nothing — committed scope file excluding Views/App/Program/`*.axaml.cs`; sanity assertions on lines-valid/lines-covered; `coverlet.msbuild`.
3. Static state leaks between parallel tests / tests touch real user folders — per-test temp roots, `LegacyStatics` collection, non-temp-path guard, never construct `Helper` in tests.
4. Explicit JSON nulls and `required` reset user data — no `required` on persisted/external DTOs; coalescing setters / `Normalize()`; all-null + missing-key fixture test per persisted type; old-release fixtures.
5. Behaviour drift during extraction — pin, extract, fix in separate commits; `git diff --color-moved`; partial-class moves are not extraction.
6. Shared HttpClient leaks the Nexus key — per-host clients, per-request key, header-absence test; stubs match absolute URIs and fail on unknown URLs.
7. Dispatcher/Rx scheduler hang in tests — `IUiDispatcher`, injected `IScheduler`/`TestScheduler`, timeouts on async tests.
8. `async void` and sync-over-async — convert VM methods to `Task`; event handlers stay one-liners; fix `Program.cs:205` `.Result`.
9. Mechanical null cleanup — baseline ~228 warnings; no new `!`/`null!`; keep meaningful domain nulls (`NexusDetails`, `SourceId`, `LastSessionData`, `Client`); ratchet then `WarningsAsErrors=nullable`.
10. Windows-only code on Linux CI — `INxmProtocolRegistry`, `IPlatform`; test built `ProcessStartInfo`; don't pin the `bash -c` injection bug.
11. Workflow gating silently doesn't gate — test job in `build.yml` (or reusable workflow called from it); document branch protection for `package.yml`.
12. Stale captured settings/client — providers (`ISettingsAccessor`, `Func<NexusClient?>`), swap-after-construction tests.
13. Rider discovery — xUnit v2 library, keep analyzers, remove stale `Stardrop.Tests/bin|obj`, same test count in Rider and CLI.
14. Artifacts pollute the repo — `.gitignore` for `TestResults/`, coverage XML, `coveragereport/`; fixtures `CopyToOutputDirectory`.
15. Destructive ops / real paths — keep `Pathing` unset in tests; never test against published/single-file output; no `-r`/`--self-contained` in test runs.

Also: `ManifestParser` fallback can throw `JsonException`; `Program.HandleSecondaryInstance` un-awaited write; 7 CS4014 sites; ~88 broad catches.

## Implications for Roadmap

Eight phases suggested, dependency-driven.

### Phase 1: Foundation (test project, gate scope, pre-commit hook, report-only CI)
Resolve uncommitted `FlexibleOptionWindowViewModel.cs`; create `Stardrop.Tests.csproj` (net8.0, xUnit 2.9.3, `RollForward=Major`, ref to app) in `Stardrop/Stardrop.sln`; `InternalsVisibleTo`; `.gitignore`; delete stale `bin/obj`; `TestSupport/` skeleton; committed coverage scope with sanity checks; spikes; version-controlled pre-commit hook (`.githooks/` + `core.hooksPath` setup script, skips docs-only commits, documented in CONTRIBUTING.md); `dotnet test` job in `build.yml` on PRs and pushes to `development`/`stable`, TRX + Cobertura artifacts, ReportGenerator summary, explicit project paths; report-only gate; nullable baseline recorded.

### Phase 2: Characterize pure utilities and persisted fixtures
Pin tests for `Pathing` pure functions, `ManifestParser`, NXM parsing, `EnumParser`, JSON converters, `Toolkit.GetFileChecksum`, version comparison, i18n key parity; round-trip fixtures for `Settings`, `ClientData`, `Profile` (explicit nulls, missing keys, old shapes).

### Phase 3: Seams (no behaviour change)
`ILogger`, `ITranslator`, `ISettingsAccessor`, `IAppPaths` + `Pathing` forwarders, `IPlatform`, `IProcessRunner`, `IShellLauncher`, `IUiDispatcher`, `AppJson`, `Result<T>`, per-host `HttpClient`. Tests for stale-settings swap and header absence.

### Phase 4: Collections logic extraction
Characterize then move `MainWindowCollections.cs` statics into `Stardrop.Services.Collections` (`CollectionUpdateReconciler`, `CollectionOverlayService`, `BundledEntryLocator`, `CollectionProfileService`, `CollectionStore`); `CollectionReferenceMatcher` tests; split `CollectionUpdatePlan` into pure planning + I/O.

### Phase 5: Persistence stores, process/platform code and HTTP clients
Stores (with all-null tests), `GitHubReleaseClient`, `SmapiWebClient`, `NexusClient` deps + `NexusSession`, stub-handler tests across status codes, redacted fixtures; `ModFolderLinker`, `SmapiLauncher`, `SmapiRunState`, `StardropUpdateService`.

### Phase 6: Domain services and view-model slimming
`ModFactory`, `ModDiscoveryService`, `ModCatalog`, requirement/state/config/ignore/deletion services, `ModUpdateService`, `GameDetailsReader`, `VersionComparer`; `MainWindowViewModel` ctor takes services, no I/O; `ModListFilter`/`ModGrouper` tests; `ProfileEditorViewModel` on `ProfileStore` + `IUiDispatcher`; `Mod`/`Settings` null cleanup. Research flag: ReactiveUI scheduler spike.

### Phase 7: Workflows
`OperationLock`, `IUserInteraction` + `AvaloniaUserInteraction`, `IWindowGate`, `ProfileSession`, archive reader/extractor (characterize entry-path rules first), `ModInstallWorkflow`, Nexus download/connection, `NxmAssociationService`, `NxmLinkProcessor`, collection workflows, `SmapiUpdateService`, `ProfileSwitchService`; scripted `FakeUserInteraction` tests. Research flag: dialog interleaving.

### Phase 8: Shell thinning, null ratchet and the blocking gate
`AppServices` wiring, `MainWindow(AppServices)`, delete `MainWindowCollections.cs` and legacy adapters, `MainWindow.axaml.cs` < 600 lines, nullable ratchet to `WarningsAsErrors=nullable`, architecture test enforced, 60% gate blocking in `build.yml`, proven to block `package-and-release.yml`.

### Phase Ordering Rationale
Foundation first (scope and runtime decisions shape everything); characterization before seams, seams before extraction; null cleanup interleaved per file; stores/clients independent of collections; workflows last; gate report-only in Phase 1 and blocking in Phase 8.

### Research Flags
- **Phase 1:** Linux + SDK 8.0.x spikes: Coverlet threshold fail/pass and `ExcludeByFile` globs; Test SDK 18.13.0 vs 17.14.1; `RollForward=Major` in Rider testhost and Rider discovery; non-zero coverage on real net8; `dotnet build "Stardrop"` ambiguity.
- **Phase 3:** Avalonia/ReactiveUI objects constructible without a platform; dispatcher behaviour.
- **Phase 6:** ReactiveUI 13.2.10 test scheduler behaviour.
- **Phase 7:** dialog interleaving; `IUserInteraction` shape.
- **Phase 8:** parallel-build PDB lock on WinExe reference.
- Standard patterns (skip research): Phases 2, 4, 5.

## Confidence Assessment

| Area | Confidence | Notes |
|------|------------|-------|
| Stack | HIGH (versions/licences); MEDIUM (Test SDK 18.x on SDK 8, runner) | NuGet API 2026-12-21; no .NET 8 run yet |
| Features | MEDIUM-HIGH | Repo facts verified; coverage share unknown |
| Architecture | HIGH (extraction map, seams, order); LOW-MEDIUM (compile claims) | Nothing compiled |
| Pitfalls | HIGH (reproduced items); MEDIUM (doc-backed) | Coverage-zero anomaly unresolved |

**Overall confidence:** MEDIUM-HIGH. None of the open items blocks Phase 1.

### Gaps to Address
- Coverage baseline unknown — measure in Phase 1; ratchet to floor until > 60%.
- Coverlet zero-hit anomaly — resolve on real net8 runtime.
- Nullable baseline (~228) — re-measure with SDK 8.0.x.
- Rider discovery / `RollForward` — spike; fallback install .NET 8 runtime.
- `Stardrop.Tests/` ignore status — check in Phase 1.
- ReactiveUI scheduler — explicit `RxApp.MainThreadScheduler`.
- Dialog interleaving — per-flow reading before Phase 7.
- Real API fixtures — capture manually, redact, never commit keys.
- Hook/CI interplay — hook must not block docs-only (`.planning/`) commits.
- Bug candidates: `ManifestParser` fallback throw; un-awaited links write; settings reset on `JsonException`; `async void` VM methods; `bash -c` quoting in `SMAPI.cs`.

## Sources

### Primary (HIGH)
- NuGet v3 API (2026-12-21); Coverlet MSBuild/VSTest docs; xUnit v3/MTP docs; Avalonia 0.10.22 `Dispatcher.cs`; Microsoft Learn System.Text.Json nullable/required (.NET 8); repository files read first-hand; prior art branches `claude-refactor` (`a230bf0`) and `../stardrop-test-support` (reference only).

### Secondary (MEDIUM)
- ReactiveUI testing docs; Rider 2024.3.6/2025.2.2 release notes; Coverlet issue #1205; Moq SponsorLink history; FluentAssertions 8 licence change.

### Tertiary (LOW)
- `dotnet build "Stardrop"` ambiguity; per-folder `.editorconfig` nullable severity; ReactiveUI 13 `ModeDetector`; `MockFileSystem` path behaviour.

---
*Research completed: 2026-12-21*
*Ready for roadmap: yes*
