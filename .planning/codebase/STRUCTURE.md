---
last_mapped_commit: 9c5e145bf55af07cd735cfadbc65c5aa5309fef4
last_mapped_at: 2026-12-21
---
# Codebase Structure

**Analysis Date:** 2026-12-21

## Directory Layout

```
Stardrop/                          # repository root
├── Stardrop/                      # Main Avalonia application project (Stardrop.csproj)
│   ├── Assets/                    # Icons, Info.plist, Stardrop.sh, smapi.png (AvaloniaResource)
│   ├── Converters/                # XAML value converters
│   ├── Models/                    # Data contracts and domain models
│   │   ├── Data/                  # Runtime DTOs
│   │   │   └── Enums/             # Enums used by DTOs and UI filters
│   │   ├── Nexus/                 # Nexus Mods API models
│   │   │   ├── Converters/        # JSON converters for Nexus payloads
│   │   │   ├── GraphQL/           # GraphQL response types
│   │   │   └── Web/               # REST response types
│   │   └── SMAPI/                 # SMAPI manifest and web API models
│   │       ├── Converters/
│   │       └── Web/
│   ├── Properties/                # AssemblyInfo, PublishProfiles/
│   ├── Themes/                    # Avalonia theme XAML (Dark, Light, Solarized-Lite, Defaults, Stardrop)
│   │   └── Contributors/          # Community themes: brogio/, hotcereal/
│   ├── Utilities/                 # Non-UI logic
│   │   ├── Extension/             # Column and TranslateExtension helpers
│   │   ├── External/              # Clients for Nexus, SMAPI, GitHub
│   │   └── Internal/              # Collection cache, manifest parsing, themes, enums
│   ├── ViewModels/                # ReactiveUI view models
│   ├── Views/                     # Avalonia windows, panels and dialogs (.axaml + .axaml.cs)
│   ├── i18n/                      # Translation JSON files (default, de, fr, ja, zh, ...)
│   ├── publish/linux/             # Checked-in publish output for Linux (Themes/, i18n/)
│   ├── Program.cs                 # Process entry point (Main)
│   ├── App.axaml(.cs)             # Avalonia Application
│   ├── ViewLocator.cs             # ViewModel → View resolution
│   └── Stardrop.csproj
├── Stardrop.Tests/                # Test project folder (currently only obj/ and bin/ artefacts)
├── .github/
│   ├── workflows/                 # build.yml, package*.yml, nightly-build.yml, version-build.yml, ...
│   └── ISSUE_TEMPLATE/
├── .planning/codebase/            # GSD codebase analysis documents (this folder)
├── .claude/                       # Claude Code project settings
├── out/                           # Build output (ignored in this analysis)
├── README.md, CONTRIBUTING.md, CODE_OF_CONDUCT.md, LICENSE
└── .gitignore, .gitattributes
```

## Directory Purposes

**`Stardrop/Views/`:**
- Purpose: every window, dialog and panel.
- Contains: `*.axaml` markup and matching `*.axaml.cs` code-behind; `MainWindowCollections.cs` (code-only partial of `MainWindow`).
- Key files: `Stardrop/Views/MainWindow.axaml` and `Stardrop/Views/MainWindow.axaml.cs` (main window, ~3,670 lines), `Stardrop/Views/MainWindowCollections.cs`, `Stardrop/Views/SettingsWindow.axaml.cs`, `Stardrop/Views/ProfileEditor.axaml.cs`, `Stardrop/Views/CollectionsWindow.axaml.cs`, `Stardrop/Views/DownloadPanel.axaml.cs`, `Stardrop/Views/BaseWindow.axaml.cs`.

**`Stardrop/ViewModels/`:**
- Purpose: presentation state for views. One view model per view, named `<View>ViewModel`.
- Contains: `ViewModelBase.cs` plus 13 concrete view models.
- Key files: `Stardrop/ViewModels/MainWindowViewModel.cs`, `Stardrop/ViewModels/CollectionsWindowViewModel.cs`, `Stardrop/ViewModels/ProfileEditorViewModel.cs`, `Stardrop/ViewModels/DownloadPanelViewModel.cs`, `Stardrop/ViewModels/ModDownloadViewModel.cs`.

**`Stardrop/Utilities/`:**
- Purpose: non-UI services, I/O and helpers.
- Top-level files: `Pathing.cs` (all paths), `Helper.cs` (logging), `Translation.cs`, `NXMProtocol.cs`, `NexusWebsocket.cs`, `JsonTools.cs`, `SimpleObscure.cs`, `Toolkit.cs`.
- `External/`: `NexusClient.cs`, `NexusClientCollections.cs`, `NexusDownloadResult.cs`, `SMAPI.cs`, `GitHub.cs`.
- `Internal/`: `CollectionCache.cs`, `CollectionReferenceMatcher.cs`, `ManifestParser.cs`, `ThemeManager.cs`, `EnumParser.cs`, `HyperlinkParser.cs`.
- `Extension/`: `ColumnExtensions.cs`, `TranslateExtension.cs`.

