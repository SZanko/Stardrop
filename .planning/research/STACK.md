# Stack Research

**Domain:** Unit-testing, testability refactoring, null minimization and CI test/coverage gating for an existing C# / .NET 8 + Avalonia 0.10.22 desktop app (no DI container)
**Researched:** 2026-12-21
**Confidence:** HIGH for package versions and licences (read directly from the NuGet v3 API and nuspecs on 2026-12-21); MEDIUM for Rider-specific behaviour and ReactiveUI scheduler behaviour (documented or recalled, not executed in this sandbox, which only has a .NET 10 SDK and no .NET 8 runtime).

## Headline Decisions

1. **xUnit v2 (2.9.3), not v3.** The Coverlet gate is the deciding factor. Coverlet's `msbuild` and `collector` packages are VSTest-only. xUnit v3 4.x defaults to Microsoft.Testing.Platform (MTP v2) and the xUnit and Coverlet docs steer v3 users to `coverlet.MTP` or `dotnet test --coverage`. v3 also requires `OutputType=Exe` in the test project. v2 is in maintenance mode, not EOL, and the move to v3 later is mechanical (see "xUnit v2 vs v3").
2. **`coverlet.msbuild` 10.1.1 for the 60% gate, not `coverlet.collector`.** The collector cannot enforce thresholds. The msbuild package can (`Threshold`, `ThresholdType`, `ThresholdStat`). Use exactly one of the two packages.
3. **xUnit built-in `Assert` only; no FluentAssertions.** FluentAssertions 8+ is under the Xceed commercial licence (free only for non-commercial use). The existing convention in `.planning/codebase/TESTING.md` is already plain `Assert`.
4. **NSubstitute 6.2.0 for interface mocks, `RichardSzalay.MockHttp` 7.1.0 for HTTP, hand-written fakes for trivial seams (`ILogger`).**
5. **Keep the classic `.sln`.** Do not migrate to `.slnx`: CI pins SDK `8.0.x`, which cannot read `.slnx` (needs SDK 9.0.200 or newer). Rider and `dotnet test` both work with `.sln`.

## Recommended Stack

### Core Technologies (test project `Stardrop.Tests`)

| Technology | Version | Purpose | Why Recommended | Confidence |
|------------|---------|---------|-----------------|------------|
| `xunit` | 2.9.3 | Test framework | Last v2 release (2.9.3). Universal Rider and VS support, VSTest-native, so Coverlet works unchanged. Bundles `xunit.analyzers` and `xunit.assert`. Supports `net8.0` and a plain class-library test project. | HIGH |
| `xunit.runner.visualstudio` | 3.1.5 (4.0.2 also acceptable) | `dotnet test` and VS discovery and execution adapter | 3.x and 4.x both run v1, v2 and v3. The 4.0.0 release notes list only v3-4.0 support and a shutdown-ordering fix, so 4.0.2 is not riskier for v2 users. Pick 3.1.5 as the conservative default. Rider uses its own native xUnit adapter, so this package matters for the CLI and CI only. | MEDIUM |
| `Microsoft.NET.Test.Sdk` | 18.13.0 | Test host, VSTest entry point | Current stable. Depends on `Microsoft.CodeCoverage` and `Microsoft.TestPlatform.TestHost` for `net8.0`. The Spike (below) must confirm it works with the .NET 8 SDK on CI. If it does not, fall back to 17.14.1. | MEDIUM |
| `coverlet.msbuild` | 10.1.1 | Instrumentation, Cobertura output, threshold gate | Only Coverlet mode with built-in `Threshold` enforcement. MIT. Works under `dotnet test` in VSTest mode. | HIGH |
| `NSubstitute` | 6.2.0 | Mock/stub interfaces (Nexus client, process launcher, settings provider) | BSD-3. Targets `net8.0` directly. Lower-ceremony syntax than Moq, with no controversy history. | HIGH |
| `RichardSzalay.MockHttp` | 7.1.0 | Fake `HttpMessageHandler` for Nexus/SMAPI/GitHub clients | MIT. `ns2.0`, `net5/6` targets. Gives URL, query and header matching (the Nexus `apikey` header), request counting, `VerifyNoOutstandingExpectation`, and `.ToHttpClient()`. Less code than a hand-rolled handler once more than two clients are tested. | HIGH |

### Supporting Libraries

