# Architecture Research

**Domain:** Testability refactor of an existing C#/.NET 8 + Avalonia 0.10.22 desktop app (Stardrop mod manager): service extraction from code-behind, constructor injection without a DI container, null-minimized models, xUnit test project
**Researched:** 2026-12-21
**Confidence:** HIGH for the extraction map, seams and build order (read directly from the code at `development` / `b382c77`). MEDIUM for tooling claims that could not be built in this sandbox (only the .NET 10 SDK is installed and `dotnet build` fails on a read-only `~/.dotnet`), so nothing below was compiled.

---

## 1. Findings That Change the Plan

These came from reading the code and are not in the codebase map. Each one drives a decision further down.

| # | Finding | Evidence | Consequence |
|---|---------|----------|-------------|
| F1 | **`Program.settings` is not a stable instance.** `SettingsWindow` takes `Program.settings.ShallowCopy()` on open and, on cancel, does `Program.settings = _oldSettings`. | `Views/SettingsWindow.axaml.cs:134`, `:313` | A service that captures `Settings` by reference in its constructor goes stale after the first cancelled settings dialog. Inject an accessor (`ISettingsAccessor.Current`), not the instance. This also invalidates the simplest reading of the `claude-refactor` branch (`new ModDiscoveryService(logger, settings)`). |
| F2 | **Persisted JSON contains explicit `null`s.** Settings, `Data.json` and friends are written with default `System.Text.Json` options, so unset reference properties are saved as `"Language": null`. | `Settings.cs` (string props without defaults), `ClientData.LastSessionData`, `Program.cs:106-118` | A CLR default of `string.Empty` is overwritten by an explicit JSON `null` on load. Non-null defaults alone do not give non-null models; the load path must coalesce or normalize (section 8). |
| F3 | **View model only reads statics; the window does the dialogs.** `ViewModels/` never opens a window (`ShowDialog` appears only in `Views/`, 62 call sites). The only UI-thread call in the VM layer is one `Dispatcher.UIThread.Post` in `ProfileEditorViewModel.cs:105`. | grep | The dialog seam is only needed for the services extracted *out of the windows*. The dispatcher seam is a single call site. |
| F4 | **`Program.helper` is only ever used as `.Log(...)`** (279 `Program.helper.Log` + 3 `helper.Log`, no other member). It is `null` until `Main`/`App.Initialize` runs, so any test touching logged code throws `NullReferenceException`. | grep | Retyping `Program.helper` to an `ILogger` with a no-op default is a one-line change that unblocks every later test without touching 282 call sites. |
| F5 | **The same file is read-modify-written from 23 places.** `Data.json` (`Pathing.GetDataCachePath()`) is deserialized and re-serialized in `MainWindow.axaml.cs` (9 sites), `MainWindowViewModel.cs` (9 sites) and elsewhere, each with its own copy of the JSON options. Keys cache 7 sites, settings 5, links 5, version cache 3. | grep | One `ClientDataStore` with an atomic `Update(Action<ClientData>)` removes lost-update risk and is the single biggest duplication win. |
| F6 | **Archive install exists twice.** `MainWindowViewModel.DirectModInstallAsync` (`:488-617`) is a near copy of the extraction half of `MainWindow.AddMods` (`:3089-3375`), including the entry-path rewriting. | code | Extract one `ModArchiveInstaller`; delete the VM copy (it is only used by the profile editor import path). |
| F7 | **`Mod` is coupled to four statics at construction.** The constructor calls `Pathing.GetCollectionSourceId`, `Program.settings.ModFolderPath`, `Pathing.GetCollectionsFolderPath()`, `Program.translation`, `Program.helper` (`Models/Mod.cs:236-304`), and 18 `Program.translation.Get` calls drive display properties. The `claude-refactor` tests had to mutate `Program.settings` and disable xUnit parallelism for this exact reason (`Stardrop.Tests/AssemblyInfo.cs` on that branch). | code + branch | Introduce a `ModFactory` so `Mod` receives precomputed `SourceId`/`Path`. Translation stays an injected-or-ambient display concern (section 5). |
| F8 | **Prior art exists but is stale.** Branch `claude-refactor` (`a230bf0`) contains `ILogger`, `ModDiscoveryService`, `ModConfigService`, 6 test files and an `InternalsVisibleTo`; worktree `../stardrop-test-support` has an NUnit variant plus an Avalonia-XAML-compile race workaround (`EnableAvaloniaXamlCompilation=false`). Both branched before the collections work, so `ModDiscoveryService` lacks multi-root scanning (`GetScanRoots`, collection roots, `ParentFolderContainsPeriod(scanRoot, ...)`). | `git show claude-refactor` | Reuse the *shape* (interface per service, `NullLogger`, `InternalsVisibleTo`, xUnit) but re-derive from current `development`. Do not merge the branch. |
| F9 | **A latent bug sits in the secondary-instance path.** `Program.HandleSecondaryInstance` calls `JsonSerializer.SerializeAsync(stream, links, ...)` without `await` inside a `using` block (`Program.cs:196`), and reads with `.Result`. | `Program.cs:177-196` | Moving the queue into `NxmLinkQueue` makes this testable; the user chose "fix bugs as tests find them". |
| F10 | **`Stardrop.sln` lives in `Stardrop/`, the test folder in the repo root.** CI runs `dotnet build "Stardrop"`. | `Stardrop/Stardrop.sln`, `.github/workflows/build.yml` | The test project needs a solution entry for Rider (`..\Stardrop.Tests\Stardrop.Tests.csproj`), and the CI test step must name the test project explicitly. Moving the `.sln` to the repo root is cleaner but touches every workflow path. LOW confidence on whether the current `dotnet build Stardrop` call works with both a `.sln` and `.csproj` in that folder; verify in Wave 0. |

---

## 2. Recommended Architecture

### Layering and the dependency rule

One assembly (`Stardrop`), layered by namespace, with the rule **enforced by a test** rather than by project boundaries.

```
┌────────────────────────────────────────────────────────────────────────┐
│ Views (Avalonia windows)  `Stardrop.Views`                              │
│   event wiring, DataGrid/ComboBox/Menu handling, window opening,        │
│   DispatcherTimers, AvaloniaUserInteraction, LockWindowHost             │
├────────────────────────────────────────────────────────────────────────┤
│ ViewModels  `Stardrop.ViewModels`   (ReactiveObject, filter/group state)│
│   inject services; no File/Directory/Process/HttpClient calls          │
├────────────────────────────────────────────────────────────────────────┤
│ Composition  `Stardrop.Composition`                                     │
│   AppServices.Create(...) -- the one place that calls `new` on services │
├────────────────────────────────────────────────────────────────────────┤
│ Services  `Stardrop.Services.*`    (NO Avalonia, NO Program, NO Views)  │
│  ┌ Workflows (orchestrate, ask the user via IUserInteraction) ────────┐ │
│  │ ModInstallWorkflow  NxmLinkProcessor  CollectionInstallWorkflow     │ │
│  │ StardropUpdateService  SmapiUpdateService  ProfileSwitchService     │ │
│  ├ Domain services (pure or file-bound, return results) ──────────────┤ │
│  │ ModFactory ModDiscoveryService ModRequirementService ModStateService│ │
│  │ ModConfigService ModUpdateService ModFolderLinker SmapiLauncher     │ │
│  │ CollectionUpdateReconciler CollectionOverlayService ...             │ │
│  ├ Session state (shared mutable state, replaces shared fields) ──────┤ │
│  │ ModCatalog  ProfileSession  OperationLock  SmapiRunState NexusSession│ │
│  ├ Persistence (one class per file on disk) ───────────────────────────┤ │
│  │ SettingsStore ClientDataStore UpdateCacheStore ModKeyStore          │ │
│  │ ProfileStore CollectionStore NxmLinkQueue                           │ │
│  └ Abstractions + thin OS adapters ────────────────────────────────────┘ │
│    ILogger ITranslator IAppPaths ISettingsAccessor IPlatform            │
│    IProcessRunner IShellLauncher IUiDispatcher TimeProvider(BCL)        │
├────────────────────────────────────────────────────────────────────────┤
│ Models  `Stardrop.Models`   data + invariants only; no statics          │
│ Utilities (existing)  Pathing(pure funcs), EnumParser, JsonTools, ...   │
│ Legacy static adapters: Program.*, Nexus, SMAPI.Process, Pathing.Get*   │
│   -> forward to the instances in AppServices, deleted last              │
└────────────────────────────────────────────────────────────────────────┘
```

Dependency direction: Views -> ViewModels -> Services -> Models. Services never reference `Stardrop.Views`, `Stardrop.ViewModels`, `Avalonia.*`, or `Program`. Legacy statics point *down* to the instances, never the reverse.

**Why one assembly, not a `Stardrop.Core` library:** `Mod` holds an Avalonia `Bitmap`, `Theme` is Avalonia, `Utilities` references `Program` 113 times, and `MainWindowViewModel` uses `DataGridCollectionView`. A project split now is a big-bang. Namespace layering plus an architecture test gives the same guarantee, and the split becomes a mechanical follow-up (move `Stardrop.Services`, `Models`, `Utilities` once Avalonia types are out of them). (HIGH confidence this is the lower-risk path; the Avalonia leftovers are verified in `Models/Mod.cs`, `Models/Theme.cs`, `Utilities/Internal/ThemeManager.cs`.)

### Component Boundaries