**`Stardrop/Models/`:**
- Purpose: serialisable state and API payload shapes. No behaviour beyond property change notification and simple helpers.
- Top-level: `Settings.cs` (persisted settings), `Config.cs`, `Profile.cs`, `ProfileExternal.cs`, `Mod.cs`, `Theme.cs`.
- `Data/`: `CollectionInstall.cs`, `CollectionUpdatePlan.cs`, `ModInstallData.cs`, `ModInstallTarget.cs`, `ModKeyInfo.cs`, `ModReference.cs`, `ModUpdateInfo.cs`, `UpdateCache.cs`, `LastSessionData.cs`, `PairedKeys.cs`, `RichText.cs`, `NXMLinkResult.cs`, `ModDownloadEvents.cs`, `ClientData.cs`.
- `Data/Enums/`: `InstallState.cs`, `DisplayFilter.cs`, `ModGrouping.cs`, `ModSourceFilter.cs`, `ChangelogState.cs`, `Choice.cs`, `CollectionModStatus.cs`, `CollectionEntryLinkResult.cs`, `EndorsementResponse.cs`, `NexusServers.cs`.
- `Nexus/`: `CollectionIndex.cs`, `NexusUser.cs`; `Nexus/GraphQL/` (`QueryData.cs`, `CollectionRevision.cs`, `ScannedModFile.cs`); `Nexus/Web/` (`ModDetails.cs`, `ModFile.cs`, `ModFiles.cs`, `DownloadLink.cs`, `Endorsement.cs`, `EndorsementResult.cs`, `NXM.cs`, `Validate.cs`, `WebsocketResponse.cs`, `WebsocketResponseData.cs`, `ChangelogVersion.cs`, `CollectionRevisionDownload.cs`, `NexusConnectionResult.cs`).
- `SMAPI/`: `Manifest.cs`, `ManifestDependency.cs`, `ManifestContentPackFor.cs`, `GameDetails.cs`; `SMAPI/Web/` (`ModEntry.cs`, `ModEntryMetadata.cs`, `ModEntryVersion.cs`, `ModSearchData.cs`, `ModSearchEntry.cs`).

**`Stardrop/Themes/`:**
- Purpose: Avalonia style dictionaries. `Defaults.xaml` and `Stardrop.xaml` are shared; `Dark.xaml`, `Light.xaml`, `Solarized-Lite.xaml` are built-in themes; `Contributors/<name>/*.xaml` holds community themes. Loaded at runtime by `ThemeManager`.

**`Stardrop/i18n/`:**
- Purpose: translation JSON. `default.json` is the fallback; one file per language (`de.json`, `fr.json`, `ja.json`, `zh.json`, `ru.json`, ...). Language list is discovered from file names.

**`Stardrop/publish/linux/`:**
- Purpose: checked-in Linux publish artefacts (copies of `Themes/` and `i18n/`). Generated; do not edit by hand.

**`.github/workflows/`:**
- Purpose: CI. `build.yml` runs `dotnet restore` and `dotnet build` with .NET 8.0.x; `package-and-release.yml`, `package-and-upload.yml`, `package.yml`, `nightly-build.yml`, `version-build.yml`, `nexus-mods-upload.yml`, `pr-target-action.yml`, `validate-issue-logs.yml`.

## Key File Locations

**Entry Points:**
- `Stardrop/Program.cs`: `Main`, single-instance handling, startup folder creation, settings load.
- `Stardrop/App.axaml.cs`: Avalonia `Application`, theme load, `MainWindow` creation.
- `Stardrop/App.axaml`: application-level XAML resources.

**Configuration:**
- `Stardrop/Stardrop.csproj`: target framework (`net8.0`), package versions (Avalonia 0.10.22, ReactiveUI, SharpCompress 0.48.1, semver, CommandLineParser), version (1.10.4), publish settings.
- `Stardrop/Models/Settings.cs`: persisted user settings model (written to `Pathing.GetSettingsPath()`).
- `Stardrop/Utilities/Pathing.cs`: all runtime folder locations.

**Core Logic:**
- `Stardrop/ViewModels/MainWindowViewModel.cs`: mod list, filters, profile operations, download handling.
- `Stardrop/Views/MainWindow.axaml.cs`: main window event handling and NXM processing.
- `Stardrop/Views/MainWindowCollections.cs`: collection install and update UI logic.
- `Stardrop/Utilities/External/NexusClient.cs`: Nexus API.
- `Stardrop/Utilities/External/SMAPI.cs`: SMAPI launch and update API.
- `Stardrop/Utilities/Internal/CollectionCache.cs`: collection persistence.
- `Stardrop/Utilities/Internal/ManifestParser.cs`: parses each mod's `manifest.json`.

