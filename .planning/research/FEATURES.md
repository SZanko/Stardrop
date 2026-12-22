# Feature Research

**Domain:** Testability and code-health tooling for a brownfield .NET 8 / Avalonia 0.10 desktop app (Stardrop, a Stardew Valley mod manager). "Features" here are developer-facing capabilities of a properly unit-tested codebase, not end-user features.
**Researched:** 2026-12-21
**Confidence:** MEDIUM-HIGH. The tooling conventions (xUnit, coverlet, ReportGenerator, `TimeProvider`, `InternalsVisibleTo`) are well established and partly verified by web search. The Stardrop-specific seams come from reading the repo. Two items are unverified: the current number of nullable warnings (the sandboxed local build failed, so it was not sized) and ReactiveUI behaviour under the test runner (MEDIUM).

## Repo facts that shape the list

Checked in this repo, not inferred:

- **Solution layout.** The only `.sln` is `Stardrop/Stardrop.sln` and it contains only the app project. `Stardrop.Tests/` sits at the repo root with no `.csproj`. Rider discovers tests through the solution, so the solution must reference the test project. A root-level `Stardrop.sln` is the cleaner place for it.
- **Entry point.** `Stardrop.csproj` is `OutputType=WinExe`, `net8.0`, `Nullable=enable`, with no `TreatWarningsAsErrors`, no `.editorconfig`, no `Directory.Build.props`, no `global.json` and no `InternalsVisibleTo`. A test project can `ProjectReference` a WinExe on net8.0.
- **Visibility.** Many targets are `internal`: `ManifestParser`, and `Pathing` members such as `SetHomePath`. Tests need `InternalsVisibleTo`.
- **CI gating already exists structurally.** `package-and-release.yml` calls `build.yml` as `verify-build`, and `package`, `release` and `upload-to-nexusmods` all list it in `needs:`. Putting the test job inside `build.yml` gates packaging and release with no new wiring. `build.yml` currently triggers on push to `stable` only, plus PRs.
- **Toolchain.** The local SDK is 10.0.404 while CI uses 8.0.x. A `global.json` or an explicit `TargetFramework` guards against drift.
- **Salvage branch.** Commit `a230bf0` (the `claude-refactor` branch per TESTING.md) has xUnit 2.7 tests (`EnumParserTests`, `NexusWebsocketMessageTests`, and others). `ModConfigService`, `ModDiscoveryService` and `ILogger` do NOT exist on `development`, so only the tests for subjects present on `development` are salvageable. An MSTest project also exists on the `stardrop-test-support` worktree. Use xUnit and discard the MSTest one.
- **Existing seams.**
  - `Pathing.GetSafePathSegment` and `ReplaceInvalidFileNameCharacters` are pure and static.
  - `ManifestParser.GetData(string)` is pure, though its fallback branch can throw.
  - `NXM.CalculatePurpose` uses `NexusClient.NxmModPattern` and `NxmCollectionPattern`, so it is testable as long as `NexusClient` statics do not initialise a client.
  - `semver` 2.3.0 is a package dependency, and version comparisons are scattered across `Mod.cs`, `SMAPI.cs`, `CollectionReferenceMatcher.cs`, `CollectionsWindowViewModel.cs` and `MainWindow.axaml.cs`.
  - The JSON converters live in `Models/SMAPI/Converters/`.

## Feature Landscape

### Table Stakes (developers won't trust the suite without these)

