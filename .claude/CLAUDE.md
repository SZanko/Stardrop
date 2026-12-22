<!-- GSD:project-start source:PROJECT.md -->

## Project

**Stardrop — Testability & Code Health**

Stardrop is a cross-platform (Windows/Linux/macOS) Stardew Valley mod manager built on C#/.NET 8 and Avalonia 0.10.22: it manages mod profiles, installs mods and Nexus collections via NXM links, checks for updates, and launches SMAPI. This project makes the existing codebase properly unit-testable: break the oversized view/view-model files into small, focused services, add an xUnit test project that runs in Rider and `dotnet test`, minimize null usage across the models and services, and gate every PR/push on tests and coverage in GitHub CI.

**Core Value:** Any developer can open the solution in Rider, run a real unit-test suite against Stardrop's business logic, and trust that CI blocks regressions — without changing what users see.

### Constraints

- **Tech stack**: Stay on `net8.0` + Avalonia 0.10.22 — upgrades are out of scope.
- **Test framework**: xUnit — chosen for Rider and `dotnet test` support.
- **Tooling**: Tests must be discoverable and runnable in JetBrains Rider (solution must include the test project).
- **Behaviour**: No user-visible behaviour change except deliberate bug fixes uncovered by tests.
- **Cross-platform**: Tests must pass on Linux CI runners (and not assume Windows paths/registry).
- **Coverage**: CI gate at 60% line coverage on tested code.

<!-- GSD:project-end -->

<!-- GSD:stack-start source:codebase/STACK.md -->

## Technology Stack

## Languages

- C# (Nullable enabled, `<Nullable>enable</Nullable>`) - All application code under `Stardrop/` (Models, Utilities, ViewModels, Views, Converters, `Program.cs`, `App.axaml.cs`)
- XAML / AXAML - Avalonia UI markup in `Stardrop/App.axaml`, `Stardrop/Views/*.axaml`, theme files in `Stardrop/Themes/` (`Dark.xaml`, `Light.xaml`, `Solarized-Lite.xaml`, `Stardrop.xaml`, plus `Stardrop/Themes/Contributors/hotcereal/*.xaml`)
- JSON - Localization files in `Stardrop/i18n/*.json` (bg, de, default, es, fr, hu, it, ja, ko, nl, pl, pt, ru, th, tr, uk, zh), profile and settings files, Nexus/SMAPI response models
- Shell / PowerShell-free scripts - `Stardrop/Assets/Stardrop.sh` (Linux launcher), `Stardrop/Assets/Info.plist` (macOS bundle metadata)
- YAML - GitHub Actions workflows in `.github/workflows/*.yml`

## Runtime

- `net8.0` - declared in `Stardrop/Stardrop.csproj` (`<TargetFramework>net8.0</TargetFramework>`)
- Note: the current branch is described as a .NET 10 upgrade, but the committed/working-tree project file still targets `net8.0`. The CI workflows also pin `dotnet-version: 8.0.x` and publish with `--framework "net8.0"`. Treat the .NET 10 target as not yet present in the tree.
- Desktop GUI application (`<OutputType>WinExe</OutputType>`), built on Avalonia
- Published as a self-contained, single-file executable (`<PublishSingleFile>true</PublishSingleFile>`, `<IncludeNativeLibrariesForSelfExtract>true</IncludeNativeLibrariesForSelfExtract>`)
- Application version is `1.10.4` (`<Version>1.10.4</Version>` in `Stardrop/Stardrop.csproj`), read at runtime via `AssemblyInformationalVersionAttribute` in `Stardrop/Program.cs`
- NuGet (via `dotnet restore`)
- Lockfile: `project.assets.json` present under `Stardrop/obj/` and `Stardrop.Tests/obj/` (build artifacts, not a committed lockfile). No `packages.lock.json` tracked; no `Directory.Packages.props` or `NuGet.config` found in the repository.
- Solution file: `Stardrop/Stardrop.sln` (contains only the `Stardrop` project)

## Frameworks

