---
last_mapped_commit: 9c5e145bf55af07cd735cfadbc65c5aa5309fef4
last_mapped_at: 2026-12-21
---
# Coding Conventions

**Analysis Date:** 2026-12-21

## Naming Patterns

**Files:**
- One public type per file, file named after the type: `Stardrop/Models/Mod.cs`, `Stardrop/Utilities/Internal/EnumParser.cs`
- Views come in pairs: `Stardrop/Views/SettingsWindow.axaml` + `Stardrop/Views/SettingsWindow.axaml.cs`; ViewModels live separately in `Stardrop/ViewModels/SettingsWindowViewModel.cs`
- Exception: `Stardrop/Views/MainWindowCollections.cs` is a partial class fragment of `MainWindow` (no `.axaml` pair)
- Partial classes split large types by feature (e.g. `NexusClient` in `Stardrop/Utilities/External/NexusClient.cs` and `Stardrop/Utilities/External/NexusClientCollections.cs`)

**Types:**
- PascalCase for classes, records, enums, interfaces. Interfaces use the `I` prefix when they exist (e.g. `IModConfigService` on the `claude-refactor` branch, see Testing doc)
- Enums: PascalCase type and members, one enum per file under `Stardrop/Models/Data/Enums/`
- Data-only shapes sometimes use `record` (e.g. `PortableModData` in `Stardrop/Models/Mod.cs`); domain models use `class` implementing `INotifyPropertyChanged`
- DTOs for web/API payloads are grouped by source: `Stardrop/Models/Nexus/Web/`, `Stardrop/Models/Nexus/GraphQL/`, `Stardrop/Models/SMAPI/Web/`, `Stardrop/Models/SMAPI/` (manifest)

**Functions / methods:**
- PascalCase: `GetDescription`, `CreateClient`, `ValidateKey`, `GetModDetailsViaNXM` (`Stardrop/Utilities/External/NexusClient.cs`)
- The `Async` suffix is NOT consistently applied. Only a few async methods carry it; most async methods are named by their action (`CreateClient`, `ValidateKey`, `GetFile`). Do not assume the suffix; follow the nearby code.
- Extension methods are declared in static classes named by target and placed in `Stardrop/Utilities/Extension/` or `Stardrop/Utilities/Internal/` (e.g. `GetDescription(this Enum? value)` in `Stardrop/Utilities/Internal/EnumParser.cs`)

**Variables and fields:**
- Private instance fields use a leading underscore and camelCase: `_modPathGrouping`, `_dragOverColor`, `_client`, `_applicationVersion` (about 160 occurrences across ViewModels, models, and utilities). No private field in the codebase omits the underscore.
- Private auto-properties in ViewModels are also used without an underscore: `private string ChromeHint { get; set; } = "NoChrome";` (`Stardrop/ViewModels/MainWindowViewModel.cs`). Follow the surrounding class.
- Public and internal static state is PascalCase: `Program.helper`, `Program.settings`, `Program.translation` in `Stardrop/Program.cs` are the exception and are camelCase `internal static` fields. Keep the existing names when touching them.
- Constants and readonly statics: `internal static readonly string defaultProfileName` (camelCase) in `Stardrop/Program.cs`. Mixed style; match the file.
- Local variables: camelCase, with `var` used heavily (about 640 `var` declarations) but explicit types appear when the type is not obvious from the right-hand side (`Mod? mod = ...`, `FieldInfo? field = ...`).

## Code Style

**Language features:**
- Target framework `net8.0` with `<Nullable>enable</Nullable>` (`Stardrop/Stardrop.csproj`). Nullable annotations are used throughout: `string?`, `ModFile?`, `NexusClient?`.
- Null checks use pattern matching: `is null`, `is not null` (about 400 occurrences) rather than `== null`. Write `if (x is null)` and `if (x is not null)`.
- Null-forgiving `!` appears sparingly (about 25 uses); prefer a guard or `?? string.Empty`.
- Two namespace styles coexist. Most files use block-scoped `namespace Stardrop.X { ... }` (about 100 files). Only two files use file-scoped `namespace X;` (`Stardrop/Views/DownloadPanel.axaml.cs` and `Stardrop/Views/BaseWindow.axaml.cs`). For new files, use the block style to match the majority.
- String building: interpolated strings (`$"..."`, about 370 uses) are the default. `String.Format` appears in older code; do not introduce it in new code.