| # | Feature | Why Expected | Complexity | Notes |
|---|---------|--------------|------------|-------|
| T1 | **Test project in the solution, discoverable in Rider and via `dotnet test`** (`Stardrop.Tests.csproj` with `Microsoft.NET.Test.Sdk`, `xunit`, `xunit.runner.visualstudio`, `ProjectReference` to Stardrop) | Core Value in PROJECT.md. If Rider shows no gutter icons, nobody runs the tests. | LOW | Add a root `Stardrop.sln` containing both projects, or add the test project to `Stardrop/Stardrop.sln`. Update the `dotnet build "Stardrop"` calls in the workflows to explicit paths so they stay unambiguous. Use xUnit v2 (2.9.x). xUnit v3 on Microsoft.Testing.Platform is an opt-in alternative that Rider supports, but the Rider and coverlet interplay is less settled. Defer it. |
| T2 | **`InternalsVisibleTo` for the test assembly** | Several targets are `internal`. | LOW | Add `<InternalsVisibleTo Include="Stardrop.Tests" />` in `Stardrop.csproj`. Do not make types public just for tests. |
| T3 | **Pure-function table tests (`[Theory]` + `[InlineData]` / `MemberData`)** | Cheapest, highest-trust tests. They establish naming and style (`Method_Scenario_Expected`, per TESTING.md). | LOW | See the Stardrop mapping below. |
| T4 | **Temp-directory file-system fixture** (`TempDirectory : IDisposable`, unique per test, deleted on dispose) | `Pathing`, `ManifestParser`, `CollectionCache`, mod discovery and profile files all touch disk. Tests must not touch the real `%AppData%` or `~/.config`. | LOW | A ~20-line helper in `Stardrop.Tests/Support/`. Prefer real temp directories over a mocked file system (see anti-features). |
| T5 | **Injectable `HttpClient` / `HttpMessageHandler` and a stub handler for mocked HTTP** | Nexus, SMAPI and GitHub clients must be tested without the network. Today `new HttpClient()` is created per call. | MEDIUM | Production change: constructors take `HttpClient` (or a factory). Test change: a ~30-line hand-written `StubHttpMessageHandler` that returns canned responses and records requests. It fits the project's "hand-written fakes" convention. No library is required, though `RichardSzalay.MockHttp` is the common drop-in if the stub grows. Also asserts the `apiKey` header is sent and is not logged. |
| T6 | **Injected paths/settings instead of statics** (`Pathing`, `Program.settings`, `Program.helper`) | Without it, tests mutate process-wide state and cannot run in parallel. | MEDIUM-HIGH | Per PROJECT.md: constructor injection behind interfaces, with the statics kept as thin adapters. Start with a path provider object that `Pathing` forwards to. |
| T7 | **Deterministic time** (inject `System.TimeProvider`) | Cache expiry, update-check throttling and `NXM.Timestamp`/`UpdateCache` freshness cannot be tested otherwise. | LOW | `TimeProvider` is in-box in .NET 8, so no new abstraction is needed. Use `Microsoft.Extensions.TimeProvider.Testing`'s `FakeTimeProvider` in tests, or a trivial fake. Replace `DateTime.Now`/`UtcNow` only in the services being extracted. |
| T8 | **Service extraction with thin views** (non-UI logic out of `MainWindow.axaml.cs`, `MainWindowCollections.cs`, `MainWindowViewModel.cs`) | Prerequisite for every logic test; this is the point of the project. | HIGH | Extract by seam, not by file: pure logic first, then I/O services behind interfaces (`IModInstaller`, `IUpdateChecker`, `INexusClient`, `ISmapiLauncher`, `IProcessRunner`). Keep each extraction as a behaviour-preserving commit with characterization tests first. |
| T9 | **Test categories / traits** (`[Trait("Category","Unit")]`, and `Integration` for anything that touches real disk or processes) | Lets CI and developers filter (`--filter "Category!=Integration"`) and keeps the fast loop fast. | LOW | Two or three traits are enough. Do not build a taxonomy. |
| T10 | **CI test stage on PR and on push to the main branches, as a hard prerequisite of build/package** | The project goal: "CI blocks regressions". | LOW-MEDIUM | Add `dotnet test` to `build.yml`, which is already `verify-build` in `package-and-release.yml`. Extend the push trigger from `stable` to `development`/`main` as PROJECT.md specifies. Use `--no-build --configuration Release`, `--logger trx`, and `actions/upload-artifact@v4`. Verify the `stable`, `development` and `main` names against the real branch model. |
| T11 | **Coverage collection (Cobertura) + a human-readable report in CI** | A gate is meaningless if nobody can see what is covered. | LOW-MEDIUM | `coverlet.msbuild` with `CoverletOutputFormat=cobertura`. Render with ReportGenerator `MarkdownSummaryGithub` into `$GITHUB_STEP_SUMMARY`. This needs no third-party action and no extra token permissions, and it works on fork PRs. Upload the Cobertura XML and the HTML report as artifacts. |
| T12 | **Coverage gate: fail below 60% line coverage, scoped to the tested surface** | An explicit PROJECT.md requirement. | MEDIUM | `coverlet.collector` cannot enforce thresholds. Use `coverlet.msbuild` with `/p:Threshold=60 /p:ThresholdType=line /p:ThresholdStat=total`, or parse the Cobertura XML in a script step. The scoping decision is the hard part: see "Gate scope" below. |
| T13 | **Test results visible on failure** (TRX uploaded as an artifact, with failures in the job log) | Developers need to see why CI failed without re-running locally. | LOW | The `trx` logger plus `upload-artifact` with `if: always()` is sufficient. |
| T14 | **Cross-platform safety of tests** (no Windows paths, registry or case-insensitive-FS assumptions) | PROJECT.md: tests must pass on Linux CI. | LOW-MEDIUM | Build paths with `Path.Combine`. Keep registry code (`NXMProtocol`) behind an interface and do not unit test it. Gate OS-specific tests with an OS-conditional skip rather than hard-coded paths. |
| T15 | **Nullable cleanup: fix the CS86xx warnings and use non-null defaults in models** | An explicit requirement. `?` should mean "absence is a domain state". | MEDIUM-HIGH | Do it per area while that area is being extracted, not as one big-bang pass. It depends on T8, and it benefits from tests existing first (T3). |
| T16 | **Disabled test parallelism initially, then removed once statics are gone** | The existing suite disabled parallelism because `Pathing`/`Program.settings` are static. | LOW | `[assembly: CollectionBehavior(DisableTestParallelization = true)]` as a stopgap, with a tracked removal condition (T6 done for the tested areas). |