- Avalonia UI `0.10.22` - Cross-platform XAML UI framework (`Avalonia`, `Avalonia.Desktop`, `Avalonia.Markup.Xaml.Loader`)
- Avalonia.ReactiveUI `0.10.22` - ReactiveUI integration for view/view-model binding (`Stardrop/ViewModels/*.cs` use `ReactiveUI` and `DynamicData`)
- Avalonia.Controls.DataGrid `0.10.22` - Data grid control; styled via `avares://Avalonia.Controls.DataGrid/Themes/Fluent.xaml` in `Stardrop/App.axaml`
- Avalonia.Diagnostics `0.10.22` - Included only in Debug configuration (`Condition="'$(Configuration)' == 'Debug'"`)
- Projektanker.Icons.Avalonia `5.13.0` and Projektanker.Icons.Avalonia.MaterialDesign `5.13.0` - Icon font support (Material Design icons)
- Test project directory `Stardrop.Tests/` exists with only `bin/` and `obj/` content (targets `net8.0` per `Stardrop.Tests/bin/Debug/net8.0/`). No `.csproj` source file for it is present in the working tree, and it is not part of `Stardrop/Stardrop.sln`.
- No test runner invocation (`dotnet test`) appears in `.github/workflows/`.
- .NET SDK (`dotnet build`, `dotnet publish`) - used by `.github/workflows/build.yml`, `.github/workflows/package.yml`, `.github/workflows/version-build.yml`, `.github/workflows/nightly-build.yml`
- `Stardrop/Stardrop.sln.DotSettings.user` - ReSharper/Rider per-user settings (present, not part of the build)
- `.idea/` and `.vscode/` directories at repo root - IDE configuration

## Key Dependencies

- `Avalonia` `0.10.22` - Whole UI layer
- `Avalonia.ReactiveUI` `0.10.22` - Reactive bindings used across view models
- `CommandLineParser` `2.9.1` - CLI argument parsing (`Options` class in `Stardrop/Program.cs`: `--start-smapi`, `--nxm`); used both for primary and secondary (NXM protocol) instances
- `SharpCompress` `0.48.1` - Archive extraction (ZIP/7z/RAR-family archives for mod and collection packages; `using SharpCompress.Archives` / `SharpCompress.Common` in `Stardrop/Utilities/`)
- `semver` `2.3.0` (namespace `Semver`) - Mod and SMAPI version parsing and comparison (`Stardrop/Models/Mod.cs`, `Stardrop/Models/SMAPI/GameDetails.cs`, `Stardrop/Utilities/External/NexusClient.cs`)
- `Json.More.Net` `2.0.1` - JSON utilities (namespace `Json.More`)
- `System.Text.Json` (in-box with .NET) - All JSON serialization: `Settings.json`, cache files, profile files, Nexus and SMAPI API payloads. Custom converters live in `Stardrop/Models/Nexus/Converters/` (`FlexibleEnumConverter`, `FlexibleNumberConverter`) and `Stardrop/Models/SMAPI/Converters/` (`BooleanConverter`, `BooleanConverterAssumeTrue`, `ModKeyConverter`) and `Stardrop/Models/Data/ModReference.cs`.
- `System.Net.Http` / `HttpClient` (in-box) - All REST calls, created per-call in `Stardrop/Utilities/External/GitHub.cs`, `NexusClient.cs`, `NexusClientCollections.cs`, `SMAPI.cs`
- `System.Net.WebSockets.ClientWebSocket` (in-box) - Nexus SSO login flow in `Stardrop/Utilities/NexusWebsocket.cs`
- `Microsoft.Win32.Registry` `5.0.0` - Windows registry access for the `nxm://` protocol handler registration in `Stardrop/Utilities/NXMProtocol.cs` (Windows only)
- `System.Security.Cryptography` (in-box) - AES (`Aes.Create()`) in `Stardrop/Utilities/SimpleObscure.cs` for light obfuscation of the stored Nexus API key (see INTEGRATIONS.md)
- `ReactiveUI` / `DynamicData` (transitive via Avalonia.ReactiveUI) - Observable collections and bindings
- `Avalonia.Controls.DataGrid` - Mod/profile grids
- Avalonia 0.10.x pulls in its own native rendering and platform packages (Skia, Avalonia.Native, etc.) when restored. Versions are not pinned in the project file.

## Configuration

