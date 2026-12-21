---
last_mapped_commit: 9c5e145bf55af07cd735cfadbc65c5aa5309fef4
last_mapped_at: 2026-12-21
---
# Technology Stack

**Analysis Date:** 2026-12-21

## Languages

**Primary:**
- C# (Nullable enabled, `<Nullable>enable</Nullable>`) - All application code under `Stardrop/` (Models, Utilities, ViewModels, Views, Converters, `Program.cs`, `App.axaml.cs`)

**Secondary:**
- XAML / AXAML - Avalonia UI markup in `Stardrop/App.axaml`, `Stardrop/Views/*.axaml`, theme files in `Stardrop/Themes/` (`Dark.xaml`, `Light.xaml`, `Solarized-Lite.xaml`, `Stardrop.xaml`, plus `Stardrop/Themes/Contributors/hotcereal/*.xaml`)
- JSON - Localization files in `Stardrop/i18n/*.json` (bg, de, default, es, fr, hu, it, ja, ko, nl, pl, pt, ru, th, tr, uk, zh), profile and settings files, Nexus/SMAPI response models
- Shell / PowerShell-free scripts - `Stardrop/Assets/Stardrop.sh` (Linux launcher), `Stardrop/Assets/Info.plist` (macOS bundle metadata)
- YAML - GitHub Actions workflows in `.github/workflows/*.yml`

## Runtime

**Target framework:**
- `net8.0` - declared in `Stardrop/Stardrop.csproj` (`<TargetFramework>net8.0</TargetFramework>`)
- Note: the current branch is described as a .NET 10 upgrade, but the committed/working-tree project file still targets `net8.0`. The CI workflows also pin `dotnet-version: 8.0.x` and publish with `--framework "net8.0"`. Treat the .NET 10 target as not yet present in the tree.

**Application type:**
- Desktop GUI application (`<OutputType>WinExe</OutputType>`), built on Avalonia
- Published as a self-contained, single-file executable (`<PublishSingleFile>true</PublishSingleFile>`, `<IncludeNativeLibrariesForSelfExtract>true</IncludeNativeLibrariesForSelfExtract>`)
- Application version is `1.10.4` (`<Version>1.10.4</Version>` in `Stardrop/Stardrop.csproj`), read at runtime via `AssemblyInformationalVersionAttribute` in `Stardrop/Program.cs`

**Package Manager:**
- NuGet (via `dotnet restore`)
- Lockfile: `project.assets.json` present under `Stardrop/obj/` and `Stardrop.Tests/obj/` (build artifacts, not a committed lockfile). No `packages.lock.json` tracked; no `Directory.Packages.props` or `NuGet.config` found in the repository.
- Solution file: `Stardrop/Stardrop.sln` (contains only the `Stardrop` project)

## Frameworks

**Core:**
- Avalonia UI `0.10.22` - Cross-platform XAML UI framework (`Avalonia`, `Avalonia.Desktop`, `Avalonia.Markup.Xaml.Loader`)
- Avalonia.ReactiveUI `0.10.22` - ReactiveUI integration for view/view-model binding (`Stardrop/ViewModels/*.cs` use `ReactiveUI` and `DynamicData`)
- Avalonia.Controls.DataGrid `0.10.22` - Data grid control; styled via `avares://Avalonia.Controls.DataGrid/Themes/Fluent.xaml` in `Stardrop/App.axaml`
- Avalonia.Diagnostics `0.10.22` - Included only in Debug configuration (`Condition="'$(Configuration)' == 'Debug'"`)

**Icons:**
- Projektanker.Icons.Avalonia `5.13.0` and Projektanker.Icons.Avalonia.MaterialDesign `5.13.0` - Icon font support (Material Design icons)

**Testing:**
- Test project directory `Stardrop.Tests/` exists with only `bin/` and `obj/` content (targets `net8.0` per `Stardrop.Tests/bin/Debug/net8.0/`). No `.csproj` source file for it is present in the working tree, and it is not part of `Stardrop/Stardrop.sln`.
- No test runner invocation (`dotnet test`) appears in `.github/workflows/`.

**Build/Dev:**
- .NET SDK (`dotnet build`, `dotnet publish`) - used by `.github/workflows/build.yml`, `.github/workflows/package.yml`, `.github/workflows/version-build.yml`, `.github/workflows/nightly-build.yml`
- `Stardrop/Stardrop.sln.DotSettings.user` - ReSharper/Rider per-user settings (present, not part of the build)
- `.idea/` and `.vscode/` directories at repo root - IDE configuration

## Key Dependencies

**Critical (runtime, from `Stardrop/Stardrop.csproj`):**
- `Avalonia` `0.10.22` - Whole UI layer
- `Avalonia.ReactiveUI` `0.10.22` - Reactive bindings used across view models
- `CommandLineParser` `2.9.1` - CLI argument parsing (`Options` class in `Stardrop/Program.cs`: `--start-smapi`, `--nxm`); used both for primary and secondary (NXM protocol) instances
- `SharpCompress` `0.48.1` - Archive extraction (ZIP/7z/RAR-family archives for mod and collection packages; `using SharpCompress.Archives` / `SharpCompress.Common` in `Stardrop/Utilities/`)
- `semver` `2.3.0` (namespace `Semver`) - Mod and SMAPI version parsing and comparison (`Stardrop/Models/Mod.cs`, `Stardrop/Models/SMAPI/GameDetails.cs`, `Stardrop/Utilities/External/NexusClient.cs`)
- `Json.More.Net` `2.0.1` - JSON utilities (namespace `Json.More`)