**Formatting:**
- No `.editorconfig`, `.prettierrc`, or `.globalconfig` is present at the repo root or in `Stardrop/`. Formatting is by convention, not tooling.
- Braces: Allman style (opening brace on its own line) for classes, methods, and control blocks in C# (e.g. `Stardrop/Utilities/Internal/EnumParser.cs`, `Stardrop/Utilities/External/NexusClient.cs`). Keep it.
- Indentation: 4 spaces in `.cs` files. XAML (`.axaml`) files use tabs in some views (e.g. `Stardrop/Views/SettingsWindow.axaml`, about 14 `.axaml` files) and spaces in others. Match the file being edited.
- Files start with a UTF-8 BOM in many cases (e.g. `Stardrop/Utilities/Internal/EnumParser.cs`). Preserve it when editing; do not strip it.
- Blank line between members; `using` directives at the top, alphabetically sorted, `System.*` mixed in with other namespaces (not grouped separately).

**Linting:**
- No analyzer ruleset or `Directory.Build.props` is checked in. Warnings are the default compiler warnings with nullable enabled.

## Import Organization

**Order:**
1. Third-party / framework namespaces alphabetically (`Avalonia.*`, `ReactiveUI`, `SharpCompress.*`, `Json.More`)
2. `Stardrop.*` project namespaces (`Stardrop.Models`, `Stardrop.Utilities.Internal`)
3. `System.*` namespaces, alphabetically (see `Stardrop/ViewModels/MainWindowViewModel.cs`, which lists `Avalonia.*` first, then `ReactiveUI`, then `Stardrop.*`, then `System.*`)

**Path Aliases:**
- None. Use full namespaces; no `using` aliases are standard.

## Error Handling

**Pattern:** catch broadly, log, and return a sentinel (`null`, `false`) rather than propagating. This is the dominant style in `Stardrop/Utilities/External/NexusClient.cs`:
```csharp
try
{
    // HTTP call and parse
}
catch (Exception ex)
{
    Program.helper.Log($"Failed to validate user's API key for Nexus Mods: {ex}", Helper.Status.Alert);
    return false; // or null
}
```
- Log severity uses `Helper.Status.Alert` for caught exceptions and `Helper.Status.Debug` (the default) for diagnostic traces.
- Non-success HTTP responses are logged with status code and reason phrase, then the response body is logged on a separate `Log` call, guarded by null checks on `response`:
  `Program.helper.Log($"Call to Nexus Mods failed. HTTP status code: {response.StatusCode}, {response.ReasonPhrase}");`
- Parsing of user-supplied values uses `TryParse`-style guards and logs on failure (e.g. `Program.helper.Log($"Unable to parse given target version {version}");`).
- New code should follow the same shape: log with context (ids, file names), then return `null` / `false` or a result type from `Stardrop/Models/Nexus/Web/NexusConnectionResult.cs`-style records. Do not swallow exceptions silently.

## Logging

**Framework:** Custom `Helper` class in `Stardrop/Utilities/Helper.cs`, accessed as the global `Program.helper` (`internal static Helper helper` in `Stardrop/Program.cs`). It writes to a log file (`log.txt` by default).

**Levels:** `Helper.Status` enum: `Debug`, `Alert`, `Warning`, `Info`.

**Patterns:**
- Call as `Program.helper.Log(message, Helper.Status.X)`. The overload taking `object` also exists.
- Messages are plain-English sentences, often with the offending value appended in interpolation. Include the mod id, file id, or path when known.
- Include the full exception (`{ex}`) in the message for caught exceptions.
- Raw response bodies are logged at Debug level on failure. Be aware this can include API data; do not log API keys or tokens (see `Stardrop/Utilities/SimpleObscure.cs` for the existing obfuscation helper).
- Tests replace the logger via the `ILogger` interface (`Stardrop/Utilities/ILogger.cs` on the `claude-refactor` branch; see TESTING.md).

## Comments

**When to comment:**
- Explain non-obvious intent or external sources. Example: `// Shamelessly copied from: https://stackoverflow.com/...` above `GetDescription` in `Stardrop/Utilities/Internal/EnumParser.cs`.
- Mark incomplete work with `// TODO:` followed by a description (6 TODO/FIXME/HACK markers total). Examples: `// TODO refactor this to use async` in `Stardrop/Utilities/External/NexusClient.cs` and in `Stardrop/ViewModels/MainWindowViewModel.cs`.
- Section headers in long files use `// ── Name ──` banners in the tests and `#region`-free grouping elsewhere.