- No `appsettings.json` or `.env` file in the project. Runtime settings are persisted as JSON in the Stardrop data folder, resolved by `Stardrop/Utilities/Pathing.cs`:
- Environment variables read/written by the app:
- `Stardrop/i18n/<lang>.json` files copied to output (`<Content Include="i18n\*" CopyToOutputDirectory="PreserveNewest" />`)
- Language resolved from `Settings.Language` or `CultureInfo.CurrentCulture` in `Stardrop/Program.cs`; `Stardrop/Utilities/Translation.cs` and `Stardrop/Utilities/Extension/TranslateExtension.cs` provide lookups
- `Stardrop/Stardrop.csproj` - Project definition, package references, resource globs (`Assets\**` as `AvaloniaResource`, `Themes\**` and `i18n\*` as content)
- `Stardrop/Properties/PublishProfiles/` - Publish profiles (not inspected in detail)
- `.gitattributes`, `.gitignore` at repo root
- No `global.json` (SDK version not pinned); CI uses `actions/setup-dotnet@v4` with `dotnet-version: 8.0.x`

## Platform Requirements

- .NET 8 SDK (per CI and project target; a .NET 10 SDK is needed if the .NET 10 upgrade is applied)
- Windows, Linux, or macOS; the app detects the OS with `RuntimeInformation` in `Stardrop/Utilities/Pathing.cs`, `Stardrop/Utilities/External/SMAPI.cs`, and `Stardrop/Utilities/External/GitHub.cs`
- A Stardew Valley installation with SMAPI is required for runtime use (paths are discovered or configured through `Pathing`)
- Self-contained single-file publishes built in CI (`.github/workflows/package.yml`, `.github/workflows/build.yml`):
- Release artifacts uploaded to GitHub Releases (`softprops/action-gh-release@v2` in `.github/workflows/package-and-release.yml`) and to Nexus Mods (`Nexus-Mods/upload-action@main` in `.github/workflows/nexus-mods-upload.yml`, `.github/workflows/package-and-upload.yml`)
- Runner images: `ubuntu-latest` for most jobs, `macos-latest` for macOS builds

<!-- GSD:stack-end -->

<!-- GSD:conventions-start source:CONVENTIONS.md -->

## Conventions

## Naming Patterns

- One public type per file, file named after the type: `Stardrop/Models/Mod.cs`, `Stardrop/Utilities/Internal/EnumParser.cs`
- Views come in pairs: `Stardrop/Views/SettingsWindow.axaml` + `Stardrop/Views/SettingsWindow.axaml.cs`; ViewModels live separately in `Stardrop/ViewModels/SettingsWindowViewModel.cs`
- Exception: `Stardrop/Views/MainWindowCollections.cs` is a partial class fragment of `MainWindow` (no `.axaml` pair)
- Partial classes split large types by feature (e.g. `NexusClient` in `Stardrop/Utilities/External/NexusClient.cs` and `Stardrop/Utilities/External/NexusClientCollections.cs`)
- PascalCase for classes, records, enums, interfaces. Interfaces use the `I` prefix when they exist (e.g. `IModConfigService` on the `claude-refactor` branch, see Testing doc)
- Enums: PascalCase type and members, one enum per file under `Stardrop/Models/Data/Enums/`
- Data-only shapes sometimes use `record` (e.g. `PortableModData` in `Stardrop/Models/Mod.cs`); domain models use `class` implementing `INotifyPropertyChanged`
- DTOs for web/API payloads are grouped by source: `Stardrop/Models/Nexus/Web/`, `Stardrop/Models/Nexus/GraphQL/`, `Stardrop/Models/SMAPI/Web/`, `Stardrop/Models/SMAPI/` (manifest)
- PascalCase: `GetDescription`, `CreateClient`, `ValidateKey`, `GetModDetailsViaNXM` (`Stardrop/Utilities/External/NexusClient.cs`)
- The `Async` suffix is NOT consistently applied. Only a few async methods carry it; most async methods are named by their action (`CreateClient`, `ValidateKey`, `GetFile`). Do not assume the suffix; follow the nearby code.
- Extension methods are declared in static classes named by target and placed in `Stardrop/Utilities/Extension/` or `Stardrop/Utilities/Internal/` (e.g. `GetDescription(this Enum? value)` in `Stardrop/Utilities/Internal/EnumParser.cs`)
- Private instance fields use a leading underscore and camelCase: `_modPathGrouping`, `_dragOverColor`, `_client`, `_applicationVersion` (about 160 occurrences across ViewModels, models, and utilities). No private field in the codebase omits the underscore.
- Private auto-properties in ViewModels are also used without an underscore: `private string ChromeHint { get; set; } = "NoChrome";` (`Stardrop/ViewModels/MainWindowViewModel.cs`). Follow the surrounding class.
- Public and internal static state is PascalCase: `Program.helper`, `Program.settings`, `Program.translation` in `Stardrop/Program.cs` are the exception and are camelCase `internal static` fields. Keep the existing names when touching them.
- Constants and readonly statics: `internal static readonly string defaultProfileName` (camelCase) in `Stardrop/Program.cs`. Mixed style; match the file.
- Local variables: camelCase, with `var` used heavily (about 640 `var` declarations) but explicit types appear when the type is not obvious from the right-hand side (`Mod? mod = ...`, `FieldInfo? field = ...`).