**Infrastructure:**
- `System.Text.Json` (in-box with .NET) - All JSON serialization: `Settings.json`, cache files, profile files, Nexus and SMAPI API payloads. Custom converters live in `Stardrop/Models/Nexus/Converters/` (`FlexibleEnumConverter`, `FlexibleNumberConverter`) and `Stardrop/Models/SMAPI/Converters/` (`BooleanConverter`, `BooleanConverterAssumeTrue`, `ModKeyConverter`) and `Stardrop/Models/Data/ModReference.cs`.
- `System.Net.Http` / `HttpClient` (in-box) - All REST calls, created per-call in `Stardrop/Utilities/External/GitHub.cs`, `NexusClient.cs`, `NexusClientCollections.cs`, `SMAPI.cs`
- `System.Net.WebSockets.ClientWebSocket` (in-box) - Nexus SSO login flow in `Stardrop/Utilities/NexusWebsocket.cs`
- `Microsoft.Win32.Registry` `5.0.0` - Windows registry access for the `nxm://` protocol handler registration in `Stardrop/Utilities/NXMProtocol.cs` (Windows only)
- `System.Security.Cryptography` (in-box) - AES (`Aes.Create()`) in `Stardrop/Utilities/SimpleObscure.cs` for light obfuscation of the stored Nexus API key (see INTEGRATIONS.md)
- `ReactiveUI` / `DynamicData` (transitive via Avalonia.ReactiveUI) - Observable collections and bindings
- `Avalonia.Controls.DataGrid` - Mod/profile grids

**Transitive-only notes:**
- Avalonia 0.10.x pulls in its own native rendering and platform packages (Skia, Avalonia.Native, etc.) when restored. Versions are not pinned in the project file.

## Configuration

**Application configuration:**
- No `appsettings.json` or `.env` file in the project. Runtime settings are persisted as JSON in the Stardrop data folder, resolved by `Stardrop/Utilities/Pathing.cs`:
  - Root: `Path.Combine(<home>, "Stardrop", "Data")` (`Pathing.defaultHomePath`)
  - Settings: `Data/Settings.json` (`Pathing.GetSettingsPath()`), loaded with `AllowTrailingCommas` in `Stardrop/Program.cs`
  - Caches: `Data/Cache/` (`Versions.json`, `Keys.json`, `Data.json`, `Notion.json`, `Links.json`)
  - Logs: `Data/Logs/`; SMAPI and Nexus working folders under `Data/SMAPI/`, `Data/Nexus/`, `Data/Thumbnails/Nexus/`, `Data/Collections/`
- Environment variables read/written by the app:
  - `SMAPI_MODS_PATH` - Set when launching SMAPI on Linux and macOS (`Stardrop/Utilities/External/SMAPI.cs`)

**Localization:**
- `Stardrop/i18n/<lang>.json` files copied to output (`<Content Include="i18n\*" CopyToOutputDirectory="PreserveNewest" />`)
- Language resolved from `Settings.Language` or `CultureInfo.CurrentCulture` in `Stardrop/Program.cs`; `Stardrop/Utilities/Translation.cs` and `Stardrop/Utilities/Extension/TranslateExtension.cs` provide lookups

**Build:**
- `Stardrop/Stardrop.csproj` - Project definition, package references, resource globs (`Assets\**` as `AvaloniaResource`, `Themes\**` and `i18n\*` as content)
- `Stardrop/Properties/PublishProfiles/` - Publish profiles (not inspected in detail)
- `.gitattributes`, `.gitignore` at repo root
- No `global.json` (SDK version not pinned); CI uses `actions/setup-dotnet@v4` with `dotnet-version: 8.0.x`

## Platform Requirements

**Development:**
- .NET 8 SDK (per CI and project target; a .NET 10 SDK is needed if the .NET 10 upgrade is applied)
- Windows, Linux, or macOS; the app detects the OS with `RuntimeInformation` in `Stardrop/Utilities/Pathing.cs`, `Stardrop/Utilities/External/SMAPI.cs`, and `Stardrop/Utilities/External/GitHub.cs`
- A Stardew Valley installation with SMAPI is required for runtime use (paths are discovered or configured through `Pathing`)

**Production / Distribution:**
- Self-contained single-file publishes built in CI (`.github/workflows/package.yml`, `.github/workflows/build.yml`):
  - `win-x64`, `win-arm64` (Windows)
  - `osx-x64`, `osx-arm64` (macOS, packaged as `Stardrop.app`, with `Stardrop/Assets/Info.plist` and `Stardrop/Assets/Stardrop.icns`)
  - `linux-x64`, `linux-arm64` (Linux, launcher `Stardrop/Assets/Stardrop.sh`)
- Release artifacts uploaded to GitHub Releases (`softprops/action-gh-release@v2` in `.github/workflows/package-and-release.yml`) and to Nexus Mods (`Nexus-Mods/upload-action@main` in `.github/workflows/nexus-mods-upload.yml`, `.github/workflows/package-and-upload.yml`)
- Runner images: `ubuntu-latest` for most jobs, `macos-latest` for macOS builds

---

*Stack analysis: 2026-12-21*