**JSDoc/TSDoc (XML docs):**
- XML `/// <summary>` docs are used sparingly, mainly on test helpers and fakes (e.g. `Stardrop/Utilities/ILogger.cs` / `Stardrop.Tests/Fakes/NullLogger.cs` on `claude-refactor`). Do not add XML docs to every member; add them on public API surfaces that other code depends on.

## Function Design

**Size:** Large orchestration methods are common in ViewModels (`Stardrop/ViewModels/MainWindowViewModel.cs` is over 3,000 lines in the working tree). For new logic, extract helpers into `Stardrop/Utilities/Internal/` rather than growing ViewModels further.

**Parameters:** Explicit typed parameters. Optional parameters use defaults (`Helper(string fileName = "log", string fileExtension = ".txt", string? path = null)`). Caller info attributes are used by the logger: `Log(string message, Helper.Status status = Helper.Status.Debug, string caller = "", int line = 0, string path = "")`.

**Return values:** `Task<T?>` for async operations that can fail (`Task<ModDetails?> GetModDetailsViaNXM`, `Task<NexusClient?> CreateClient`). `bool` for validation. Return `null` rather than throwing for "not found" in Nexus/SMAPI web calls.

## Module Design

**Exports:** `public` for models and ViewModels, `internal` for implementation helpers (`internal static class EnumParser`, `internal class Helper`, `internal static Helper helper`). Keep new utilities `internal` unless they are used by the Views or tests.

**Barrel Files:** Not used. Import each namespace directly.

## MVVM and UI Conventions

**ViewModels:**
- Derive from `Stardrop/ViewModels/ViewModelBase.cs` (`public class ViewModelBase : ReactiveObject`). Use ReactiveUI for property change notification: `RaiseAndSetIfChanged` (about 60 uses) for properties.
- Commands are `ReactiveCommand<Unit, Unit>` created with `ReactiveCommand.Create(...)` in the constructor (`Stardrop/ViewModels/ModDownloadViewModel.cs`: `CancelCommand = ReactiveCommand.Create(Cancel);`). Expose them as `public ... { get; }` properties suffixed `Command`.
- `Mod` (`Stardrop/Models/Mod.cs`) implements `INotifyPropertyChanged` manually; do not mix styles in the same class.

**Views:**
- Code-behind is minimal. Views are `Window`/`UserControl` subclasses with `InitializeComponent()` in the constructor. Wiring logic goes in the ViewModel.
- `Stardrop/ViewLocator.cs` maps ViewModel to View by name convention (`XViewModel` -> `XView`). Name new ViewModels and Views in that pattern.

**Localization:**
- All user-facing strings go through the i18n system: XAML uses `{i18n:Translate ui.window.settings.name}` (`Stardrop/Utilities/Extension/TranslateExtension.cs`), and C# uses `Translation` (`Stardrop/Utilities/Translation.cs`). Keys live in `Stardrop/i18n/default.json` and are mirrored in the other `Stardrop/i18n/*.json` locales. Add new keys to `default.json` first.
- Keys are dotted, lowercase, snake_case segments: `ui.settings_window.labels.smapi_path`.

**Serialization:**
- `System.Text.Json` with `[JsonPropertyName]` / `[JsonIgnore]` attributes on DTOs (about 85 uses). Custom converters live in `Stardrop/Models/SMAPI/Converters/` and `Stardrop/Models/Nexus/Converters/` (e.g. `FlexibleEnumConverter`, `FlexibleNumberConverter`, `BooleanConverter`).
- Enum display text uses `[Description]` plus the `GetDescription()` extension (`Stardrop/Utilities/Internal/EnumParser.cs`).

## Adding New Code: Checklist

- Match block-scoped namespaces and Allman braces in `.cs` files; keep the UTF-8 BOM if the file has one.
- Use `_camelCase` for new private fields; use `is null` / `is not null`.
- Log via `Program.helper.Log(...)` with a `Helper.Status`; return `null`/`false` on failure.
- Route UI strings through `Translation`/`{i18n:Translate}` and add keys to `Stardrop/i18n/default.json`.
- Put new non-UI logic in `Stardrop/Utilities/Internal/` as `internal` types so it can be unit-tested (see TESTING.md).

---

*Convention analysis: 2026-12-21*