### Differentiators (valuable, not expected from a first suite)

| # | Feature | Value Proposition | Complexity | Notes |
|---|---------|-------------------|------------|-------|
| D1 | **`Directory.Build.props` + `.editorconfig` + `global.json`** | One place for `Nullable`, `LangVersion`, analyzers and SDK pinning. Guards the 10.0 local SDK vs 8.0.x CI drift. | LOW | Keep it minimal. Nothing exists today. `global.json` with `rollForward: latestFeature` pinned to 8.0.x. |
| D2 | **Nullable warnings as errors, ratcheted** | Stops null regressions after the cleanup. | LOW after T15, HIGH before | Set `<WarningsAsErrors>nullable</WarningsAsErrors>` (not blanket `TreatWarningsAsErrors`) once the warning count reaches zero. Before that, enable it per folder via `.editorconfig` or `#nullable` scoping, or keep the warnings visible without failing the build. Generated Avalonia XAML code can add noise. |
| D3 | **Roslyn analyzers with severity in `.editorconfig`** (`Microsoft.CodeAnalysis.NetAnalyzers`, plus a targeted `async void` rule such as VSTHRD100 from `Microsoft.VisualStudio.Threading.Analyzers`) | Mechanically prevents the debt in CONCERNS.md (`async void`, swallowed exceptions, per-call `HttpClient`). | MEDIUM | Enable a small set as warnings first. The ~88 broad `catch` sites mean full rule sets will flood the output. Start with `CA2000`, `CA1031` and `CA2007` suppressed or off, and tighten later. |
| D4 | **Characterization ("golden master") tests before extraction** | Proves the "no user-visible behaviour change" constraint during the large extractions (T8). | MEDIUM | Targeted: capture current output for update planning and reference matching, then refactor. This is not snapshot-everything (see anti-features). |
| D5 | **Test data builders / object mothers** (`ModBuilder`, `ManifestBuilder`, `CollectionBuilder`) | The `Mod`, `Manifest` and `Collection*` models are wide. Builders keep tests readable after the null cleanup. | MEDIUM | Add them when the third test needs the same object, not up front. |
| D6 | **Sample JSON fixtures as embedded resources** (real SMAPI `manifest.json` quirks, Nexus GraphQL responses, collection manifests) | Highest-value input for `ManifestParser`, converters and the clients. Real-world messy input is where bugs surface. | LOW-MEDIUM | Embed under `Stardrop.Tests/Fixtures/`. Sanitise Nexus data. Never include an API key. |
| D7 | **OS matrix for the test job** (ubuntu + windows + macos) | The app ships on all three platforms and path logic differs. | LOW | `strategy.matrix.os`. Costs about 3x the CI minutes. Run the coverage gate on the ubuntu leg only, so coverage is computed once. |
| D8 | **PR comment with coverage delta and test summary** (sticky comment) | Visible feedback in the PR itself. | MEDIUM | `$GITHUB_STEP_SUMMARY` (T11) already covers most of the value. A sticky PR comment needs `pull-requests: write`, which fork PRs do not get. A third-party action also needs SHA pinning (CONCERNS.md flags `@main` actions). Optional. |
| D9 | **Test-result publishing action** (`dorny/test-reporter` or `EnricoMi/publish-unit-test-result-action`) | Annotates failures on the PR. | LOW-MEDIUM | Needs `checks: write`, and on fork PRs a separate `workflow_run` workflow. TRX artifacts (T13) are enough for this repo's contributor model. |
| D10 | **Coverage excludes via attribute/globs** (`[ExcludeFromCodeCoverage]`, `ExcludeByFile`) | Makes the "tested code" definition explicit and reviewable. | LOW | See "Gate scope". |
| D11 | **Pre-commit/dev-loop helpers** (`dotnet watch test`, a `run-tests` script, a CONTRIBUTING.md section) | Lowers the barrier for a community contributor. | LOW | The repo has CONTRIBUTING.md. Add a "running tests" section. |
| D12 | **Pin all actions by SHA, with Dependabot for actions and NuGet** | Directly addresses the CONCERNS.md unpinned-action risk, and the test stage adds new third-party actions. | LOW | A `gh-actions-lock` skill is available. Pin the new actions you add. |
| D13 | **Mutation testing (Stryker.NET) on pure utilities** | Tests that assert something. | MEDIUM-HIGH | Overkill for now. Revisit once the suite is stable. |
| D14 | **Split a UI-free `Stardrop.Core` class library** | Cleaner coverage scope, with no Avalonia dependency in tests. | HIGH | Strong long-term design, but it expands the churn of this project (project files, namespaces, publish settings). Not recommended now. A single project with namespaced services and `InternalsVisibleTo` is enough. |