**Testing:**
- `Stardrop.Tests/`: test project directory; no test source files exist yet (only `obj/` and `bin/`).

## Naming Conventions

**Files:**
- Views: `PascalCase` plus `Window`/`Panel`/no suffix, paired with `.axaml` and `.axaml.cs` (e.g. `Stardrop/Views/SettingsWindow.axaml` + `.axaml.cs`).
- View models: `<ViewName>ViewModel.cs` in `Stardrop/ViewModels/`, namespace `Stardrop.ViewModels`. Name mapping is relied on by `ViewLocator` (`Views`↔`ViewModels`, `ViewModel`→`View`), so keep the suffix exact.
- Models: `PascalCase` noun names, grouped by source (`Nexus/`, `SMAPI/`, `Data/`).
- Converters: `<Thing>Converter.cs`.
- Partial-class helpers for a window: `<Window>Collections.cs` next to `<Window>.axaml.cs` (`MainWindowCollections.cs`).
- Translation files: BCP-47-like two-letter codes (`de.json`, `zh.json`); `default.json` is the fallback.

**Directories:**
- `PascalCase` for code folders (`Utilities`, `ViewModels`, `Models`); lowercase only for `i18n`, `publish/linux`, `.github`.
- Enum folders are named `Enums` under the model group that owns them.

**Code identifiers:**
- Types and public members are `PascalCase`; private fields are `_camelCase`; `internal static` fields on `Program` are `camelCase` (`settings`, `translation`, `helper`).
- Constants in `Program` are `PascalCase` (`defaultProfileName`); some `Pathing` constants use `camelCase`.

## Where to Add New Code

**New window or dialog:**
- View: `Stardrop/Views/<Name>.axaml` and `Stardrop/Views/<Name>.axaml.cs`. Add a `<Compile Update=...>` entry in `Stardrop/Stardrop.csproj` only if the code-behind is not picked up automatically (existing entries exist for `FlexibleOptionWindow`, `NexusInfo`, `ProfileNaming`, `ProfileEditor`, `WarningWindow`, `DownloadPanel`).
- View model: `Stardrop/ViewModels/<Name>ViewModel.cs` deriving from `ViewModelBase`.
- Strings: add keys to `Stardrop/i18n/default.json` and mirror in other language files.

**New feature logic (non-UI):**
- Primary code: `Stardrop/Utilities/External/` for remote APIs, `Stardrop/Utilities/Internal/` for local-only logic.
- Models: `Stardrop/Models/Data/` for DTOs, `Stardrop/Models/Nexus/Web/` or `GraphQL/` for Nexus payloads, `Stardrop/Models/SMAPI/Web/` for SMAPI payloads.
- Tests: `Stardrop.Tests/` (create test files there; the project folder exists but has no sources).

**New collection or profile behaviour:**
- Profile model changes: `Stardrop/Models/Profile.cs` (and `ProfileExternal.cs` for export format).
- Collection logic: `Stardrop/Utilities/External/NexusClientCollections.cs` and `Stardrop/Utilities/Internal/CollectionCache.cs`; UI in `Stardrop/Views/MainWindowCollections.cs` or `Stardrop/ViewModels/CollectionsWindowViewModel.cs` (prefer the view model).

**New utility:**
- Shared helpers: `Stardrop/Utilities/Toolkit.cs` or `Stardrop/Utilities/Extension/` for extension methods.
- Filesystem location: add `Get...Path()` to `Stardrop/Utilities/Pathing.cs`, create the folder in `Program.Main` if it must exist at startup.

**New XAML converter:** `Stardrop/Converters/`.

**New theme:** `Stardrop/Themes/Contributors/<author>/<Name>.xaml` (picked up by `ThemeManager.GetThemeFilePaths()`); add the path to the `<Content Include>` list in `Stardrop/Stardrop.csproj` if it is not included by the `Themes\**` glob.

**New translation:** `Stardrop/i18n/<code>.json`; the language list is discovered at runtime.

## Special Directories

**`out/`:**
- Purpose: build output.
- Generated: Yes
- Committed: No (ignored; excluded from this analysis)

**`Stardrop/publish/`:**
- Purpose: publish output for Linux, including copied `Themes/` and `i18n/`.
- Generated: Yes
- Committed: Yes (present in repository tree)

**`Stardrop/.idea/`, `Stardrop.Tests/.idea/`:**
- Purpose: JetBrains Rider/IDE metadata.
- Generated: Yes
- Committed: Mixed; treat as IDE-owned.

**`Stardrop/obj/`, `Stardrop/bin/`, `Stardrop.Tests/obj/`, `Stardrop.Tests/bin/`:**
- Purpose: MSBuild intermediate and output.
- Generated: Yes
- Committed: No

**`.planning/`:**
- Purpose: GSD planning and codebase analysis documents.
- Generated: Yes (by GSD commands)
- Committed: Per project policy

---

*Structure analysis: 2026-12-21*