| Component | Responsibility | Communicates With |
|-----------|---------------|-------------------|
| `MainWindow` (view) | Own controls, route events, host timers, open windows, implement `IUserInteraction`, `IWindowGate`, `IUiDispatcher` | ViewModel, `ModInstallWorkflow`, `NxmLinkProcessor`, `SmapiLauncher`, `ProfileSession` |
| `MainWindowViewModel` | Grid presentation state: filter text, source filter, grouping, counts, status strings, column prefs | `ModCatalog`, `ModStateService`, `ModRequirementService`, `ClientDataStore`, `ISettingsAccessor` |
| `ModCatalog` (session state) | Owns `ObservableCollection<Mod> Mods` and the last scan; raises `ModsRescanned` | `ModDiscoveryService`, VM, workflows |
| `ProfileSession` (session state) | Current profile (replaces `ComboBox.SelectedItem` reads), raises `SelectionRequested` so services can ask the view to switch profile | `ProfileStore`, view, workflows |
| `OperationLock` (session state) | `IsLocked`, reason, cancellation source, progress; the window host reacts to it | all workflows, `LockWindowHost` (view) |
| `NexusSession` | Instance replacement for static `Nexus`: current `NexusClient?`, `ClientChanged`, cached key, create/clear | `NexusClient`, `SettingsStore`, `IAppPaths`, `HttpClient` factory |
| `ModInstallWorkflow` | Install archives: wait for lock, update-caution prompts, delete-old prompts, extract, refresh, enable, save profile | `ModArchiveInstaller`, `IUserInteraction`, `OperationLock`, `ModCatalog`, `ProfileSession`, `ClientDataStore` |
| `NxmLinkProcessor` | One `nxm://` link end to end -> `NXMLinkResult` | `NexusSession`, `NexusModDownloadService`, `ModInstallWorkflow`, `CollectionEntryService`, `CollectionInstallWorkflow`, `IUserInteraction` |
| `CollectionInstallWorkflow` | Collection install/update orchestration | collection pure services, `ModInstallWorkflow`, `CollectionStore`, `ProfileStore`, `NexusSession` |
| `SmapiLauncher` | Build launch plan per OS, link enabled mods, start process, track `SmapiRunState` | `IPlatform`, `IProcessRunner`, `ModFolderLinker`, `IAppPaths` |
| Stores (`*Store`) | The only classes that read/write app JSON files | `IAppPaths`, `ILogger`, `AppJson` options |
| Legacy statics | `Program.settings/helper/translation`, `Nexus`, `SMAPI.Process`, `Pathing.Get*` | forward to `AppServices.Current` during migration |

### Data Flow

Direction is always View -> (ViewModel) -> Workflow -> Domain/Persistence -> OS. Results flow back as return values; the only upward channels are the narrow interfaces `IUserInteraction` (ask the user), `OperationLock` (busy state + progress) and the `ModCatalog`/`ProfileSession` events.

**NXM link (the longest flow today, `MainWindow.axaml.cs:506-589`, `:2178-2292`):**

```
secondary process ──Enqueue──► Links.json ◄──TryDequeueAll── NxmLinkQueue ◄── view DispatcherTimer (1s, macOS excluded)
OS URL handler ──App.OnUrlsOpen──┐                                   │ (gated by IWindowGate + OperationLock)
                                 ▼                                   ▼
                          NxmLinkProcessor.ProcessAsync(NXM)  ──►  NXMLinkResult {Success|Failed|Canceled|Blocked}
   ├─ NexusSession.Client null ─► IUserInteraction.Notify(require_nexus_login) ─► Blocked
   ├─ purpose == Collection ─► SmapiInstallValidator ─► CollectionInstallWorkflow
   ├─ CollectionEntryService.TryHandle(link) ─► Handled | Declined | NotMatched
   ├─ NexusModDownloadService.Resolve(link) ─► Result<ResolvedDownload>  (link, details, safety)
   ├─ IUserInteraction.Confirm (unverified file / install confirm) ─► ModInstallTargetResolver
   ├─ NexusClient.DownloadFileAndGetPath ─► ModInstallWorkflow.InstallAsync([archive], target)
   └─ ModUpdateService.RefreshFor(added) ─► ModCatalog ─► VM filter/counts refresh
```

**Mod install (`AddMods`):**

```
InstallAsync(paths, target, options)
  OperationLock.WaitUntilFree ► ModCatalog.Rescan ► OperationLock.Lock(reason)
  per archive: ModArchiveReader.ReadManifests ► ModUpdateCautionCheck (IUserInteraction)
     per manifest: ExistingModResolver (same SourceId) ► DeleteOld? (IUserInteraction: Choice) ► ModDeletionService
                   ► ModArchiveExtractor.Extract(entries -> safe output paths) ► ModFactory.Create
  OperationLock.Unlock ► show warnings ► ClientDataStore.Save ► ModCatalog.Rescan ► ModStateService.EnableAdded ► ProfileService.SaveCurrent
```

**Update check (`CheckForModUpdates`, `:2428-2751`):** `UpdateCacheStore` + `ClientDataStore.IgnoredUpdates` -> `ModUpdateService.ApplyCached(mods)` (pure transform + ignore-lapse rule) ; online path: `GameDetailsReader` (SMAPI-latest.txt regex) -> `SmapiWebClient.GetModUpdateData` -> `ModUpdateService.ApplyRemote(mods, entries, cache)` -> `UpdateCacheStore.Save` + `ModKeyStore.Merge`. The VM only receives `UpdateSummary { ModsWithUpdates }`.

### State management

Shared mutable state moves out of partial-class fields and statics into five small injected objects, all plain C# with events (no Avalonia types): `ModCatalog`, `ProfileSession`, `OperationLock`, `SmapiRunState`, `NexusSession`. The two `MainWindow` partials currently communicate through private fields (`_lockReason`, `_lockWindow`, `_collectionsWindow`, `_hasCheckedCollectionRevisions`, `_isProcessingNXMLinks`); each field is assigned to exactly one owner in section 3.

---

## 3. Service Extraction Map

Line ranges are against `development` @ `b382c77`. "Test value" is the payoff in unit tests per unit of refactor effort (H/M/L).

### 3.1 From `Views/MainWindow.axaml.cs` (3,673 lines)

| Lines | Responsibility today | Target | Key dependencies (all injected) | Test value |
|-------|---------------------|--------|-------------------------------|-----------|
| 107-139, 340-365, 367-410 | Read/write `Data.json` for column state, last window session; write settings on close; version-changed changelog prompt | `ClientDataStore`, `SettingsStore`; view keeps pixel/position code | `IAppPaths`, `ILogger` | H (store), L (view) |
| 486-504, 1530-1580 | SMAPI start, run-state timer | `SmapiLauncher` + `SmapiRunState`; view keeps `DispatcherTimer` and calls `smapiRunState.Poll()` | `IPlatform`, `IProcessRunner`, `ModFolderLinker`, `ISettingsAccessor`, `IAppPaths`, `ProfileSession`, `ModConfigService` | M |
| 506-589 and `Program.cs:160-225` | Links.json queue (dequeue in app, enqueue in second instance) | `NxmLinkQueue.Enqueue` / `TryDequeueAll` (one class, both sides) | `IAppPaths`, `ILogger` | H (fixes F9) |
| 622-724, 2922-2954, 2006-2050 | Enable/disable rules: requirements cascade, dependents cascade, bulk change, duplicate collapse | `ModStateService` (+ existing VM logic `ForceModState`, `ResolveEnabledDuplicates`, `DisableDuplicatesOf` at VM `:1283-1350`) | `ModCatalog`, `ModRequirementService` | H (pure over `Mod` list) |
| 806-869, 3047-3076 | Delete mod with retries | `ModDeletionService.TryDelete(mod, retries)` | `ILogger` | M |
| 871-938 | Toggle ignored update, persist | `IgnoredUpdateService.Toggle(mod)` | `ClientDataStore` | H |
| 1017-1048, 1261-1294, 2956-2970 | Profile switch with unsaved-config prompt; save config; `UpdateProfile`; `GetCurrentProfile` (ComboBox read) | `ProfileSwitchService` + `ProfileSession`; `ProfileService.SaveCurrent` | `ModConfigService`, `ProfileStore`, `IUserInteraction`, `ISettingsAccessor` | H |
| 1050-1135 | Endorsement, changelog | stay thin in view; call `NexusSession.Client` (already testable through `NexusClient`) | - | L (defer) |
| 1137-1173, 2052-2101, 2972-3045 | Install button, bulk install, `InstallModViaNexus` | `NexusModDownloadService` (file lookup, link, safety, download -> `Result<string>`) and `ModInstallWorkflow` | `NexusSession`, `IUserInteraction`, `ISettingsAccessor`, `ModInstallWorkflow` | H |
| 453-484, 1582-1615 | Drop / Add-mod entry points | stay in view, 5 lines each: gather paths, `workflow.InstallAsync` | - | n/a |
| 1706-1822 | Stardrop self-update (check, prompt, download, Windows `cmd`/Unix `bash` swap, restart) | `StardropUpdateService` (version compare + `BuildWindowsSwapCommand` / `BuildUnixSwapCommand` as pure string builders; process start via `IProcessRunner`) | `GitHubReleaseClient`, `IPlatform`, `IProcessRunner`, `IUserInteraction`, `OperationLock` | H (command builders), M (flow) |
| 1824-1941 | SMAPI update (version check, install.dat extraction, `deps.json` copy, `chmod`) | `SmapiUpdateService` | `GitHubReleaseClient`, `SmapiVersionReader`, `IPlatform`, `IProcessRunner`, `IAppPaths`, `IUserInteraction` | M |
| 1943-2004 | Rescan preserving unsaved enable/note state | `ModUpdateService.RescanPreservingPendingState` (pure capture/reapply over `ModCatalog`) | `ModCatalog`, `ModDiscoveryService` | H (the capture/reapply is a classic regression trap) |
| 2428-2751 | Cached + remote update application, game-details parsing from SMAPI log, key cache merge | `ModUpdateService.ApplyCached/ApplyRemote`, `GameDetailsReader`, `UpdateCacheStore`, `ModKeyStore` | `ClientDataStore`, `SmapiWebClient`, `IAppPaths`, `TimeProvider` | **H** (largest pure-logic block in the file; ignore-lapse, status mapping, unofficial-update rule) |
| 2103-2155, 2765-2854 | Nexus login, key storage (`SimpleObscure` + Notion cache), connection check, client-changed hooks | `NexusConnectionService` over `NexusSession`; view keeps window opening | `NexusSession`, `SettingsStore`, `IAppPaths` | M |
| 2860-2901 | NXM protocol association (Windows registry) | `NxmAssociationService` over `INxmProtocolRegistry` (wraps static `NXMProtocol`) | `IPlatform`, `IUserInteraction` | M (decision logic), registry itself untestable on Linux |
| 2178-2292 | `ProcessNXMLink` | `NxmLinkProcessor` | see section 2 | H |
| 2299-2426, 591-620 | Lock window orchestration, window-busy checks | `OperationLock` (state) + `IWindowGate.IsBlocked`; view keeps `LockWindowHost` (creates `WarningWindow`, `Topmost`, `OwnedWindows`) | - | M |
| 3089-3375 | `AddMods` | split: `ModArchiveReader` (manifest discovery, 3129-3146), `ModArchiveExtractor` (entry -> safe output path, 3257-3307), `ModInstallWorkflow` (prompts, update-vs-install, post-refresh) | `ModFactory`, `ModDeletionService`, `IUserInteraction`, `OperationLock`, `ClientDataStore`, `ModCatalog`, `ProfileSession`, `ModStateService`, `ISettingsAccessor`, `IAppPaths` | **H** (extractor path rules are the highest-risk string logic in the app) |
| 3377-3542, 3553-3589 | Junction/symlink creation, argument batching (8000-char split), SMAPI config override | `ModFolderLinker` (`BuildLinkCommands(mods, profile, enabledPath, platform)` pure; `Link(...)` calls `IProcessRunner`), `SmapiConfigOverrideWriter` | `IPlatform`, `IProcessRunner`, `ISettingsAccessor`, `ILogger` | H (pure command builder, runs on Linux for the Windows branch via `FakePlatform`) |
| 3591-3615, `Toolkit.OpenBrowser` | Open folder/URL | `IShellLauncher` | `IPlatform` | L |
| 3617-3639 | Validate SMAPI path | `SmapiInstallValidator.IsValid()`; dialog stays in view | `ISettingsAccessor`, `IAppPaths` | M |