### Anti-Features (commonly requested, deliberately not built)

| Anti-Feature | Why Requested | Why Problematic | Alternative |
|--------------|---------------|-----------------|-------------|
| **Chasing 100% (or 80%+) coverage / gating on branch coverage** | Looks rigorous. | Drives tests of trivial property bags and generated code, and rewards assertion-free tests. The project already chose 60% line. | Gate 60% line on the declared tested surface. Track branch coverage as information only. Ratchet upward only when it is already exceeded by margin. |
| **Gating on global coverage that includes the 3,670-line code-behind** | "Coverage of the whole assembly" is the default. | Un-extracted views will dominate the denominator, so the gate is either impossible or meaningless. | Scope the gate (see "Gate scope"). |
| **Avalonia headless / UI automation tests** | Feels like complete coverage. | Already out of scope in PROJECT.md. It is slow and flaky on CI, and tied to Avalonia 0.10 APIs that will be migrated. | Keep views as event wiring only. Test view models and services. |
| **DI container** (`Microsoft.Extensions.DependencyInjection`) | The conventional answer to testability. | Out of scope in PROJECT.md. It forces reworking app bootstrap and Avalonia view construction. | Constructor injection with a manual composition root, and statics kept as adapters. |
| **Mocking everything with a mocking framework / mocking static adapters** | Speed of writing. | Interaction-style tests lock in implementation and break on every refactor, which is exactly what this project does. | Hand-written fakes (a project convention) and state-based assertions. Allow NSubstitute only if hand fakes get repetitive. |
| **Abstracting the file system (`System.IO.Abstractions`)** | Popular for "pure" unit tests. | Adds an abstraction through all file code. Mock file systems diverge from real behaviour (case sensitivity, locking, `FileShare.None`), which matters for `Links.json`. | Real temp directories (T4). |
| **Snapshot-testing everything (Verify/Snapshooter on every model and view model)** | Fast to produce many tests. | Brittle, unreviewed approvals, and noisy diffs from timestamps and paths. | Targeted characterization tests (D4) and explicit asserts. Use snapshots only for large stable payload parses, if at all. |
| **Testing private methods / reflection into code-behind** | A way to get coverage without extraction. | Defeats the extraction goal and breaks on every move. | Extract the logic. |
| **Live-API integration tests (Nexus, GitHub, SMAPI) in the default suite** | "Real" confidence. | Needs a secret API key, rate limits (CONCERNS.md notes none are handled), and flaky CI. | Mocked HTTP with recorded fixtures (T5, D6). Optional manual-trigger workflow later. |
| **Unit-testing the Windows registry or process spawning (`NXMProtocol`, `SMAPI.Process`, self-update scripts)** | Part of the app's risky behaviour. | Cannot run on a Linux runner, and machine-state side effects. | Hide behind `IProcessRunner` / protocol-registrar interfaces and test the argument construction only. |
| **Blanket `TreatWarningsAsErrors` on day one** | Strictness. | The ~88 broad catches, generated XAML code and the existing warnings would break the build immediately and block the whole project. | Ratchet: `WarningsAsErrors=nullable` after cleanup (D2). |
| **Big-bang refactor PR** | "Do the whole extraction at once". | Unreviewable, and breaks the no-behaviour-change constraint. | Per-seam extraction, each with tests first. |
| **Adding the MSTest project from `stardrop-test-support`** | It already exists. | Two frameworks in one repo confuse Rider discovery and CI. | Single xUnit project. |