| Library | Version | Purpose | When to Use |
|---------|---------|---------|-------------|
| `TestableIO.System.IO.Abstractions` | 23.1.1 | `IFileSystem` wrapper (this is the current package id of the former `System.IO.Abstractions`) | Add to **`Stardrop.csproj`** only for extracted services that do real file work (mod discovery, profile persistence, collection cache). It is a runtime dependency of the shipped app, so keep it limited. |
| `TestableIO.System.IO.Abstractions.TestingHelpers` | 23.1.1 | `MockFileSystem` | Test project only. Use for services that take `IFileSystem`. It targets `net8.0`. |
| `Microsoft.Extensions.TimeProvider.Testing` | 10.1.0 (9.10.0 and 11.1.0 also carry a `net8.0` group) | `FakeTimeProvider` | Test project only. `System.TimeProvider` is in-box on net8.0, so the production code needs **no** package, only a `TimeProvider` constructor parameter (default `TimeProvider.System`). Use it for cache expiry, update-check throttling and download-rate sampling. |
| `ReactiveUI.Testing` | **13.2.10** (exact) | `TestScheduler`, `WithScheduler` helpers | Only if view-model tests need virtual time (`Sample(500ms)` in `ModDownloadViewModel`). **Pin to 13.2.10**: `Avalonia.ReactiveUI` 0.10.22 depends on `ReactiveUI` 13.2.10, and `ReactiveUI.Testing` 28.x requires ReactiveUI 28 and would force a major bump. It brings `Microsoft.Reactive.Testing` 5.0.0 (matches `System.Reactive` 5.0.0). |
| `GitHubActionsTestLogger` | 3.0.6 | Failure annotations in the GitHub Actions UI (`--logger GitHubActions`) | Optional CI nicety. It is a development dependency and does not affect the gate. |
| `Microsoft.VisualStudio.Threading.Analyzers` | 18.13.4 | VSTHRD100 "avoid `async void`" and related rules | Add to `Stardrop.csproj` as `PrivateAssets=all` **only** if the team wants an analyzer ratchet for the `async void` cleanup (about 63 occurrences, 42 in `MainWindow.axaml.cs`). Enable VSTHRD100 as a warning and keep the other VSTHRD rules at `suggestion` or `none` in `.editorconfig` to avoid noise. |

### Development Tools

| Tool | Purpose | Notes |
|------|---------|-------|
| `dotnet-reportgenerator-globaltool` 5.6.3 | Cobertura to HTML and Markdown (`MarkdownSummaryGithub`, `TextSummary`) | Install as a **local tool** (`.config/dotnet-tools.json`) so CI and developers use the same version. ReportGenerator does not gate on thresholds. The gate stays in Coverlet. Alternative for CI only: `danielpalme/ReportGenerator-GitHub-Action` 5.6.3 (released 2026-12-05). |
| Rider built-in test runner | Run and debug tests, "Cover Unit Tests" (dotCover) | Native xUnit v2 support, zero config once the test project is in the solution. Rider coverage uses dotCover and is independent of Coverlet. |
| SDK analyzers (`EnableNETAnalyzers`, `AnalysisLevel`) | CA rules | In-box for net8.0. Do **not** add `Microsoft.CodeAnalysis.NetAnalyzers` as a package unless a specific newer rule is needed. |
| `.editorconfig` | Nullable diagnostic severities | Needed for the ratchet (see "Null Minimization Toolkit"). |

## Installation

```bash
# Create the project (classic .sln stays; add the test project so Rider discovers it)
dotnet new xunit -n Stardrop.Tests -o Stardrop.Tests --framework net8.0
dotnet sln Stardrop/Stardrop.sln add Stardrop.Tests/Stardrop.Tests.csproj

# Test project packages
cd Stardrop.Tests
dotnet add package xunit --version 2.9.3
dotnet add package xunit.runner.visualstudio --version 3.1.5
dotnet add package Microsoft.NET.Test.Sdk --version 18.13.0
dotnet add package coverlet.msbuild --version 10.1.1
dotnet add package NSubstitute --version 6.2.0
dotnet add package RichardSzalay.MockHttp --version 7.1.0
dotnet add package TestableIO.System.IO.Abstractions.TestingHelpers --version 23.1.1
dotnet add package Microsoft.Extensions.TimeProvider.Testing --version 10.1.0
dotnet add package ReactiveUI.Testing --version 13.2.10     # only when virtual time is needed
dotnet add reference ../Stardrop/Stardrop.csproj

# App project (only when the first service takes IFileSystem)
dotnet add ../Stardrop/Stardrop.csproj package TestableIO.System.IO.Abstractions --version 23.1.1

# Local tool for reports
dotnet new tool-manifest
dotnet tool install dotnet-reportgenerator-globaltool --version 5.6.3
```