### 3.2 From `Views/MainWindowCollections.cs` (2,170 lines)

Almost everything here is already `private static` and UI-free; it is the cheapest code to move and the best early coverage.

| Lines | Methods | Target | Test value |
|-------|---------|--------|-----------|
| 157-346 | `ReconcileCollectionUpdate`, `TakeMatchingEntry`, `IsSamePin`, `CaptureReplacedConfigs`, `RestoreReplacedConfigs`, `RemoveStaleCollectionFolders` | `CollectionUpdateReconciler` (static, then instance if it needs `ILogger`) | **H** |
| 681-880 | `SortArchivesByInstallOrder`, `TakeNonModEntries`, `IsArchiveFile`, `ArchiveHasManifest`, `ApplyCollectionOverlays`, `GetOverwrittenTargets`, `GetArchiveRootFolders`, `TryExtractOverlay` | `CollectionOverlayService` | H |
| 988-1246 | `DownloadCollectionEntry`, `GetAvailableDownloadName`, `FindBundledFile`, `MatchBundledFile/Folder`, `IsBundleNameMatch`, `PackBundledFolder`, `IsBundleContainer`, `FailBundledEntry` | `CollectionEntryDownloader` + `BundledEntryLocator` (pure, temp-dir tests) | H |
| 1248-1369 | `CreateProfileForCollection`, `UpdateProfileForCollection` (user-disabled / add-on merge), `IsCollectionReference`, `GetAvailableProfileName`; `SelectCollectionProfile` is UI | `CollectionProfileService` + `ProfileSession.RequestSelect` | **H** (the amend-not-rebuild rules) |
| 1921-2170 | `Report*Result`, `OfferToRemoveDroppedEntries`, `GetProfilesUsingDroppedMods`, `GetDroppedFolderNames`, `BuildPlainEntryLines`, `BuildEntryLines` | `CollectionReportBuilder` (pure strings via `ITranslator`) + prompts through `IUserInteraction` | M |
| 348-460 | `DownloadAndReadCollectionIndex` | `CollectionArchiveService` | M |
| 41-147, 462-669 | `ProcessCollectionLink`, `InstallOrUpdateCollection`, `InstallCollection` | `CollectionInstallWorkflow` (the orchestrator; ~200 lines of UI/lock calls that stay as `IUserInteraction`/`OperationLock` calls) | M |
| 1371-1458, 1529-1579, 1642-1910 | entry link, drop, `InstallEntryIntoCollections`, `FindUnsatisfiedCollectionEntries` (x2), `DownloadCollectionEntryViaNXM`, `InstallCollectionEntryArchive`, `AddEntryToCollectionProfile`, `CopyIntoDownloadFolder` | `CollectionEntryService` | M |
| 1460-1511 | `ResolveModInstallTarget` | `ModInstallTargetResolver` (uses `ProfileSession`, `IUserInteraction.Choose`) | H |
| 1581-1640 | `CheckForCollectionUpdates`, `RefreshCollectionUpdateCount` | `CollectionUpdateChecker` (owns `_hasCheckedCollectionRevisions`) | M |
| 882-940, 941-962, 964-986, 1912-1919 | cleanup helpers, progress, `RecordInstalledMods`, `YieldToLockWindow` | `FileCleanup` (static), `OperationLock.ReportProgress`, extension on `CollectionInstall`, `OperationLock.YieldAsync` | M |

### 3.3 From `ViewModels/MainWindowViewModel.cs` (1,571 lines)