## Code Style

- Target framework `net8.0` with `<Nullable>enable</Nullable>` (`Stardrop/Stardrop.csproj`). Nullable annotations are used throughout: `string?`, `ModFile?`, `NexusClient?`.
- Null checks use pattern matching: `is null`, `is not null` (about 400 occurrences) rather than `== null`. Write `if (x is null)` and `if (x is not null)`.
- Null-forgiving `!` appears sparingly (about 25 uses); prefer a guard or `?? string.Empty`.
- Two namespace styles coexist. Most files use block-scoped `namespace Stardrop.X { ... }` (about 100 files). Only two files use file-scoped `namespace X;` (`Stardrop/Views/DownloadPanel.axaml.cs` and `Stardrop/Views/BaseWindow.axaml.cs`). For new files, use the block style to match the majority.
- String building: interpolated strings (`$"..."`, about 370 uses) are the default. `String.Format` appears in older code; do not introduce it in new code.
- No `.editorconfig`, `.prettierrc`, or `.globalconfig` is present at the repo root or in `Stardrop/`. Formatting is by convention, not tooling.
- Braces: Allman style (opening brace on its own line) for classes, methods, and control blocks in C# (e.g. `Stardrop/Utilities/Internal/EnumParser.cs`, `Stardrop/Utilities/External/NexusClient.cs`). Keep it.
- Indentation: 4 spaces in `.cs` files. XAML (`.axaml`) files use tabs in some views (e.g. `Stardrop/Views/SettingsWindow.axaml`, about 14 `.axaml` files) and spaces in others. Match the file being edited.
- Files start with a UTF-8 BOM in many cases (e.g. `Stardrop/Utilities/Internal/EnumParser.cs`). Preserve it when editing; do not strip it.
- Blank line between members; `using` directives at the top, alphabetically sorted, `System.*` mixed in with other namespaces (not grouped separately).
- No analyzer ruleset or `Directory.Build.props` is checked in. Warnings are the default compiler warnings with nullable enabled.

## Import Organization

- None. Use full namespaces; no `using` aliases are standard.

## Error Handling

- Log severity uses `Helper.Status.Alert` for caught exceptions and `Helper.Status.Debug` (the default) for diagnostic traces.
- Non-success HTTP responses are logged with status code and reason phrase, then the response body is logged on a separate `Log` call, guarded by null checks on `response`:
- Parsing of user-supplied values uses `TryParse`-style guards and logs on failure (e.g. `Program.helper.Log($"Unable to parse given target version {version}");`).
- New code should follow the same shape: log with context (ids, file names), then return `null` / `false` or a result type from `Stardrop/Models/Nexus/Web/NexusConnectionResult.cs`-style records. Do not swallow exceptions silently.

## Logging

- Call as `Program.helper.Log(message, Helper.Status.X)`. The overload taking `object` also exists.
- Messages are plain-English sentences, often with the offending value appended in interpolation. Include the mod id, file id, or path when known.
- Include the full exception (`{ex}`) in the message for caught exceptions.
- Raw response bodies are logged at Debug level on failure. Be aware this can include API data; do not log API keys or tokens (see `Stardrop/Utilities/SimpleObscure.cs` for the existing obfuscation helper).
- Tests replace the logger via the `ILogger` interface (`Stardrop/Utilities/ILogger.cs` on the `claude-refactor` branch; see TESTING.md).

## Comments

- Explain non-obvious intent or external sources. Example: `// Shamelessly copied from: https://stackoverflow.com/...` above `GetDescription` in `Stardrop/Utilities/Internal/EnumParser.cs`.
- Mark incomplete work with `// TODO:` followed by a description (6 TODO/FIXME/HACK markers total). Examples: `// TODO refactor this to use async` in `Stardrop/Utilities/External/NexusClient.cs` and in `Stardrop/ViewModels/MainWindowViewModel.cs`.
- Section headers in long files use `// ── Name ──` banners in the tests and `#region`-free grouping elsewhere.
- XML `/// <summary>` docs are used sparingly, mainly on test helpers and fakes (e.g. `Stardrop/Utilities/ILogger.cs` / `Stardrop.Tests/Fakes/NullLogger.cs` on `claude-refactor`). Do not add XML docs to every member; add them on public API surfaces that other code depends on.

