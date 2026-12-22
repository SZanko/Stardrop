# Phase 3: Testability Seams - Context

**Gathered:** 2026-12-22
**Status:** Ready for planning

<domain>
## Phase Boundary

Services reach logging, settings, file locations, OS-specific behaviour, UI dispatch, Rx scheduling, time and HTTP through small injectable abstractions (SEAM-01..07). The legacy statics (`Program.helper`, `Program.settings`, `Pathing.Get*`, `Nexus`, `GitHub`, `SMAPI`) become thin forwarders. An architecture test guards `Stardrop.Services` (HARD-04). Nothing changes for users, except deliberate FIX-01 bug fixes. Every test pinned in Phase 2 still passes unchanged.

Not in this phase: extracting logic out of `MainWindow.axaml.cs`/`MainWindowCollections.cs` (Phases 4–7), the full composition root and designer constructor (SEAM-08, Phase 8), the client status-code/timeout test matrix (Phase 5).

</domain>

<decisions>
## Implementation Decisions

### How statics forward
- **D-01:** Introduce a **minimal `AppServices`** in Phase 3. It holds only the seams (`ILogger`, `ISettingsAccessor`, `IAppPaths`, `IPlatform`, `IProcessRunner`, `IShellLauncher`, `INxmProtocolRegistry`, `TimeProvider`, per-host HTTP clients/`NexusSession`) and has a settable static `Current`. Legacy statics forward to it (e.g. `Pathing.GetX() => AppServices.Current.Paths.GetX()`). Phase 8 (SEAM-08) grows this same type into the full composition root; don't create a second one. `AppServices.Current` may be read only in `App`/`Program`, designer paths, and legacy forwarders, never under `Stardrop.Services`. — **Reversibility:** costly — every forwarder and every test that sets `Current` would need rewiring.
- **D-02:** `Program.helper` is retyped to `ILogger` with `NullLogger.Instance` as the default. `Main` and `App.Initialize` replace it with the real `Helper` (which implements `ILogger`). The 282 `Program.helper.Log(...)` call sites stay unchanged. Tests never construct `Helper`.
- **D-03:** **`ISettingsAccessor` owns the current `Settings`.** `Program.settings` becomes a property that forwards get/set to the accessor's `Current`, so the Settings-dialog cancel swap (`Views/SettingsWindow.axaml.cs:340`, `Program.settings = _oldSettings`) goes through the accessor. The SC1 settings-swap test proves services see the swapped instance.
- **D-04:** Test isolation extends the Phase 2 rule. Tests that pass fakes through constructors run **in parallel**. Only tests that set `AppServices.Current` or other legacy statics join the serial `LegacyStatics` collection. The existing `LegacyStaticsScopeTests` / meta guards should be updated to recognise `AppServices.Current` as a legacy static.

### How far call sites migrate
- **D-05:** HTTP: `GitHub` and smapi.io (`SMAPI`) become **instance clients taking an injected `HttpClient`**, held on `AppServices`. The existing static methods stay as facades forwarding to them, so callers in Views are unchanged. The static `Nexus` cache becomes a `NexusSession` instance that builds clients through a `Func<string, HttpClient>` (or equivalent factory delegate, not `IHttpClientFactory`). The Nexus `apiKey` is set **per request**, and the GitHub/smapi.io clients never carry it. Phase 3 tests cover header isolation and the per-request key only. The 401/403/404/429/5xx/timeout/malformed matrix stays in Phase 5.
- **D-06:** OS seams: route **all of `Utilities/`** through `IPlatform`/`IProcessRunner`/`IShellLauncher`/`INxmProtocolRegistry`: `Pathing` OS branches, `NXMProtocol`, SMAPI launch, GitHub asset selection, and shell-open helpers. `Process.Start`/`RuntimeInformation` sites inside `Views/` (mainly `MainWindow.axaml.cs`) keep their direct calls until Phases 4–7 extract them. SC2 tests check the built `ProcessStartInfo` / registry calls through fakes and never start real processes.
- **D-07:** Time and dispatch are migrated now, not just defined. `ProfileEditorViewModel` (`Dispatcher.UIThread.Post`, line ~105) gets `IUiDispatcher`. `DownloadPanelViewModel` and `ModDownloadViewModel` (`RxApp.MainThreadScheduler` in `AutoRefresh`/`Sample`) get an injected `IScheduler`. `DateTime.Now` sites in `Utilities/` move to `TimeProvider`. `DateTime.Now` sites in `Views/` wait for extraction. At least one real VM test must prove SC3 (no hang on the Avalonia dispatcher, no wall-clock wait). View-side construction passes the Avalonia/`RxApp` implementations so runtime behaviour is unchanged.
- **D-08:** Bugs exposed by the seams are fixed **in Phase 3** under the FIX-01 convention: pinned test first, then a separate fix commit that flips it. Do this only where the fix is needed for a success criterion, e.g. moving the Nexus key out of `DefaultRequestHeaders` to per-request, or disposing the replaced Nexus `HttpClient`. Other discovered bugs get pinned tests and a note for Phase 5.