## Feature Dependencies

```
T1 test project in solution ──requires──> T2 InternalsVisibleTo
        │
        ├──requires──> T3 pure-function tests (no production change needed)
        │                   └──> T9 traits, T4 temp-dir fixture
        │
        ├──enables──> T10 CI test stage ──requires──> T13 results artifact
        │                  └──enables──> T11 coverage + report ──requires──> T12 gate
        │                                         ▲
        │                                         └── needs gate scope decision (D10) BEFORE T12
        │
T6 injected paths/settings ──requires──> T8 service extraction
T5 injectable HttpClient ──requires──> T8 service extraction (clients)
T7 TimeProvider ──requires──> T8 (cache / update-check services)
T8 extraction ──requires──> D4 characterization tests (for risky areas)
T6 ──enables──> T16 parallel execution (removal of parallel-disabled stopgap)
T15 nullable cleanup ──enables──> D2 warnings-as-errors ──enables──> D3 strict analyzers
D1 Directory.Build.props ──hosts──> D2, D3, T2 (optional placement)
T12 gate ──conflicts──> un-scoped global coverage of code-behind (anti-feature)
D7 OS matrix ──enhances──> T10 (gate runs on ubuntu leg only)
D8/D9 PR comments ──requires──> extra permissions / pinned actions (D12)
```

### Dependency Notes

- **T1 before everything.** T3 (pure tests) needs no production refactor, so the first runnable suite and the first CI gate can ship before any extraction. This de-risks the project.
- **T12 requires a scope decision.** Decide what "tested code" is before turning the gate on. Otherwise the gate either fails from day one or is set so low it means nothing.
- **T5, T6, T7 depend on T8.** Injection seams are created as part of extraction. Extract one service at a time, so each extraction PR adds its own tests and fakes.
- **T15 should follow extraction per area.** Nullable fixes in code that is about to move are wasted. Do them in the new services, then in the remaining models.
- **D2 depends on T15.** Flipping the switch earlier blocks the build.
- **T16 depends on T6.** Parallel tests are safe only when the code under test has no process-wide state.
- **T10 and the existing workflows.** The `verify-build` reuse means the test job belongs in `build.yml` or a new `test.yml` called from it. A separate workflow that is not in `needs:` will not gate packaging.

## Gate scope (the decision that makes T12 workable)

PROJECT.md says "60% line coverage on the tested code". With about 8.4k lines in the three main files alone and none of it extracted, an assembly-wide figure would be well under 60% for most of the project. Options, in order of recommendation:

1. **Exclude by file/namespace.** Exclude `**/Views/**`, `**/*.axaml.cs`, `**/obj/**`, generated code and `Program.cs`, and include everything else (`Utilities`, `Models`, `ViewModels`, extracted services). The gate measures the logic layer, and the exclusion list shrinks as views get thinner. Implement it with `ExcludeByFile` and `ExcludeByAttribute=GeneratedCode,CompilerGenerated,ExcludeFromCodeCoverage`.
2. **Include only the extracted-services namespace** (`[Stardrop.Services.*]*`). This is stricter but needs the namespace to exist first.
3. **Ratchet.** Store the current figure, fail on any drop, and raise the floor toward 60%. This is more work and is not required for the stated goal.

Whichever is chosen, put the list in `Directory.Build.props` or the test csproj and keep it reviewable. Exclusions are also visible in code review.

## Stardrop area mapping