## Function Design

## Module Design

## MVVM and UI Conventions

- Derive from `Stardrop/ViewModels/ViewModelBase.cs` (`public class ViewModelBase : ReactiveObject`). Use ReactiveUI for property change notification: `RaiseAndSetIfChanged` (about 60 uses) for properties.
- Commands are `ReactiveCommand<Unit, Unit>` created with `ReactiveCommand.Create(...)` in the constructor (`Stardrop/ViewModels/ModDownloadViewModel.cs`: `CancelCommand = ReactiveCommand.Create(Cancel);`). Expose them as `public ... { get; }` properties suffixed `Command`.
- `Mod` (`Stardrop/Models/Mod.cs`) implements `INotifyPropertyChanged` manually; do not mix styles in the same class.
- Code-behind is minimal. Views are `Window`/`UserControl` subclasses with `InitializeComponent()` in the constructor. Wiring logic goes in the ViewModel.
- `Stardrop/ViewLocator.cs` maps ViewModel to View by name convention (`XViewModel` -> `XView`). Name new ViewModels and Views in that pattern.
- All user-facing strings go through the i18n system: XAML uses `{i18n:Translate ui.window.settings.name}` (`Stardrop/Utilities/Extension/TranslateExtension.cs`), and C# uses `Translation` (`Stardrop/Utilities/Translation.cs`). Keys live in `Stardrop/i18n/default.json` and are mirrored in the other `Stardrop/i18n/*.json` locales. Add new keys to `default.json` first.
- Keys are dotted, lowercase, snake_case segments: `ui.settings_window.labels.smapi_path`.
- `System.Text.Json` with `[JsonPropertyName]` / `[JsonIgnore]` attributes on DTOs (about 85 uses). Custom converters live in `Stardrop/Models/SMAPI/Converters/` and `Stardrop/Models/Nexus/Converters/` (e.g. `FlexibleEnumConverter`, `FlexibleNumberConverter`, `BooleanConverter`).
- Enum display text uses `[Description]` plus the `GetDescription()` extension (`Stardrop/Utilities/Internal/EnumParser.cs`).

## Adding New Code: Checklist

- Match block-scoped namespaces and Allman braces in `.cs` files; keep the UTF-8 BOM if the file has one.
- Use `_camelCase` for new private fields; use `is null` / `is not null`.
- Log via `Program.helper.Log(...)` with a `Helper.Status`; return `null`/`false` on failure.
- Route UI strings through `Translation`/`{i18n:Translate}` and add keys to `Stardrop/i18n/default.json`.
- Put new non-UI logic in `Stardrop/Utilities/Internal/` as `internal` types so it can be unit-tested (see TESTING.md).

<!-- GSD:conventions-end -->

<!-- GSD:architecture-start source:ARCHITECTURE.md -->

## Architecture

## System Overview

```text

```

## Pattern Overview

- Single executable (`Stardrop/Stardrop.csproj`, `net8.0`, `WinExe`, single-file publish) that is both the GUI and a secondary-instance NXM-link forwarder.
- MVVM is used for the main window (`Stardrop/ViewModels/MainWindowViewModel.cs` bound via `DataContext` in `Stardrop/Views/MainWindow.axaml.cs` line ~81), but much of the logic lives in the code-behind: `Stardrop/Views/MainWindow.axaml.cs` is ~3,670 lines and `Stardrop/Views/MainWindowCollections.cs` (~2,170 lines) is a second `partial class MainWindow` holding collection-install logic.
- View models are created with `new` inside views (e.g. `new MainWindowViewModel(Pathing.defaultModPath, Program.ApplicationVersion)`), not resolved from a container.
- Global mutable state is held in `Program` as `internal static` fields: `Program.settings`, `Program.translation`, `Program.helper` (logger), `Program.assetLoader`, `Program.nxmLink`, `Program.onBootStartSMAPI` (`Stardrop/Program.cs`).
- Views are resolved from view models through `Stardrop/ViewLocator.cs`, which maps `XxxViewModel` → `XxxView` by type-name string replacement and `Activator.CreateInstance`.
- Stateful helper classes exist as static singletons: `Nexus` (static client cache, `Stardrop/Utilities/External/NexusClient.cs` line ~22), `SMAPI` (static `Process` and `IsRunning`, `Stardrop/Utilities/External/SMAPI.cs` line ~19), `CollectionCache` (static file cache, `Stardrop/Utilities/Internal/CollectionCache.cs`).

