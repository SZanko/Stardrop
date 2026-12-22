# Pitfalls Research

**Domain:** Retrofitting tests, service extraction, null-minimization and a CI coverage gate onto an existing C#/.NET 8 + Avalonia 0.10.22 + ReactiveUI 13 desktop app (Stardrop)
**Researched:** 2026-12-21
**Confidence:** HIGH for findings marked VERIFIED (reproduced in a scratch copy of this repo with a real xUnit project); MEDIUM for findings backed by docs or web sources; LOW where flagged.

## How to read this file

- **VERIFIED** means I added a throwaway `Stardrop.Tests` project (xUnit 2.9.2, Microsoft.NET.Test.Sdk 17.11.1, coverlet.collector 6.0.2 and 6.0.4) to a copy of the repo in a scratch directory and observed the behaviour. The repo itself was not modified.
- Phase names below are **suggested labels**. The roadmapper should map them to real phases:
  - **P-FOUNDATION**: test project, solution, `InternalsVisibleTo`, runner choice, first CI test job.
  - **P-CHARACTERIZE**: characterization tests for the pure utilities (`Pathing`, `ManifestParser`, NXM parsing, `EnumParser`, converters, `JsonTools`, version comparison).
  - **P-SEAMS**: injectable seams (logger, settings, paths, `HttpClient`, scheduler, process launcher, clock, dialogs).
  - **P-EXTRACT**: moving logic out of `MainWindow.axaml.cs`, `MainWindowCollections.cs` and `MainWindowViewModel.cs`.
  - **P-NULL**: nullable-reference cleanup and Try-pattern conversion.
  - **P-VM-HTTP**: view-model tests and mocked-HTTP client tests.
  - **P-CI-GATE**: coverage collection, threshold, workflow wiring.

## Verified facts about this repo (read these first)

| # | Observation | Consequence |
|---|-------------|-------------|
| V1 | A `net8.0` xUnit project referencing `Stardrop.csproj` (WinExe, `PublishSingleFile`, `AppendTargetFrameworkToOutputPath=false`) **builds and restores fine** on Linux. The app's own build output lands in `Stardrop/bin/Debug/` and is copied next to the test dll. | The WinExe/single-file worry is real only in the narrow cases in Pitfall 3. A plain `ProjectReference` works. |
| V2 | The first compile of that test project failed with CS0117/CS0122: `Pathing.SetHomePath`, `Pathing.GetLogFolderPath` and the `Program` class are `internal`, and there is **no `InternalsVisibleTo`** anywhere in the repo. | Pitfall 2. |
| V3 | The dev machine has **only the .NET 10 runtime** (`dotnet --list-runtimes` shows `Microsoft.NETCore.App 10.0.15`). `dotnet test` on a `net8.0` test project aborts with "You must install or update .NET to run this application ... Framework 'Microsoft.NETCore.App', version '8.0.0'". With `DOTNET_ROLL_FORWARD=Major` it runs. | Pitfall 1. Tests cannot be run locally or from Rider on this machine without a fix. |
| V4 | With `InternalsVisibleTo` added, touching `Program.settings` from a test works (the static initializer of `Program`, including `new AssetLoader()` and `SemVersion.Parse(...)`, runs fine). `Program.helper` is **null**. The repo has ~675 `Program.helper` / `Program.settings` / `Program.translation` references in 33 files. | Pitfall 4. Any test that reaches a code path calling `Program.helper.Log(...)` throws `NullReferenceException`. |
| V5 | `Pathing.defaultHomePath` is null until `SetHomePath` is called; `Pathing.GetSettingsPath()` then throws `ArgumentNullException`. | Pitfalls 4 and 5. |
| V6 | `Dispatcher.UIThread.Post(...)` in a test host **silently never runs** the action; `Dispatcher.UIThread.InvokeAsync(...)` **never completes** (hangs until a timeout). | Pitfall 6. `ProfileEditorViewModel.cs:105` uses `Dispatcher.UIThread.Post`. |
| V7 | `JsonSerializer.Deserialize<Settings>("{\"Theme\":\"Dark\"}")` returns an object whose `SMAPIFolderPath`, `Language` and `NexusDetails` are **null** even though `<Nullable>enable</Nullable>` is on. `Deserialize<Settings>("null")` returns **null**, and `Program.cs:109` assigns that straight into `Program.settings`. | Pitfall 8. |
| V8 | Coverlet on a trivial test run reported **one module `Stardrop` with 11,674 valid lines, 353 classes, including every `Views/*.axaml.cs`, `App.axaml.cs` and compiler-generated closure classes.** | Pitfall 10. A 60 percent gate on the raw module is unreachable. |
| V9 | In the same experiment (net8 target, roll-forward onto the .NET 10 runtime, coverlet.collector 6.0.2 **and** 6.0.4), the Cobertura report showed **`lines-covered="0"` although 3 tests that execute `Pathing` code passed.** The cause was not isolated (probably the net8-on-net10 roll-forward in the testhost). | Pitfall 10: a coverage step can be green-looking and measure nothing. Add a sanity assertion and prove the gate on a real net8 runtime in CI first. |
| V10 | The current app build emits ~228 compiler warnings: roughly 103 CS8618 (uninitialized non-nullable), 34 CS8602, 23 CS8600, 19 CS8604, 7 CS4014 (un-awaited async calls), 5 CS8603, 4 CA1416 (Windows-only API on all platforms), 4 CS0618 (obsolete `IgnoreNullValues`). `<Nullable>enable</Nullable>` is on, so this is the real baseline. | Pitfall 9. |
| V11 | `Program.settings` is **reassigned**: `Program.cs:109/113` (load/reset) and `SettingsWindow.axaml.cs:313` (`Program.settings = _oldSettings` on cancel). `Nexus.Client` is replaced on login/logout and raises `ClientChanged`. | Pitfall 12: a service that captures the `Settings` instance or `NexusClient` in its constructor goes stale. |
| V12 | `.gitignore` ignores `bin/`, `obj/`, `*.coverage`, `TestResult.xml` but **not** `TestResults/` or `coverage.cobertura.xml`. `Stardrop.Tests/` currently contains stale gitignored `bin/` + `obj/` (with an old `project.assets.json`). | Pitfall 14. |

## Critical Pitfalls

### Pitfall 1: Test project targets net8.0 but the dev machine only has the .NET 10 runtime