| Lines | Responsibility | Target |
|-------|---------------|--------|
| 118-145 | Constructor runs `DiscoverMods` (disk I/O) and reads `Program.translation`/`Program.settings` in field initializers (`:77,101,107,112-116`) | Constructor takes `ModCatalog`, `ISettingsAccessor`, `ITranslator`, `ModStateService`, `ClientDataStore`; **no I/O in the constructor**; first scan is requested by the view after wiring |
| 152-292 | Column visibility/order (take `MenuItem`/`DataGrid`) | Stay in view layer (extract to `ModGridColumnController` in `Views/`); persistence via `ClientDataStore`. Not unit-tested. |
| 294-321, 379-476 | `ParentFolderContainsPeriod`, `GetScanRoots`, `GetDiscoverableFiles/ModFolders`, `GetModFolders` | `ModDiscoveryService` |
| 323-373, 619-823 | `GetCollectionsBySourceId`, `ApplyCollectionDetails`, `RefreshCollectionDetails`, `DiscoverMods` | `ModDiscoveryService.Discover(modsPath)` returning `ModDiscoveryResult { Mods, InstallData }`; `ModCatalog` applies it. Key cache and `ClientData` come from stores. |
| 488-617 | `DirectModInstallAsync` | **Delete**; the profile editor calls `ModInstallWorkflow` / `ModArchiveInstaller` (F6) |
| 825-945 | `HideRequiredMods`, `ResolveRequirement`, `GetDependents`, `EvaluateRequirements` | `ModRequirementService` (pure given `IReadOnlyList<Mod>` + key map) |
| 947-1196 | `GetConfigFiles`, `DiscoverConfigs`, `GetPendingConfigUpdates`, `HasCollectionOwnedConfigs`, `Read/WriteModConfigs` | `ModConfigService` (see `claude-refactor`'s `IModConfigService` for the surface; re-derive against current code, including the collection-owned-config skip at `:1031`) |
| 1085-1127 | `UpdateEndorsements`, `UpdateThumbnails` (`async void`) | `ModMetadataService` returning `Task`; the VM/view calls them with a logged fire-and-forget helper |
| 1203-1350 | `EnableModsByProfile`, `ForceModState`, `DisableDuplicatesOf`, `ResolveEnabledDuplicates` | `ModStateService` |
| 1236-1277 | `PassesSourceFilter`, `RefreshModCounts` | Stay in VM (presentation state) |
| 1352-1571 | Grouping, `ModFilter`, `UpdateFilter` | Stay in VM; test after constructor I/O is removed |

### 3.4 Other classes that need the same treatment

| Class | Change |
|-------|--------|
| `ProfileEditorViewModel` (275) | Split file I/O (`:40-80`, `:190-238`: load, `CreateProfile`, `DeleteProfile`, `GetProfileFilePath`) into `ProfileStore`; VM keeps `Profiles`/`OldProfiles` and ordering; replace `Dispatcher.UIThread.Post` (`:105`) with `IUiDispatcher`; `Program.defaultProfileName` becomes a `ProfileStore.DefaultProfileName` constant |
| `NexusClient` / `NexusClientCollections` (834 + 313) | Constructor `(HttpClient, ILogger, ISettingsAccessor, IAppPaths, string appVersion)`; remove `_settings = null!` (`:113`); 64+12 `Program.helper` and 7+2 `Program.settings` uses go through the injected members; `TryParseModNxmLink`/`TryParseCollectionNxmLink` are already static and testable today |
| `Nexus` (static, `:20-100`) | Becomes `NexusSession`; the static class stays as a 10-line adapter during migration |
| `SMAPI` (static, 177) | `SmapiLauncher` (process plan), `SmapiWebClient` (smapi.io POST with injected `HttpClient`), `SmapiVersionReader`; `SMAPI.Process`/`IsRunning` -> `SmapiRunState` |
| `GitHub` (static, 170) | `GitHubReleaseClient(HttpClient, IPlatform, IAppPaths, ILogger)` with `ReleaseInfo` record instead of `KeyValuePair<string,string>?` |
| `Pathing` (336) | Split: pure functions stay static (`GetSafePathSegment`, `ReplaceInvalidFileNameCharacters`, `GetSafeDestinationPath`, `IsSamePath`, `IsSameOrUnder`, `TryGetFullPath`); location getters and `GetCollectionSourceId` move to `AppPaths : IAppPaths`; static `Pathing.Get*` forward to `AppServices.Current.Paths` |
| `CollectionCache` (static) | `CollectionStore : ICollectionStore` (instance, same behaviour) |
| `Program.cs` | Startup block `:87-146` -> `SettingsStore.LoadOrDefault()` + `AppDefaults.Apply(settings, paths)`; `HandleSecondaryInstance` -> `NxmLinkQueue.Enqueue` |
| `Toolkit` | `GetFileChecksum`, `ToHumanReadableSize` testable now (the latter needs `ITranslator`); `OpenBrowser` -> `IShellLauncher` |

---

## 4. Seams for Statics

Decision rule: abstract only what a test cannot control with a real object. Real temp directories beat a file-system abstraction here (see Alternatives). Interfaces are `internal`; implementations `internal sealed`.

| Static / ambient | Seam | Shape | Adapter during migration | Test double |
|------------------|------|-------|--------------------------|-------------|
| `Program.helper` (`Helper`, null until `Main`) | `ILogger` (as on `claude-refactor`: `Log(string/object, Helper.Status, [CallerMemberName]...)`) | Keep `Helper.Status` nested enum for now to avoid a 282-site rename; `Helper : ILogger` | `internal static ILogger helper = NullLogger.Instance;` in `Program` (call sites unchanged) | `NullLogger`, `RecordingLogger` (assert on `Alert` entries) |
| `Program.settings` (replaced by `SettingsWindow` cancel, F1) | `ISettingsAccessor { Settings Current { get; } }` | Services read `_settings.Current.X` at use time, never cache | `ProgramSettingsAccessor => Program.settings` | `FixedSettingsAccessor(new Settings{...})` |
| `Program.translation` | `ITranslator { string Get(string key); string Format(string key, params object[] args); }`; `Translation` implements it and stays the `INotifyPropertyChanged` object XAML binds to | Services take `ITranslator`; `Mod`'s 18 display strings keep using it through `ModFactory`-supplied translator or the ambient `Translation` until presentation moves out of `Mod` (not required for testability: `Translation.Get` on an empty instance already returns `(No translation provided for key ...)`) | `Translation : ITranslator` | `KeyTranslator` returns `key` (+ `|arg1|arg2`), tests assert keys not English |
| `Program.executablePath`, `ApplicationVersion`, `gameDetailsPattern`, `nxmLink`, `onBootStartSMAPI`, `defaultProfileName` | `AppInfo` record (`ExecutablePath`, `Version`) in composition; `GameDetailsReader` owns the regex; `StartupOptions` record (`StartSmapi`, `NxmLink`) | one-time values, constructor args | `Program` fills them | plain values |
| `Pathing` location getters and `defaultHomePath/ModPath/GamePath` | `IAppPaths` (same method names as `Pathing.Get*`, plus `SetModPath`/`SetSmapiPath` because `SettingsWindow` changes them at runtime) | Mutable singleton, same semantics as today | `Pathing.GetX() => AppServices.Current.Paths.GetX()` | `TestAppPaths(tempDir)` |
| `Nexus` static client cache + `ClientChanged` | `NexusSession` instance | `Client`, `ClientChanged`, `TryGetCachedKey`, `CreateClientAsync`, `Clear`; takes `Func<string, HttpClient>` so tests inject a stub handler | `Nexus.Client => AppServices.Current.Nexus.Client` | `NexusSession` with `StubHttpMessageHandler` |
| `SMAPI.Process`, `SMAPI.IsRunning` | `SmapiRunState` (+ `Poll(IProcessRunner)`) | state object | `SMAPI.IsRunning` forwards | `FakeProcessRunner` |
| `new HttpClient()` per call (`GitHub` x4, `SMAPI` x1, `Nexus.CreateClient`) | Constructor-injected `HttpClient` | One long-lived `HttpClient` for GitHub+smapi.io, set headers per `HttpRequestMessage`; Nexus per API key, disposed in `Clear()` (today it leaks). **Do not add `IHttpClientFactory`** (needs `Microsoft.Extensions.Http`, i.e. the container you ruled out) | none | `StubHttpMessageHandler` (queue of canned `HttpResponseMessage`, records requests); no mocking library needed |
| `RuntimeInformation.IsOSPlatform` in `Pathing`, `SMAPI`, `GitHub`, `MainWindow` (Windows/Linux/macOS branches in launch, link, update) | `IPlatform { bool IsWindows, IsLinux, IsMacOS; Architecture Arch }` | `SystemPlatform` | none | `FakePlatform.Windows` etc. so every OS branch runs on the Linux CI runner |
| `Process.Start` (SMAPI, link commands, self-update, chmod, explorer) | `IProcessRunner { Start(ProcessStartInfo); RunCapture(ProcessStartInfo) -> ProcessResult }` | wraps both start-and-forget and the redirected-output junction case in `CreateDirectoryJunctions` (`:3377-3418`) | none | `FakeProcessRunner` records `ProcessStartInfo` (assert on built arguments) |
| `Toolkit.OpenBrowser`, `OpenNativeExplorer` | `IShellLauncher { OpenUrl; OpenFolder }` | thin | none | `FakeShellLauncher` |
| File system | **No abstraction.** Real temp directory per test (`TempDirectory : IDisposable`) | `Mod.ModFileInfo` is a `FileInfo`, scan code is `DirectoryInfo`-based, SharpCompress needs real streams. `System.IO.Abstractions` would force changing `Mod`'s public shape for little gain | stores are the file seam for app data | `TempDirectory`, `ArchiveBuilder` (zip via `System.IO.Compression`) |
| `DateTime.Now` (update cache, install timestamps), `Task.Delay` polling loops (`WaitForMainWindowToBeFree`, `AddMods` lock wait, `:2299-2312`, `:3095-3098`) | BCL `TimeProvider` (.NET 8) | `timeProvider.GetLocalNow()`, `Task.Delay(span, timeProvider)` | `TimeProvider.System` | fake provider (hand-written or `Microsoft.Extensions.TimeProvider.Testing`) |
| `Dispatcher.UIThread.Post` (`ProfileEditorViewModel:105`) and the view's `DispatcherTimer`s | `IUiDispatcher { Post(Action) }` for the VM; timers stay in the view and just call service methods | `AvaloniaUiDispatcher` | none | `ImmediateDispatcher` |
| Dialogs / windows | `IUserInteraction` (next section) and `IWindowGate` | | | `FakeUserInteraction` |
| `Environment.SetEnvironmentVariable("SMAPI_MODS_PATH")` (`:1542`, `:2550`) | Set inside `SmapiLauncher` through `ProcessStartInfo.EnvironmentVariables` (already done at `SMAPI.cs`); drop the process-wide set from the view | | | assert `psi.EnvironmentVariables` |

### Dialog / window abstraction

Services never construct `MessageWindow`, `WarningWindow`, `FlexibleOptionWindow`. There are 20 `new MessageWindow(`, 25 `new WarningWindow(`, 4 `new FlexibleOptionWindow(` call sites, all in `Views/`. They collapse to three operations, matching the three existing windows:

```csharp
namespace Stardrop.Services.Abstractions
{
    internal interface IUserInteraction
    {
        // WarningWindow(text, buttonText[, width, enableHyperlinks])
        Task NotifyAsync(string message, NoticeOptions? options = null);

        // MessageWindow(text) -> bool
        Task<bool> ConfirmAsync(string message, bool keepAboveLock = false);

        // FlexibleOptionWindow(text, first, second, third[, width]) -> Choice
        Task<Choice> ChooseAsync(string message, string first, string second, string third, double? width = null, bool keepAboveLock = false);
    }

    internal sealed record NoticeOptions(double? Width = null, bool EnableHyperlinks = false, string? ButtonText = null);
}
```

- `AvaloniaUserInteraction` lives in `Views/`, holds the owner `Window`, applies `KeepDialogAboveSiblings` and `ShowDialogOverLock` (`MainWindow.axaml.cs:2329-2362`) behind `keepAboveLock`. The two "Topmost = true" call sites in `AddMods` (`:3152`, `:3196`) become `keepAboveLock: true`.
- Messages are already composed with `String.Format(Program.translation.Get(key), args)`; services call `ITranslator.Format` and pass the final text. This keeps behaviour identical (constraint: no user-visible change).
- Tests use `FakeUserInteraction` with a scripted queue (`EnqueueConfirm(false)`, `EnqueueChoice(Choice.Second)`) and a `Calls` list, so a test reads like "user declines the update caution -> archive skipped, no files written".
- Two-tier rule: **domain services return results and never prompt** (`ModFactory`, `ModUpdateService`, reconciler, linker). **Workflows prompt** through `IUserInteraction`. Where a workflow's decision logic is non-trivial, pull it into a pure function that takes the user's answer (e.g. `UpdateDeletionPolicy.Decide(manifest, mod, settings, choice)`).
- Dialogs that need a view model they construct themselves (`WarningWindow(reason, _viewModel, cancellationSource)` for the lock window, `SettingsWindow`, `NexusLogin`, `NexusInfo`, `ProfileEditor`, `CollectionsWindow`) stay view-side. `CollectionsWindow` already takes `Action`/`Func` callbacks (`CollectionsWindow.axaml.cs:61`); re-point them at workflow methods instead of private `MainWindow` methods.

### Lock state

`SetLockState`/`UpdateLockWindow`/`ReportLockProgress` (`:2369-2426`) become `OperationLock`:

```csharp
internal sealed class OperationLock
{
    public bool IsLocked { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public CancellationTokenSource? Cancellation { get; private set; }
    public event EventHandler? Changed;                    // view's LockWindowHost + VM.IsLocked subscribe
    public event EventHandler<LockProgress>? ProgressReported;
    public void Lock(string reason, CancellationTokenSource? cancellation = null);
    public void Unlock();
    public void ReportProgress(string? reason = null, int? progress = null, int? max = null);
    public Task WaitUntilFreeAsync(TimeProvider time, CancellationToken ct = default);
    public Task YieldAsync();   // replaces YieldToLockWindow's 150 ms delay (:32, :1912)
}
```

`MainWindowViewModel.IsLocked` becomes a projection of `OperationLock.IsLocked`. The 100 ms `_lockSentinel` timer keeps polling in the view (it opens the window), but now polls `OperationLock`, not a VM bool plus a private string.

---

## 5. Composition Root Without a DI Container

### Where objects are built

`Program.Main` stays responsible for process-level concerns (single-instance check, working directory, logging, folder creation). It builds *only* the low-level objects that must exist before Avalonia starts, then publishes the graph once:

```csharp
// Stardrop/Composition/AppServices.cs
namespace Stardrop.Composition
{
    internal sealed class AppServices
    {
        public static AppServices Current { get; private set; } = null!;   // set exactly once; read only by App, designer ctors and legacy adapters

        public ILogger Log { get; }
        public ITranslator Translator { get; }
        public ISettingsAccessor Settings { get; }
        public IAppPaths Paths { get; }
        public ModCatalog Mods { get; }
        public ProfileSession Profiles { get; }
        public OperationLock Lock { get; }
        public NexusSession Nexus { get; }
        public SmapiRunState SmapiRun { get; }
        // ...stores and services as get-only properties

        public static AppServices Create(AppServicesOptions o) { /* the only place `new` appears for services */ }
        public static AppServices CreateForDesigner() { /* NullLogger, in-memory paths, new Settings(), FakeUserInteraction-like no-ops */ }

        public static void Publish(AppServices services) => Current = services;

        // Views supply the pieces only they can create:
        public MainWindowBindings Bind(IUserInteraction ui, IWindowGate gate, IUiDispatcher dispatcher) { ... }
    }
}
```

Order inside `Create` (acyclic by construction): `ILogger` -> `IPlatform`/`TimeProvider`/`IProcessRunner`/`IShellLauncher` -> `ISettingsAccessor`, `IAppPaths` -> `AppJson` options -> stores -> `HttpClient`s -> clients (`GitHubReleaseClient`, `SmapiWebClient`, `NexusSession`) -> domain services (`ModFactory`, `ModDiscoveryService`, `ModConfigService`, ...) -> session state (`ModCatalog`, `ProfileSession`, `OperationLock`) -> workflows (need `IUserInteraction`, supplied late by the view).

`IUserInteraction`, `IWindowGate`, `IUiDispatcher` are the only dependencies that depend on a live window. Workflows therefore take them through a small `UiHost` holder that `MainWindow` fills in its constructor (`services.UiHost.Attach(this)`), or the workflows are constructed in `App.OnFrameworkInitializationCompleted` after the window exists. Prefer the second: build the window first, then `services.CreateWorkflows(ui, gate, dispatcher)`. No settable-after-construction fields.

### How `MainWindow` and `MainWindowViewModel` receive services

```csharp
public partial class MainWindow : Window
{
    // Avalonia previewer and XAML loader need this public parameterless constructor.
    public MainWindow() : this(AppServices.Current ?? AppServices.CreateForDesigner()) { }

    // internal: the parameter type is internal and MainWindow is public (CS0051 otherwise)
    internal MainWindow(AppServices services)
    {
        InitializeComponent();
        _viewModel = new MainWindowViewModel(services.Mods, services.Settings, services.Translator, ...);
        DataContext = _viewModel;
        // ... event wiring only; each handler is one or two calls into a workflow
    }
}
```

- `App.OnFrameworkInitializationCompleted` does `new MainWindow(AppServices.Current)` (today `new MainWindow()`).
- The design-time path already exists (`Design.IsDesignMode` branches in `Program.BuildAvaloniaApp`, `App.Initialize`, `Mod(Manifest)` ctor). `CreateForDesigner()` replaces the `Program.helper is null` patch in `App.axaml.cs:22-26` and keeps the previewer working with no `Main`.
- `ViewLocator` instantiates views with `Activator.CreateInstance`; every view it can resolve keeps a public parameterless ctor. Windows opened with `new SettingsWindow(...)` etc. can keep their current ctors and read `AppServices.Current` internally until each is migrated, which is acceptable for dialogs not in this milestone.
- `MainWindowViewModel`, `ProfileEditorViewModel` stay `public` classes but their new constructors are `internal` (same CS0051 reason). Tests reach them through `InternalsVisibleTo("Stardrop.Tests")`.
- **Service locator discipline:** `AppServices.Current` may be read in exactly three kinds of place: `App`, designer constructors, and legacy adapters (`Nexus.Client`, `Pathing.GetX`, `Program.helper`). The architecture test (section 9) fails the build if anything under `Stardrop.Services` references `AppServices`.

### Legacy adapters (how statics "become thin adapters")

Migration is safe to do file by file because both worlds point at the same instances:

```csharp
// Program.cs
internal static ILogger helper = NullLogger.Instance;                 // step 0, 282 call sites unchanged
internal static Settings settings = new Settings();                  // still replaced by SettingsWindow; accessor reads this field
// Nexus.cs (static)
public static NexusClient? Client => AppServices.Current.Nexus.Client;
// Pathing.cs
public static string GetProfilesFolderPath() => AppServices.Current.Paths.GetProfilesFolderPath();
```

Delete an adapter only when its last caller is gone; the final phase removes `Program.helper`/`Program.settings` last because `Mod` and the legacy dialogs read them.

---

## 6. Null-Minimization Model

### Principles (in priority order)

1. **Nulls are rejected at the boundary, not propagated.** Anything read from JSON, a file, an HTTP response or `Process` is coerced to a non-null shape in the store/client that read it.
2. **A service method never returns `null`.** Lookup that may find nothing -> `bool TryX(..., [NotNullWhen(true)] out T value)`. Operation that may fail with a reason the caller shows -> `Result<T>`. Collections -> empty, never null. Strings -> `string.Empty`.
3. **`?` stays only where absence is a domain state** (list below). Each remaining `?` should be defensible in one sentence.
4. **Ratchet, do not flip.** Turn nullable warnings into errors per folder, starting with the new `Services/` folder and `Stardrop.Tests`, then folders as they are cleaned. A global `WarningsAsErrors=nullable` on day one is not viable: the baseline warning count could not be measured here (build blocked), but `Settings`, `NexusUser`, `ClientData`, `Mod` (`UpdateUri`, `ModPageUri`, `_requirements`, ...) and `MainWindow` (`_lockReason`, `_lastSessionDate`, `_searchBoxTimer`) are uninitialized non-nullable members by inspection. Implementation: `.editorconfig` in `Stardrop/Services/` with `dotnet_diagnostic.CS8600.severity = error` (and 8601-8604, 8618, 8625) (MEDIUM confidence on per-folder compiler-diagnostic severity via `.editorconfig`; verify in Wave 0).

### Types to change

| Current | Problem | Target | Pattern |
|---------|---------|--------|---------|
| `Nexus.GetCachedKey() : string?` (`NexusClient.cs:36`) | "no key" and "decrypt failed" are both `null`; also deserializes without a try | `bool TryGetCachedKey([NotNullWhen(true)] out string? apiKey)` on `NexusSession` | Try |
| `NexusClient.GetModDetailsViaNXM : Task<ModDetails?>`, `GetFile`, `GetFileByVersion : Task<ModFile?>`, `GetFileDownloadLink : Task<string?>`, `GetModChangelogs : Task<Dictionary<..>?>`, `DownloadThumbnail : Task<string?>`, `ValidateFileSafety : Task<bool?>` | Callers (`MainWindow.axaml.cs:2215-2244`, `:2994-3026`) all map `null` to "warn user, abort" but cannot tell *not found* from *HTTP failure* from *unverifiable* | `Task<Result<T>>` for lookups the UI reports on; `ValidateFileSafety` -> `enum FileSafety { Safe, Quarantined, Unverified }` | Result / enum replaces tri-state `bool?` |
| `ModDetails.Name/ThumbnailUrl`, `ModFile.Name/Description/Version/Category : string?` | Nexus payload fields; callers do `String.IsNullOrEmpty` anyway | non-null `string` `= string.Empty` with coalescing setter | External-payload DTO rule |
| `Pathing.GetSafeDestinationPath : string?` (null = path escapes destination) | null carries a security meaning | `bool TryGetSafeDestinationPath(string, string?, [NotNullWhen(true)] out string safePath)` | Try |
| `Pathing.GetCollectionSourceId : string?` | null = loose install, a real domain state | keep `string?` | Domain null |
| `ManifestParser.GetData : Manifest?` + unguarded second parse in the catch (`:20-34`) | second `Deserialize` can throw out of the catch | `bool TryParse(string, [NotNullWhen(true)] out Manifest?)` (+ error text for the log) | Try |
| `CollectionCache.Load : CollectionInstall?`, `LoadAll` | "not installed" vs "corrupt record" | `ICollectionStore.TryLoad(sourceId, out var install)`; `LoadAll` returns empty list | Try |
| `GitHub.GetLatest* : KeyValuePair<string,string>?`; `Download* : string` with `String.Empty` as failure | sentinel values | `Task<Result<ReleaseInfo>>`, `Task<Result<string>>` with `record ReleaseInfo(string Tag, string DownloadUrl)` | Result |
| `Mod.MissingRequirements/HardRequirements : List<..>` returns `null` when `_requirements` null (`Mod.cs:84-85`) | binding code must null-check | always non-null list, `_requirements = new()` | Empty collection |
| `Mod.UpdateUri`, `ModPageUri`, `SuggestedVersion`, `Name`, `Author`, `Description` (unannotated non-nullable, unassigned) | CS8618; code already treats `""` and `null` the same via `IsNullOrEmpty` | initialize to `string.Empty` | Non-null default |
| `Settings.Language/Version/LastSelectedProfileName/SMAPIFolderPath/ModFolderPath/ModInstallPath/CollectionInstallPath/GameDetails/NexusDetails` | all unannotated and unset; `Program.cs` patches `NexusDetails` after load | `= string.Empty` / `= new()` with coalescing setters; `GameDetails` and `NexusDetails` default to empty objects | Non-null default + coalescing setter |
| `ClientData.ModInstallData`, `LastSessionData` | list and object may be absent | `ModInstallData = new()` normalized; `LastSessionData?` stays nullable (no previous session is real) | `Normalize()` + domain null |
| `NexusUser.Username/Key` | unset | `string.Empty`, `Array.Empty<byte>()` | Non-null default |
| `GetCachedModUpdates : Task<UpdateCache?>` | "no cache file" | `UpdateCacheStore.TryLoad(out UpdateCache)` | Try |
| `SMAPI.Process : Process` (null-assigned) | | `SmapiRunState.Process : Process?` private to state object; callers use `IsRunning` | Domain null, encapsulated |
| `Nexus.Client : NexusClient?` | "not logged in" is real | keep `NexusClient?` on `NexusSession` only; pattern `if (session.Client is not { } client) ...` | Domain null, one place |
| `GetCurrentProfile()` returns `ComboBox.SelectedItem as Profile` (null-forgiven, `:2956`) | can be null before selection | `ProfileSession.Current : Profile` (never null: the default profile always exists, `ProfileEditorViewModel` guarantees it); `ProfileSession` throws at construction if no profile exists | Invariant |

**Domain nulls to keep:** `Profile.SourceId`, `Mod.SourceId`, `Mod.CollectionName`, `Mod.IgnoredVersion`, `Mod.Config`, `Mod.InstallTimestamp/LastUpdateTimestamp`, `Mod.NexusModId`, `Mod.NexusModThumbnailPath/File`, `ClientData.LastSessionData`, `NXM.Purpose` (lazy), `NexusSession.Client`, `Pathing.GetCollectionSourceId`.

### `Result<T>` and Try shapes

```csharp
namespace Stardrop.Models.Results
{
    internal sealed class Result<T>
    {
        private readonly T? _value;
        public bool IsSuccess { get; }
        public ResultError Error { get; }                    // Kind (NotFound, Failed, Unverified, Canceled) + Message; ResultError.None on success
        private Result(T? value, ResultError error, bool ok) { _value = value; Error = error; IsSuccess = ok; }

        public static Result<T> Success(T value) => new(value, ResultError.None, true);
        public static Result<T> Fail(ResultKind kind, string message) => new(default, new(kind, message), false);

        public bool TryGetValue([NotNullWhen(true)] out T? value) { value = _value; return IsSuccess; }
    }
}

// call site (replaces `if (modFile is null) { warn; return null; }`)
if (await client.GetFileByVersion(modId, version, flag) is not { IsSuccess: true } fileResult || !fileResult.TryGetValue(out var modFile)) { ... }
```

Keep it this small. No third-party result library (ErrorOr, OneOf, CSharpFunctionalExtensions): the codebase has three existing hand-rolled result types (`NexusDownloadResult`, `NXMLinkResult`, `NexusConnectionResult`) and no project dependency worth adding for this. Existing result types stay as they are.

### How `System.Text.Json` interacts with non-null defaults (net8.0)

| Situation | Behaviour on `net8.0` | Rule |
|-----------|----------------------|------|
| JSON property **absent** | Deserializer news the object via the parameterless constructor and leaves untouched properties at their initializer value | A non-null initializer (`= string.Empty`, `= new()`) *is* preserved. Good for new fields added to old files. |
| JSON property is explicit `null` | Setter is called with `null`, overwriting the initializer, even on a non-nullable reference property. `JsonSerializerOptions.RespectNullableAnnotations`, which makes the serializer reject this, only exists from **.NET 9** and the property-level flag does not cover top-level types or collection elements ([MS Docs: nullable annotations](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/nullable-annotations)) | Because Stardrop's own writer emits `null` for unset properties (F2), existing user files do contain nulls. Defaults are not enough: add a coalescing setter or a `Normalize()` on load. |
| `required` member missing from JSON | Throws `JsonException` ([MS Docs: required properties](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/required-properties)) | **Do not use `required` on anything deserialized from outside the app** (Nexus/SMAPI/GitHub payloads, `manifest.json` written by mod authors, settings/profile/data files from older versions). One missing key would reject a whole mod or reset user settings, a behaviour change. Use `required` only for types built in code (e.g. a `ModInstallRequest` record). |
| Init-only / constructor-bound properties | Supported by reflection-based STJ on net8.0 (works for `init`; constructor binding needs `[JsonConstructor]` for multi-ctor types) | Prefer parameterless ctor + settable props for DTOs to keep existing JSON compatibility; use `init` for in-code records. |
| Custom converters (`FlexibleEnumConverter`, `FlexibleNumberConverter`, `BooleanConverter*`) | Unaffected by nullability | Keep; they already return non-null values; add tests, they are the highest-value pure tests in `Models/`. |
| Options duplicated at ~60 call sites (`new JsonSerializerOptions { AllowTrailingCommas = true }`) | Allocates and caches serializer metadata each time | `internal static class AppJson { Read, Write, Manifest, Smapi }` with four cached options instances; stores use these. `IgnoreNullValues = true` (`SMAPI.cs:122`, obsolete) -> `DefaultIgnoreCondition = WhenWritingNull`. |

Two small patterns cover almost everything:

```csharp
// Coalescing setter: small persisted/external models, a handful of strings
private string _language = string.Empty;
public string Language { get => _language; set => _language = value ?? string.Empty; }

// Normalize on load: object graphs (ClientData, UpdateCache, CollectionInstall)
internal ClientData Normalize()
{
    ModInstallData ??= new();
    ColumnActiveStates ??= new();
    ColumnOrder ??= new();
    IgnoredUpdates ??= new();
    return this;                                   // LastSessionData stays nullable on purpose
}
```

The store is the only caller of `Normalize()`; a unit test per persisted type feeds a JSON file with explicit `null` for every property and asserts nothing is null afterwards. That test is the executable definition of "null-minimized models".

---

## 7. Recommended Project Structure

### Main project (`Stardrop/`)

```
Stardrop/
├── Composition/                      # AppServices.cs (composition root), AppServicesOptions.cs, DesignTime wiring
├── Services/                         # namespace Stardrop.Services.*   -- no Avalonia / Program / Views / ViewModels
│   ├── Abstractions/                 # ILogger, ITranslator, IAppPaths, ISettingsAccessor, IPlatform,
│   │                                 # IProcessRunner, IShellLauncher, IUiDispatcher, IUserInteraction, IWindowGate
│   ├── Infrastructure/               # AppPaths, SystemPlatform, SystemProcessRunner, SystemShellLauncher, AppJson, NullLogger
│   ├── Persistence/                  # SettingsStore, ClientDataStore, UpdateCacheStore, ModKeyStore,
│   │                                 # ProfileStore, CollectionStore (was CollectionCache), NxmLinkQueue
│   ├── State/                        # ModCatalog, ProfileSession, OperationLock, SmapiRunState
│   ├── Mods/                         # ModFactory, ModDiscoveryService, ModRequirementService, ModStateService,
│   │                                 # ModConfigService, ModArchiveReader, ModArchiveExtractor, ModInstallWorkflow,
│   │                                 # ModDeletionService, IgnoredUpdateService, ModUpdateService, GameDetailsReader
│   ├── Nexus/                        # NexusSession, NexusConnectionService, NexusModDownloadService,
│   │                                 # NxmLinkProcessor, NxmAssociationService, INxmProtocolRegistry
│   ├── Collections/                  # CollectionUpdateReconciler, CollectionOverlayService, BundledEntryLocator,
│   │                                 # CollectionEntryDownloader, CollectionArchiveService, CollectionProfileService,
│   │                                 # CollectionEntryService, CollectionUpdateChecker, CollectionReportBuilder,
│   │                                 # CollectionInstallWorkflow, ModInstallTargetResolver
│   ├── Smapi/                        # SmapiLauncher, ModFolderLinker, SmapiConfigOverrideWriter, SmapiInstallValidator,
│   │                                 # SmapiUpdateService, SmapiWebClient, SmapiVersionReader
│   ├── Updates/                      # GitHubReleaseClient, StardropUpdateService, ReleaseInfo
│   └── Profiles/                     # ProfileService, ProfileSwitchService
├── Models/ ...                       # unchanged layout; + Models/Results/ (Result<T>, ResultError, ResultKind)
├── Utilities/ ...                    # existing; Pathing keeps pure functions; External/ clients stay here (ctor changes only)
├── ViewModels/ ...                   # slimmed
└── Views/ ...                        # event wiring + AvaloniaUserInteraction, LockWindowHost, ModGridColumnController
```

Namespaces follow folders (`Stardrop.Services.Mods`), block-scoped, Allman braces, `_camelCase` fields, UTF-8 BOM preserved where the file had one (CONVENTIONS.md). Keep `NexusClient`/`NexusClientCollections` where they are: moving them is churn without testability gain. Interfaces and classes `internal` unless a `public` type's public API must expose them (then keep the constructor `internal`).

The namespace split doubles as the **coverage boundary**: the 60% gate in PROJECT.md is only reachable if Views are excluded from the denominator. Configure Coverlet to include `[Stardrop]Stardrop.Services.*`, `Stardrop.Models.*`, `Stardrop.Utilities.*`, `Stardrop.ViewModels.*` and exclude `Stardrop.Views.*`, `Stardrop.Program`, `Stardrop.App`, generated XAML. (Tooling detail belongs to STACK.md; the architectural point is that the namespace layout makes this a filter instead of per-file attributes.)

### Test project (`Stardrop.Tests/`, mirrors the above)

```
Stardrop.Tests/
├── Stardrop.Tests.csproj             # net8.0, xunit, Microsoft.NET.Test.Sdk, runner, coverlet.collector;
│                                     # ProjectReference ..\Stardrop\Stardrop.csproj;
│                                     # <EnableAvaloniaXamlCompilation>false</EnableAvaloniaXamlCompilation> (from stardrop-test-support)
├── TestSupport/
│   ├── Fakes/                        # NullLogger/RecordingLogger, KeyTranslator, FixedSettingsAccessor, TestAppPaths,
│   │                                 # FakePlatform, FakeProcessRunner, FakeShellLauncher, FakeUserInteraction,
│   │                                 # ImmediateDispatcher, FakeWindowGate, FakeTimeProvider
│   ├── Http/                         # StubHttpMessageHandler, JsonResponses (canned Nexus/smapi.io/GitHub payloads)
│   ├── Files/                        # TempDirectory, ArchiveBuilder (zip via System.IO.Compression), ModFolderBuilder
│   └── Builders/                     # ModBuilder, ManifestBuilder, ProfileBuilder, CollectionInstallBuilder, SettingsBuilder
├── Services/                         # mirrors Stardrop/Services/** one-to-one (Mods/, Nexus/, Collections/, Smapi/, ...)
├── Models/                           # Mod, Profile, NXM, converters (Flexible*, Boolean*), persisted-null round-trip tests
├── Utilities/                        # PathingTests (pure functions), EnumParserTests, ManifestParserTests, JsonToolsTests
├── ViewModels/                       # MainWindowViewModelTests (filter, grouping, counts), ProfileEditorViewModelTests
└── Architecture/                     # LayeringTests: Stardrop.Services must not reference Avalonia/Program/Views/ViewModels/AppServices
```

- `InternalsVisibleTo("Stardrop.Tests")` in `Stardrop.csproj` (as on `claude-refactor`: an `AssemblyAttribute` item). Test namespaces mirror source: `Stardrop.Tests.Services.Mods`.
- Static state left in tests: only the legacy adapter tests touch `Program.settings`. Put them in one `[Collection("LegacyStatics")]`; everything else runs in parallel. This replaces the blanket `DisableTestParallelization` from `claude-refactor`.
- The architecture test is a ~30-line reflection scan of the `Stardrop` assembly (referenced assembly names and type references from `Stardrop.Services.*`). A package such as NetArchTest is an optional convenience, not required.

---

## 8. Patterns to Follow

### Pattern 1: Interface per collaborator, concrete class in the composition root

**What:** A service takes only the seams it uses; tests pass fakes through the same constructor. No container, no reflection.
**When:** Every extracted class that touches a static, the file system or the network.
**Trade-offs:** Hand-written `Create` grows with the number of services (expect ~45 lines of wiring, readable top to bottom). Avoid by grouping into the five session-state objects and passing `AppServices`-derived sub-bundles to views, not 20 constructor arguments.

```csharp
internal sealed class IgnoredUpdateService
{
    private readonly ClientDataStore _store;
    private readonly ILogger _log;

    public IgnoredUpdateService(ClientDataStore store, ILogger log) { _store = store; _log = log; }

    public void Toggle(Mod mod)
    {
        if (!mod.HasNewerVersion) { return; }
        mod.IgnoredVersion = mod.IsUpdateIgnored ? null : mod.SuggestedVersion;
        _store.Update(data =>
        {
            if (string.IsNullOrEmpty(mod.IgnoredVersion)) { data.IgnoredUpdates.Remove(mod.UniqueId); }
            else { data.IgnoredUpdates[mod.UniqueId] = mod.IgnoredVersion; }
        });
    }
}
```

### Pattern 2: One store per file with an atomic update

**What:** `Load()` returns a normalized object; `Update(Action<T>)` does read -> mutate -> write under a lock, logging and swallowing nothing silently (returns `bool`).
**When:** `Data.json`, `Versions.json`, `Keys.json`, `Settings.json`, `Links.json`, profile and collection files.
**Why:** Removes 23 copies of the read/serialize/write block and the lost-update window between them (F5).

### Pattern 3: Scripted fake for the interaction seam

**What:** Tests drive workflows by queueing the user's answers and asserting the dialogs shown.
```csharp
var ui = new FakeUserInteraction().EnqueueConfirm(false);          // user declines the update-caution prompt
var result = await workflow.InstallAsync(new[] { zip }, ModInstallTarget.Default());
Assert.Empty(Directory.GetFiles(modsDir, "*", SearchOption.AllDirectories));
Assert.Single(ui.Confirmations, c => c.Message.StartsWith("ui.message.confirm_mod_update_caution"));
```

### Pattern 4: Pure core, impure shell for OS branches

**What:** Split "decide" from "do". `ModFolderLinker.BuildLinkCommands(...)` returns `IReadOnlyList<string>` for the platform it is given; `Link(...)` batches them (the 8000-char split at `:3506-3532`) and calls `IProcessRunner`. Same for `SmapiLauncher.BuildLaunchPlan`, `StardropUpdateService.BuildSwapCommand`.
**Why:** Windows `mklink /J`, `\\?\` long-path prefix at 260 chars, Linux `ln -sf` with escaped quotes and macOS `open -a Terminal` can all be asserted on any CI OS.

### Pattern 5: Session-state objects instead of shared fields

**What:** Fields shared by the two `MainWindow` partials (`_lockReason`, `_lockWindow`, `_collectionsWindow`, `_hasCheckedCollectionRevisions`, `_isProcessingNXMLinks`, `_hasLoggedNXMHold`) get an owner each: `OperationLock`, view-only (`_lockWindow`, `_collectionsWindow` stay in the view and are exposed via `IWindowGate`), `CollectionUpdateChecker`, view timer helper (`_isProcessingNXMLinks`, `_hasLoggedNXMHold` live with the sentinel).

---

## 9. Anti-Patterns to Avoid

| Anti-pattern | Why it is wrong here | Instead |
|--------------|----------------------|---------|
| Injecting `Settings` instance into services | F1: `SettingsWindow` swaps `Program.settings` on cancel; services silently keep the cancelled values | Inject `ISettingsAccessor`; optionally later make cancel restore in place (`CopyFrom`) and collapse the accessor |
| Moving code into `partial class MainWindow` files or `MainWindowViewModel` regions | Already the status quo; no testability | Move into `Stardrop.Services` classes with injected seams |
| `IFileSystem` / `System.IO.Abstractions` everywhere | `Mod.ModFileInfo` is a `FileInfo`, scans use `DirectoryInfo`, SharpCompress needs real streams; a mock file system would force changing `Mod` | Real temp directories; stores as the app-data seam |
| `IHttpClientFactory` / `Microsoft.Extensions.Hosting` | Pulls in the DI container PROJECT.md excludes | Long-lived `HttpClient` created in `AppServices.Create`; `Func<string, HttpClient>` for the per-key Nexus client |
| `required` on externally deserialized DTOs | Missing key -> `JsonException` -> mod rejected or settings reset | Defaults + coalescing/`Normalize` |
| Mocking `Mod`/`Profile` | They are data; mocks hide bugs | Builders (`ModBuilder`) producing real instances |
| Making `Mod` read translations through a new injected interface per instance | 1000s of mods, constructor noise | Leave display strings on `Mod` using the existing `Translation` object (works unloaded); inject `ITranslator` into *services* only |
| Service locator creep (`AppServices.Current` inside services) | Recreates the global state being removed | Constructor parameters only; enforced by architecture test |
| Converting all `async void` handlers in one pass | 62 occurrences, ~60 are legitimate UI event handlers | Make **service** methods return `Task`; convert only the two VM `async void` (`UpdateEndorsements`, `UpdateThumbnails`) and keep handlers `async void` but one-line |

---

## 10. Suggested Build Order

Dependencies, not calendar: each wave needs the previous wave's seams. Items inside a wave are independent and can run as parallel plans.

### Wave 0: Enablers (sequential, small, no behaviour change)

0.1 Resolve the uncommitted `FlexibleOptionWindowViewModel.cs` change on `development` (PROJECT.md context).
0.2 Test project: `Stardrop.Tests.csproj`, add to the solution (see F10), `InternalsVisibleTo`, `EnableAvaloniaXamlCompilation=false`, `TestSupport/` skeleton, one smoke test, CI `dotnet test` step. *Spike item:* confirm a test can reference `Program` (its static initializer runs `AssetLoader` and reads `AssemblyInformationalVersion`) without Avalonia initialized; confirm `DataGridCollectionView` and `ReactiveObject` construct headlessly; confirm `Dispatcher.UIThread.Post` fails without a platform (expected, hence `IUiDispatcher`). LOW-MEDIUM confidence on each until the spike runs.
0.3 `ILogger` + `NullLogger`; `Helper : ILogger`; `Program.helper` retyped with null default. `ITranslator`; `Translation : ITranslator`. `AppJson` options. `Result<T>`.
0.4 Pure-function tests that need no refactor: `Pathing` pure methods, `EnumParser`, `ManifestParser`, `NexusClient.TryParseModNxmLink/TryParseCollectionNxmLink`, `NXM.CalculatePurpose`, JSON converters, `CollectionReferenceMatcher`, `Toolkit.GetFileChecksum`. These give early coverage and prove the harness.

### Wave 1: Leaf extractions (4 parallel tracks; each depends only on Wave 0)

- **1A Collections pure code** (3.2 rows 157-346, 681-880, 988-1246, 1921-2170): move `private static` methods out of `MainWindow` into `Stardrop.Services.Collections` as-is (static first, `ILogger` parameter where they log). Zero behaviour risk, largest quick coverage.
- **1B Paths + persistence:** `IAppPaths/AppPaths` (+ `Pathing` forwarders), `ISettingsAccessor`, `SettingsStore`, `ClientDataStore`, `UpdateCacheStore`, `ModKeyStore`, `CollectionStore`, `ProfileStore`, `NxmLinkQueue` (fix F9). Replace the 23 `Data.json` sites mechanically.
- **1C Platform/process:** `IPlatform`, `IProcessRunner`, `IShellLauncher`, `ModFolderLinker`, `SmapiConfigOverrideWriter`, `SmapiLauncher` + `SmapiRunState`, `StardropUpdateService` command builders.
- **1D HTTP clients:** `GitHubReleaseClient`, `SmapiWebClient` (injected `HttpClient`), `NexusClient` constructor deps, `NexusSession`; `StubHttpMessageHandler` tests including failure paths (non-200, malformed JSON, cancelled download deleting the partial file).

Order constraint inside the wave: 1B's `IAppPaths` and `ISettingsAccessor` should land first (a day-one PR) because 1A/1C/1D reference them; everything else in the wave is independent.

### Wave 2: Domain services over session state (depends on 1B; 1D for the update service)

2.1 `ModFactory` (removes `Mod` ctor statics, F7) then `ModDiscoveryService` (needs 1B stores) then `ModCatalog`.
2.2 `ModRequirementService`, `ModStateService`, `ModConfigService`, `IgnoredUpdateService`, `ModDeletionService` (parallel after 2.1).
2.3 `ModUpdateService` + `GameDetailsReader` (needs 1B update cache + 1D smapi client).
2.4 `MainWindowViewModel` slimming: constructor without I/O, inject services, add VM tests (filter text/column filter/source filter, grouping, counts, `EnableModsByProfile`). `ProfileEditorViewModel`: `ProfileStore` + `IUiDispatcher`.

### Wave 3: Workflows (depend on Waves 1-2, `OperationLock`, `IUserInteraction`)

3.1 `OperationLock`, `IUserInteraction` + `AvaloniaUserInteraction`, `IWindowGate`, `ProfileSession` (first, small).
3.2 `ModArchiveReader`/`ModArchiveExtractor` -> `ModInstallWorkflow`; delete `DirectModInstallAsync` (F6).
3.3 `NexusModDownloadService`, `NexusConnectionService`, `NxmAssociationService`, `NxmLinkProcessor`.
3.4 `CollectionProfileService`, `CollectionEntryService`, `CollectionUpdateChecker`, `CollectionInstallWorkflow`, `ModInstallTargetResolver`.
3.5 `SmapiUpdateService`, `ProfileSwitchService`.
Order: 3.1 -> 3.2 -> {3.3, 3.4, 3.5 in parallel}. `CollectionInstallWorkflow` depends on `ModInstallWorkflow` (it calls `AddMods` today at `:562`) and `NxmLinkProcessor` depends on both workflows.

### Wave 4: Thin the shell and close out

4.1 `AppServices.Create`/`CreateForDesigner`, `MainWindow(AppServices)` constructor, `App` wiring, `CollectionsWindow` callbacks re-pointed. (Can start earlier incrementally: add services to `AppServices` as each lands, rather than a final big wire-up.)
4.2 `MainWindow` and `MainWindowCollections.cs` reduced to wiring; delete `MainWindowCollections.cs`.
4.3 Delete legacy adapters whose callers are gone; per-folder nullable error ratchet; architecture test enforced.

**Parallelism summary:** Wave 0.2/0.3 can run together; Wave 1 has four independent tracks after the `IAppPaths`/`ISettingsAccessor` PR; Wave 2 splits into 2.2 parallel streams after `ModFactory`; Wave 3 forks after `ModInstallWorkflow`. The null-minimization ratchet runs continuously: every file moved into `Services/` is born nullable-clean.

**What must come first and why:** `ILogger` (every extracted class logs, F4) -> `IAppPaths` + `ISettingsAccessor` (every service reads a path or a setting, F1) -> stores (F5) -> `ModFactory` (nothing that builds `Mod` is testable before F7 is fixed) -> `OperationLock`/`IUserInteraction` (every workflow). Reordering any of these makes later extractions carry a static reference that has to be revisited.

---

## 11. Growth Considerations (project-size, not users)

| Concern | Today | After refactor |
|---------|-------|----------------|
| Cost of a new feature touching install/update | edit a 3,670-line window and two partials | one workflow + its tests |
| Number of places that parse `Data.json` | 23 | 1 store |
| Largest file | `MainWindow.axaml.cs` 3,673 | target < 600 (wiring + `AvaloniaUserInteraction` + `LockWindowHost`) |
| Test run time | none | all-unit, temp-dir I/O, no Avalonia platform: seconds. Keep integration-style tests (real zip extraction) under ~200 ms each by building tiny archives in memory |
| Avalonia 11 upgrade (out of scope, but a consequence) | every window touched | views are wiring-only; services unaffected; the `Stardrop.Core` split becomes mechanical |

Scaling priorities: (1) the shared-mutable-state objects stay few and small; if `ModCatalog` grows UI concerns, split it. (2) Do not let `AppServices` become a dumping ground: it is a bag of already-constructed singletons with no logic.

---

## 12. Integration Points

### External services

| Service | Pattern after refactor | Notes |
|---------|------------------------|-------|
| Nexus Mods REST/GraphQL | `NexusClient(HttpClient,...)` behind `NexusSession` | API key in `apiKey` header per client; rate-limit headers update `DailyRequestsRemaining`; `ValidateKey` mutates `NexusUser` (route through `ISettingsAccessor`) |
| smapi.io mod API | `SmapiWebClient(HttpClient)` | request body built from `Mod` list; response parse needs `PropertyNameCaseInsensitive`; keep "collection mods are not sent" rule (`SMAPI.cs:84`) under test |
| GitHub releases | `GitHubReleaseClient(HttpClient, IPlatform)` | download URL is chosen per OS/arch (pure; test all six combinations) |
| Windows registry (`NXMProtocol`) | `INxmProtocolRegistry` | `Microsoft.Win32.Registry`, `[SupportedOSPlatform("windows")]`: test the decision logic in `NxmAssociationService`, not the registry |
| Nexus websocket (`NexusWebsocket`) | message parsing extracted/tested (the `claude-refactor` branch has `NexusWebsocketMessageTests` as a reference) | not in the main flows above |
| SMAPI/game process | `IProcessRunner` | launch args differ per OS (`SMAPI.cs:20-70`) |

### Internal boundaries

| Boundary | Communication | Notes |
|----------|---------------|-------|
| View <-> workflows | method call + `IUserInteraction` / `OperationLock` events | No workflow references a `Window` |
| Workflow <-> view state | `ModCatalog`, `ProfileSession` (events) | `ProfileSession.SelectionRequested` replaces `SelectCollectionProfile` setting `ComboBox.SelectedItem` |
| `CollectionsWindow` <-> main flow | existing `Action`/`Func` callbacks, re-pointed at workflow methods | keeps the window decoupled without a message bus |
| Second process <-> first | `Links.json` via `NxmLinkQueue` (file lock, `FileShare.None`, 3 retries with 500 ms) | same format, one implementation |
| Stores <-> disk | `AppJson` options, `IAppPaths` | atomic `Update`, normalized loads |

---

## 13. Alternatives Considered

| Decision | Recommended | Alternative | Why not |
|----------|-------------|-------------|---------|
| Project layout | Single assembly + namespace layering + architecture test | `Stardrop.Core` class library | `Mod` holds Avalonia `Bitmap`; `Utilities` references `Program` 113 times; big-bang. Revisit after Wave 4 |
| Settings access | `ISettingsAccessor` | Inject `Settings`; or fix `SettingsWindow` to `CopyFrom` in place | Works today without touching the dialog; the in-place fix is a good follow-up but needs a "every property copied" reflection test to stay correct as settings are added |
| Dialogs | 3-method `IUserInteraction` mirroring the 3 existing windows | Services return outcome enums and the view prompts | Cleaner in theory but rewrites ~50 call sites' control flow; interleaved prompts (update-caution inside the per-archive loop) make it invasive. Scripted fake gives equivalent test power |
| File system | Real temp dirs | `System.IO.Abstractions` | See anti-patterns |
| Result type | 40-line internal `Result<T>` + Try pattern | ErrorOr / OneOf / FluentResults | New dependency for a handful of call sites; codebase already hand-rolls result records |
| Mod display strings | Leave on `Mod`, services take `ITranslator` | Move to row view-model | Large XAML binding churn for no testability gain |
| xUnit flavour | xUnit v2 (`xunit` 2.x) | xUnit v3 | v3 test projects are executables and need a different runner setup; Rider added xUnit v3 3.x support only in 2025.2.2 ([JetBrains blog](https://blog.jetbrains.com/dotnet/2025/09/18/resharper-rider-2025-2-2/)). Final version pins belong to STACK.md |

---

## 14. Pitfalls Specific to This Architecture (feeds PITFALLS.md)

1. **Stale `Settings` after cancel** (F1). Add a regression test: `SettingsWindow`-style swap of `Program.settings` is observed by a service through the accessor.
2. **Explicit nulls in user files** (F2). Every persisted type gets a "file with all-null properties" test before its non-null defaults count as done.
3. **`public` class + `internal` parameter** -> CS0051. Make the new `MainWindow`/VM constructors `internal`; keep the public parameterless one for the previewer.
4. **Static initializer of `Program`** runs on first touch from a test (`AssetLoader`, `AssemblyInformationalVersion`). Keep tests off `Program` except in the legacy-adapter collection; Wave 0 spike verifies.
5. **`Helper` ctor has side effects** (adds a global `Trace` listener, deletes the previous log). Never construct it in tests; `NullLogger` only.
6. **Behaviour drift in extraction.** The entry-path rules in `AddMods` (`:3257-3307`: `manifestFolderPath` prefixing, `installDirectory.Name` equality special case, `Regex.Replace(outputPath, @"\s+\/", "/")`, `__MACOSX`/`.DS_Store` skip, `GetSafeDestinationPath`) are subtle. Write characterization tests against the *current* code in `MainWindow` (or a copy) before moving, then move.
7. **Lock/dialog ordering.** `SetLockState(false)` before showing a dialog, the `Topmost` juggling and `YieldToLockWindow` exist because the lock window is opened by a timer. Preserve call order inside workflows; do not "simplify" it.
8. **`AddMods` blocks on `while (IsLocked) Task.Delay(500)`** (`:3095`). With `TimeProvider` this is testable, but a test that forgets to advance the fake clock hangs; give `WaitUntilFreeAsync` a cancellation token with a test timeout.
9. **Windows-only code under `[SupportedOSPlatform("windows")]`** (`VerifyNXMAssociation`, `NXMProtocol`) raises CA1416 when called from cross-platform services; keep the call behind `INxmProtocolRegistry` so the analyzer stays quiet.
10. **WinExe project reference.** Stardrop is `WinExe` with `PublishSingleFile`, `AppendTargetFrameworkToOutputPath=false` and a Release `PlatformTarget` of x64. Referencing it from a test project works (prior art in the `stardrop-test-support` worktree) but needs the `EnableAvaloniaXamlCompilation=false` workaround for a parallel-build PDB lock; confirm on a clean CI checkout.
11. **Measured coverage includes Views unless excluded** (section 7). Decide the include/exclude filter in Wave 0, not when the gate first fails.

---

## Sources

Code read (HIGH confidence, first-hand):
- `Stardrop/Views/MainWindow.axaml.cs`, `Views/MainWindowCollections.cs`, `ViewModels/MainWindowViewModel.cs`, `ViewModels/ProfileEditorViewModel.cs`, `ViewModels/CollectionsWindowViewModel.cs`, `Views/CollectionsWindow.axaml.cs`, `Views/SettingsWindow.axaml.cs`
- `Stardrop/Program.cs`, `Utilities/Pathing.cs`, `Utilities/Helper.cs`, `Utilities/Translation.cs`, `Utilities/Toolkit.cs`, `Utilities/External/{NexusClient,NexusClientCollections,SMAPI,GitHub,NexusDownloadResult}.cs`, `Utilities/Internal/{CollectionCache,ManifestParser}.cs`
- `Stardrop/Models/{Mod,Settings,Profile}.cs`, `Models/Nexus/Web/{ModFile,ModDetails,NXM}.cs`, `Models/Data/{ClientData,ModInstallTarget,NXMLinkResult}.cs`, `Stardrop.csproj`, `Stardrop.sln`, `.github/workflows/build.yml`
- Prior art: branch `claude-refactor` (`a230bf0`: `ILogger`, `IModDiscoveryService`, `IModConfigService`, `Stardrop.Tests/*`), worktree `../stardrop-test-support` (NUnit, `EnableAvaloniaXamlCompilation` workaround)

External (MEDIUM-HIGH, official docs):
- [System.Text.Json: nullable annotations (`RespectNullableAnnotations`, .NET 9)](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/nullable-annotations): explicit `null` throws only with the .NET 9 opt-in; missing property stays at initializer
- [System.Text.Json: required properties](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/required-properties): missing `required` member throws `JsonException`
- [JetBrains Rider/ReSharper 2025.2.2 release notes](https://blog.jetbrains.com/dotnet/2025/09/18/resharper-rider-2025-2-2/): xUnit v3 3.x support in Rider
- [xunit.runner.visualstudio on NuGet](https://www.nuget.org/packages/xunit.runner.visualstudio): current adapter versions (listings disagree on newest; confirm in STACK.md)

Not verified (LOW): behaviour of the repo's `dotnet build Stardrop` with both `.sln` and `.csproj` present; per-folder `.editorconfig` severity for compiler nullable diagnostics; headless construction of `DataGridCollectionView`/`ReactiveObject`/`Program` statics. All three are Wave 0 spikes.

---
*Architecture research for: Stardrop testability refactor*
*Researched: 2026-12-21*