`dotnet new xunit` on SDK 10 scaffolds a template that may reference `xunit.v3`. Edit the generated `.csproj` to the v2 package set above rather than trusting the template.

### Test project `.csproj` skeleton (decisions encoded)

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <IsPackable>false</IsPackable>
    <IsTestProject>true</IsTestProject>
    <!-- Lets tests run on a dev box that only has a newer runtime (this machine has only .NET 10). CI has 8.0.x and uses it. -->
    <RollForward>Major</RollForward>
  </PropertyGroup>
  <!-- Coverage config lives here so Rider, CLI and CI share it. Properties only matter when CollectCoverage=true. -->
  <PropertyGroup>
    <Include>[Stardrop]*</Include>
    <ExcludeByAttribute>GeneratedCode,CompilerGenerated,ExcludeFromCodeCoverage</ExcludeByAttribute>
    <ExcludeByFile>**/Views/**/*.cs;**/App.axaml.cs;**/Program.cs;**/ViewLocator.cs</ExcludeByFile>
    <CoverletOutputFormat>cobertura</CoverletOutputFormat>
    <Threshold>60</Threshold>
    <ThresholdType>line</ThresholdType>
    <ThresholdStat>total</ThresholdStat>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="coverlet.msbuild" Version="10.1.1" PrivateAssets="all" />
    <!-- ... other packages as listed above ... -->
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\Stardrop\Stardrop.csproj" />
  </ItemGroup>
</Project>
```

CI invocation (CLI only supplies the switches that should not be on by default):

```bash
dotnet test Stardrop.Tests/Stardrop.Tests.csproj -c Release \
  /p:CollectCoverage=true /p:CoverletOutput=./TestResults/coverage/ \
  --logger "trx;LogFileName=test-results.trx" --logger GitHubActions
dotnet tool restore
dotnet reportgenerator -reports:Stardrop.Tests/TestResults/coverage/coverage.cobertura.xml \
  -targetdir:coveragereport -reporttypes:"Html;MarkdownSummaryGithub;TextSummary"