| Area | Target | Needs production change? | Test style | Notes / traps |
|------|--------|--------------------------|------------|---------------|
| Pure utilities | `Pathing.GetSafePathSegment`, `ReplaceInvalidFileNameCharacters` | No | `[Theory]` tables | Cross-OS: invalid-char sets differ on Windows and Linux. Assert the contract, not a hard-coded set. |
| | `Pathing` default/home/mod/collection path getters | Yes (T6) | Temp dir + path provider | Static `defaultGamePath`, `defaultModPath` and `defaultHomePath` currently leak between tests. |
| | `ManifestParser.GetData` | No | `[Theory]` + fixtures (D6) | Real SMAPI manifests contain comments, trailing commas, BOMs and newlines inside strings. Note that the fallback path re-deserialises and can still throw `JsonException`, which is a likely test-found bug. The null-return contract needs a decision, per the nullable goal. |
| | `ManifestParser.GetDataAsync` (SharpCompress `IArchiveEntry`) | Maybe | Build a small zip in a temp dir | Needs a real archive, so create it with `System.IO.Compression` or SharpCompress in the fixture. |
| | NXM link parsing (`NXM.CalculatePurpose`, `NexusClient.NxmModPattern`/`NxmCollectionPattern`, `NXMProtocol` parsing) | Slight (move patterns/parse to a pure class, keep the registry code separate) | `[Theory]` | Today the parse depends on `NexusClient` statics. Watch regex-escaped links (`Regex.Unescape`). |
| | `EnumParser` (`GetDescription`, null enum) | No | `[Theory]` | Salvageable from `a230bf0`. |
| | JSON converters (`BooleanConverter`, `BooleanConverterAssumeTrue`, others in `Models/SMAPI/Converters`) | No | Serialize/deserialize round trips | Include malformed and edge inputs. |
| | Semver compare (the `semver` package plus bespoke comparisons in `Mod.cs`, `SMAPI.cs`, `CollectionReferenceMatcher.cs`) | Yes: consolidate into one `VersionComparer` | `[Theory]` | The same comparison appears in about 6 files. Extract first, then test once, covering pre-release tags, 4-part versions, `null`/empty and "1.0" vs "1.0.0". |
| | `HyperlinkParser`, `Translation` fallbacks | No / slight | `[Theory]`, key-parity test across `i18n/*.json` | The i18n key-parity check is a cheap high-value test (CONCERNS.md lists localization as a gap). |
| Collections logic | `CollectionReferenceMatcher` | Likely none | State-based tests with built mod lists (D5) | Matching by Nexus mod and file ID plus version comparison. Performance scans (repeated passes) are a candidate for a later index refactor, which tests will protect. |
| | `CollectionUpdatePlan`, `CollectionInstall` | Yes: separate planning (pure) from execution (I/O, downloads) | Plan in/out tests, characterization (D4) | Highest-risk logic per CONCERNS.md ("duplicate installs"). |
| | `CollectionCache` | Yes: injectable path and `TimeProvider` (T6, T7) | Temp dir, corrupt-file cases | Assert the "corrupt cache silently resets" behaviour as a deliberate decision (log and reset), not an accident. |
| View models | `MainWindowViewModel` filtering/grouping (`DisplayFilter`, `ModGrouping`, `ModSourceFilter`) | Yes: pull the filter/group predicates into a pure `ModListFilter`/`ModGrouper` | State-based | Do not instantiate the full view model if it constructs Avalonia types (`Bitmap`). Test the extracted predicates. ReactiveUI usually switches to an immediate scheduler under a test runner, but verify (MEDIUM). |
| | Profile editing / save (`Profile`, `ProfileExternal`, `SaveProfileChanges`) | Yes: a `ProfileService` over a path provider | Temp dir round trips | Settings/profile serialization is listed in CONCERNS.md as untested (medium). |
| | `UpdateEndorsements` / `UpdateThumbnails` (`async void`) | Yes: convert to `async Task` | Async tests with a stub client | Cannot be awaited in tests today. Fixing the signature is the "bug surfaced by tests" case. |
| Clients | `NexusClient` / `NexusClientCollections` (GraphQL and REST) | Yes: injectable `HttpClient`, with the static `Client` held by an adapter | Stub handler with recorded JSON fixtures | Assert request shape (headers, GraphQL query) and error mapping (401, 403, 429 and malformed JSON). The `apiKey` header must not reach the log. |
| | `SMAPI` update-check client | Yes | Stub handler | The `SMAPI.cs` launch code (`bash -c`) is process spawning: test the command-building function only. |
| | `GitHub` (latest release parsing, the two TODOs) | Yes, and convert to async | Stub handler | Includes rate-limited and non-200 responses. |

## MVP Definition

### Launch With (Phase 1: "suite exists and gates")

Delivers the Core Value early, with no refactoring risk.