**What goes wrong:** Rider and `dotnet test` fail with "You must install or update .NET to run this application" (VERIFIED, V3). Developer concludes "Rider test discovery is broken" or silently switches the test project to `net10.0`, which then diverges from CI (`8.0.x`) and from the app target.
**Why it happens:** The SDK is backward compatible for *building* `net8.0` (the app builds fine with SDK 10.0.404), but the *testhost* needs the matching shared runtime unless roll-forward is configured. CI installs `8.0.x` so CI never shows the problem.
**Consequences:** Local runs differ from CI; people add `DOTNET_ROLL_FORWARD=Major` to their shell only, so Rider and the terminal behave differently; analyzers/compiler differences between SDK 10 and SDK 8 cause "green locally, red in CI" nullable warnings (C# 14 vs C# 12 flow analysis).
**How to avoid:**
- Decide once and document it: either (a) install the .NET 8 runtime on dev machines, or (b) set `<RollForward>Major</RollForward>` in `Stardrop.Tests.csproj` only (never in the app csproj; the release artifacts are self-contained so it does not matter there). Confidence MEDIUM that the csproj property is honoured by the testhost in Rider; verify in P-FOUNDATION.
- Add a `global.json` pinning an 8.0.x SDK with `rollForward: latestFeature` (there is none today) **or** consciously accept SDK drift, but then run the same compiler in CI as locally.
- Keep `TargetFramework` `net8.0` in the test project (matches the Constraints in PROJECT.md).
**Warning signs:** Rider shows tests as "Inconclusive / not run"; `dotnet test` says "testhost.dll ... Framework 8.0.0 not found".
**Phase to address:** P-FOUNDATION (first task, before any test is written).

---

### Pitfall 2: Everything worth testing is `internal`, and tests are "fixed" by making it `public`

**What goes wrong:** `Program`, `Helper`, `Translation`, most `Pathing` members and many utilities are `internal` (VERIFIED, V2). The quick fix is to flip them to `public`, which widens the API surface of an app assembly for no reason and makes the Avalonia/XAML-facing types look like a library.
**How to avoid:** One line in `Stardrop.csproj`: `<ItemGroup><InternalsVisibleTo Include="Stardrop.Tests" /></ItemGroup>` (SDK 5+ supports the item). Do not change accessibility to satisfy tests. Newly extracted services should be `internal` + interfaces at boundaries.
**Warning signs:** PRs whose diff is mostly `internal` -> `public`.
**Phase to address:** P-FOUNDATION.

---

### Pitfall 3: Test project / CI leaks `RuntimeIdentifier`, `SelfContained` or `PublishSingleFile` into the test build

**What goes wrong:** A plain `ProjectReference` to the app works (VERIFIED, V1). It breaks in these specific ways:
1. A global `-r linux-x64` / `--self-contained` on the **command line** is applied to the test project *and* the referenced app. If the test project is an `Exe` (xUnit v3 requires `OutputType=Exe`) and its `SelfContained` differs from the referenced exe, the SDK raises NETSDK1031 (exe-referencing-exe self-contained mismatch). Source: [Microsoft Learn: referencing an executable generates error](https://learn.microsoft.com/en-us/dotnet/core/compatibility/sdk/5.0/referencing-executable-generates-error), [dotnet/sdk#10566](https://github.com/dotnet/sdk/issues/10566).
2. Someone points `dotnet publish` (as in `package.yml`: `--runtime osx-arm64 --self-contained`) at a solution or folder that now also contains the test project, publishing/single-filing the tests.
3. The existing csproj sets `PublishSingleFile` and `IncludeNativeLibrariesForSelfExtract` unconditionally (twice). They are inert for `build`/`test`, but any `dotnet test --no-build` after a publish step into the same `bin` folder uses a different layout.
**How to avoid:**
- Run tests only via `dotnet test Stardrop.Tests/Stardrop.Tests.csproj` with **no** `-r`, `--self-contained`, `--framework` flags. Keep the publish commands in `package.yml` pointed at `Stardrop` (the project dir), never at a solution.
- Use a plain `Microsoft.NET.Sdk` xUnit v2 library (not `Exe`) so the exe-to-exe check never fires (see Pitfall 13).
- Never test against published/single-file output. Coverage and tests run against the build output only.
- If NETSDK1031 appears, set `ValidateExecutableReferencesMatchSelfContained=false` on the test project rather than adding RIDs to it.
**Warning signs:** NETSDK1031/NETSDK1150 in CI logs; test output folder containing a `publish` layout.
**Phase to address:** P-FOUNDATION (project setup), P-CI-GATE (command lines).

---

### Pitfall 4: `Program.helper` (null), `Program.settings`, `Program.translation` make every service untestable, and tests "fix" it with a real `Helper`

**What goes wrong:** ~675 references to `Program.*` statics (VERIFIED, V4). Extracted services that still call `Program.helper.Log(...)` throw NRE in tests. The tempting workaround is `Program.helper = new Helper("log", ".txt", tempDir)` in a test constructor. `Helper`'s constructor **deletes a previous log file and registers a `DelimitedListTraceListener` on the global `Trace.Listeners`** (and `Trace.AutoFlush = true`). Doing this per test leaks one listener per test, writes to shared files, and breaks under parallel execution.
**Why it happens:** Logger, settings and translation are globals initialised in `Main`, not constructed.
**How to avoid:**
- First seam to introduce: a tiny `ILog`/logger interface with a no-op default and an adapter over `Helper`. Services take it by constructor. Tests pass a recording fake (and assert logs where behaviour is "log and swallow").
- Same for settings: services take a `Settings` (or `Func<Settings>`, see Pitfall 12) not `Program.settings`. Same for `Translation` (a `Func<string,string>` is enough).
- `Program.helper` stays as the production adapter; do not delete it in this milestone (no user-visible change).
- If an interim shim is unavoidable, one shared xUnit fixture sets `Program.helper` once for the assembly, and tests run non-parallel (Pitfall 5).
**Warning signs:** `NullReferenceException` at `Program.helper.Log`; test failures only when run together; a `log.txt` appearing in the test bin folder.
**Phase to address:** P-SEAMS (before P-EXTRACT; extraction without these seams just moves the NRE).

---

### Pitfall 5: Static state leaking between parallel xUnit tests (`Pathing`, `Program.settings`, `Nexus.Client`, `SMAPI.Process`, `Directory.SetCurrentDirectory`)

**What goes wrong:** `Pathing.defaultHomePath/defaultGamePath/defaultModPath`, `Program.settings`, `Nexus.Client`, `SMAPI.IsRunning/Process`, `ThemeManager._hasCheckedForDefaultsFile` are process-global. xUnit v2 runs **test classes (collections) in parallel**; two classes each calling `Pathing.SetHomePath(myTempDir)` race, and failures are intermittent and order-dependent. A static `RxApp.MainThreadScheduler` replacement (Pitfall 6) has the same problem.
**Consequences:** Flaky suite; developers respond with retries or `[assembly: CollectionBehavior(DisableTestParallelization = true)]` forever.
**How to avoid:**
- Real fix: `Pathing` becomes an instance (`IAppPaths`/`PathProvider` built from a root directory) that services receive; the static `Pathing` stays as a thin adapter over a default instance (matches the PROJECT.md decision). New tests construct their own instance rooted at a unique temp dir.
- Interim, until a given area is converted: put every test touching statics into one `[Collection("StaticState")]` (xUnit serialises within a collection) and reset in `Dispose` (`Pathing.defaultHomePath = null`, etc.). Do **not** disable parallelism globally "temporarily".
- Never let production code under test call `Directory.SetCurrentDirectory` (only `Program.Main` does; do not extract that).
- Add a test-assembly guard: a `[ModuleInitializer]`/fixture that fails fast if `Pathing.defaultHomePath` points outside `Path.GetTempPath()` (see Pitfall 15).
**Warning signs:** A test passes alone and fails in the full run; failures move when test order changes; `ArgumentNullException` from `Path.Combine` (V5).
**Phase to address:** P-SEAMS; interim collection guard in P-FOUNDATION.

---

### Pitfall 6: `Dispatcher.UIThread` and `RxApp.MainThreadScheduler` in code under test

**What goes wrong:** (VERIFIED, V6) `Dispatcher.UIThread.Post` never executes in a test host and `InvokeAsync` hangs forever (no Avalonia platform is initialised, and Avalonia 0.10 has no usable headless platform without the separate headless package, which is out of scope). `ProfileEditorViewModel.cs:105` posts to the dispatcher; `DownloadPanelViewModel.cs:33` and `ModDownloadViewModel.cs:83/104/139` use `RxApp.MainThreadScheduler` with `.Sample(500ms, ...)`.
ReactiveUI swaps `MainThreadScheduler` for a synchronous scheduler when it detects a unit-test runner, per the [ReactiveUI testing handbook](https://www.reactiveui.net/docs/handbook/testing) and the [`RxApp` API docs](https://www.reactiveui.net/api/reactiveui.rxapp) (docs say Immediate; an older source says `CurrentThreadScheduler`; behaviour varies by version, and the app is on ReactiveUI **13.2.10** (from `project.assets.json`), so confirm by experiment). Time-based operators (`Sample`, `Throttle`, `Delay`) on a synchronous scheduler either fire immediately, block the thread, or never tick, so the test passes for the wrong reason or hangs.
**How to avoid:**
- Inject `IScheduler` (UI) and, where needed, `IScheduler` (background) into view models/services; production passes `RxApp.MainThreadScheduler`/`AvaloniaScheduler.Instance`, tests pass `Microsoft.Reactive.Testing.TestScheduler` and advance time deterministically (`AdvanceBy`).
- Wrap `Dispatcher.UIThread.Post` behind a tiny `IUiDispatcher` (`Post(Action)`); the fake runs inline.
- Do **not** use `ReactiveUI.Testing`'s `TestScheduler.With(...)` in parallel tests: it replaces the *global* `RxApp` schedulers for the duration of the block (see Pitfall 5).
- Every test touching async/Rx work gets a hard timeout (`await task.WaitAsync(TimeSpan.FromSeconds(5))`); a hang must fail, not stall CI.
- Do not try to instantiate Avalonia `Window`/`Control` types in unit tests. Keep that out of scope per PROJECT.md.
**Warning signs:** Test runs "hang then get killed"; `Assert` on a value that is set inside `Post`; view-model tests asserting nothing about intermediate states.
**Phase to address:** P-SEAMS (inject), P-VM-HTTP (tests).

---

### Pitfall 7: Extracting from 3,670-line code-behind without characterization tests, so behaviour silently changes

**What goes wrong:** `MainWindow.axaml.cs` (3,673 lines), `MainWindowCollections.cs` (2,170 lines, a `partial class MainWindow`) and `MainWindowViewModel.cs` (1,571 lines) mix UI, I/O and Nexus calls. Moving code changes:
- **Ordering/timing**: `SetLockState`, `_nxmSentinelTimer_Tick`, `_lockSentinelTimer_Tick` and `ProfileComboBox_SelectionChanged` share mutable fields; CONCERNS.md notes ordering "is not enforced".
- **Fire-and-forget semantics**: 7 CS4014 sites (un-awaited calls) are currently "background"; making a service method `async Task` and awaiting it changes UI responsiveness.
- **Duplicate overloads** (`SaveProfileChanges_Click`, `Smapi_Click`, `AddMod_Click`) whose bodies have already drifted; "unifying" them picks one behaviour.
- **Log lines**: `Helper.Log` records `[CallerFilePath]`/`[CallerMemberName]`; moving code renames log sources. Users paste logs in issues (`validate-issue-logs.yml` only checks for a pastebin link, so no automation breaks, but triage habits do).
- **Dialogs mid-flow**: install/update flows `await` windows (`MessageWindow`, `WarningWindow`, `FlexibleOptionWindow`) in the middle of the logic; a service that takes a `Window` can never be unit-tested.
- **"Extraction" that is just a new `partial class`**: moving methods between partial files adds nothing testable (and inflates coverage-by-line only if it is later excluded).
**How to avoid:**
- Order: characterization test **first** (pins today's output, including odd cases), refactor second, bug fix third, each as separate commits ("pin", "extract", "fix"). PROJECT.md says "fix bugs as tests uncover them"; keep the fix commit separate and flip the pinned expectation in that commit so the diff shows the behaviour change deliberately.
- Start extraction from the **pure-logic leaves** (matching, planning, parsing, path decisions) and leave I/O+dialog orchestration last. Split "decide" (pure, returns a plan/result record) from "execute" (I/O) and "ask" (`IDialogService`/callbacks injected).
- Extract by cut-and-paste with a `git diff --color-moved` review; do not "improve" while moving.
- Golden-master tests for non-trivial pure outputs (`CollectionReferenceMatcher`, `CollectionUpdatePlan`, `JsonTools.Merge`, `ManifestParser`) using **real** manifests/collection JSON copied from fixtures, not invented samples.
- Only create an interface at a real boundary (FS, HTTP, process, clock, dialogs, settings). Interface-per-class with one implementation is noise.
- Resist a `MainWindowService` god class: name services by capability (`ModInstaller`, `UpdateChecker`, `CollectionPlanner`).
**Warning signs:** A "refactor" PR with test changes in the same commit; services with `Avalonia.*` using-statements; services whose constructor takes more than ~5 dependencies.
**Phase to address:** P-CHARACTERIZE then P-EXTRACT (strict ordering).

---

### Pitfall 8: System.Text.Json, nullable annotations and `settings.json` backward compatibility

**What goes wrong:**
- **Non-nullable does not mean non-null after deserialization** (VERIFIED, V7). On .NET 8, `System.Text.Json` neither enforces nullable annotations nor rejects a missing property; `RespectNullableAnnotations` only arrives with .NET 9 ([Microsoft Learn: nullable annotations](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/nullable-annotations)). A property declared `string Language { get; set; } = string.Empty;` still ends up **null** if the JSON contains `"Language": null`, and keeps its initializer only if the key is absent. Code that then drops its `is null` guard crashes at runtime with no compiler warning.
- **`required`/`[JsonRequired]` breaks old files.** Marking a new or "cleaned" property `required` makes deserialization throw `JsonException` when an older `Settings.json`/profile/cache file lacks it ([required properties](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/required-properties)). `Program.cs:111` catches `JsonException` and **resets all settings to defaults** (and logs it). That is user data loss triggered by a type annotation.
- **Literal `null` file content** deserializes to `null`, assigned straight to `Program.settings` (`Program.cs:109`).
- **Option drift when consolidating**: the codebase builds `JsonSerializerOptions` inline ~10 different ways (`AllowTrailingCommas` for settings; `PropertyNameCaseInsensitive` for SMAPI/Nexus; `ReadCommentHandling.Skip` for i18n; `IgnoreNullValues` for the SMAPI request). Replacing them with one shared static options object changes case-sensitivity, trailing-comma tolerance and null emission. Settings property names are serialized verbatim (no naming policy), so **renaming a C# property during cleanup renames the persisted JSON key**. `IgnoreNullValues` is obsolete (CS0618); its replacement `DefaultIgnoreCondition = WhenWritingNull` is equivalent, but `WhenWritingDefault` is not.
- Custom converters (`FlexibleEnumConverter`, `FlexibleNumberConverter`, `BooleanConverter*`, `ModKeyConverter`, `ModReference` converter) encode API quirks. Returning `null`/default from them for a non-null member is a hidden source of null.
**How to avoid:**
- Treat every persisted model (`Settings`, `Profile`, `ProfileExternal`, `CollectionInstall`, caches) as a **wire contract**: `[JsonPropertyName("...")]` pins the key, and a test deserializes real fixture files from **past releases** (keep `Settings.json` samples from v1.x, files with missing keys, extra keys, trailing commas, explicit nulls, BOM, CRLF) and asserts the resulting object has no unexpected nulls.
- Defensive normalization after deserialize: `settings = Deserialize(...) ?? new Settings()`, then a `Normalize()`/OnDeserialized step that replaces nulls with defaults. This is the place for "non-null defaults", not the property type alone.
- Do not use `required` on persisted models. Use property initializers (`= string.Empty`, `= new()`) plus normalization. Reserve `required` for in-memory-only DTOs.
- Keep a single named place for each options instance, but **per call-site family** (settings options, API options), preserving today's exact flags. Round-trip test each.
- Do not rename serialized properties; if a rename is truly desired, add `[JsonPropertyName]` with the old name.
**Warning signs:** Users report "my settings reset after update" (log line "Reset the settings.json file as it was unreadable"); new `required` keywords; a diff touching `Settings.cs` without a fixture test.
**Phase to address:** P-CHARACTERIZE (fixtures + round-trip tests *before* P-NULL touches the models).

---

### Pitfall 9: Null minimization done mechanically (suppressions, wrong "empty" defaults, lost domain states)

**What goes wrong:** Baseline is ~228 warnings, dominated by CS8618 on models (V10). Typical wrong moves:
1. **`null!` / `default!` / `= null!` everywhere.** The warning count hits zero, the runtime nulls (Pitfall 8) are still there, and the gate you wanted ("null is the exception") is cosmetic. `NexusClient.cs:113` already has `_settings = null!`.
2. **Turning a meaningful null into an empty object.** `Settings.NexusDetails == null` means "not logged in"; `Nexus.GetCachedKey` checks `Program.settings.NexusDetails?.Key is null`. `new NexusUser()` makes `NexusDetails is not null` true and flips branches. Similarly `Language` null falls back to `CurrentCulture` (`Program.cs`), `LastSelectedProfileName` null vs `"Default"`, `ModFolderPath` null vs empty (`String.IsNullOrEmpty` tolerates both, `is null` does not). Before changing a type, grep every `is null`, `== null`, `?.`, `??` and `is not null` use of that member.
3. **UI-visible changes via bindings.** ReactiveUI `RaiseAndSetIfChanged` with a different initial value changes whether the first assignment raises a change notification; Avalonia `ComboBox.SelectedItem`/`SelectedIndex`, `IsVisible` converters and watermarks behave differently for `null` vs `""`/`new()`. PROJECT.md forbids user-visible change.
4. **Replacing `T?` returns with exceptions.** `ModFile?`/`ModDetails?` lookups returning null are *expected* "not found" outcomes. Converting to throw breaks flows that rely on the null. Use `bool TryGet(..., [NotNullWhen(true)] out T value)` or a small purpose-built result record, not a generic `Result<T>` framework (scope creep).
5. **Large-bang enablement of warnings-as-errors** while 228 warnings exist, or `TreatWarningsAsErrors` + SDK drift (Pitfall 1): a newer compiler in CI or locally reports new warnings and the build "breaks on its own".
6. **Cleaning the same file twice** because null cleanup and extraction are separate phases.
**How to avoid:**
- Rule: nulls represent absence only where the domain says so; document these (`NexusDetails`, "no profile selected", "no update available") in a short list in the plan, and make them `T?` deliberately.
- Make new/extracted code null-clean **at extraction time** (new files are `#nullable enable` with zero warnings), and clean models *before* the code that consumes them. Do not run a repo-wide sweep.
- Ratchet, do not flip: record the warning count, fail CI only if it **increases** (or treat only `CS8600-CS8605,CS8618` in new/changed files as errors via per-directory `.editorconfig` `dotnet_diagnostic.CS8618.severity = error`), and finish with `WarningsAsErrors=nullable` when the count is zero.
- Write a failing-then-passing test for each domain-null decision, and run the old behaviour (Pitfall 7) through it.
- CS4014 (un-awaited calls) are not nullability, but they appear in the same sweep; decide each deliberately.
**Warning signs:** `!` count rising in the diff; models gaining `new()` defaults for object-typed members that used to be null; new `NullReferenceException` reports for settings paths.
**Phase to address:** P-NULL (after P-CHARACTERIZE fixtures exist; interleaved with P-EXTRACT for files that move).

---

### Pitfall 10: The 60 percent coverage gate measures the wrong thing (or nothing)

**What goes wrong:**
- **Wrong denominator (VERIFIED, V8).** Everything lives in one assembly: 11,674 lines including `MainWindow.axaml.cs`, all `Views/*`, `App.axaml.cs`, closure classes, and Program. 60 percent of that is not reachable with unit tests per PROJECT.md scope (no UI tests). Teams then respond by excluding "everything hard", which makes the gate pass vacuously.
- **Collecting but not enforcing.** `coverlet.collector` (the default in the xUnit template, used with `--collect:"XPlat Code Coverage"`) **cannot enforce a threshold**; the threshold is a `coverlet.msbuild` feature (`/p:Threshold=60 /p:ThresholdType=line`) ([coverlet issue #1205](https://github.com/coverlet-coverage/coverlet/issues/1205), [MSBuild integration docs](https://github.com/tonerdo/coverlet/blob/master/Documentation/MSBuildIntegration.md)). A step that only collects is green forever.
- **Threshold scope.** coverlet.msbuild applies the threshold per module by default, and `ThresholdStat` (`minimum`/`average`/`total`) changes the result; the *module* is the whole Stardrop assembly.
- **Zero hits (VERIFIED, V9).** Tests passed, instrumentation found 11,674 lines, `lines-covered="0"`. A gate computed on `line-rate` would fail loudly, but a gate built from a filtered report with an empty set of lines (`0/0`) can pass or divide-by-zero. A mis-scoped include filter is the "excludes everything" case.
- **Test-count gaming.** Smoke tests that call a method without asserting raise line coverage without protecting behaviour.
**How to avoid:**
- Define the gated scope **explicitly and committed in-repo** (a `coverlet.runsettings` or `Directory.Build.props`), not in the CI YAML only, so Rider/local runs and CI agree. Suggested scope: include `Stardrop.Models.*`, `Stardrop.Utilities.*`, new `Stardrop.Services.*`, `Stardrop.ViewModels.*`; exclude `Stardrop.Views.*`, `Stardrop.App`, `Stardrop.Program`, `Stardrop.Converters`, `*.axaml.cs`, `[GeneratedCode]`/`[CompilerGenerated]` (use `ExcludeByAttribute`, plus `ExcludeByFile` for `**/Views/**`). The statement "60 percent on tested code" in PROJECT.md must be translated into this file list on day one.
- Enforce with `coverlet.msbuild` (or parse the Cobertura file with a tiny script/ReportGenerator `-reporttypes:TextSummary`) and add **sanity assertions**: `lines-valid > N` (so an include filter cannot become empty) and `lines-covered > 0`.
- Ratchet from the measured baseline upwards rather than starting the gate at 60 on day one; the gate only becomes 60 when the denominator is stable. Pick one engine (coverlet) and do not mix with `Microsoft.CodeCoverage` in the same run.
- Review `[ExcludeFromCodeCoverage]` additions in PRs; require a reason comment.
- Prove the pipeline on a real net8 runtime (CI) before trusting any local number (V9).
**Warning signs:** CI coverage step passes with a 5-line test suite; report shows a single `Stardrop` package with tens of thousands of lines; `ExcludeFromCodeCoverage` appearing on large classes.
**Phase to address:** P-CI-GATE (design the scope early in P-FOUNDATION so extraction targets land inside the gated namespaces).

---

### Pitfall 11: CI workflow wiring: gate does not actually block packaging/release, or blocks the wrong things

**What goes wrong:** The workflows here are interlinked:
- `build.yml` triggers on `push: [stable]` and `pull_request` (opened/edited/reopened/synchronize), plus `workflow_call`. It does **not** run on pushes to `development` or `main`, which PROJECT.md asks for.
- `package-and-release.yml` calls `build.yml` as `verify-build` and `needs: [verify-build]` for packaging, release and Nexus upload; `version-build.yml` (tags) and `nightly-build.yml` (cron) call that. So tests placed in `build.yml` will automatically gate releases **and nightlies** (a flaky test or a coverage dip stops the nightly), but a *new* standalone test workflow will not.
- `package.yml` also triggers independently on `pull_request` (labeled etc.); `needs:` cannot cross workflow files, so "build/package jobs depend on tests passing" only holds for the `workflow_call` chain. On PRs only branch protection (required status checks) enforces it.
- `edited` on `pull_request` re-runs the whole pipeline on every title/description edit.
- `dotnet build "Stardrop"` / `dotnet restore "Stardrop"` target the project directory; a test step with a different path convention can restore twice or build the app twice.
**How to avoid:**
- Put the test + coverage job in `build.yml` (or a new reusable `test.yml` called from `build.yml`) so the existing `verify-build` dependency chain gates release. Add `development` and `main` to the `push` trigger deliberately. Decide whether nightly should be gated (recommended: yes, but surface failure clearly).
- Document that required status checks in branch protection are what gate PR-triggered `package.yml`.
- Add `concurrency` with `cancel-in-progress` for PR runs to save minutes; add `permissions: contents: read` to the test job.
- Use `dotnet test Stardrop.Tests/Stardrop.Tests.csproj --configuration Release` (matches publish config) after a single `restore`; upload `coverage.cobertura.xml` and the TRX as artifacts with `if: always()`.
- Pin any **new** third-party actions to a commit SHA (CONCERNS.md already flags `Nexus-Mods/upload-action@main`). `gh-actions-lock` is available.
- Do not require secrets in the test job (fork PRs get none); do not post coverage comments through a token that fork PRs lack.
**Warning signs:** Package job runs on a PR with failing tests; nightly build fails only because of a coverage dip; PR from a fork shows a red "missing secret" step.
**Phase to address:** P-CI-GATE.

---

### Pitfall 12: Constructor injection with captured statics goes stale (`Settings`, `NexusClient`)

**What goes wrong:** "Pass `Program.settings` into the service constructor" captures **the instance at construction time**. But `Program.settings` is reassigned: on load/reset (`Program.cs:109,113`) and on Settings-window cancel (`SettingsWindow.axaml.cs:313`: `Program.settings = _oldSettings`). `Nexus.Client` is replaced on login/logout and `ClientChanged` fires. A service built before the swap keeps reading the discarded object, so settings changes "don't take effect" until restart. Tests will not catch it because they construct a service and a settings object once.
**How to avoid:** Inject providers, not values, for anything reassigned: `Func<Settings>` / `ISettingsProvider`, `Func<NexusClient?>` / `INexusClientProvider`. Alternatively mutate the single `Settings` instance in place instead of replacing it (a behaviour change; avoid). Write one test per such dependency that swaps the instance after construction and asserts the service sees the new one.
**Warning signs:** Settings toggles not honoured until restart after Cancel/Save sequences; services with fields typed `Settings` or `NexusClient`.
**Phase to address:** P-SEAMS.

---

### Pitfall 13: Test framework/runner choice (xUnit v3 vs v2) and Rider discovery

**What goes wrong:** xUnit v3 test projects must be `OutputType=Exe` ([xUnit v3 migration guide](https://xunit.net/docs/getting-started/v3/migration)), which (a) makes the test project an exe that references the WinExe app (NETSDK1031 risk, Pitfall 3), (b) changes the runner model (Microsoft Testing Platform vs VSTest) and (c) changes the coverage story (xUnit docs now point at MTP-native coverage; users report coverlet/Sonar numbers dropping after the switch, see [SonarSource community thread](https://community.sonarsource.com/t/code-coverage-dropped-greatly-when-switch-to-xunit-v3/139585)). JetBrains fixed xUnit v3 issues in point releases (e.g. 2024.3.6 "Inconclusive: Test has not run", [JetBrains blog](https://blog.jetbrains.com/dotnet/2025/02/28/resharper-rider-2024-3-6/)), so Rider support is newer and version-dependent. Common v2 mistakes: missing `Microsoft.NET.Test.Sdk` or `xunit.runner.visualstudio` (Rider and `dotnet test` both discover nothing); an outdated Test SDK (observed warning with 17.11.1 on SDK 10: "VSTEST_ARTIFACTS_DIRECTORY ... outdated Microsoft.NET.Test.Sdk"); and stale discovery needing a rebuild.
**How to avoid:**
- **Recommendation: xUnit v2 (2.9.x) + `Microsoft.NET.Test.Sdk` (latest 17.x) + `xunit.runner.visualstudio` + `coverlet.collector`/`coverlet.msbuild`.** It is a plain library project, works with VSTest in Rider and `dotnet test`, and keeps the coverage tooling simple. Revisit v3 only after the gate is stable. Confidence MEDIUM (based on docs and community reports, not a Rider run on this machine).
- Add the test project to `Stardrop/Stardrop.sln` (PROJECT.md constraint; the sln today only contains the app and the test folder is a sibling `../Stardrop.Tests`). Rider needs the project in the open solution; verify by opening the solution fresh and running "Discover tests" after a clean rebuild.
- Do not add a `global.json` that opts into the MTP runner (.NET 10 SDK feature) unless you chose v3.
- Remove the stale `Stardrop.Tests/bin` and `obj` before creating the csproj (V12), or restore picks up an old `project.assets.json`.
- Avoid analyzers-off: keep `xunit.analyzers`, notably xUnit1031 ("do not use blocking task operations in test methods"), which exists because xUnit's sync context can deadlock `.Result`/`.Wait()` (relevant: `GitHub.cs` still has sync-over-async TODOs and `Program.cs:205` uses `.Result`).
**Warning signs:** Rider tests tree empty; `dotnet test` says "0 tests"; two different counts between Rider and CLI.
**Phase to address:** P-FOUNDATION.

---

### Pitfall 14: Test artifacts and stale build output pollute the repo and CI

**What goes wrong:** `TestResults/` and `coverage.cobertura.xml` are not in `.gitignore` (V12), so `dotnet test --collect` drops files that get committed. Stale `Stardrop.Tests/bin|obj` content can poison restore. Fixture files not marked `CopyToOutputDirectory` are not found at test time (tests that "work in Rider" because of working directory, fail in CI); CRLF/BOM differences between Windows and Linux checkouts alter fixture bytes (`.gitattributes` has `* text=auto`, so JSON fixtures are normalized unless marked binary/`eol=lf`).
**How to avoid:** Add `TestResults/`, `coverage*.xml`, `*.cobertura.xml`, `coveragereport/` to `.gitignore` in P-FOUNDATION; delete the stale dirs; load fixtures via `AppContext.BaseDirectory` with `<None Include="Fixtures\**" CopyToOutputDirectory="PreserveNewest" />`; for byte-exact fixtures add `.gitattributes` entries (`Stardrop.Tests/Fixtures/** -text` or `eol=lf`).
**Phase to address:** P-FOUNDATION.

---

### Pitfall 15: Flaky or dangerous temp-directory / file-system tests

**What goes wrong:** Tests share `Path.GetTempPath()/Stardrop`, reuse fixed names, or forget cleanup; parallel classes collide. More dangerous: services that **move/delete/overwrite** (mod uninstall, update copy, `entry.WriteToFile(... Overwrite = true)`, `Directory.Delete(recursive)`) operate on whatever `Pathing` returns. If a test forgets to override a path (or an unset static from an earlier test lingers), it can act on a real `~/.config/Stardrop/Data` or the developer's actual Stardew mods folder. Other flake sources: `Links.json` opened with `FileShare.None` and polled every 500 ms (`Program.cs`), Windows file locks on delete (antivirus/indexer), Linux permission differences, tests relying on the current directory (`Program.Main` calls `Directory.SetCurrentDirectory`; test hosts do not), `Thread.Sleep`-based waits.
**How to avoid:**
- One base class/fixture: `Path.Combine(Path.GetTempPath(), "stardrop-tests", Guid.NewGuid().ToString("N"))`, created in the constructor, deleted in `Dispose` with a retry-and-swallow. Never share a root across tests.
- A guard that asserts every path handed to a destructive service starts with the temp root (and a test-only `IFileSystem`/`DeleteGuard` for risky services). Make the default `Pathing` unset in tests (V5 already throws), so forgetting to set it fails loudly rather than touching real data.
- Use `System.IO.Abstractions` only if a service needs it; for most this app's code, a real temp dir is simpler and exercises real behaviour (case sensitivity, separators).
- Replace waits with awaited signals/`TaskCompletionSource` plus timeouts; test the NXM link-file queue by extracting the read/write/merge logic from the 500 ms polling loop and testing it with the file unlocked and locked.
- Run the suite twice and in random order locally before merging a new FS test group (xUnit v2 does not randomise by default; `[assembly: TestCollectionOrderer]`/ `-parallel` toggles help).
**Warning signs:** Intermittent `IOException: file in use`; temp dirs accumulating; any test that references `Environment.SpecialFolder.*`.
**Phase to address:** P-FOUNDATION (base fixture), P-SEAMS/P-EXTRACT (guards on destructive services).

---

### Pitfall 16: Mocking `HttpClient` incorrectly, and a shared client that leaks the Nexus API key

**What goes wrong:**
- `HttpClient` cannot be mocked directly (non-virtual `SendAsync`); the working seam is a fake `HttpMessageHandler`. Common mistakes: Moq `Protected().Setup("SendAsync", ...)` with string names (fragile); returning the **same `HttpResponseMessage` instance** for multiple calls (its content stream is consumed on first read, so the second call sees an empty body); not asserting the outgoing request; handlers that ignore the URL.
- Several call sites use **absolute URLs** (`https://smapi.io/api/v3.0/mods` in `SMAPI.cs`; GitHub URLs in `GitHub.cs`), so setting `BaseAddress` in a test is ignored; the handler must match on the full `RequestUri`.
- `new HttpClient()` per call (GitHub x4, SMAPI, Nexus) blocks injection. The CONCERNS.md fix "use a single shared `HttpClient`" is a **security trap here**: `Nexus.CreateClient` adds `apiKey` to `DefaultRequestHeaders`. If one shared client is used for Nexus, GitHub and smapi.io, the API key is sent to GitHub and smapi.io (and ends up in third-party logs). Also `DefaultRequestHeaders` on a shared instance is not safe to mutate after first use.
- Invented JSON fixtures: `FlexibleNumberConverter`/`FlexibleEnumConverter` exist because real Nexus/SMAPI payloads are irregular (numbers as strings, odd enums). Tests built on hand-written ideal JSON pass and miss the quirks.
**How to avoid:**
- Constructor-inject `HttpClient` (per host: Nexus, GitHub, SMAPI) built by one composition root; set the `apiKey` header **per request** (`HttpRequestMessage.Headers`) or only on the Nexus client instance; add a test that a request to the GitHub/SMAPI client carries no `apiKey` header.
- Write one small hand-rolled `StubHttpMessageHandler` (queue of `Func<HttpRequestMessage, HttpResponseMessage>`, records requests, creates a fresh response per call). Test status handling (200/401/403/404/429/5xx/timeout) and malformed bodies, not just the happy path (CONCERNS.md notes rate-limit handling is absent; pin current behaviour first).
- Fixtures: capture real responses once (redact keys and user names), store under `Fixtures/`, and test the converters directly against them.
- Never hit the network in tests; set an assertion in the handler that unknown URLs fail the test.
**Warning signs:** Tests passing with an empty response body; any test creating `new HttpClient()`; a PR that introduces a static shared client with default headers.
**Phase to address:** P-SEAMS (inject), P-VM-HTTP (tests).

---

### Pitfall 17: Windows-only and OS-branching code on Linux CI (`Registry`, NXM protocol, `RuntimeInformation`)

**What goes wrong:** `NXMProtocol.cs` (578 lines) writes/reads `Registry.CurrentUser` and is marked `[SupportedOSPlatform("windows")]`; the app already emits 4 CA1416 warnings at its call sites (V10). On Linux the `Microsoft.Win32.Registry` package compiles but calls throw `PlatformNotSupportedException`. `SMAPI.GetPrepareProcess` branches on Linux/macOS/Windows with different command strings; `Pathing.GetSmapiPath`, `GetSmapiLogFolderPath`, `Toolkit.OpenBrowser`, `GitHub.cs`, `ProfileEditorViewModel` all branch on `RuntimeInformation.IsOSPlatform`. Tests that call these only exercise the branch of the CI runner (Linux), so Windows/macOS branches are untested while coverage looks fine. Also, `IsOSPlatform` cannot be faked.
**How to avoid:**
- Extract the registry access behind `INxmProtocolRegistrar` (Windows implementation + a fake for tests); test the **pure** parts (NXM URL parsing, `IsExpectedCommand` string comparison, state computation from key values) on every OS by feeding values rather than reading the registry.
- Introduce an injectable `IPlatform`/`OSPlatform` parameter on OS-branching logic so all three branches are testable on Linux (build-the-`ProcessStartInfo` is pure; assert on `FileName`/`Arguments`/env).
- OS-specific tests: v2 has no dynamic skip; use a small `[WindowsFact]` attribute that sets `Skip` in its constructor when not on Windows (or `Xunit.SkippableFact`). Do not blanket-suppress CA1416 in the test project; use `[SupportedOSPlatform]` on those tests.
- Consider running the test job on a `windows-latest` matrix leg as well (cheap; ubuntu stays the gate). It catches separator/case/registry issues.
- Careful with "characterization": pinning the current `bash -c "SMAPI_MODS_PATH='...'"` string pins a **known injection bug** (CONCERNS.md: single quote in path breaks out). Pin the *intended* behaviour with `ArgumentList` in the fix commit; do not enshrine the quoting.
**Warning signs:** `PlatformNotSupportedException` in CI; tests green on Linux that fail on a Windows dev machine.
**Phase to address:** P-SEAMS (platform/registrar seams), P-CHARACTERIZE (pure NXM parsing), P-CI-GATE (matrix).

---

### Pitfall 18: Path separators, case sensitivity, and platform-dependent defaults in test data

**What goes wrong:** `Mod.cs` uses `Path.DirectorySeparatorChar` and `StartsWith(prefix, OrdinalIgnoreCase)` (`GetPathUnderRoot`, `GetRootPath`, grouping); `Pathing.cs:215` splits on both `/` and `\`. Hard-coded Windows test strings (`C:\Games\Stardew\Mods\Foo`) behave differently on Linux: `Path.GetFileName`/`GetDirectoryName` do **not** treat `\` as a separator there, so grouping returns the wrong group and the test is meaningless. Case: the app compares ignoring case even on a case-sensitive file system; Linux CI will not reproduce a Windows/macOS case-insensitivity bug and vice versa. `Pathing.GetSmapiPath` returns `.exe` on Windows and `.dll` elsewhere; `GetSmapiLogFolderPath` uses `ApplicationData` (`~/.config` on Linux) or `~/.config/StardewValley` on macOS; `Program.executablePath` hard-codes `Stardrop.exe`. `ManifestParser` looks for `manifest.json` on disk: casing of the file name matters on Linux.
**How to avoid:** Build all test paths with `Path.Combine` from a temp root (never string literals with `\` or drive letters); where a test is *about* Windows-style strings, call the pure function on explicit strings and assert with `Path.DirectorySeparatorChar`-aware expectations, or make the function take a separator/`PathFormat`. Add at least one test per case-sensitivity decision, including mixed-case manifest/folder names. Include the `windows-latest` leg (Pitfall 17) for the path-heavy suites.
**Warning signs:** Tests that contain `C:\\`; `Path.Combine` results with mixed separators in assertions; a test that passes only on the author's OS.
**Phase to address:** P-CHARACTERIZE.

---

### Pitfall 19: `async void` to `async Task` conversion and sync-over-async during extraction

**What goes wrong:** `UpdateEndorsements()` and `UpdateThumbnails()` (`MainWindowViewModel.cs:1085,1099`) are `async void` (cannot be awaited in tests); ~30 UI handlers are `async void` (fine, they are event signatures). Converting the VM methods to `Task` changes exception behaviour: previously an exception crashed the process via the sync context or vanished; now callers that don't await (CS4014) leave unobserved task exceptions, and callers that await propagate the exception into UI flow that never expected it. `Program.cs:205` `.Result` inside a `while(true)` loop and `GitHub.cs` sync-over-async TODOs can deadlock or hang if they ever run under a sync context (xUnit installs one; see xUnit1031 above).
**How to avoid:** Convert to `async Task`, then at the **call site** (the handler) do `try { await ... } catch (Exception ex) { log }`; keep `async void` only at the Avalonia event boundary. Make extracted loops take a `CancellationToken` and a delay abstraction (`TimeProvider` is in .NET 8) so tests can run one iteration deterministically. Never `.Result`/`.Wait()` in tests; use `await`. Test the "swallowed exception is logged" behaviour with the recording logger (Pitfall 4) so the fix for the ~88 broad catch sites is observable.
**Phase to address:** P-EXTRACT / P-VM-HTTP.

---

## Technical Debt Patterns

| Shortcut | Immediate Benefit | Long-term Cost | When Acceptable |
|----------|-------------------|----------------|-----------------|
| `[assembly: CollectionBehavior(DisableTestParallelization = true)]` | Hides static-state flakiness | Suite slows; statics never removed | Only as a documented, time-boxed bridge in P-FOUNDATION; remove when `Pathing` is instance-based |
| `null!` / `default!` to silence CS8618 | Warning count drops | Runtime nulls remain (V7); false confidence | Never on persisted models; maybe in test code |
| Making `internal` types `public` for tests | Compiles immediately | Larger public surface, accidental coupling | Never; use `InternalsVisibleTo` |
| Real `Helper` in tests | No logger seam needed | Global `Trace` listener leaks, shared log file | Never per-test; one assembly fixture at most |
| Excluding `Views/**` and `Program` from coverage | Makes 60 percent reachable | Hidden logic in code-behind stays uncounted | Acceptable *only* if a metric tracks code-behind line count shrinking (goal of the project) |
| Single shared static `HttpClient` | Fixes socket reuse | Leaks `apiKey` header to other hosts (Pitfall 16) | Only one-client-per-host |
| Hand-written JSON fixtures | Fast tests | Miss real API quirks | Only for converters' edge cases, alongside captured real fixtures |
| Mocking the file system everywhere | Fast, isolated tests | Misses separator/case/lock behaviour; more abstraction | Only for destructive-operation guards; otherwise use real temp dirs |

## Integration Gotchas

| Integration | Common Mistake | Correct Approach |
|-------------|----------------|------------------|
| Nexus REST/GraphQL | Testing against ideal JSON; ignoring rate-limit/429 | Captured real fixtures; pin current behaviour (no rate-limit handling), then add handling with tests |
| SMAPI web API (`smapi.io`) | `BaseAddress` in test, absolute URL in code | Match the full `RequestUri` in the stub handler |
| GitHub releases / self-update | Testing the full update flow (move/overwrite/`cmd /C`) | Extract version comparison and asset selection (pure) first; leave the process/copy script out of the unit scope |
| Nexus SSO WebSocket (`NexusWebsocket`) | Real sockets in tests | Wrap `ClientWebSocket` behind an interface or leave out of scope and exclude from the gate |
| NXM single-instance handoff (`Links.json`, `FileShare.None`) | Testing via two real processes | Extract read/merge/write with an injected stream factory; test locked and corrupt files (today they silently reset the queue) |
| Registry (NXM protocol) | Calling on Linux CI | Registrar interface + pure state/command-comparison tests (Pitfall 17) |
| Process launch (14 `Process.Start`/`new Process` sites) | Test accidentally starts `xdg-open`, SMAPI, `bash` | `IProcessLauncher`; the test default throws |
| `SimpleObscure` / `Notion.json` key storage | Fixtures with real keys | Use throwaway keys; never commit a real API key; redact `apiKey` in captured responses and logs |

## Performance Traps

| Trap | Symptoms | Prevention | When It Breaks |
|------|----------|------------|----------------|
| Coverage instrumentation of an 11k-line single module in every PR run | CI minutes grow; coverage runs slower than tests | Restore/build once, `--no-build` for test, cache NuGet (`actions/setup-dotnet` cache) | Always noticeable; acceptable (~1 to 3 min) |
| Real-FS tests with large mod trees | Slow suite | Small synthetic trees; one "big tree" test tagged separately | Hundreds of fixture files |
| `Thread.Sleep`/real delays for Rx `Sample(500ms)` | Slow, flaky VM tests | `TestScheduler` virtual time (Pitfall 6) | Immediately |
| Parallelism disabled globally | Suite time scales linearly | Fix statics instead (Pitfall 5) | After ~500 tests |

## Security Mistakes

| Mistake | Risk | Prevention |
|---------|------|------------|
| Shared `HttpClient` with `apiKey` default header | Nexus API key sent to GitHub/smapi.io | One client per host or per-request header (Pitfall 16) |
| Pinning shell-string process construction in characterization tests | Locks in command injection (`bash -c '...'`, `cmd /C`) | Test intended `ArgumentList` behaviour in the same change that fixes it |
| Real API key or user data in fixtures/logs committed to the repo | Credential leak in a public repo | Redaction step when capturing fixtures; grep check in CI is cheap |
| New unpinned CI actions with coverage upload tokens | Supply-chain risk (already present for `Nexus-Mods/upload-action@main`) | Pin by SHA; keep the test job `permissions: contents: read` |
| Test code that logs `HttpRequestMessage` | Key ends up in CI logs | Redaction in the recording logger; never dump headers |

## UX Pitfalls

Not applicable as a feature domain (no user-facing change is the constraint). The UX risk is **accidental** change from refactoring:

| Pitfall | User Impact | Better Approach |
|---------|-------------|-----------------|
| Null to empty-default changes binding behaviour | Different initial selection, watermark, or visibility | Pitfall 9 point 3: verify bindings for each changed property manually once |
| Moving blocking code to async | UI no longer freezes (good) or races (bad) | Add explicit state/lock handling, test the sequence |
| Reset-on-parse-error behaviour altered | Users lose or keep settings unexpectedly | Fixture tests with corrupt/old files (Pitfall 8) |
| Settings window cancel semantics (`_oldSettings`) | Changes persist after Cancel | Provider-based injection (Pitfall 12) plus a test |

## "Looks Done But Isn't" Checklist

- [ ] **Test project:** Often missing from `Stardrop.sln` or missing `Microsoft.NET.Test.Sdk`/`xunit.runner.visualstudio` — verify Rider's tree lists tests after a clean rebuild AND `dotnet test` shows the same count.
- [ ] **Runs on .NET 8:** passes on the CI runner **and** on this dev machine (roll-forward or runtime installed, Pitfall 1).
- [ ] **Coverage gate:** has a sanity check for `lines-valid` and `lines-covered > 0`; fails when you break a test on purpose; scope file committed.
- [ ] **Gate blocks release:** a failing test in `build.yml` actually stops `package-and-release.yml`; verify with a deliberately failing test on a throwaway branch (via `workflow_dispatch`).
- [ ] **Extraction:** moved code has a test that existed *before* the move; services have no `Avalonia.*`/`Program.*` using; `MainWindow*.cs` line count dropped.
- [ ] **Null cleanup:** no new `!`; each `T?` retained has a documented domain reason; `settings.json` fixtures from older versions load with no nulls.
- [ ] **HTTP tests:** stub handler asserts URL, method, headers (including *absence* of `apiKey` on non-Nexus clients) and returns a fresh response per call.
- [ ] **Temp-dir tests:** cleaned up; unique root per test; no reference to real `Environment.SpecialFolder` paths.
- [ ] **Windows-only code:** has a Windows leg or a pure-logic test; not "covered" only via mocks.
- [ ] **Uncommitted `FlexibleOptionWindowViewModel.cs` change:** resolved before any refactor touches that file (PROJECT.md flags it; the diff is nullable-annotation churn on the same file that P-NULL will edit).

## Recovery Strategies

| Pitfall | Recovery Cost | Recovery Steps |
|---------|---------------|----------------|
| Behaviour changed during extraction (7) | MEDIUM | `git bisect` against characterization tests; revert the extraction commit, add the missing characterization test, redo |
| Settings reset bug shipped via `required`/rename (8) | HIGH (user data) | Hotfix: remove `required`/restore `JsonPropertyName`, add fixture test; ship; users' files may already be reset (they are logged) |
| Coverage gate passes vacuously (10) | LOW | Add sanity assertions; re-baseline from the Cobertura summary; temporarily ratchet down rather than excluding |
| Static-state flakiness (5) | MEDIUM | Quarantine tests into a serial collection, add the reset fixture, then convert the offending static to an instance |
| API key sent to wrong host (16) | HIGH | Rotate affected key guidance in release notes, fix the client, add the header-absence test |
| Destructive test hit real folders (15) | HIGH | Restore from backup; add the temp-root guard before any further FS test |
| Release blocked by flaky nightly gate (11) | LOW | Quarantine the flaky test (tag + issue), do not lower the threshold |

## Pitfall-to-Phase Mapping

| Pitfall | Prevention Phase | Verification |
|---------|------------------|--------------|
| 1. net8 test on .NET 10-only machine | P-FOUNDATION | `dotnet test` and Rider both run green on the dev machine and CI |
| 2. internals invisible / made public | P-FOUNDATION | `InternalsVisibleTo` present; `git diff` shows no accessibility widening |
| 3. RID/self-contained/single-file leakage | P-FOUNDATION, P-CI-GATE | CI log has no NETSDK1031; test cmd has no `-r`/`--self-contained` |
| 4. `Program.helper`/settings statics | P-SEAMS | New services compile without `Program.` references |
| 5. Static leakage in parallel | P-FOUNDATION, P-SEAMS | Suite green 3x in a row with parallelism on |
| 6. Dispatcher/RxApp scheduler | P-SEAMS, P-VM-HTTP | VM tests use `TestScheduler`; none sleep; each has a timeout |
| 7. Silent behaviour change | P-CHARACTERIZE then P-EXTRACT | Pin commit precedes extract commit for every extracted unit |
| 8. JSON/nullability/settings compat | P-CHARACTERIZE, P-NULL | Fixtures from old releases deserialize with no unexpected nulls; no `required` on persisted models |
| 9. Mechanical null cleanup | P-NULL | Warning count monotonic down; `!` count not up; domain-null list reviewed |
| 10. Coverage gate scope/vacuity | P-FOUNDATION (scope), P-CI-GATE | Break-a-test experiment; gate fails below threshold; `lines-covered > 0` check |
| 11. Workflow wiring | P-CI-GATE | Failing test blocks `verify-build` consumers; push triggers include `development`/`main` |
| 12. Stale captured settings/client | P-SEAMS | Test swaps `Settings`/`NexusClient` after construction |
| 13. Runner/Rider discovery | P-FOUNDATION | Same test count in Rider and CLI after clean rebuild |
| 14. Artifacts/ignore/fixtures | P-FOUNDATION | `git status` clean after a test+coverage run |
| 15. Temp-dir flakiness/destructive tests | P-FOUNDATION, P-EXTRACT | Guard test proves a non-temp path is refused |
| 16. HttpClient mocking/key leak | P-SEAMS, P-VM-HTTP | Header-absence test; fresh-response-per-call stub |
| 17. Windows-only code on Linux CI | P-SEAMS, P-CI-GATE | Registrar fake in use; optional windows-latest leg green |
| 18. Separators/case | P-CHARACTERIZE | No `C:\` literals in tests; mixed-case test present |
| 19. async void conversion | P-EXTRACT, P-VM-HTTP | Every converted method is awaited at the call site with try/catch + logging test |

## Suggested ordering implications for the roadmap

1. P-FOUNDATION must contain: runtime/roll-forward decision (1), `InternalsVisibleTo` (2), xUnit v2 + sln + `.gitignore` + stale dir cleanup (13, 14), base temp-dir fixture (15), a serial collection for statics (5), **and the coverage scope decision** (10), so later extraction targets the gated namespaces.
2. P-CHARACTERIZE (pure utilities and JSON fixtures) goes **before** P-SEAMS/P-EXTRACT/P-NULL, because Pitfalls 7, 8 and 9 all require fixtures that exist beforehand.
3. P-SEAMS (logger, settings/NexusClient providers, paths, HttpClient per host, scheduler, process launcher, platform) precedes P-EXTRACT; extraction without seams moves the `Program.helper` NRE into new files.
4. P-NULL should be interleaved per file with P-EXTRACT, not a separate sweep.
5. P-CI-GATE: add the test job early (non-gating, report-only) in P-FOUNDATION, and flip it to **gating** at the end, once the denominator is stable.

## Research flags for phases

- **P-FOUNDATION**: needs a short spike to confirm `<RollForward>` honoured by Rider's testhost and to get a trustworthy coverage number on a real net8 runtime (V9 unresolved).
- **P-SEAMS (Rx/dispatcher)**: spike on ReactiveUI 13.2.10 unit-test-mode scheduler behaviour with `Sample`; the docs and older answers disagree on Immediate vs CurrentThread.
- **P-EXTRACT (collections, install/update)**: needs per-flow reading of dialog interleaving before choosing the `IDialogService` shape.
- **P-NULL, P-CI-GATE, P-CHARACTERIZE**: standard patterns; no extra research beyond the fixtures.

## Sources

- Reproduced locally (scratch copy of this repo, 2026-12-21): V1 to V10 above.
- Repo analysis: `.planning/PROJECT.md`, `.planning/codebase/CONCERNS.md`, `.planning/codebase/STACK.md`, `Stardrop/Stardrop.csproj`, `Stardrop/Program.cs`, `Stardrop/Utilities/{Pathing,Helper,Translation}.cs`, `Stardrop/Utilities/External/{SMAPI,NexusClient}.cs`, `Stardrop/Models/{Settings,Mod}.cs`, `.github/workflows/*.yml`, `.gitignore`.
- [xUnit v3 migration guide](https://xunit.net/docs/getting-started/v3/migration) (OutputType=Exe) - official, HIGH
- [xUnit v3 code coverage with MTP](https://xunit.net/docs/getting-started/v3/code-coverage-with-mtp) - official, HIGH
- [JetBrains: ResharperRider 2024.3.6 fixes (xUnit v3 "Inconclusive")](https://blog.jetbrains.com/dotnet/2025/02/28/resharper-rider-2024-3-6/) - vendor, HIGH
- [Rider xUnit options: discovery modes](https://jetbrains.com/help/rider/Reference_Options_Tools_Unit_Testing_xUnit.html) - vendor, HIGH
- [SonarSource community: coverage dropped after xUnit v3](https://community.sonarsource.com/t/code-coverage-dropped-greatly-when-switch-to-xunit-v3/139585) - community, MEDIUM
- [coverlet issue #1205: threshold with collector](https://github.com/coverlet-coverage/coverlet/issues/1205) and [MSBuild integration docs](https://github.com/tonerdo/coverlet/blob/master/Documentation/MSBuildIntegration.md) - project docs, MEDIUM-HIGH
- [Microsoft Learn: System.Text.Json nullable annotations](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/nullable-annotations) and [required properties](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/required-properties) - official, HIGH
- [ReactiveUI testing handbook](https://www.reactiveui.net/docs/handbook/testing), [RxApp API](https://www.reactiveui.net/api/reactiveui.rxapp), [scheduling](https://www.reactiveui.net/docs/handbook/scheduling) - official, MEDIUM (version-specific behaviour unverified for 13.2.10)
- [Microsoft Learn: referencing an executable generates error (NETSDK1031)](https://learn.microsoft.com/en-us/dotnet/core/compatibility/sdk/5.0/referencing-executable-generates-error) and [dotnet/sdk#10566](https://github.com/dotnet/sdk/issues/10566) - official/issue, MEDIUM-HIGH
- xUnit analyzer xUnit1031 (blocking operations in tests) and `HttpMessageHandler` stub pattern - general knowledge, MEDIUM (not re-verified against current docs in this session)

---
*Pitfalls research for: testability, service extraction, null minimization and CI coverage gate on Stardrop (Avalonia 0.10 / ReactiveUI 13 / .NET 8)*
*Researched: 2026-12-21*