## Layers

- Purpose: process entry, single-instance check, folder creation, settings load, language selection, Avalonia startup.
- Location: `Stardrop/Program.cs`, `Stardrop/App.axaml.cs`, `Stardrop/App.axaml`.
- Contains: `Main`, `HandleSecondaryInstance`, `BuildAvaloniaApp`, `App.Initialize` (theme loading), `App.OnFrameworkInitializationCompleted` (creates `MainWindow`).
- Depends on: `Pathing`, `Helper`, `Settings`, `Translation`, `ThemeManager`.
- Used by: OS process start, the NXM protocol handler, Avalonia lifetime.
- Purpose: windows, dialogs, panels, and user interaction handling.
- Location: `Stardrop/Views/` (15 `.axaml` files, each with a code-behind `.axaml.cs`; `MainWindowCollections.cs` has no XAML).
- Contains: `MainWindow` (main UI), `SettingsWindow`, `ProfileEditor`, `ProfileNaming`, `ProfileExportWindow`, `CollectionsWindow`, `DownloadPanel`, `MissingModsWindow`, `ChangelogWindow`, `WarningWindow`, `MessageWindow`, `FlexibleOptionWindow`, `NexusLogin`, `NexusInfo`, `BaseWindow`.
- Depends on: ViewModels, Utilities, Models.
- Used by: `App` (only `MainWindow` is created eagerly; others are opened on demand).
- Purpose: presentation state and commands for the windows that use them.
- Location: `Stardrop/ViewModels/`.
- Contains: `ViewModelBase` (base, derives from ReactiveUI `ReactiveObject`), `MainWindowViewModel` (~1,570 lines), `CollectionsWindowViewModel`, `ProfileEditorViewModel`, `DownloadPanelViewModel`, `ModDownloadViewModel`, `SettingsWindowViewModel`, `ChangelogWindowViewModel`, `MissingModsWindowViewModel`, `ProfileExportWindowViewModel`, `MessageWindowViewModel`, `WarningWindowViewModel`, `FlexibleOptionWindowViewModel`.
- Depends on: Models, Utilities (static calls).
- Used by: Views via `DataContext`.
- Note: several dialogs (e.g. `Stardrop/Views/MessageWindow.axaml`, `Stardrop/Views/WarningWindow.axaml`) take their view model as an argument or set it up in code-behind.
- Purpose: serialized data contracts and domain objects.
- Location: `Stardrop/Models/`.
- Contains:
- Depends on: nothing outside `System.Text.Json` and `Json.More`.
- Used by: all layers.
- Purpose: all I/O, network, process and business logic that is not UI.
- Location: `Stardrop/Utilities/`.
- Contains:
- Depends on: Models, `Pathing`, `Helper`.
- Used by: ViewModels, Views, `Program`.
- Purpose: XAML value converters.
- Location: `Stardrop/Converters/` (`EnumConverter.cs`, `EnumEqualsConverter.cs`).

## Data Flow

### Primary Request Path (startup)

### Mod Profile Activation Flow

### NXM Download Flow (Nexus "Download with Manager")

### Collection Install Flow

- Application settings: `Program.settings` (in-memory) ⇄ `settings.json` (on disk).
- Per-window UI state: ReactiveUI properties in each ViewModel (`RaiseAndSetIfChanged`).
- Caches: JSON files under `Pathing.GetCacheFolderPath()` (version cache, key cache, data cache, collections cache, Nexus download folder).
- Last session: `Models/Data/LastSessionData.cs`.

## Key Abstractions