```

Notes on the gate (HIGH on the options, MEDIUM on the exact glob syntax, to be validated in the spike):
- The Coverlet doc defines `ThresholdStat` as `Minimum` (default, each module must pass), `Total` or `Average`. Set `Total` explicitly.
- The gate is only honest if the exclusion list is short and committed. The `**/Views/**` exclusion is the main scope decision: it is justified because the milestone moves logic out of the views, and the file list should be reviewed at the end of the extraction phase.
- Do not set `CollectCoverage=true` in the csproj by default. It slows Rider runs and conflicts with Rider's own coverage runs.

### App project additions (`Stardrop.csproj`)

```xml
<ItemGroup>
  <InternalsVisibleTo Include="Stardrop.Tests" />
  <!-- Needed only if an interface that NSubstitute/Castle must proxy is `internal`: -->
  <InternalsVisibleTo Include="DynamicProxyGenAssembly2" />
</ItemGroup>
```

SDK-style projects (SDK 5 and later) emit the `InternalsVisibleTo` assembly attribute from this item. No strong naming is used in the repo, so no public key is needed. 16 `internal` types exist today. Preferred order: (1) make a new service interface `public` when it is a seam, (2) otherwise `internal` plus the item above. Do not widen visibility with `public` just for tests.

## xUnit v2 vs v3 (the deciding detail)

| Question | v2 2.9.3 | v3 4.0.4 |
|----------|----------|----------|
| Maintenance | Maintenance mode. NuGet page says security-only updates. Feature work has moved to v3. | Active. |
| Test project shape | Class library, `Microsoft.NET.Test.Sdk` supplies the entry point | `OutputType=Exe`; MTP v2 is the default from 4.0.0 (`xunit.v3.mtp-v2`); MTP v1 support removed in 4.0.0 |
| `dotnet test` | VSTest only | VSTest by default with `xunit.runner.visualstudio` and `Microsoft.NET.Test.Sdk`; MTP opt-in (`TestingPlatformDotnetTestSupport=true` on SDK 8/9; `global.json` runner setting on SDK 10) |
| Coverlet msbuild/collector | Fully supported | Coverlet docs say both are incompatible with MTP. xUnit docs point to `coverlet.MTP` (10.1.1) or `dotnet test --coverage` for MTP. It would likely still work in VSTest mode, but this is unverified |
| Rider | Native, mature | Rider 2025.2.2 release notes added xUnit v3 3.x support. Nothing found confirming 4.x. MTP in Rider is behind a setting and ignores projects handled by native providers by default |
| `async void` tests | Allowed | Fail fast |

Recommendation (confidence MEDIUM-HIGH): **v2 2.9.3 now.** The milestone's hard requirements are "runs in Rider", "runs in `dotnet test`", and "Coverlet 60% gate". v2 satisfies all three with one well-trodden path. v3 adds an `Exe` test project, MTP choices, and an unverified Coverlet story for no benefit the project needs. Revisit v3 after this milestone when .NET 10 or Avalonia 11 is on the table and the CI gate can move to `coverlet.MTP` or Microsoft code coverage in one planned change. Migration from v2 to v3 is mostly package renames (`xunit` to `xunit.v3`, add `OutputType=Exe`, `Task`/`ValueTask` instead of `void`).

## Alternatives Considered

| Recommended | Alternative | When to Use Alternative |
|-------------|-------------|-------------------------|
| xUnit v2 2.9.3 | xUnit v3 4.0.4 | After the milestone, when the project moves to .NET 10 / MTP and the coverage gate is migrated to `coverlet.MTP` or `dotnet test --coverage` |
| `coverlet.msbuild` (gate in the build) | `coverlet.collector` plus a script that parses `line-rate` from Cobertura | If someone insists on the collector (`--collect:"XPlat Code Coverage"`, `--settings coverlet.runsettings`). It cannot fail the build by itself, so a CI step must parse the XML and compare with 60. More moving parts, so not recommended |
| xUnit `Assert` | **Shouldly 4.3.0** (BSD-3, net8.0 target) | If readable failure messages on large object graphs matter. Cheap to add later and does not conflict with `Assert` |
| xUnit `Assert` | **AwesomeAssertions 9.6.0** (Apache-2.0, net8.0 target) | If the team wants FluentAssertions-style syntax without the Xceed licence. Check its current namespace and API before adopting. Sources disagreed on namespace handling and this was not verified |
| NSubstitute 6.2.0 | **Moq 4.21.0** (BSD-3) | Acceptable if the team already knows Moq. SponsorLink was added in 4.20.0 and removed in 4.20.2. The maintainer said it may return in another form, which is the trust concern. No technical gap that matters here |
| NSubstitute 6.2.0 | **FakeItEasy 9.0.1** | Fine technically. No advantage over NSubstitute for this codebase, so it is one more thing to learn |
| MockHttp 7.1.0 | A custom 15-line `HttpMessageHandler` stub | Only if just one or two simple tests need HTTP. For Nexus (headers, rate-limit retries, paged responses) MockHttp's matchers pay off |
| `TestableIO.System.IO.Abstractions` in new services | Real temp directories (`Directory.CreateTempSubdirectory`) as in current `TESTING.md` | Use temp directories for code that stays on static `File.*` and for any test that must exercise real I/O semantics. Use `MockFileSystem` where tests need failure injection (access denied, locked file) or where parallel-safe, deterministic tests matter |
| `System.TimeProvider` (in-box) | A custom `IClock` | No reason. `TimeProvider` is in the BCL for net8.0 and `FakeTimeProvider` is the standard fake |
| Plain constructor injection | Microsoft.Extensions.DependencyInjection | Out of scope by project decision. Do not add `Microsoft.Extensions.Http` / `IHttpClientFactory` either, because they pull in a DI dependency. Share one `HttpClient` instance via constructor injection instead |

## What NOT to Use

| Avoid | Why | Use Instead |
|-------|-----|-------------|
| FluentAssertions 8.x (up to 8.12.1) | Xceed commercial licence from v8 (free only for non-commercial use). The project is a free OSS tool, but contributors and forks would carry licence ambiguity. 7.x stays Apache-2.0 but is frozen | xUnit `Assert` (or Shouldly if more is wanted) |
| Both `coverlet.collector` and `coverlet.msbuild` in one project | Coverlet docs say not to combine them. Double instrumentation produces confusing or empty reports | `coverlet.msbuild` only |
| `Avalonia.Headless` / UI tests | Exists on NuGet for 0.10.20 to 0.10.22, but there is **no** `Avalonia.Headless.XUnit` package before 11.0.0-rc1.1, and UI tests are out of scope. 0.10 headless requires manual platform setup | Extract logic so view-model and service tests never touch Avalonia controls |
| `ReactiveUI.Testing` 28.x | Requires ReactiveUI 28. `Avalonia.ReactiveUI` 0.10.22 pins ReactiveUI 13.2.10 | `ReactiveUI.Testing` 13.2.10 or plain `System.Reactive`/`TestScheduler` |
| `Microsoft.Win32.Registry` code paths in tests | Windows-only. Linux CI fails or throws `PlatformNotSupportedException` | Put `NXMProtocol` registration behind an `INxmProtocolRegistrar` interface and test the Linux/macOS branch only. Mark the Windows adapter `[ExcludeFromCodeCoverage]` |
| Mocking `HttpClient` with a mocking library | `HttpClient` has no mockable seam, and mocking `SendAsync` on `HttpMessageHandler` is brittle | MockHttp (or a stub handler) passed to `new HttpClient(handler)` |
| `new HttpClient()` per call (current state) | Blocks testing, risks socket exhaustion | Inject one `HttpClient` into each client service. Keep one app-lifetime instance in `Program` |
| Moving the solution to `.slnx` | CI pins SDK 8.0.x which cannot read `.slnx` | Keep `Stardrop/Stardrop.sln` and add the test project by relative path |
| `Directory.Packages.props` (Central Package Management) in this milestone | Forces edits to `Stardrop.csproj` version attributes unrelated to testing | Inline `Version=` in the test csproj |
| `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` globally | Avalonia 0.10 and existing code will produce non-nullable warnings and others. A global switch blocks the build | `<WarningsAsErrors>nullable</WarningsAsErrors>` once the baseline is clean (see below) |

## Stack Patterns by Variant

**Testing view models (ReactiveUI 13.2.10 under Avalonia 0.10.22):**
- No Avalonia platform is needed for view-model tests if the view model does not construct Avalonia controls, bitmaps, or touch `Application.Current`.
- Avalonia source check (0.10.22 `Dispatcher.cs`): with no platform initialised, `Dispatcher.UIThread.CheckAccess()` returns `true` (`_platform?.CurrentThreadIsLoopThread ?? true`), but `Post` and `InvokeAsync` queue to a job runner that nothing drains, so `await Dispatcher.UIThread.InvokeAsync(...)` would hang. Only one file uses it (`ProfileEditorViewModel`). Wrap it behind an `IUiDispatcher` seam (or inject an `IScheduler`) and use a synchronous fake in tests.
- ReactiveUI's `ModeDetector` recognises xUnit and switches `RxApp` schedulers to synchronous ones in test runs (MEDIUM, recalled from ReactiveUI 13 behaviour; verify in the spike). To be explicit, a base fixture should set `RxApp.MainThreadScheduler = Scheduler.Immediate` (or use `ReactiveUI.Testing`'s `WithScheduler(new TestScheduler())` for `Sample(500ms)` flows) and restore it on dispose. Three view models read `RxApp.MainThreadScheduler`: `DownloadPanelViewModel` (1 use) and `ModDownloadViewModel` (3 uses).
- Seven view models import Avalonia namespaces (`Controls`, `Media`, `Media.Imaging`, `Styling`, `Collections`, `Threading`). Loading those types is fine. Instantiating `Bitmap`, `Window` or styles without a platform is not. Extraction should move bitmap and window work into the view or a thin adapter.

**Testing HTTP clients (Nexus, SMAPI, GitHub):**
- Constructor takes an `HttpClient` (and base URI or API key provider). Tests build `var mock = new MockHttpMessageHandler(); mock.When("https://api.nexusmods.com/v1/...").WithHeaders("apikey", "x").Respond("application/json", json); var client = new NexusClient(mock.ToHttpClient(), ...)`.
- Store JSON fixtures as embedded resources or files under `Stardrop.Tests/Fixtures/`, copied via `<None Update="Fixtures\**" CopyToOutputDirectory="PreserveNewest" />`.

**Testing file-system code:**
- New services take `IFileSystem` (constructor, default `new FileSystem()` is acceptable only in the static adapter, not in the service). Tests use `MockFileSystem`.
- Caveat (MEDIUM): `MockFileSystem` follows the host's path separators and case rules. On Linux CI, Windows-path scenarios (`C:\Games\...`) must be written with the library's cross-platform path helper or avoided. Keep platform-specific path logic in `Pathing` and test it per OS with `[SkippableFact]`-style guards (or `OperatingSystem.IsWindows()` early return, since xUnit 2.9 has no built-in dynamic skip).
- Keep the existing "real temp directory" pattern for tests that exercise archive extraction (`SharpCompress`) or true I/O.

**Parallelism:**
- Today `Program.settings` and `Pathing` are process-wide statics. Keep `[assembly: CollectionBehavior(DisableTestParallelization = true)]` as a transitional measure (as in the earlier `claude-refactor` branch) and delete it when no test touches statics.

**If a developer machine has only a newer runtime (this machine has only .NET 10):**
- `<RollForward>Major</RollForward>` in the test csproj, or `DOTNET_ROLL_FORWARD=Major`, lets net8.0 tests run on .NET 10. CI installs 8.0.x via `actions/setup-dotnet` so it runs the real target.

## Null Minimization Toolkit

All of this is in the compiler and BCL for net8.0 (C# 12 default). No package is required.

| Aid | Use for | Notes |
|-----|---------|-------|
| `[NotNullWhen(true)] out T value` (Try-pattern) | Replace `ModFile? Find(...)` style returns | `System.Diagnostics.CodeAnalysis`. This is the project's chosen Try-pattern. Also `[MaybeNullWhen(false)]` for generics |
| `[MemberNotNull(nameof(x))]` / `[MemberNotNullWhen]` | Init helpers that set fields after construction | Silences CS8618 honestly |
| `ArgumentNullException.ThrowIfNull(x)` | Guard public service constructors | In-box since .NET 6 |
| `required` members and `init` | Non-null DTOs and models created in code | **Do not** use `required` on types deserialised from Nexus/SMAPI/GitHub JSON. System.Text.Json (net8.0) throws on a missing `required` property, which changes behaviour for lenient payloads. Use non-null defaults instead (`= string.Empty`, `= new()`) |
| Non-null defaults | `string Name { get; set; } = string.Empty;` `List<T> Items { get; set; } = new();` | STJ in net8.0 does **not** enforce nullable annotations (`RespectNullableAnnotations` arrived in .NET 9). An explicit JSON `null` can still overwrite a non-null default. For fields known to arrive as `null`, coalesce in a setter backing field (`set => _name = value ?? string.Empty;`). The C# 14 `field` keyword is unavailable on the 8.0 SDK |
| Result or Try types instead of `null` | `bool TryParse(..., out Result)`, or a small `Result<T>` record for client calls (`Success`, `Value`, `Error`) | Keep `?` only where absence is a domain state (for example, a mod with no Nexus ID) |
| `<WarningsAsErrors>nullable</WarningsAsErrors>` | Ratchet. Turn on after the baseline is clean for a given project | `nullable` is a valid special value covering CS86xx. It is much safer than global `TreatWarningsAsErrors` |
| `.editorconfig` per-rule severities | Incremental ratchet (`dotnet_diagnostic.CS8602.severity = error`, `CS8600`, `CS8603`, `CS8604`, `CS8618`) | Lets the team promote rules one at a time before using the blanket `nullable` switch. Apply to `Stardrop.Tests` earlier (cheap, new code) |
| `#nullable disable` per file | Temporary quarantine for the three giant files | Avoid long-term. It hides the very warnings the milestone targets. If used, track the files in the roadmap and remove at the end |
| SDK analyzers (CA) | `CA1031` (general catch) at `suggestion` to find swallowed exceptions, `CA2012`/`CA2007` as desired | Roughly 88 broad `catch` sites exist. Do not escalate CA1031 to warning in this milestone. Use it to locate sites |
| `Microsoft.VisualStudio.Threading.Analyzers` (VSTHRD100) | Track the `async void` cleanup | Optional (see Supporting Libraries) |

## Version Compatibility

| Package A | Compatible With | Notes |
|-----------|-----------------|-------|
| `xunit` 2.9.3 | `xunit.runner.visualstudio` 3.1.5 and 4.0.2 | 3.x and 4.x run v1, v2 and v3. 4.0.2 targets net8.0 and .NET Framework 4.7.2 only |
| `Microsoft.NET.Test.Sdk` 18.13.0 | `net8.0` | Pulls `Microsoft.TestPlatform.TestHost` 18.13.0 and `Microsoft.CodeCoverage` 18.13.0 |
| `coverlet.msbuild` 10.1.1 | VSTest mode `dotnet test` on SDK 8, 9 and 10 | **Not** compatible with Microsoft Testing Platform (the .NET 10 `dotnet test` MTP mode). Do not set `test.runner` to `Microsoft.Testing.Platform` in `global.json`, and keep `TestingPlatformDotnetTestSupport` unset or `false`. 10.1.1 excludes unreachable branches from branch totals, so line coverage (the gate) is unaffected |
| `ReactiveUI.Testing` 13.2.10 | `ReactiveUI` 13.2.10 (via `Avalonia.ReactiveUI` 0.10.22), `System.Reactive` 5.0.0, `Microsoft.Reactive.Testing` 5.0.0 | Do not let NuGet float to 13.3.x or 28.x |
| `NSubstitute` 6.2.0 | `Castle.Core` 5.1.1 | Mocking `internal` interfaces needs `InternalsVisibleTo("DynamicProxyGenAssembly2")` |
| `TestableIO.System.IO.Abstractions` 23.1.1 | `TestingHelpers` 23.1.1, `Testably.Abstractions.FileSystem.Interface` 11.1.0 | Keep the three at matching versions |
| `Microsoft.Extensions.TimeProvider.Testing` 10.1.0 | `net8.0` (no extra dependencies for net8.0) | `System.TimeProvider` itself is part of the net8.0 BCL |
| Test project `net8.0` | `Stardrop.csproj` `net8.0` (WinExe, `AppendTargetFrameworkToOutputPath=false`) | Referencing a WinExe from a test library is allowed. Only the self-contained plus non-self-contained combination causes NETSDK1150. The test project is framework-dependent |
| `Stardrop.sln` (classic) | SDK 8.0.x on CI, Rider, `dotnet test` | `.slnx` needs SDK 9.0.200 or newer, so it is not safe here |

## CI Integration Notes (stack-level, for the roadmap)

- **Workflow versions (checked 2026-12-21):** `actions/checkout` v7.0.1, `actions/setup-dotnet` v6.1.0, `actions/upload-artifact` v7.0.2. Existing workflows use `@v4` of checkout and setup-dotnet. For a new test job, current majors are preferable. There is a `gh-actions-lock` skill if the team wants SHA pinning. Do not mix a version-bump sweep into this milestone's critical path.
- **Triggers:** `PROJECT.md` says pushes to `development`/`main`. The repository's branches are `development` and `stable` (no `main`). The existing `build.yml` runs on pushes to `stable` and on `pull_request`. Use `development` and `stable`.
- **Gating:** `package-and-release.yml` already calls `build.yml` as `verify-build` and `package` has `needs: [verify-build, ...]`. Put the test and coverage steps in `build.yml` (or a new reusable `test.yml` called from it) so every package, release and nightly path inherits the gate without edits.
- **Explicit project paths:** `build.yml` and the six `dotnet publish "Stardrop" --runtime ... --self-contained` commands in `package.yml` pass the directory `Stardrop`, which contains both `Stardrop.csproj` and `Stardrop.sln`. Once the test project is in the `.sln`, a solution-level publish with `--runtime` and `--self-contained` would try to publish the test project. Change those commands to `Stardrop/Stardrop.csproj` and run tests with `Stardrop.Tests/Stardrop.Tests.csproj`. (MEDIUM: MSBuild's choice between the same-named `.sln` and `.csproj` was not verified here. Making the paths explicit removes the question.)
- **Artifacts:** upload `coveragereport/` (HTML) and the `.trx` with `if: always()`. Append `coveragereport/SummaryGithub.md` to `$GITHUB_STEP_SUMMARY`.
- **Local .NET 10 SDK, CI SDK 8:** the dev machine here has only SDK/runtime 10.0.x. The .NET 10 `dotnet test` still defaults to VSTest unless `global.json` opts into MTP, so the plan holds, but run the Spike below on the CI SDK (8.0.x) before locking versions.

## Roadmap Flags (validation spike)

Do this first in the test-project phase, on a Linux runner with SDK 8.0.x, before writing real tests:
1. A single trivial `[Fact]` plus `coverlet.msbuild` with `Threshold=60` that **fails** when set to 99 and passes at 1. This confirms the gate actually breaks the build and that `ExcludeByFile` globs with `;` separators behave.
2. `Microsoft.NET.Test.Sdk` 18.13.0 versus 17.14.1 on SDK 8.0.x (fall back if discovery fails).
3. Rider discovery of the project via the `.sln` (needs Rider with the bundled xUnit support, and the first build before discovery).
4. ReactiveUI scheduler behaviour in a view-model test (confirm `ModeDetector` auto-detection or set `Scheduler.Immediate` explicitly).

## Sources

- NuGet v3 flat-container API (`api.nuget.org/v3-flatcontainer/...`), queried 2026-12-21 for versions, licences, target frameworks and dependency groups of: `xunit` 2.9.3, `xunit.v3` 4.0.4, `xunit.runner.visualstudio` 4.0.2 (and 3.1.5 as the last 3.x), `Microsoft.NET.Test.Sdk` 18.13.0, `coverlet.msbuild`/`coverlet.collector`/`coverlet.MTP` 10.1.1, `NSubstitute` 6.2.0, `Moq` 4.21.0, `FakeItEasy` 9.0.1, `Shouldly` 4.3.0, `AwesomeAssertions` 9.6.0, `FluentAssertions` 8.12.1, `RichardSzalay.MockHttp` 7.1.0, `TestableIO.System.IO.Abstractions(.TestingHelpers)` 23.1.1, `Microsoft.Extensions.TimeProvider.Testing` 11.1.0/10.1.0/9.10.0, `ReactiveUI.Testing` 13.2.x, `Avalonia.Headless` (0.10.20 to 0.10.22 exist), `Avalonia.Headless.XUnit` (earliest 11.0.0-rc1.1), `Avalonia.ReactiveUI` 0.10.22 dependencies, `dotnet-reportgenerator-globaltool` 5.6.3, `Microsoft.VisualStudio.Threading.Analyzers` 18.13.4, `GitHubActionsTestLogger` 3.0.6. **HIGH**
- Coverlet MSBuild integration docs, https://github.com/coverlet-coverage/coverlet/blob/master/Documentation/MSBuildIntegration.md (threshold options, exclusions, MTP incompatibility). **HIGH**
- Coverlet VSTest integration docs, https://github.com/coverlet-coverage/coverlet/blob/master/Documentation/VSTestIntegration.md (collector has no threshold validation, not MTP-compatible). **HIGH**
- Coverlet releases, https://github.com/coverlet-coverage/coverlet/releases (10.0.0 to 10.1.1; `coverlet.MTP`; 10.1.1 branch-reachability note). **HIGH**
- xUnit v3 migration guide, https://xunit.net/docs/getting-started/v3/migration (net8.0 minimum, `OutputType=Exe`, `async void` fast-fail, runner.visualstudio 3.0.0 or newer). **HIGH**
- xUnit v3 MTP guide, https://xunit.net/docs/getting-started/v3/microsoft-testing-platform (VSTest default, MTP opt-in, MTP v2 default in 4.0.0, no Coverlet with MTP). **HIGH**
- xunit.runner.visualstudio 4.0.0 release notes, https://xunit.net/releases/visualstudio/4.0.0. **HIGH**
- xUnit v2 maintenance status (search results: xunit.net docs, NuGet page for 2.9.3). **MEDIUM**
- JetBrains Rider release notes 2025.2.2 (xUnit v3 3.x support) and Rider 2026.x Testing Platform help, via web search. **MEDIUM** (Rider 4.x-v3 support not confirmed)
- FluentAssertions v8 licence change: InfoQ, https://www.infoq.com/news/2025/01/fluent-assertions-v8-license, and NuGet licence page. **MEDIUM-HIGH**
- Moq releases, https://github.com/devlooped/moq/releases (SponsorLink added in 4.20.0, removed in 4.20.2; latest 4.21.0). **MEDIUM**
- Avalonia 0.10.22 `Dispatcher.cs`, https://raw.githubusercontent.com/AvaloniaUI/Avalonia/0.10.22/src/Avalonia.Base/Threading/Dispatcher.cs (behaviour with no platform). **HIGH**
- GitHub API latest releases for `actions/checkout`, `actions/setup-dotnet`, `actions/upload-artifact`, `danielpalme/ReportGenerator-GitHub-Action`, queried 2026-12-21. **HIGH**
- Repository inspection: `Stardrop/Stardrop.csproj`, `Stardrop/Stardrop.sln`, `.github/workflows/*.yml`, `.planning/codebase/STACK.md`, `.planning/codebase/TESTING.md`, grep counts for `async void`, `Dispatcher.UIThread`, `RxApp.MainThreadScheduler`, Avalonia usings in view models. **HIGH**
- Not verified (recalled knowledge): ReactiveUI 13 `ModeDetector` unit-test auto-detection; MSBuild same-name `.sln`/`.csproj` selection; `MockFileSystem` cross-platform path behaviour. **MEDIUM or LOW**

---
*Stack research for: unit-testing, testability refactor, null cleanup and CI coverage gate on Stardrop (.NET 8, Avalonia 0.10.22)*
*Researched: 2026-12-21*
