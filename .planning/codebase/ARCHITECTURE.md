---
last_mapped_commit: 9c5e145bf55af07cd735cfadbc65c5aa5309fef4
last_mapped_at: 2026-12-21
---
<!-- refreshed: 2026-12-21 -->
# Architecture

**Analysis Date:** 2026-12-21

## System Overview

```text
┌──────────────────────────────────────────────────────────────────────┐
│                 Avalonia Views (XAML + code-behind)                  │
│  `Stardrop/Views/*.axaml`, `Stardrop/Views/*.axaml.cs`               │
│  MainWindow.axaml.cs (partial: + MainWindowCollections.cs)           │
├──────────────────────────────┬───────────────────────────────────────┤
│   ViewModels (ReactiveUI)    │   Converters / Extensions / Themes    │
│  `Stardrop/ViewModels/`      │  `Stardrop/Converters/`,              │
│  MainWindowViewModel, ...    │  `Stardrop/Utilities/Extension/`,     │
│                              │  `Stardrop/Themes/`                   │
└──────────────┬───────────────┴───────────────────────────────────────┘
               │ calls static services / reads static state
               ▼
┌──────────────────────────────────────────────────────────────────────┐
│                    Utilities (services and infrastructure)            │
│  `Stardrop/Utilities/External/`  NexusClient, SMAPI, GitHub,         │
│                                  NexusClientCollections              │
│  `Stardrop/Utilities/Internal/`  CollectionCache, ManifestParser,    │
│                                  ThemeManager, EnumParser, ...       │
│  `Stardrop/Utilities/`           Pathing, Helper (logger), Translation│
│                                  NexusWebsocket, NXMProtocol         │
└──────────────┬───────────────────────────────────────────────────────┘
               │ reads / writes
               ▼
┌──────────────────────────────────────────────────────────────────────┐
│  Models (data contracts)                                             │
│  `Stardrop/Models/` (Config, Settings, Mod, Profile)                 │
│  `Stardrop/Models/Nexus/`, `Stardrop/Models/SMAPI/`,                 │
│  `Stardrop/Models/Data/`                                             │
└──────────────┬───────────────────────────────────────────────────────┘
               ▼
┌──────────────────────────────────────────────────────────────────────┐
│  External world: local filesystem (profiles, mods, caches, logs,     │
│  settings.json), Nexus Mods HTTP/GraphQL/websocket, SMAPI web API,   │
│  GitHub API, SMAPI/game process launch                               │
└──────────────────────────────────────────────────────────────────────┘
```

## Pattern Overview

**Overall:** Desktop MVVM-style application (Avalonia 0.10.22 + ReactiveUI) with a large code-behind-heavy View layer and process-wide static state. There is no dependency-injection container and no separate service layer interface; services are static classes or instantiated directly by views and view models.

**Key Characteristics:**
- Single executable (`Stardrop/Stardrop.csproj`, `net8.0`, `WinExe`, single-file publish) that is both the GUI and a secondary-instance NXM-link forwarder.
- MVVM is used for the main window (`Stardrop/ViewModels/MainWindowViewModel.cs` bound via `DataContext` in `Stardrop/Views/MainWindow.axaml.cs` line ~81), but much of the logic lives in the code-behind: `Stardrop/Views/MainWindow.axaml.cs` is ~3,670 lines and `Stardrop/Views/MainWindowCollections.cs` (~2,170 lines) is a second `partial class MainWindow` holding collection-install logic.
- View models are created with `new` inside views (e.g. `new MainWindowViewModel(Pathing.defaultModPath, Program.ApplicationVersion)`), not resolved from a container.
- Global mutable state is held in `Program` as `internal static` fields: `Program.settings`, `Program.translation`, `Program.helper` (logger), `Program.assetLoader`, `Program.nxmLink`, `Program.onBootStartSMAPI` (`Stardrop/Program.cs`).
- Views are resolved from view models through `Stardrop/ViewLocator.cs`, which maps `XxxViewModel` → `XxxView` by type-name string replacement and `Activator.CreateInstance`.
- Stateful helper classes exist as static singletons: `Nexus` (static client cache, `Stardrop/Utilities/External/NexusClient.cs` line ~22), `SMAPI` (static `Process` and `IsRunning`, `Stardrop/Utilities/External/SMAPI.cs` line ~19), `CollectionCache` (static file cache, `Stardrop/Utilities/Internal/CollectionCache.cs`).

## Layers

**Program / Bootstrap:**
- Purpose: process entry, single-instance check, folder creation, settings load, language selection, Avalonia startup.
- Location: `Stardrop/Program.cs`, `Stardrop/App.axaml.cs`, `Stardrop/App.axaml`.
- Contains: `Main`, `HandleSecondaryInstance`, `BuildAvaloniaApp`, `App.Initialize` (theme loading), `App.OnFrameworkInitializationCompleted` (creates `MainWindow`).
- Depends on: `Pathing`, `Helper`, `Settings`, `Translation`, `ThemeManager`.
- Used by: OS process start, the NXM protocol handler, Avalonia lifetime.

**Views:**
- Purpose: windows, dialogs, panels, and user interaction handling.
- Location: `Stardrop/Views/` (15 `.axaml` files, each with a code-behind `.axaml.cs`; `MainWindowCollections.cs` has no XAML).
- Contains: `MainWindow` (main UI), `SettingsWindow`, `ProfileEditor`, `ProfileNaming`, `ProfileExportWindow`, `CollectionsWindow`, `DownloadPanel`, `MissingModsWindow`, `ChangelogWindow`, `WarningWindow`, `MessageWindow`, `FlexibleOptionWindow`, `NexusLogin`, `NexusInfo`, `BaseWindow`.
- Depends on: ViewModels, Utilities, Models.
- Used by: `App` (only `MainWindow` is created eagerly; others are opened on demand).

**ViewModels:**
- Purpose: presentation state and commands for the windows that use them.
- Location: `Stardrop/ViewModels/`.
- Contains: `ViewModelBase` (base, derives from ReactiveUI `ReactiveObject`), `MainWindowViewModel` (~1,570 lines), `CollectionsWindowViewModel`, `ProfileEditorViewModel`, `DownloadPanelViewModel`, `ModDownloadViewModel`, `SettingsWindowViewModel`, `ChangelogWindowViewModel`, `MissingModsWindowViewModel`, `ProfileExportWindowViewModel`, `MessageWindowViewModel`, `WarningWindowViewModel`, `FlexibleOptionWindowViewModel`.
- Depends on: Models, Utilities (static calls).
- Used by: Views via `DataContext`.
- Note: several dialogs (e.g. `Stardrop/Views/MessageWindow.axaml`, `Stardrop/Views/WarningWindow.axaml`) take their view model as an argument or set it up in code-behind.

**Models:**
- Purpose: serialized data contracts and domain objects.
- Location: `Stardrop/Models/`.
- Contains:
  - Persisted app state: `Settings.cs`, `Config.cs`, `Profile.cs`, `ProfileExternal.cs`, `Theme.cs`, `Mod.cs`.
  - `Models/Data/` — runtime DTOs and enums (`ModInstallData.cs`, `CollectionInstall.cs`, `CollectionUpdatePlan.cs`, `UpdateCache.cs`, `LastSessionData.cs`, `Enums/` with `InstallState`, `DisplayFilter`, `ModGrouping`, etc.).
  - `Models/Nexus/` — Nexus Mods `Web/`, `GraphQL/` response types and `Converters/` (`FlexibleEnumConverter.cs`, `FlexibleNumberConverter.cs`).
  - `Models/SMAPI/` — SMAPI `manifest.json` (`Manifest.cs`, `ManifestDependency.cs`, `ManifestContentPackFor.cs`), `GameDetails.cs`, `Web/` (SMAPI mod-update API), and `Converters/`.
- Depends on: nothing outside `System.Text.Json` and `Json.More`.
- Used by: all layers.

**Utilities:**
- Purpose: all I/O, network, process and business logic that is not UI.
- Location: `Stardrop/Utilities/`.
- Contains:
  - `Pathing.cs` — the single source of truth for all filesystem locations (`GetProfilesFolderPath`, `GetCacheFolderPath`, `GetNexusPath`, `GetCollectionsRootPath`, `GetDefaultCollectionsFolderPath`, etc.). Also `GetSafePathSegment` and `ReplaceInvalidFileNameCharacters`.
  - `Helper.cs` — file logger (`Helper.Status` levels Debug/Warning/Alert).
  - `Translation.cs` — loads `i18n/*.json`; `Extension/TranslateExtension.cs` exposes it to XAML.
  - `External/` — `NexusClient.cs` (partial class; GraphQL/REST), `NexusClientCollections.cs`, `NexusDownloadResult.cs`, `SMAPI.cs` (launch and update checks), `GitHub.cs`.
  - `Internal/` — `CollectionCache.cs`, `CollectionReferenceMatcher.cs`, `ManifestParser.cs`, `ThemeManager.cs`, `EnumParser.cs`, `HyperlinkParser.cs`.
  - Top-level: `NexusWebsocket.cs`, `NXMProtocol.cs` (NXM link parsing and OS protocol registration), `JsonTools.cs`, `SimpleObscure.cs`, `Toolkit.cs`.
- Depends on: Models, `Pathing`, `Helper`.
- Used by: ViewModels, Views, `Program`.

**Converters:**
- Purpose: XAML value converters.
- Location: `Stardrop/Converters/` (`EnumConverter.cs`, `EnumEqualsConverter.cs`).

## Data Flow

### Primary Request Path (startup)

1. `Program.Main` sets working directory, computes `Pathing` roots, and checks for a running sibling process (`Stardrop/Program.cs`).
2. If a second instance exists, `HandleSecondaryInstance` appends the NXM link to the links cache file (`Pathing.GetLinksCachePath()`) and exits (`Stardrop/Program.cs`).
3. Otherwise `Program.Main` creates the required folders, deserializes `settings.json` into `Program.settings` (falls back to `new Settings()` on `JsonException`), resolves mod and install paths, and loads translations (`Stardrop/Program.cs`).
4. `BuildAvaloniaApp().StartWithClassicDesktopLifetime(args)` starts Avalonia with `App` (`Stardrop/App.axaml.cs`).
5. `App.Initialize` loads themes from `ThemeManager.GetThemeFilePaths()` and inserts the selected one at `ThemeManager.THEME_STYLE_INDEX` (`Stardrop/Utilities/Internal/ThemeManager.cs`).
6. `App.OnFrameworkInitializationCompleted` constructs `MainWindow`, which constructs `MainWindowViewModel` and sets `DataContext` (`Stardrop/Views/MainWindow.axaml.cs`).

### Mod Profile Activation Flow

1. User selects a profile in `MainWindow` / `MainWindowViewModel`.
2. The profile's `EnabledModIds` (`List<ModReference>`) in `Stardrop/Models/Profile.cs` determines which mods are linked/enabled in `Pathing.GetSelectedModsFolderPath()`.
3. Persisted to `Program.settings` and `settings.json` under `Pathing.GetSettingsPath()`.
4. Launch: `Utilities/External/SMAPI.cs` builds a `ProcessStartInfo` (`GetPrepareProcess`) and starts SMAPI, tracking `SMAPI.Process` and `SMAPI.IsRunning`.

### NXM Download Flow (Nexus "Download with Manager")

1. Browser hands an `nxm://` URL to the OS; either `App.OnUrlsOpen` (`UrlsOpened` event) or a second instance writes to the links cache (`Program.HandleSecondaryInstance`).
2. `MainWindow.ProcessNXMLink(NXM)` drives the flow (`Stardrop/Views/MainWindow.axaml.cs`).
3. `NexusClient.TryParseModNxmLink` and `GetModDetailsViaNXM` / `GetFileDownloadLink` resolve the file (`Stardrop/Utilities/External/NexusClient.cs`).
4. `DownloadFileAndGetPath` streams the archive into `Pathing.GetNexusPath()`; extraction uses SharpCompress (`Stardrop/ViewModels/MainWindowViewModel.cs`).
5. Progress is shown through `DownloadPanelViewModel` / `Views/DownloadPanel.axaml`.

### Collection Install Flow

1. `CollectionsWindow` / `CollectionsWindowViewModel` list Nexus collections (`Utilities/External/NexusClientCollections.cs`).
2. Installs produce `Models/Data/CollectionInstall.cs` records persisted by `Utilities/Internal/CollectionCache.cs` under `Pathing.GetCollectionsCacheFolderPath()`.
3. Update planning uses `Models/Data/CollectionUpdatePlan.cs` and `Utilities/Internal/CollectionReferenceMatcher.cs`.
4. Installed files go to `Pathing.GetCollectionInstallPath(sourceId)` under the default collections folder, deliberately outside the mod folder (comment in `Program.cs`).
5. Collection-specific main-window code is in `Views/MainWindowCollections.cs`.

**State Management:**
- Application settings: `Program.settings` (in-memory) ⇄ `settings.json` (on disk).
- Per-window UI state: ReactiveUI properties in each ViewModel (`RaiseAndSetIfChanged`).
- Caches: JSON files under `Pathing.GetCacheFolderPath()` (version cache, key cache, data cache, collections cache, Nexus download folder).
- Last session: `Models/Data/LastSessionData.cs`.

## Key Abstractions

**Profile:**
- Purpose: a named set of enabled mods (optionally linked to a Nexus collection through `SourceId`).
- Examples: `Stardrop/Models/Profile.cs`, `Stardrop/Models/ProfileExternal.cs`.
- Pattern: `INotifyPropertyChanged` POCO; `IsFromCollection` derived from `SourceId`.

**Mod:**
- Purpose: an installed mod folder with parsed SMAPI manifest and update state.
- Examples: `Stardrop/Models/Mod.cs`, `Stardrop/Models/SMAPI/Manifest.cs`, `Stardrop/Utilities/Internal/ManifestParser.cs`.

**NexusClient:**
- Purpose: Nexus Mods API access (GraphQL + REST + websocket), created via the static factory `Nexus.CreateClient(apiKey)`.
- Examples: `Stardrop/Utilities/External/NexusClient.cs`, `Stardrop/Utilities/NexusWebsocket.cs`.
- Pattern: partial class split across `External/` and `Models/Nexus/`; static cached instance with `NexusClientChangedHandler` event.

**Pathing:**
- Purpose: central map of all on-disk locations; must be initialised (`SetHomePath`, `SetSmapiPath`, `SetModPath`) before use.
- Examples: `Stardrop/Utilities/Pathing.cs`.
- Pattern: static class with `internal static` defaults and `public static Get*Path()` accessors.

**ViewModelBase / ReactiveUI:**
- Purpose: change notification and commands.
- Examples: `Stardrop/ViewModels/ViewModelBase.cs`, `Stardrop/ViewModels/MainWindowViewModel.cs`.
- Pattern: `this.RaiseAndSetIfChanged(ref _field, value)`; `ObservableCollection<T>` and `DataGridCollectionView` for the mod grid.

**Theme / Translation:**
- Purpose: runtime-swappable styles and localized strings.
- Examples: `Stardrop/Utilities/Internal/ThemeManager.cs` (themes in `Stardrop/Themes/` plus `Themes/Contributors/`), `Stardrop/Utilities/Translation.cs` (`Stardrop/i18n/*.json`).
- Pattern: language list discovered from `i18n/` files; theme names are file names.

## Entry Points

**`Main` (process entry):**
- Location: `Stardrop/Program.cs` (`[STAThread] public static void Main(string[] args)`).
- Triggers: user launch, OS NXM protocol handler, `--start-smapi`, `--nxm <link>` command-line options (`Program.Options`).
- Responsibilities: single-instance forwarding, logging, folder setup, settings load, Avalonia startup.

**`App`:**
- Location: `Stardrop/App.axaml.cs`.
- Triggers: Avalonia lifetime (`OnFrameworkInitializationCompleted`).
- Responsibilities: theme load, create `MainWindow`, route `UrlsOpened`.

**`BuildAvaloniaApp`:**
- Location: `Stardrop/Program.cs` (line ~254); skips some setup when `Design.IsDesignMode` (Avalonia previewer).

**Designer entry:** `Stardrop/App.axaml.cs` `Initialize` creates `Helper` if `Program.helper` is null so the previewer can run without `Main`.

## Architectural Constraints

- **Threading:** UI runs on the Avalonia UI thread (STA). Network and archive work uses `async`/`Task` (e.g. `NexusClient.DownloadFileAndGetPath`, `SMAPI.GetModUpdateData`). Updates to bound properties from background tasks must be marshalled through the Avalonia dispatcher; the codebase does this inconsistently (see CONCERNS if present).
- **Global state:** `Program.settings`, `Program.translation`, `Program.helper`, `Program.assetLoader`, `Program.nxmLink` (`Stardrop/Program.cs`); `Nexus` cached client (`Stardrop/Utilities/External/NexusClient.cs`); `SMAPI.Process`/`IsRunning` (`Stardrop/Utilities/External/SMAPI.cs`); `Pathing` default paths (`Stardrop/Utilities/Pathing.cs`).
- **Circular dependencies:** `Utilities` references `Program.settings`/`Program.helper` and `Views`/`ViewModels` reference `Program` statics, so `Utilities` depends upward on the entry-point type. `MainWindow` is split over two files via `partial`.
- **Process model:** single-instance guard relies on `Process.GetProcessesByName` (skipped on macOS) and a file-based bridge (`nxm.txt` log and links cache file).
- **Tests:** `Stardrop.Tests/` contains only build artefacts (`obj/`, `bin/`); there are no test sources in the architecture yet.

## Anti-Patterns

### Oversized code-behind windows

**What happens:** Business logic for downloads, collections and profiles is in `Stardrop/Views/MainWindow.axaml.cs` (~3,670 lines) and `Stardrop/Views/MainWindowCollections.cs` (~2,170 lines) rather than in the view model.
**Why it's wrong:** Logic cannot be unit-tested without Avalonia, and the two `partial` files share mutable fields, making changes hard to reason about.
**Do this instead:** Put new non-visual logic in `Stardrop/ViewModels/` or `Stardrop/Utilities/` and keep the view to event wiring. Follow the existing pattern in `Stardrop/ViewModels/CollectionsWindowViewModel.cs` for new work.

### Direct construction of view models and services

**What happens:** Views call `new MainWindowViewModel(...)` and services are reached through statics (`Program.settings`, `Nexus.GetCachedKey()`, `SMAPI.Process`).
**Why it's wrong:** Hidden global dependencies make tests and alternative configurations hard.
**Do this instead:** For new classes, accept dependencies (settings, `NexusClient`, `Pathing` results) through constructor parameters, as `NexusClient(HttpClient client)` already does in `Stardrop/Utilities/External/NexusClient.cs`.

### Filesystem paths built outside `Pathing`

**What happens:** Most paths come from `Stardrop/Utilities/Pathing.cs`, but some code joins paths with `Path.Combine` directly, e.g. `Path.Combine(Pathing.defaultModPath, "Stardrop Installed Mods")` in `Stardrop/Program.cs`.
**Why it's wrong:** Path rules (safe segments, default roots) are spread across files.
**Do this instead:** Add a `Get...Path()` accessor to `Stardrop/Utilities/Pathing.cs` and use `GetSafePathSegment` for user-supplied names.

## Error Handling

**Strategy:** Catch-and-log at boundaries. `Program.Main` wraps startup in `try/catch` and logs through `helper.Log(ex, Helper.Status.Alert)`. Theme load failures are logged as warnings and fall back to the first theme (`Stardrop/App.axaml.cs`). Corrupt `settings.json` is reset to defaults with an alert log (`Stardrop/Program.cs`).

**Patterns:**
- Nullable reference types are enabled (`<Nullable>enable</Nullable>`); `Nexus` and `Mod` lookups return `null` on failure (`ModFile?`, `ModDetails?`).
- Network results are returned as result objects (`NexusDownloadResult`, `NexusConnectionResult`, `NXMLinkResult`) rather than thrown exceptions.
- Logging is file-based via `Helper` (`Pathing.GetLogFolderPath()`).

## Cross-Cutting Concerns

**Logging:** `Helper` (`Stardrop/Utilities/Helper.cs`) writes to `log.txt` (or `nxm.txt` for secondary instances) in `Pathing.GetLogFolderPath()`.

**Validation:** Nexus and SMAPI payloads are normalised by custom converters (`Models/Nexus/Converters/FlexibleEnumConverter.cs`, `Models/SMAPI/Converters/ModKeyConverter.cs`, `BooleanConverterAssumeTrue.cs`). File and folder names are sanitised with `Pathing.GetSafePathSegment`.

**Authentication:** Nexus API key is stored in settings/cache and wrapped by `Utilities/SimpleObscure.cs` (light obfuscation, not encryption); validated with `NexusClient.ValidateKey`. Key cache is at `Pathing.GetKeyCachePath()`.

**Localization:** `Translation` loads `Stardrop/i18n/*.json` at startup; XAML uses `Utilities/Extension/TranslateExtension.cs`.

---

*Architecture analysis: 2026-12-21*