- Purpose: a named set of enabled mods (optionally linked to a Nexus collection through `SourceId`).
- Examples: `Stardrop/Models/Profile.cs`, `Stardrop/Models/ProfileExternal.cs`.
- Pattern: `INotifyPropertyChanged` POCO; `IsFromCollection` derived from `SourceId`.
- Purpose: an installed mod folder with parsed SMAPI manifest and update state.
- Examples: `Stardrop/Models/Mod.cs`, `Stardrop/Models/SMAPI/Manifest.cs`, `Stardrop/Utilities/Internal/ManifestParser.cs`.
- Purpose: Nexus Mods API access (GraphQL + REST + websocket), created via the static factory `Nexus.CreateClient(apiKey)`.
- Examples: `Stardrop/Utilities/External/NexusClient.cs`, `Stardrop/Utilities/NexusWebsocket.cs`.
- Pattern: partial class split across `External/` and `Models/Nexus/`; static cached instance with `NexusClientChangedHandler` event.
- Purpose: central map of all on-disk locations; must be initialised (`SetHomePath`, `SetSmapiPath`, `SetModPath`) before use.
- Examples: `Stardrop/Utilities/Pathing.cs`.
- Pattern: static class with `internal static` defaults and `public static Get*Path()` accessors.
- Purpose: change notification and commands.
- Examples: `Stardrop/ViewModels/ViewModelBase.cs`, `Stardrop/ViewModels/MainWindowViewModel.cs`.
- Pattern: `this.RaiseAndSetIfChanged(ref _field, value)`; `ObservableCollection<T>` and `DataGridCollectionView` for the mod grid.
- Purpose: runtime-swappable styles and localized strings.
- Examples: `Stardrop/Utilities/Internal/ThemeManager.cs` (themes in `Stardrop/Themes/` plus `Themes/Contributors/`), `Stardrop/Utilities/Translation.cs` (`Stardrop/i18n/*.json`).
- Pattern: language list discovered from `i18n/` files; theme names are file names.

## Entry Points

- Location: `Stardrop/Program.cs` (`[STAThread] public static void Main(string[] args)`).
- Triggers: user launch, OS NXM protocol handler, `--start-smapi`, `--nxm <link>` command-line options (`Program.Options`).
- Responsibilities: single-instance forwarding, logging, folder setup, settings load, Avalonia startup.
- Location: `Stardrop/App.axaml.cs`.
- Triggers: Avalonia lifetime (`OnFrameworkInitializationCompleted`).
- Responsibilities: theme load, create `MainWindow`, route `UrlsOpened`.
- Location: `Stardrop/Program.cs` (line ~254); skips some setup when `Design.IsDesignMode` (Avalonia previewer).

## Architectural Constraints

- **Threading:** UI runs on the Avalonia UI thread (STA). Network and archive work uses `async`/`Task` (e.g. `NexusClient.DownloadFileAndGetPath`, `SMAPI.GetModUpdateData`). Updates to bound properties from background tasks must be marshalled through the Avalonia dispatcher; the codebase does this inconsistently (see CONCERNS if present).
- **Global state:** `Program.settings`, `Program.translation`, `Program.helper`, `Program.assetLoader`, `Program.nxmLink` (`Stardrop/Program.cs`); `Nexus` cached client (`Stardrop/Utilities/External/NexusClient.cs`); `SMAPI.Process`/`IsRunning` (`Stardrop/Utilities/External/SMAPI.cs`); `Pathing` default paths (`Stardrop/Utilities/Pathing.cs`).
- **Circular dependencies:** `Utilities` references `Program.settings`/`Program.helper` and `Views`/`ViewModels` reference `Program` statics, so `Utilities` depends upward on the entry-point type. `MainWindow` is split over two files via `partial`.
- **Process model:** single-instance guard relies on `Process.GetProcessesByName` (skipped on macOS) and a file-based bridge (`nxm.txt` log and links cache file).
- **Tests:** `Stardrop.Tests/` contains only build artefacts (`obj/`, `bin/`); there are no test sources in the architecture yet.

## Anti-Patterns

### Oversized code-behind windows

### Direct construction of view models and services

### Filesystem paths built outside `Pathing`

## Error Handling

- Nullable reference types are enabled (`<Nullable>enable</Nullable>`); `Nexus` and `Mod` lookups return `null` on failure (`ModFile?`, `ModDetails?`).
- Network results are returned as result objects (`NexusDownloadResult`, `NexusConnectionResult`, `NXMLinkResult`) rather than thrown exceptions.
- Logging is file-based via `Helper` (`Pathing.GetLogFolderPath()`).

## Cross-Cutting Concerns

<!-- GSD:architecture-end -->

<!-- GSD:skills-start source:skills/ -->

## Project Skills