### Test doubles and packages (test project only)
- **D-09:** Fake time: `Microsoft.Extensions.TimeProvider.Testing` (`FakeTimeProvider`), 8.x line to match `net8.0`.
- **D-10:** Rx scheduling: `Microsoft.Reactive.Testing` `TestScheduler` (virtual time, `AdvanceBy`) for `Sample`/`AutoRefresh` tests. The version must be compatible with the System.Reactive that Avalonia.ReactiveUI 0.10.22 pulls in transitively.
- **D-11:** Architecture test (HARD-04): **`NetArchTest.Rules`**, so references inside method bodies are caught (e.g. a `Program.settings` read), not just signatures. The rule says `Stardrop.Services.*` must not depend on `Avalonia*`, `Stardrop.Program`, `Stardrop.Views*`, `Stardrop.ViewModels*` or `AppServices`. Because `Stardrop.Services` is new in this phase, the test must not pass vacuously: it must assert that the namespace contains at least one type, or include a self-check that a deliberately violating fixture is detected.
- **D-12:** HTTP stubbing: **`RichardSzalay.MockHttp`** (user's choice over a hand-written handler). Configure it to match absolute URIs and fail on unmatched requests (`Fallback` throws), matching the Phase 5 SC3 rule, and reuse it in Phase 5.

### Claude's Discretion
- `ILogger` shape: keep the nested `Helper.Status` enum on the interface to avoid a 282-site rename, as in research (claude-refactor `a230bf0` prior art). Provide `NullLogger` and a `RecordingLogger` (assert on `Alert` entries).
- Where the abstractions live (`Stardrop/Services/Abstractions/`, namespace `Stardrop.Services.Abstractions`, per research) and `internal` vs `public` visibility (default `internal`; `InternalsVisibleTo` already exists).
- How `AppServices.Current` is initialised (eager default with real implementations vs set in `Program.Main`), provided design mode and the NXM secondary-instance path in `Program.cs` still work.
- `IAppPaths` mutability: keep today's semantics (`SetModPath`/`SetSmapiPath` mutate at runtime because `SettingsWindow` changes them).
- Exact package versions; verify each restores on the .NET 8 SDK in the flake devShell.

</decisions>

<canonical_refs>
## Canonical References

**Downstream agents MUST read these before planning or implementing.**

### Phase scope and requirements
- `.planning/ROADMAP.md` §"Phase 3: Testability Seams" — goal and 5 success criteria
- `.planning/REQUIREMENTS.md` — SEAM-01..07, HARD-04 (SEAM-08 is Phase 8 but D-01 builds toward it)
- `.planning/PROJECT.md` §Key Decisions — constructor injection, no DI container; fix bugs as tests find them

### Design research
- `.planning/research/ARCHITECTURE.md` §4 "Seams for Statics" — seam table, adapter-during-migration column, test doubles; §"Service locator discipline"; the `AppServices` creation order; target folder layout (`Services/Abstractions`, `Stardrop.Tests/Fakes`, `Stardrop.Tests/Architecture`)
- `.planning/research/PITFALLS.md` — known risks for statics and HttpClient migration
- `.planning/research/STACK.md` — package and tooling notes

### Prior phase decisions
- `.planning/phases/01-test-foundation-ci/01-CONTEXT.md` — xUnit 2.9.3, coverlet.msbuild only, .NET 8 SDK via flake devShell, Category traits
- `.planning/phases/02-behaviour-characterization/02-RESEARCH.md` and `02-0*-SUMMARY.md` — LegacyStatics collection design, FIX-01 convention (ManifestParser fix precedent)
- `.planning/codebase/CONVENTIONS.md`, `.planning/codebase/ARCHITECTURE.md`, `.planning/codebase/CONCERNS.md`

### Prior art
- Branch `claude-refactor` commit `a230bf0` — `ILogger`/`NullLogger` shape (`git show a230bf0:Stardrop/Utilities/ILogger.cs`). Reuse the shape and re-derive from `development`; do not merge.

</canonical_refs>

<code_context>
## Existing Code Insights

### Reusable Assets
- `Stardrop.Tests/Infrastructure/TempDirectory.cs` + `PathGuard.cs`: back a `TestAppPaths(tempDir)` implementation of `IAppPaths`
- `Stardrop.Tests/Infrastructure/LegacyStaticsCollection.cs`, `LegacyStaticsScope.cs`, `LegacyStaticsTestBase.cs`: serial collection and save/restore scope; extend for `AppServices.Current` (D-04)
- `Stardrop.Tests/Infrastructure/Traits.cs`: `Category=Unit/Integration` traits for new tests
- `Stardrop/Utilities/Helper.cs`: becomes the production `ILogger`

### Established Patterns
- `Program.helper` is used only as `.Log(...)` (282 sites), so retyping is enough (D-02)
- `new HttpClient()` per call: `Utilities/External/GitHub.cs` (4×, lines ~20/49/80/133), `SMAPI.cs` (1×); `NexusClient.cs:71-74` puts `apiKey` into `DefaultRequestHeaders`
- `Program.settings` is reassigned in `Program.cs:109/113` (load) and `Views/SettingsWindow.axaml.cs:340` (cancel swap)
- UI and Rx in VMs: `ProfileEditorViewModel.cs:105`, `DownloadPanelViewModel.cs:33`, `ModDownloadViewModel.cs:83/104/139`
- ~50 `Process.Start`/`RuntimeInformation.IsOSPlatform` sites and 11 `DateTime.Now` sites across the app; only `Utilities/` ones migrate now (D-06/D-07)
- Block-scoped namespaces, Allman braces, `_camelCase`, UTF-8 BOM preserved (CONVENTIONS.md)

### Integration Points
- `Program.Main` / `App.Initialize` / `App.OnFrameworkInitializationCompleted`: set up `AppServices.Current` and the real `Helper`
- `Program.HandleSecondaryInstance` (NXM forwarder) and `Design.IsDesignMode` paths must keep working
- Views that construct the migrated VMs pass the Avalonia dispatcher and `RxApp.MainThreadScheduler`

</code_context>

<specifics>
## Specific Ideas

- The user picked MockHttp over a hand-written stub; everything else followed the recommended options.
- The SC4 test must show GitHub and smapi.io requests carry no `apiKey` header, and that the Nexus key is attached per request.

</specifics>

<deferred>
## Deferred Ideas

- Client status-code/timeout/malformed-body matrix → Phase 5 (D-05)
- Migrating `Process.Start` / `DateTime.Now` sites inside `Views/` → as each block is extracted in Phases 4–7 (D-06/D-07)
- Full `AppServices` composition root + designer constructor → Phase 8 (SEAM-08)
- Non-SC bugs exposed by seams → pinned in Phase 3, fixed in Phase 5 (D-08)

</deferred>

---

*Phase: 03-testability-seams*
*Context gathered: 2026-12-22*