- [ ] T1, T2: test project in the solution, Rider and `dotnet test` both work, with `InternalsVisibleTo`.
- [ ] T3, T4, T9, T14: first real tests on pure utilities (`Pathing` segment helpers, `ManifestParser`, NXM parsing, `EnumParser`, JSON converters, version compare as it exists today).
- [ ] T10, T13: CI test stage inside `build.yml` (so it gates packaging), TRX artifact, trigger on PR and on pushes to the real main branches.
- [ ] T11, T12: coverage collected with the report in the job summary. Gate scope decided and the 60% gate enabled only once the figure on the scoped surface is already above it, so the first PR does not fail.
- [ ] D1 (minimal): `global.json`, and `Directory.Build.props` if shared settings are needed.

### Add After Validation (Phase 2 to 4: extraction + injection)

- [ ] T5, T6, T7, T8: extract per seam with injected HTTP/paths/time. Collections logic first (pure and high-risk), then the clients, then the view-model logic. Add D4 characterization tests before each risky extraction.
- [ ] D5, D6: builders and fixtures as duplication appears.
- [ ] T15 (per area) and T16 (remove the parallelism stopgap once the statics are gone for the tested areas).
- [ ] Fix bugs the tests surface (`async void` view-model methods, `ManifestParser` fallback throw, swallowed exceptions).

### Future Consideration (after the milestone)

- [ ] D2, D3: warnings-as-errors for nullable, then a small analyzer set, once warnings reach zero.
- [ ] D7: OS matrix, once tests are stable (about 3x CI cost).
- [ ] D8, D9: PR comment and annotation, only if contributors ask.
- [ ] D12: SHA-pin the actions you add, plus Dependabot.
- [ ] D13, D14: mutation testing, and a UI-free `Stardrop.Core` library. Revisit with the .NET 10 and Avalonia 11 work.

## Feature Prioritization Matrix

| Feature | Developer Value | Implementation Cost | Priority |
|---------|-----------------|---------------------|----------|
| T1 test project in solution (Rider + CLI) | HIGH | LOW | P1 |
| T2 InternalsVisibleTo | HIGH | LOW | P1 |
| T3 pure-function tests | HIGH | LOW | P1 |
| T4 temp-dir fixture | HIGH | LOW | P1 |
| T10 CI test stage gating package/release | HIGH | LOW-MEDIUM | P1 |
| T11 coverage report in job summary | MEDIUM | LOW-MEDIUM | P1 |
| T12 coverage gate (scoped, 60% line) | HIGH | MEDIUM | P1 |
| T13 TRX artifacts | MEDIUM | LOW | P1 |
| T9 traits | MEDIUM | LOW | P1 |
| T14 cross-platform-safe tests | HIGH | LOW-MEDIUM | P1 |
| T16 parallelism stopgap | MEDIUM | LOW | P1 |
| T5 injectable HttpClient + stub handler | HIGH | MEDIUM | P1 (with the client phase) |
| T6 injected paths/settings | HIGH | MEDIUM-HIGH | P1 (with extraction) |
| T7 TimeProvider | MEDIUM | LOW | P2 |
| T8 service extraction | HIGH | HIGH | P1 |
| T15 nullable cleanup | HIGH | MEDIUM-HIGH | P1 |
| D4 characterization tests | HIGH | MEDIUM | P2 |
| D5 builders | MEDIUM | MEDIUM | P2 |
| D6 JSON fixtures | HIGH | LOW-MEDIUM | P2 |
| D1 build props / global.json / editorconfig | MEDIUM | LOW | P2 |
| D2 nullable warnings-as-errors | MEDIUM | LOW (after T15) | P2 |
| D3 analyzers | MEDIUM | MEDIUM | P3 |
| D7 OS matrix | MEDIUM | LOW | P2/P3 |
| D8 PR coverage comment | LOW-MEDIUM | MEDIUM | P3 |
| D9 test-report action | LOW | LOW-MEDIUM | P3 |
| D10 explicit coverage excludes | HIGH | LOW | P1 (part of T12) |
| D12 SHA-pin / Dependabot | MEDIUM | LOW | P2 |
| D13 mutation testing | LOW | HIGH | P3 |
| D14 Stardrop.Core split | MEDIUM | HIGH | P3 |

**Priority key:** P1 = needed for the milestone's stated goal; P2 = should have when the dependency is met; P3 = defer.

## Reference practice analysis