| Skill | Description | Path |
|-------|-------------|------|
| analyzing-dotnet-performance | >- Scans .NET code for ~50 performance anti-patterns across async, memory, strings, collections, LINQ, regex, serialization, and I/O with tiered severity classification. Use when analyzing .NET code for optimization opportunities, reviewing hot paths, or auditing allocation-heavy patterns. | `.agents/skills/analyzing-dotnet-performance/SKILL.md` |
| csharp-docs | 'Ensure that C# types are documented with XML comments and follow best practices for documentation.' | `.agents/skills/csharp-docs/SKILL.md` |
| dotnet-pinvoke | > Correctly call native (C/C++) libraries from .NET using P/Invoke and LibraryImport. Covers function signatures, string marshalling, memory lifetime, SafeHandle, and cross-platform patterns. USE FOR: writing new P/Invoke or LibraryImport declarations, reviewing or debugging existing native interop code, wrapping a C or C++ library for use in .NET, diagnosing crashes, memory leaks, or corruption at the managed/native boundary. DO NOT USE FOR: COM interop, C++/CLI mixed-mode assemblies, or pure managed code with no native dependencies. | `.agents/skills/dotnet-pinvoke/SKILL.md` |
| microsoft-code-reference | Look up Microsoft API references, find working code samples, and verify SDK code is correct. Use when working with Azure SDKs, .NET libraries, or Microsoft APIs—to find the right method, check parameters, get working examples, or troubleshoot errors. Catches hallucinated methods, wrong signatures, and deprecated patterns by querying official docs. | `.agents/skills/microsoft-code-reference/SKILL.md` |
| migrate-nullable-references | > Enable nullable reference types in a C# project and systematically resolve all warnings. USE FOR: adopting NRTs in existing codebases, file-by-file or project-wide migration, fixing CS8602/CS8618/CS86xx warnings, annotating APIs for nullability, cleaning up null-forgiving operators, upgrading dependencies with new nullable annotations. DO NOT USE FOR: projects already fully migrated with zero warnings (unless auditing suppressions), fixing a handful of nullable warnings in code that already has NRTs enabled, suppressing warnings without fixing them, C# 7.3 or earlier projects. INVOKES: Get-NullableReadiness.ps1 scanner script. | `.agents/skills/migrate-nullable-references/SKILL.md` |
| migrate-xunit-to-xunit-v3 | > Migrate .NET test projects from xUnit.net v2 to xunit.v3 and fix v3 breaks. Use for package/CPM conversion, OutputType=Exe, preserving the VSTest or MTP runner (including projects currently using YTest.MTP.XUnit2), incompatible TFMs, async void tests, string-to-Type attributes, custom Fact/Theory/BeforeAfterTest attributes, Xunit.SkippableFact, xunit.abstractions/extensibility consolidation, and Xunit.Combinatorial/StaFact compatibility. Do not use for framework conversion or a runner-only migration. For xUnit v3 MTP filter syntax, also use migrate-vstest-to-mtp. | `.agents/skills/migrate-xunit-to-xunit-v3/SKILL.md` |
| msbuild-modernization | "Guide for modernizing and migrating MSBuild project files to SDK-style format. USE FOR: converting legacy .csproj/.vbproj with verbose XML to SDK-style, migrating packages.config to PackageReference, removing Properties/AssemblyInfo.cs in favor of auto-generation, eliminating explicit Compile Include lists via implicit globbing, consolidating shared settings into Directory.Build.props. Indicators of legacy projects: ToolsVersion attribute, an Import of Microsoft.CSharp.targets via $(MSBuildToolsPath), .csproj files over 50 lines for simple projects. DO NOT USE FOR: projects already in SDK-style format, non-.NET build systems (npm, Maven, CMake), .NET Framework projects that cannot move to SDK-style." | `.agents/skills/msbuild-modernization/SKILL.md` |
<!-- GSD:skills-end -->

<!-- GSD:workflow-start source:GSD defaults -->

## GSD Workflow Enforcement

Before using Edit, Write, or other file-changing tools, start work through a GSD command so planning artifacts and execution context stay in sync.

Use these entry points:
- `/gsd-fast` for a trivial task inline, with no subagents and no PLAN.md
- `/gsd-quick` for small fixes, doc updates, and ad-hoc tasks
- `/gsd-debug` for investigation and bug fixing
- `/gsd-execute-phase` for planned phase work

Do not make direct repo edits outside a GSD workflow unless the user explicitly asks to bypass it.
<!-- GSD:workflow-end -->

<!-- GSD:profile-start -->

## Developer Profile

> Profile not yet configured. Run `/gsd-profile-user` to generate your developer profile.
> This section is managed by `generate-claude-profile` -- do not edit manually.
<!-- GSD:profile-end -->