| Capability | Typical mature OSS .NET desktop/CLI repo | Stardrop today | Our approach |
|------------|-------------------------------------------|----------------|--------------|
| Test project + framework | A single xUnit (or NUnit) project, `Foo.Tests`, in the solution | None (stale `bin/obj`); xUnit tests and an MSTest project sit on side branches | One xUnit project, salvage only what compiles against `development` |
| CI test stage | `dotnet test` on PR + push, packaging `needs: test` | Build only, no tests | Put it in `build.yml` so the existing `verify-build` gate carries it |
| Coverage | coverlet + ReportGenerator, a badge or Codecov, soft thresholds | None | coverlet.msbuild + ReportGenerator job summary, hard 60% gate on the scoped surface |
| Mocked HTTP | `HttpMessageHandler` stub or MockHttp | `new HttpClient()` per call | Injectable client + stub handler |
| File system | Real temp dirs, or an abstraction layer for large projects | Real paths via statics | Real temp dirs, injected path provider |
| Time | `TimeProvider` (.NET 8+) or a custom `IClock` | `DateTime` calls | `TimeProvider` |
| Static analysis | `.editorconfig`, `Directory.Build.props`, nullable as errors | `Nullable=enable` only | Ratchet toward `WarningsAsErrors=nullable` |
| OS matrix | Common for cross-platform apps | Ubuntu build only | Defer until the suite is stable |

The "typical" column reflects general practice from training knowledge rather than a citation-by-citation survey (MEDIUM confidence). The coverlet behaviour is verified below.

## Sources

- Repo files read: `.planning/PROJECT.md`, `.planning/codebase/CONCERNS.md`, `.planning/codebase/TESTING.md`, `Stardrop/Stardrop.csproj`, `Stardrop/Stardrop.sln`, `.github/workflows/build.yml` and `package-and-release.yml`, `Stardrop/Utilities/Internal/ManifestParser.cs`, `Stardrop/Models/Nexus/Web/NXM.cs`, and the `Pathing`/`GitHub` signatures. HIGH confidence for repo facts.
- Coverlet threshold behaviour, `coverlet.collector` lacking threshold validation and `coverlet.msbuild` `/p:Threshold` + `/p:ThresholdType`: [coverlet MSBuild integration docs](https://github.com/tonerdo/coverlet/blob/master/Documentation/MSBuildIntegration.md), [NuGet: coverlet.msbuild](https://www.nuget.org/packages/coverlet.msbuild), [threshold validation for code coverage in net5 (Q&A)](https://kiwix.lema.org/stackoverflow.com_en_all_2023-11/questions/68292034/threshold-validation-for-code-coverage-in-net5). MEDIUM-HIGH. The newest coverlet.msbuild version was not confirmed, so check NuGet when pinning.
- ReportGenerator `MarkdownSummaryGithub` and `$GITHUB_STEP_SUMMARY`: [ReportGenerator](https://github.com/danielpalme/ReportGenerator), [ReportGenerator integration wiki](https://github.com/danielpalme/ReportGenerator/wiki/Integration), [GitHub blog: job summaries](https://github.blog/news-insights/product-news/supercharging-github-actions-with-job-summaries/). MEDIUM. The exact output filename was not checked on the official wiki.
- xUnit v3 / Microsoft.Testing.Platform and Rider support: [xUnit.net v3 MTP docs](https://xunit.net/docs/getting-started/v3/microsoft-testing-platform), [xunit.v3.mtp-v1 on NuGet](https://www.nuget.org/packages/xunit.v3.mtp-v1/). MEDIUM. This is the basis for the "stay on xUnit v2 for now" recommendation.
- `System.TimeProvider` in .NET 8, `FakeTimeProvider`, `InternalsVisibleTo` item syntax and `WarningsAsErrors`: from training knowledge, not re-verified in this session (MEDIUM).

## Gaps

- The nullable warning count was not measured. The sandboxed `dotnet build` failed, and the local SDK is 10.0.404. Measure it with a clean build in the planning phase, because it sizes T15 and decides when D2 can land.
- Whether `dotnet build "Stardrop"` is ambiguous (the folder holds both a `.csproj` and a `.sln`) was not checked. Workflows should use explicit file paths once a second project is added.
- Whether `Stardrop.Tests/` is git-ignored or merely untracked (TESTING.md says ignored, but `git check-ignore` printed nothing) needs a quick check. It matters for committing the new project.
- ReactiveUI behaviour when view models are constructed in tests (scheduler, `Bitmap`/Avalonia platform dependencies) needs a spike on the first view-model extraction.

---
*Feature research for: testability and code-health initiative, Stardrop (.NET 8 / Avalonia 0.10)*
*Researched: 2026-12-21*
