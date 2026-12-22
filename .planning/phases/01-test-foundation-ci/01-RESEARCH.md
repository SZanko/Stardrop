# Phase 1: Test Foundation & CI - Research

**Researched:** 2026-12-21
**Domain:** xUnit v2 test project retrofit, coverlet.msbuild scoped coverage, POSIX pre-commit hook, GitHub Actions gating and SHA pinning, Nix devShell for .NET 8
**Confidence:** MEDIUM-HIGH. Everything below was either probed in a scratch copy of the repo this session (tagged `[VERIFIED: probe]`) or read from a file/URL. Two things could not be proven here because the sandbox only has the .NET 10 SDK: that `dotnet test` works with Microsoft.NET.Test.Sdk 18.13.0 on a real .NET 8 SDK, and that coverlet records non-zero hits on .NET 8 (see Pitfall 1). Both must be proven by the first CI run and by `nix develop`.

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions

#### .NET SDK pinning & dev environment
- **D-01:** Add a `flake.nix` at the repo root with a devShell that provides `dotnet-sdk_8`, plus a `.envrc` (`use flake`) for direnv users. The user develops on NixOS and currently has only the .NET 10.0.404 SDK installed system-wide. The migration to a test structure must happen on .NET 8. Commit `flake.lock` too. — **Reversibility:** reversible
- **D-02:** `global.json` pins the .NET 8 SDK **strictly**: `8.0.x` with `rollForward: latestFeature`, NOT `latestMajor`. Building outside the devShell on a machine with only .NET 10 must fail loudly instead of silently using SDK 10. CI's `actions/setup-dotnet` (8.0.x) satisfies it.
- **D-03:** **TINF-02 and success criterion 1 are reworded.** The wording "runs on a machine with only the .NET 10 runtime" no longer holds as a build requirement. New meaning: tests build and run inside the flake devShell (.NET 8 SDK) and on CI's .NET 8 SDK. Keep `RollForward=Major` in `Stardrop.Tests.csproj` only, so already-built test binaries can still execute on a 10-only runtime (for example Rider's runner). The planner should update the TINF-02 text in `.planning/REQUIREMENTS.md` and criterion 1 in `.planning/ROADMAP.md` to match.

#### Initial test content
- **D-04:** At the end of Phase 1 the suite contains (a) tests for the shared temp-directory fixture and its destructive-path guard (TINF-04), tagged appropriately, and (b) `EnumParserTests` ported from the `claude-refactor` commit `a230bf0` (`git show a230bf0:Stardrop.Tests/EnumParserTests.cs`). Adapt it as needed: it must not depend on `ILogger` or other types not present on `development`. Tag it `Category=Unit`.
- **D-05:** Do NOT port `ModConfigServiceTests`, `ModDiscoveryServiceTests`, `NexusWebsocketMessageTests`, `ILogger`/`NullLogger` or the services from `a230bf0` in this phase. They belong to seams and extraction work (Phases 2–4). `NexusWebsocketMessageTests` may fit Phase 2 characterization.
- **D-06:** Ignore the MSTest `Stardrop.Test/` project on the `stardrop-test-support` branch/worktree. xUnit is locked. That branch is reference material only.

#### Pre-commit hook
- **D-07:** The hook runs only `Category=Unit` tests (`--filter Category=Unit`). Integration tests run in CI only.
- **D-08:** One POSIX `sh` script at `.githooks/pre-commit`, with no PowerShell variant. Git for Windows' bundled sh covers Windows users. Enable it with `git config core.hooksPath .githooks`, documented in `CONTRIBUTING.md` (HOOK-03).
- **D-09:** Skip rule per HOOK-02: run tests only when staged files include `*.cs`, `*.csproj`, `*.sln`, `*.props`, or `*.axaml`.
- **D-10:** `git commit --no-verify` is a documented, allowed escape hatch, because CI is the real gate. If `dotnet` is not on PATH, the hook **fails** with a hint to enter the devShell (`nix develop` / direnv). It does not silently skip.

#### CI layout
- **D-11:** `build.yml` gets a separate `test` job, and the existing `build` job declares `needs: test`. Callers that `uses: ./.github/workflows/build.yml` (`package-and-upload.yml`, and through it the version/nightly paths) inherit the gate via `workflow_call`. The planner must verify that `package-and-release.yml`, `version-build.yml` and `nightly-build.yml` all reach `build.yml` (or the test job). Any path that packages without going through it must be wired in (CI-02).
- **D-12:** Add `development` to `build.yml`'s `push.branches`. Today it only lists `stable` (CI-01).
- **D-13:** Pin **every** third-party action in **all** workflows to a full commit SHA, with a trailing `# vX.Y.Z` comment. This includes `Nexus-Mods/upload-action@main`, `softprops/action-gh-release@v2`, `actions/github-script@v7`, checkout, setup-dotnet, upload- and download-artifact, and any new ReportGenerator action. This goes beyond the strict "added or touched" wording of HARD-05.
- **D-14:** Work lands on the fork `SZanko/Stardrop` `development` first and may be PR'd to `Floogen/Stardrop` upstream later. The test job must work for PRs from forks: no secrets, a read-only `GITHUB_TOKEN` (`permissions: contents: read`, plus whatever the job summary needs), and artifacts uploaded with `if: always()` (CI-05).

### Claude's Discretion
- How the destructive-path guard works (a test-mode temp-root registry, an injected root, or similar), provided TINF-04 holds and production behaviour does not change.
- Where the coverage scope lives (`coverlet.msbuild` properties in the test csproj vs `Directory.Build.props` vs a runsettings file), provided it is committed and matches TINF-07. Use `coverlet.msbuild` 10.1.1 only, never `coverlet.collector`. Phase 1 sets no threshold, or a non-failing one.
- What goes into the minimal `Directory.Build.props` (HARD-01).
- The ReportGenerator invocation (dotnet tool vs pinned action) for the job summary.
- Whether `Stardrop.Tests` is added to the existing `Stardrop/Stardrop.sln`. It must be, for Rider (TINF-01), but the exact project path layout is up to you.

### Deferred Ideas (OUT OF SCOPE)
- Porting the `ModConfigService`/`ModDiscoveryService`/`ILogger` work from `claude-refactor` → Phases 3–4 (seams/extraction).
- `NexusWebsocketMessageTests` from `a230bf0` → candidate for Phase 2 characterization.
- A PowerShell hook variant → not planned. Revisit only if a Windows contributor needs it.
</user_constraints>

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|------------------|
| TINF-01 | Rider sees `Stardrop.Tests` xUnit v2.9.3 project in `Stardrop/Stardrop.sln` | `dotnet sln Stardrop/Stardrop.sln add Stardrop.Tests/Stardrop.Tests.csproj` produced `"..\Stardrop.Tests\Stardrop.Tests.csproj"` entry in probe; package set verified on nuget.org (Standard Stack) |
| TINF-02 | Tests run via `dotnet test` (reworded per D-03: devShell .NET 8 SDK and CI .NET 8 SDK) | global.json probe (Pitfall 2), RollForward probe, flake skeleton, proposed rewording text |
| TINF-03 | `InternalsVisibleTo("Stardrop.Tests")` | `<InternalsVisibleTo Include="Stardrop.Tests" />` item compiled; internal `EnumParser` reached by tests in probe |
| TINF-04 | Per-test temp dir fixture + destructive-path guard | `TempDirectory`/`PathGuard` design and skeleton (Code Examples) |
| TINF-06 | Test output git-ignored, stale `Stardrop.Tests/bin|obj` removed | `.gitignore` audit: `TestResults/` already ignored via line 37; coverage output path decision; stale dirs listed |
| TINF-07 | Committed coverage scope | coverlet `Include` / `ExcludeByFile` / `ExcludeByAttribute` properties probed: 4,873 valid lines, only Models/Utilities/ViewModels files |
| TINF-08 | `Category` traits Unit / Integration | `[Trait("Category","Unit")]` + `--filter Category=Unit` probed (17 of 17), `Category=Integration` matches none and exits 0 |
| CI-01 | Test job on every PR and on push to `development`/`stable` | build.yml trigger edit; fork-PR safe job skeleton |
| CI-02 | Test job gates packaging/release | Gate-path analysis of all 9 workflows (CI Architecture) |
| CI-04 | ReportGenerator summary in job summary | `dotnet-reportgenerator-globaltool` 5.6.3 local tool; `SummaryGithub.md` and `Summary.txt` file names probed |
| CI-05 | TRX and Cobertura uploaded on every run | TRX yes; **Cobertura is not produced when tests fail** (probed) - decision needed (Pitfall 3) |
| CI-06 | Explicit project file in every build/publish | `dotnet build Stardrop` resolves to `Stardrop.sln` (probed); 6 publish sites in package.yml |
| HOOK-01 | Version-controlled pre-commit hook blocks failing tests | Hook skeleton |
| HOOK-02 | Hook skips when no relevant staged files | `git diff --cached -z` filter; quoting pitfall |
| HOOK-03 | One documented command to enable | `git config core.hooksPath .githooks`; `.gitattributes` LF rule |
| HARD-01 | `global.json` pin + minimal `Directory.Build.props` | global.json must use `8.0.100`, not `8.0.x` (probed); props content recommendation |
| HARD-05 | Actions pinned to SHAs | SHA table below, verified with `git ls-remote` this session |
</phase_requirements>

## Project Constraints (from CLAUDE.md)

Source: `/home/stefan/Dokumente/build/Stardrop/.claude/CLAUDE.md` (read this session).

- Stay on `net8.0` + Avalonia 0.10.22. Upgrades are out of scope.
- Test framework is xUnit. Tests must be discoverable in Rider (solution must include the test project).
- No user-visible behaviour change. Tests must pass on Linux CI runners and must not assume Windows paths or registry.
- Coverage gate is 60% line coverage on tested code (blocking only in Phase 8; Phase 1 reports only).
- C# style for new files: block-scoped `namespace X { }`, Allman braces, 4-space indent, `_camelCase` private fields, `is null` / `is not null`, interpolated strings (no `String.Format`), UTF-8 BOM preserved when editing existing files (e.g. `Stardrop/Stardrop.csproj` starts with a BOM; `Stardrop/Utilities/Internal/EnumParser.cs` too).
- Note: the a230bf0 `EnumParserTests.cs` uses a file-scoped namespace. CLAUDE.md says new files use the block style, so convert it when porting.
- Prefer `internal` types for non-UI logic so tests reach them via `InternalsVisibleTo`; do not widen accessibility to `public` for tests.
- Log via `Program.helper.Log` in app code. Tests must not construct `Helper` (it registers global trace listeners).
- GSD workflow: do not edit outside a GSD workflow. The working tree has an uncommitted user edit to `Stardrop/ViewModels/FlexibleOptionWindowViewModel.cs`; plans must stage explicit paths only and never `git add -A`.

## Summary

The phase is plumbing, and most risk is in the plumbing details rather than in the test code. A scratch copy of the repo (outside the repo, in the session scratchpad) with a net8.0 xUnit project, `InternalsVisibleTo`, coverlet.msbuild 10.1.1 and the ported `EnumParserTests` built and passed 17 of 17 tests, the `Category=Unit` filter selected all 17, and the coverage scope filter produced a Cobertura file containing only `Models/`, `Utilities/` and `ViewModels/` sources (4,873 valid lines, 57 files). So the project layout, package set and scope filter are sound.

Six facts change the plan relative to CONTEXT.md and the prior research, and the planner must act on them: (1) `global.json` cannot contain `"version": "8.0.x"`: the SDK 10 muxer silently ignored it and used SDK 10, so use `8.0.100` with `latestFeature` (probed). (2) coverlet.msbuild writes no Cobertura file when any test fails, so success criterion 5 ("Cobertura uploaded on failed runs too") cannot hold as written (probed). (3) Once `Stardrop.Tests` is in `Stardrop/Stardrop.sln`, `dotnet build Stardrop` and `dotnet publish Stardrop` in the current workflows resolve to the solution, not the project (probed), so CI-06 is a correctness fix and not tidying; also `package.yml` has no `setup-dotnet` step, so the new strict `global.json` can break its publishes on runner images that no longer carry SDK 8. (4) Every action pinned today (`@v4`, `@v7`, `@v2`) declares `using: node20`, and GitHub's September 2026 notice says Node 20 is gone from runners, so the SHA pin should land on node24 releases. (5) coverlet reported 0 covered lines even for a trivial two-file project under SDK 10 in this sandbox, so a coverage number from here is not evidence; a sanity check must exist in CI. (6) `.NET 8` went out of support on 2026-11-10, which matters for nixpkgs and runner-image longevity but not for this phase's correctness.

**Primary recommendation:** Build in this order: flake + `global.json` + `Directory.Build.props` + ignore/attributes housekeeping, then the test project with fixture and traits, then the hook, then CI (test job, explicit project paths, node24 SHA pins, `setup-dotnet` in `package.yml`, `pattern: release-artifacts-*` on downloads), then the REQUIREMENTS/ROADMAP rewording. Put coverage scope in `Stardrop.Tests.csproj` as coverlet properties, install ReportGenerator as a local dotnet tool, and make the job summary degrade gracefully when no Cobertura exists.

## Architectural Responsibility Map

| Capability | Primary Tier | Secondary Tier | Rationale |
|------------|-------------|----------------|-----------|
| Test discovery/execution | Test project (`Stardrop.Tests`) | IDE (Rider adapter) / `dotnet test` | VSTest adapters live in the test project's package set |
| Access to internal app types | App project (`Stardrop.csproj`) | Test project | `InternalsVisibleTo` is an assembly attribute on the app |
| Temp dir isolation and destructive-path guard | Test project infrastructure | - | Production code must not change; the guard is enforced by the only code that can create roots |
| Coverage scope | Test project (`coverlet.msbuild` properties) | CI (switches only) | One committed source of truth shared by Rider, CLI and CI |
| Coverage reporting/summary | CI job | Local dotnet tool | ReportGenerator renders; it does not gate in Phase 1 |
| Test gating of packaging | `build.yml` (`test` job + `needs`) | Callers via `workflow_call` | Callers already depend on `verify-build` |
| Pre-commit test run | Repo-level hook script | CONTRIBUTING.md | Version-controlled, opt-in via `core.hooksPath` |
| SDK pinning | `global.json` | Nix flake devShell, `setup-dotnet` | Local, CI and hook all read the same pin |

## Standard Stack

### Core (test project `Stardrop.Tests`)

All versions confirmed on the NuGet v3 flat container on 2026-12-21 (`api.nuget.org/v3-flatcontainer/<id>/index.json`) `[VERIFIED: NuGet registry]`. Package IDs come from the official xUnit and coverlet documentation and are locked by the user (STATE.md, CONTEXT.md).

| Library | Version | Purpose | Why Standard |
|---------|---------|---------|--------------|
| `xunit` | 2.9.3 | Test framework (v2, locked) | Last v2 release; VSTest-native so coverlet.msbuild works. Latest 2.x on registry is 2.9.3. Depends on `xunit.core` 2.9.3, `xunit.assert` 2.9.3, `xunit.analyzers` 1.18.0 (nuspec) |
| `Microsoft.NET.Test.Sdk` | 18.13.0 | Test host / VSTest entry | Latest stable on registry; has a `net8.0` dependency group (nuspec). Worked on SDK 10 in the probe; **not yet proven on SDK 8**. Fallback: 17.14.1 (also built and ran in the probe on SDK 10) |
| `xunit.runner.visualstudio` | 3.1.5 | VSTest adapter for `dotnet test` and CI | Has a `net8.0` group (nuspec). 4.0.2 is the latest; 3.1.5 is the conservative pick that supports v2 tests. Set `PrivateAssets=all` |
| `coverlet.msbuild` | 10.1.1 | Instrumentation and Cobertura output | User-locked. Instruments `BeforeTargets="VSTest"` when `VSTestNoBuild` is true, so `--no-build` works with 10.x (read from `coverlet.msbuild.targets`). Never combine with `coverlet.collector` |

### Supporting / tooling

| Tool | Version | Purpose | When to Use |
|------|---------|---------|-------------|
| `dotnet-reportgenerator-globaltool` | 5.6.3 | Cobertura to `SummaryGithub.md` / `Summary.txt` | Local tool in `.config/dotnet-tools.json`. The package ships `tools/net8.0/any` (verified by listing the nupkg), so it runs on the SDK 8 runtime |
| `danielpalme/ReportGenerator-GitHub-Action` | v5.6.3 = `fd404d06b34ea07a99ad9bf691bfc0b2cb9fcdb4` | Alternative to the local tool | Only if a third-party action is preferred. Not recommended: adds a pin to maintain and cannot be used locally |

### Alternatives Considered

| Instead of | Could Use | Tradeoff |
|------------|-----------|----------|
| Local dotnet tool for ReportGenerator | Pinned marketplace action | Action = one more SHA to pin and update; tool = same version locally and in CI, no new action |
| `coverlet.msbuild` properties in test csproj | `runsettings` / `Directory.Build.props` | runsettings is for the collector, which is excluded. Props in `Directory.Build.props` would apply to every project; csproj keeps scope next to the test project |
| xunit.runner.visualstudio 3.1.5 | 4.0.2 | Both run v2; 4.0.x notes cover v3. No reason to take the newer major here |

**Installation (run inside the devShell, from the repo root):**
```bash
dotnet new tool-manifest                      # creates .config/dotnet-tools.json
dotnet tool install dotnet-reportgenerator-globaltool --version 5.6.3
dotnet sln Stardrop/Stardrop.sln add Stardrop.Tests/Stardrop.Tests.csproj
```
Do not use `dotnet new xunit` (the SDK 10 template may scaffold xunit v3); write the csproj by hand (skeleton below).

**Version verification:** versions above were read from `https://api.nuget.org/v3-flatcontainer/<id>/index.json` on 2026-12-21: xunit ends at 2.9.3, Microsoft.NET.Test.Sdk at 18.13.0, xunit.runner.visualstudio at 4.0.2 (3.1.5 present), coverlet.msbuild at 10.1.1, dotnet-reportgenerator-globaltool at 5.6.3.

## Package Legitimacy Audit

The `gsd_run query package-legitimacy check` seam supports only `npm|pypi|crates`; for `--ecosystem nuget` it returned `Error: Usage: gsd-tools package-legitimacy check --ecosystem <npm|pypi|crates> ...`. So no seam verdict exists for NuGet. Compensating evidence: publisher, license and source repository read from each package's nuspec on nuget.org, names taken from the official xUnit/coverlet/ReportGenerator documentation and from the user's locked decisions. Downloads and age were not measured.

| Package | Registry | Authors (nuspec) | Source Repo (nuspec) | License | Verdict | Disposition |
|---------|----------|------------------|----------------------|---------|---------|-------------|
| xunit 2.9.3 | NuGet | jnewkirk, bradwilson | github.com/xunit/xunit | Apache-2.0 | n/a (seam unsupported) | Approved - user-locked, well-known |
| xunit.runner.visualstudio 3.1.5 | NuGet | jnewkirk, bradwilson | github.com/xunit/visualstudio.xunit | Apache-2.0 | n/a | Approved |
| Microsoft.NET.Test.Sdk 18.13.0 | NuGet | Microsoft | github.com/microsoft/vstest | MIT | n/a | Approved |
| coverlet.msbuild 10.1.1 | NuGet | tonerdo | github.com/coverlet-coverage/coverlet | MIT | n/a | Approved - user-locked |
| dotnet-reportgenerator-globaltool 5.6.3 | NuGet | Daniel Palme | github.com/danielpalme/ReportGenerator | Apache-2.0 | n/a | Approved |

**Packages removed due to SLOP:** none. **Packages flagged SUS:** none. No `postinstall` check applies (NuGet has no install scripts of that kind; `coverlet.msbuild` ships MSBuild targets that run at build time, which is its function).

## Architecture Patterns

### System Architecture Diagram

```
 developer commit                         PR / push to development|stable / tag / nightly
        |                                                   |
 .githooks/pre-commit                                 GitHub Actions
   | staged *.cs|csproj|sln|props|axaml ?                    |
   |-- no  --> exit 0 (docs/.planning only)        package-and-release.yml / package-and-upload.yml
   |-- yes --> dotnet on PATH? --no--> exit 1 + devShell hint     |  (jobs: verify-build -> package -> release/upload)
   |           |yes                                              v
   |           v                                          build.yml  (workflow_call or PR/push)
   |   dotnet test Stardrop.Tests.csproj                    |
   |      --filter Category=Unit                            |-- job test  (ubuntu, no secrets, contents: read)
   |           |fail -> exit 1 (commit blocked)             |     restore -> dotnet test + coverlet
   |           |pass -> commit proceeds                     |       -> TRX (always) + Cobertura (only if tests passed)
   v                                                        |       -> reportgenerator -> $GITHUB_STEP_SUMMARY
 (nix develop / direnv provides .NET 8 SDK;                 |       -> upload-artifact (if: always())
  global.json refuses SDK 10 inside the repo)               |
                                                            '-- job build  (needs: test)
                                                                  restore + build Stardrop/Stardrop.csproj
                                              verify-build fails if either job fails => package/release/upload skipped
```

### Recommended Project Structure
```
/                                  repo root
├── flake.nix  flake.lock  .envrc  # D-01 devShell (.NET 8 SDK)
├── global.json                    # D-02 pin: 8.0.100 + latestFeature
├── Directory.Build.props          # HARD-01 minimal shared settings
├── .config/dotnet-tools.json      # reportgenerator 5.6.3 (local tool)
├── .githooks/pre-commit           # D-08 (mode 100755, LF)
├── .gitattributes                 # add: .githooks/* text eol=lf
├── CONTRIBUTING.md                # hook + devShell + test commands
├── Stardrop/                      # app project + Stardrop.sln (+ InternalsVisibleTo)
└── Stardrop.Tests/
    ├── Stardrop.Tests.csproj
    ├── Infrastructure/            # TempDirectory, PathGuard, Traits
    ├── Infrastructure.Tests/ or TempDirectoryTests.cs
    ├── EnumParserTests.cs         # ported, Category=Unit
    └── MetaTests.cs               # every test class carries a Category trait
```

### Pattern 1: Test project csproj (decisions encoded)

Probe-verified shape (the probe used a `net10.0` TFM in its last runs only to diagnose coverage; the first run used `net8.0` + `RollForward=Major` and passed 17/17 on the .NET 10 runtime).

```xml
<!-- Stardrop.Tests/Stardrop.Tests.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <IsPackable>false</IsPackable>
    <IsTestProject>true</IsTestProject>
    <!-- D-03: only so already-built test binaries can run on a 10-only runtime (e.g. Rider's runner). -->
    <RollForward>Major</RollForward>
  </PropertyGroup>

  <!-- Coverage scope (TINF-07). Inert unless CollectCoverage=true is passed. No Threshold in Phase 1. -->
  <PropertyGroup>
    <Include>[Stardrop]Stardrop.Models.*,[Stardrop]Stardrop.Utilities.*,[Stardrop]Stardrop.ViewModels.*,[Stardrop]Stardrop.Services.*</Include>
    <ExcludeByAttribute>GeneratedCode,CompilerGenerated,ExcludeFromCodeCoverage</ExcludeByAttribute>
    <ExcludeByFile>**/*.axaml.cs,**/Views/**/*.cs</ExcludeByFile>
    <CoverletOutputFormat>cobertura</CoverletOutputFormat>
    <CoverletOutput>$(MSBuildThisFileDirectory)TestResults/coverage/</CoverletOutput>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="18.13.0" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.5" PrivateAssets="all" />
    <PackageReference Include="coverlet.msbuild" Version="10.1.1" PrivateAssets="all" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\Stardrop\Stardrop.csproj" />
  </ItemGroup>
</Project>
```

App project addition (preserve the BOM and tab indentation of `Stardrop/Stardrop.csproj`):
```xml
<ItemGroup>
    <InternalsVisibleTo Include="Stardrop.Tests" />
</ItemGroup>
```
`[VERIFIED: probe]` compiled and the internal `EnumParser` was reachable. No strong naming in the repo, so no public key is needed.

Scope facts `[VERIFIED: probe]`: with the properties above the Cobertura file listed 91 `<class>` elements, filenames only under `Models/` (30), `Utilities/` (44), `ViewModels/` (17), `lines-valid="4873"`. No `Views/`, `Program.cs`, `App.axaml.cs`, `ViewLocator.cs` entries. `Stardrop.Services.*` matches nothing today and is harmless. 60% of 4,873 is about 2,924 lines, which is the Phase 8 hill (the denominator will shift as code is extracted). `Stardrop.Converters` (2 files) is outside the scope (not named in TINF-07).

Namespaces in the app, counted from `namespace` declarations: `Stardrop.Views` (15), `Stardrop.Models.*`, `Stardrop.ViewModels` (13), `Stardrop.Utilities` / `.Internal` / `.External` / `.Extension`, `Stardrop.Converters` (2), `Stardrop` (4 files: `Program`, `App`, `ViewLocator` and one more).

### Pattern 2: Traits as the filter contract (TINF-08)

Use constants so the strings are not retyped:
```csharp
namespace Stardrop.Tests.Infrastructure
{
    internal static class Traits
    {
        public const string Category = "Category";
        public const string Unit = "Unit";
        public const string Integration = "Integration";
    }
}
// usage: [Trait(Traits.Category, Traits.Unit)] on the class
```
`[VERIFIED: probe]` `dotnet test --filter "Category=Unit"` ran 17; `--filter "Category=Integration"` printed "No test matches the given testcase filter" and **exited 0**. Consequence: an untagged test is silently skipped by the hook. Add a meta-test that reflects over the test assembly and fails if any class containing `[Fact]`/`[Theory]` lacks a `Category` trait with value `Unit` or `Integration` (on the class or the method). Rider honours `[Trait]` in its xUnit adapter; the exact Rider UI for filtering by category is `[ASSUMED]` (A5).

### Pattern 3: Hook script (`.githooks/pre-commit`)

```sh
#!/bin/sh
# Runs Category=Unit tests when staged files could affect them. Bypass with: git commit --no-verify
set -eu

repo_root=$(git rev-parse --show-toplevel)
cd "$repo_root"

# -z avoids core.quotePath quoting of non-ASCII names, which would break the `$`-anchored match.
if ! git diff --cached --name-only -z --diff-filter=ACDMRT | tr '\0' '\n' | grep -E -q '\.(cs|csproj|sln|props|axaml)$'; then
    exit 0
fi

if ! command -v dotnet >/dev/null 2>&1; then
    echo "pre-commit: 'dotnet' not found on PATH." >&2
    echo "pre-commit: enter the dev shell first ('nix develop' or 'direnv allow'), or commit with --no-verify." >&2
    exit 1
fi

echo "pre-commit: running unit tests (Category=Unit)..."
dotnet test Stardrop.Tests/Stardrop.Tests.csproj --filter "Category=Unit" --nologo --verbosity minimal
```
Notes: no `pipefail` (POSIX sh/dash lack it); the `if !` pipeline status is `grep`'s. Deletions (`D`) are included because removing a `.cs` file can break tests. The hook tests the **working tree**, not the index, so partially staged changes are tested as they sit on disk; document that. Commit the file with the exec bit: `git update-index --chmod=+x .githooks/pre-commit` (or `git add --chmod=+x`). Add `.githooks/* text eol=lf` to `.gitattributes`; the current `* text=auto` plus Windows `core.autocrlf=true` would otherwise check the extensionless script out with CRLF and `#!/bin/sh\r` fails. `.gitattributes` today: `*    text=auto` and `*.sh text      eol=lf` (no rule covers extensionless files). Because `cd "$repo_root"` precedes `dotnet`, the hook always runs inside the directory where `global.json` applies.

Hook acceptance can be tested without .NET: create a throwaway repo, copy the hook, put a stub `dotnet` script (exit 0 or 1) first on `PATH`, stage a `.md` file (expect pass, stub not called), stage a `.cs` file with stub exit 1 (expect commit rejected), and run with `dotnet` absent from `PATH` (expect exit 1 and the hint). This is a good committed verification script for SC3.

### Pattern 4: `build.yml` test job

```yaml
name: Build

on:
  push:
    branches: [ "stable", "development" ]
  pull_request:
    types: [ opened, edited, reopened, synchronize ]
  workflow_call:
  workflow_dispatch:

permissions:
  contents: read

env:
  APP_PROJECT: "Stardrop/Stardrop.csproj"
  TEST_PROJECT: "Stardrop.Tests/Stardrop.Tests.csproj"

jobs:
  test:
    runs-on: ubuntu-latest
    timeout-minutes: 20
    steps:
    - uses: actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1 # v7.0.1
    - uses: actions/setup-dotnet@0f4a354dd5547a28c70b7853dbd95d5b67886e73 # v6.1.0
      with:
        dotnet-version: 8.0.x
    - name: Restore
      run: dotnet restore "${{ env.TEST_PROJECT }}"
    - name: Test
      run: >
        dotnet test "${{ env.TEST_PROJECT }}" --no-restore
        --logger "trx;LogFileName=test-results.trx"
        --results-directory "${{ github.workspace }}/TestResults"
        /p:CollectCoverage=true
        /p:CoverletOutput="${{ github.workspace }}/TestResults/coverage/"
    - name: Coverage summary
      if: always()
      run: |
        dotnet tool restore
        cobertura="TestResults/coverage/coverage.cobertura.xml"
        if [ -f "$cobertura" ]; then
          dotnet reportgenerator -reports:"$cobertura" -targetdir:TestResults/report -reporttypes:"MarkdownSummaryGithub;TextSummary"
          { echo "### Coverage (scope: Models, Utilities, ViewModels, Services)"; cat TestResults/report/SummaryGithub.md; } >> "$GITHUB_STEP_SUMMARY"
          covered=$(grep -o 'lines-covered="[0-9]*"' "$cobertura" | head -1 | grep -o '[0-9]*')
          if [ "${covered:-0}" -eq 0 ]; then echo "::warning::Coverage reports 0 covered lines. Instrumentation may have failed."; fi
        else
          echo "No Cobertura file was produced (the test run failed or coverage was not collected). See the TRX artifact." >> "$GITHUB_STEP_SUMMARY"
        fi
    - uses: actions/upload-artifact@cf430e030ddbb5b0abf93d22962f4752f3646cd9 # v7.0.2
      if: always()
      with:
        name: test-results
        path: TestResults
        if-no-files-found: warn

  build:
    needs: test
    runs-on: ubuntu-latest
    steps:
    - uses: actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1 # v7.0.1
    - uses: actions/setup-dotnet@0f4a354dd5547a28c70b7853dbd95d5b67886e73 # v6.1.0
      with:
        dotnet-version: 8.0.x
    - run: dotnet restore "${{ env.APP_PROJECT }}"
    - run: dotnet build "${{ env.APP_PROJECT }}" --no-restore
```
Reasons: `permissions: contents: read` at workflow level is allowed in a called workflow (it may only reduce the caller's token, and callers declare `contents: write`); the job-summary file needs no permission; `pull_request` (not `pull_request_target`) gives fork PRs a read-only token and no secrets (D-14). Do not use `dotnet test --no-build` together with coverage unless you accept coverlet's instrument-before-VSTest path; the simpler `dotnet test` (build included) after an explicit restore is what the probe exercised. The `grep -o 'lines-covered=...'` assumes coverlet's root-element attribute order, which the probe's file confirmed (`lines-covered="0" lines-valid="4873"` on the `<coverage>` element).

### Anti-Patterns to Avoid
- **`dotnet build "Stardrop"` / `dotnet publish "Stardrop"`:** a directory argument containing a same-named `.sln` and `.csproj` resolves to the `.sln` `[VERIFIED: probe]` (MSBuild log: `Projekt ".../Stardrop/Stardrop.sln" auf Knoten "1"`). With the test project added, publishing would take in the test project and `--output` with a solution is unsupported.
- **`"version": "8.0.x"` in `global.json`:** not a valid version string. SDK 10 ignored it (see Pitfall 2).
- **Unfiltered `actions/download-artifact` with `merge-multiple: true`:** after this phase the run also contains the `test-results` artifact; restrict with `pattern: release-artifacts-*`.
- **Disabling test parallelization globally** (a230bf0's `AssemblyInfo.cs` does this): CONTEXT.md says do not rely on it. The per-test temp root makes tests parallel-safe.
- **Constructing `Helper`/`Program.helper` in tests:** it registers global trace listeners and deletes log files.

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| Unique temp dir creation | GUID + `Directory.CreateDirectory` | `Directory.CreateTempSubdirectory("stardrop-tests-")` (.NET 7+, available on net8.0) | Atomic, unique, mode 0700 on Unix |
| Path containment check | `string.StartsWith(root)` | `Path.GetFullPath(candidate, root)` + trailing-separator-aware comparison + link check | Prefix bug (`/tmp/ab` vs `/tmp/abc`), `..` traversal, symlink escape |
| Coverage report rendering | Custom Cobertura XML parsing for the summary | ReportGenerator `MarkdownSummaryGithub` | Probed output is ready to append to `$GITHUB_STEP_SUMMARY` |
| Hook installation | Custom installer script/postbuild | `git config core.hooksPath .githooks` | One documented command (HOOK-03) |
| Action SHA bookkeeping | Hand-edited tag-to-SHA table forever | The table below now; optionally `gh-actions-lock` skill / Dependabot `github-actions` later | Pins rot; automation is out of this phase's scope |
| Mocking/fake libraries | NSubstitute, MockHttp, `System.IO.Abstractions` | Nothing yet | Not needed in Phase 1; STATE.md locked real temp dirs and no `System.IO.Abstractions` |

**Key insight:** every hand-rolled piece in this phase is a thin wrapper around one platform primitive; the risk is in the edge cases (prefix match, CRLF, quoting, exit codes), not in the volume of code.

## Runtime State Inventory

Not a rename/refactor/migration phase. Omitted per instructions, except two inventory-style findings relevant to deletion work:

| Category | Items Found | Action Required |
|----------|-------------|------------------|
| Stored data | None - nothing in the repo stores state keyed by names changed here | none |
| Build artifacts | `Stardrop.Tests/bin`, `Stardrop.Tests/obj` (restore files for a former test project, e.g. `obj/project.assets.json`, `rider.project.restore.info`) and `Stardrop.Tests/.idea` (all git-ignored: `.gitignore:24 [Bb]in/`, `:25 [Oo]bj/`, `:292 .idea/`) | Delete the three directories before creating the csproj (TINF-06); stale `obj/` can poison restore |
| Live service config / OS state / Secrets | None | none |

## Common Pitfalls

### Pitfall 1: Coverage reads 0% and looks like a result
**What goes wrong:** Cobertura shows `lines-covered="0"` although tests ran code. Probe `[VERIFIED: probe]`: with SDK 10.0.404, even a two-file trivial `Lib` + xunit project with coverlet.msbuild 10.1.1 printed `[coverlet] No coverage hits were collected from any of the 1 instrumented module(s)` and `Lib | 0%`; Test SDK 17.14.1 and 18.13.0 behaved the same; both `net8.0`-rolled-forward and a native `net10.0` test project too. So it is not Stardrop-specific and not the roll-forward. Prior research (PITFALLS V9) saw the same with `coverlet.collector`. The cause here is unisolated (sandbox or SDK 10 `dotnet test`).
**Why it matters:** ReportGenerator will faithfully render "0%" and nothing fails in Phase 1 (no threshold).
**How to avoid:** (a) the CI summary step above emits a `::warning::` when `lines-covered` is 0; (b) the first green CI run and the first `nix develop` run on the user's machine must show a non-zero covered count (EnumParser alone covers its few lines); (c) if SDK 8 also reads 0, try `Microsoft.NET.Test.Sdk` 17.14.1 and `coverlet.msbuild` 6.0.4 before touching anything else (coverlet.collector remains forbidden). Phase 8's CI-03 already requires failing on zero valid/covered lines.
**Warning signs:** the `coverlet.msbuild.targets(73,5): warning` line in the build log.

### Pitfall 2: `global.json` with `8.0.x` silently pins nothing
**What goes wrong:** D-02 says "`8.0.x` with `rollForward: latestFeature`". `[VERIFIED: probe]` a `global.json` with `"version": "8.0.x"` made `dotnet --version` print `10.0.404` with no error, while `"version": "8.0.100"` plus `"rollForward": "latestFeature"` failed with `A compatible .NET SDK was not found. Requested SDK version: 8.0.100`.
**How to avoid:** write
```json
{
  "sdk": {
    "version": "8.0.100",
    "rollForward": "latestFeature",
    "allowPrerelease": false
  }
}
```
`latestFeature` accepts any 8.0.x feature band at or above 100, so CI's `8.0.x` and nixpkgs' SDK both satisfy it, and SDK 10 is refused. Also `[VERIFIED: probe]`: the pin is evaluated from the **current directory**; `cd $TMPDIR && dotnet build /abs/path/Stardrop.Tests.csproj` ignored the repo's `global.json` and used SDK 10. Two consequences: the guarantee holds for commands run inside the repo (the hook does `cd` to the repo root), and an executor agent in a sandbox that only has SDK 10 can still verify builds by running `dotnet` from a directory outside the repo with absolute project paths. Rider uses its own resolution: it must be started from the devShell or pointed at the nix-store SDK 8, otherwise it reports "compatible SDK not found" `[ASSUMED]` (A4).

### Pitfall 3: Cobertura is not written when any test fails
**What goes wrong:** `[VERIFIED: probe]` a run with one failing test produced `TestResults/t.trx` and no `coverage.cobertura.xml`. A custom `AfterTargets="VSTest"` target printed nothing on failure, i.e. AfterTargets do not run after a failed VSTest target, which is how coverlet's `GenerateCoverageResultAfterTest` hooks in (read from `coverlet.msbuild.targets`). So SC5 "Every CI run, including failed ones, uploads TRX and Cobertura artifacts" cannot be met with coverlet.msbuild alone.
**How to handle (decision for the user, recommend A):**
- **A (recommended):** upload with `if: always()` and `if-no-files-found: warn`; TRX is always present when tests ran; Cobertura exists whenever the run is green; the job summary says so when it is missing. Reword SC5 and CI-05 to "TRX on every run; Cobertura on every run whose tests complete green".
- B: rerun tests in a second step to force coverage output. It does not help (the failure repeats) and doubles run time.
- C: switch to `coverlet.collector`. Locked out by STATE.md/CONTEXT.md.

### Pitfall 4: `dotnet build/publish Stardrop` becomes a solution build
Same-named `Stardrop.sln` + `Stardrop.csproj` in `Stardrop/` means the directory argument picks the `.sln` `[VERIFIED: probe]`. The six `dotnet publish "${{ env.WORKING_DIRECTORY }}" ...` lines in `package.yml` and the `restore`/`build` lines in `build.yml` therefore silently change meaning when the test project joins the solution. Replace `WORKING_DIRECTORY: "Stardrop"` with a project file path variable in `build.yml` and `package.yml` (CI-06). `--framework "net8.0"` stays valid with the csproj's `<TargetFramework>net8.0</TargetFramework>`.

### Pitfall 5: `package.yml` has no `actions/setup-dotnet`
`[VERIFIED: read package.yml]` its six jobs run `dotnet publish` on the runner's preinstalled SDK. With a strict `global.json`, any runner image that no longer carries an SDK 8.x fails with "compatible SDK not found". .NET 8 left support on 2026-11-10 `[CITED: dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core, row ".NET 8 ... November 10, 2026"]`, so images may drop it. Add `actions/setup-dotnet` (8.0.x) to every `package.yml` job (also satisfies D-13 pin coverage). `[ASSUMED]` that the images are at risk (A8); the setup step is cheap insurance.

### Pitfall 6: The new test artifact is swept into release packaging
`package-and-release.yml` `release` job and all four `nexus-mods-upload.yml` jobs use `actions/download-artifact` with `merge-multiple: true` and no `name`/`pattern` `[VERIFIED: read]`. After this phase the same workflow run contains the `test-results` artifact, which would be merged into the workspace next to the zips. It is harmless today (`softprops` lists explicit zip names) but unintentional; add `pattern: release-artifacts-*` (the upload names in package.yml are `release-artifacts-<os>-<arch>`).

### Pitfall 7: Node 20 actions
`[VERIFIED: raw action.yml at each pinned SHA]` current pins (`checkout@v4.x`, `setup-dotnet@v4.3.1`, `upload-artifact@v4.6.2`, `download-artifact@v4.3.0`, `github-script@v7.1.0`, `softprops@v2.6.2`) declare `using: node20`. GitHub's changelog dated 2026-09-23 says "Node 20 is no longer available on GitHub Actions runners", "Runners now use Node 24 for JavaScript actions", and the `ACTIONS_ALLOW_USE_UNSECURE_NODE_VERSION` opt-out "is no longer available" `[CITED: blog.github.com/changelog/2026-09-23-node-20-is-no-longer-available-in-github-actions/]`. The page does not say what happens to a node20-declared action, so treat old pins as at risk. The SHA table below picks node24 releases. Release-only actions (`download-artifact`, `softprops`, `github-script`, `Nexus-Mods`) are only exercised on tag/nightly runs, so validate them with a `workflow_dispatch` prerelease dry run on the fork before relying on them (A9).

### Pitfall 8: flakes only see git-tracked files
`nix develop` ignores an untracked `flake.nix`. `git add flake.nix .envrc` (not necessarily commit) before the first `nix develop`/`nix flake lock`. The agent sandbox cannot run `nix` (an `nix eval` attempt failed with `cannot create Unix domain socket: Operation not permitted`), so generating `flake.lock` and confirming `nix develop -c dotnet --version` prints `8.0.x` is a `checkpoint:human-action` on the user's machine.

### Pitfall 9: Hook line endings and quoting
See Pattern 3: `.githooks/* text eol=lf`, exec bit in the index, and `git diff --cached -z` so non-ASCII paths are not quoted.

### Pitfall 10: Rolled-forward test host and `RollForward=Major` scope
`[VERIFIED: probe]` a `net8.0` test project with `<RollForward>Major</RollForward>` ran and passed on the .NET 10 runtime (only runtime installed). Keep it in `Stardrop.Tests.csproj` only (D-03); never in `Stardrop.csproj`.

### Pitfall 11: .NET 8 is out of support
Not a blocker (PROJECT.md pins net8.0). Practical effects: SDK 8 patch releases have stopped (latest listed `8.0.34` on the support page), nixpkgs may eventually drop `dotnet-sdk_8` (as of today `dotnet-sdk_8 = dotnetCorePackages.sdk_8_0;` exists in `nixos-26.11`, `nixos-26.05`, `nixos-25.11` and `nixos-unstable`, with no EOL marker for 8 in `dotnet/default.nix`, which marks only 2.1/2.2/3.0/3.1/5.0 as `throw` EOL `[VERIFIED: raw.githubusercontent.com nixpkgs]`). The committed `flake.lock` freezes the working revision.

## Code Examples

### `global.json` (repo root)
See Pitfall 2.

### `Directory.Build.props` (repo root) - minimal (HARD-01)
```xml
<Project>
  <PropertyGroup>
    <Nullable>enable</Nullable>
    <!-- Deterministic paths in CI builds; no effect on local builds. -->
    <ContinuousIntegrationBuild Condition="'$(GITHUB_ACTIONS)' == 'true'">true</ContinuousIntegrationBuild>
  </PropertyGroup>
</Project>
```
Recommendation: move only `Nullable` out of `Stardrop.csproj` (leave `TargetFramework`, `Version`, `OutputType` where they are so publish and Rider behaviour stay identical). Do not add `TreatWarningsAsErrors` (HARD-02 is Phase 8; 228 nullable warnings exist today per prior research), `ImplicitUsings` or `LangVersion`. For a `net8.0` TFM the default C# language version is 12 on any SDK, so SDK 10 does not change language features, only analyzer and flow-analysis output (prior research Pitfall 1). `[ASSUMED]` that `ContinuousIntegrationBuild` has no effect on `PublishSingleFile` output (A7); if the planner wants zero risk, ship `Nullable` only.

### `flake.nix` (devShell, unverified here because `nix` cannot run in the sandbox)
```nix
{
  description = "Stardrop dev shell (.NET 8 SDK)";

  inputs.nixpkgs.url = "github:NixOS/nixpkgs/nixos-26.11";

  outputs = { self, nixpkgs }:
    let
      systems = [ "x86_64-linux" "aarch64-linux" "x86_64-darwin" "aarch64-darwin" ];
      forAll = f: nixpkgs.lib.genAttrs systems (system: f nixpkgs.legacyPackages.${system});
    in {
      devShells = forAll (pkgs: {
        default = pkgs.mkShell {
          packages = [ pkgs.dotnet-sdk_8 ];
          DOTNET_ROOT = "${pkgs.dotnet-sdk_8}/share/dotnet";
          DOTNET_NOLOGO = "1";
          DOTNET_CLI_TELEMETRY_OPTOUT = "1";
        };
      });
    };
}
```
`.envrc`: `use flake`. Add `.direnv/` to `.gitignore`. `dotnet-sdk_8` evidence: raw `all-packages.nix` of `nixos-26.11` line `dotnet-sdk_8 = dotnetCorePackages.sdk_8_0;`. The `${...}/share/dotnet` layout is inferred from the existing SDK 10 store path (`.../dotnet-sdk-10.0.404/share/dotnet/sdk`). Setting `DOTNET_ROOT` also fixed an apphost failure for a global tool in the probe (`ReportGenerator` apphost said "Download the .NET runtime" until `DOTNET_ROOT` pointed at the SDK's `share/dotnet`). `~/.config/nix/nix.conf` already enables `nix-command flakes`. Whether the SDK 8 package contains the 8.0 shared runtime is `[ASSUMED]` by analogy with the SDK 10 package, whose `shared/Microsoft.NETCore.App` was present (A3).

### Temp directory fixture and destructive-path guard (TINF-04) - recommended design
Production code stays unchanged: the guard lives in the test infrastructure, and every path a test hands to code under test originates from the fixture (later phases build `IAppPaths`/store instances only from a `TempDirectory`, which makes "outside the temp root" unrepresentable). This interprets "destructive services refuse to operate outside a temp root under test" as a harness guarantee for Phase 1, because no destructive service is testable yet (Phase 3 introduces the seams). Flag to user (A1).

```csharp
namespace Stardrop.Tests.Infrastructure
{
    internal sealed class UnsafePathException : Exception
    {
        public UnsafePathException(string message) : base(message) { }
    }

    internal static class PathGuard
    {
        private static StringComparison Comparison =>
            OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

        // Resolves candidate against root, rejects anything not strictly inside root (or root itself unless allowed).
        public static string EnsureInside(string root, string candidate, bool allowRoot = false)
        {
            if (string.IsNullOrWhiteSpace(candidate))
            {
                throw new UnsafePathException("Empty path.");
            }

            string fullRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
            string full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(candidate, fullRoot));

            bool isRoot = string.Equals(full, fullRoot, Comparison);
            bool isInside = full.StartsWith(fullRoot + Path.DirectorySeparatorChar, Comparison);
            if ((isRoot && !allowRoot) || (!isRoot && !isInside))
            {
                throw new UnsafePathException($"Refusing path outside the test root. Root: {fullRoot} Path: {full}");
            }

            // Reject symlinks that point out of the root (checked on the existing part of the path).
            FileSystemInfo info = Directory.Exists(full) ? new DirectoryInfo(full) : new FileInfo(full);
            FileSystemInfo? target = info.Exists ? info.ResolveLinkTarget(returnFinalTarget: true) : null;
            if (target is not null)
            {
                EnsureInside(root, target.FullName, allowRoot: true);
            }

            return full;
        }
    }

    internal sealed class TempDirectory : IDisposable
    {
        private const string SentinelFileName = ".stardrop-test-root";

        public string Root { get; }

        public TempDirectory()
        {
            Root = Directory.CreateTempSubdirectory("stardrop-tests-").FullName;
            File.WriteAllText(Path.Combine(Root, SentinelFileName), "created by Stardrop.Tests");
        }

        public string Resolve(params string[] segments) => PathGuard.EnsureInside(Root, Path.Combine(segments));

        public void DeleteFile(string path) => File.Delete(PathGuard.EnsureInside(Root, path));

        public void DeleteDirectory(string path) => Directory.Delete(PathGuard.EnsureInside(Root, path), recursive: true);

        public void Dispose()
        {
            // Only ever remove a directory this class created.
            if (File.Exists(Path.Combine(Root, SentinelFileName)))
            {
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    try { Directory.Delete(Root, recursive: true); return; }
                    catch (IOException) { Thread.Sleep(50); }
                    catch (UnauthorizedAccessException) { Thread.Sleep(50); }
                }
            }
        }
    }
}
```
This skeleton was not compiled; the API surface it uses is standard (`Directory.CreateTempSubdirectory`, `Path.GetFullPath(string, string)`, `FileSystemInfo.ResolveLinkTarget`, `Path.TrimEndingDirectorySeparator` are all .NET 6/7+). Convert to project style on write: private-field `_camelCase`, `is null`. The sentinel makes `Dispose` safe even if `TMPDIR` points somewhere odd. xUnit constructs a new test-class instance per test, so a `TempDirectory` field on an `IDisposable` test class is a per-test root and is parallel-safe.

Tests for the guard (tag `Category=Unit`, they only touch the temp root): root created and removed after `Dispose`; `Resolve("..", "x")` throws; sibling-prefix path (`<root>-evil`) throws; absolute outside path throws; root itself refused by `DeleteDirectory`; symlink inside root pointing outside throws (skip on Windows); two instances get different roots; `Dispose` does not remove a directory lacking the sentinel; the sentinel exists after construction.

### Port of `EnumParserTests`
Take `git show a230bf0:Stardrop.Tests/EnumParserTests.cs` and change only: block-scoped namespace (CLAUDE.md), add `[Trait(Traits.Category, Traits.Unit)]` to the class. No `ILogger` dependency exists in it. `[VERIFIED: probe]` the unchanged test body (17 test cases: 1 null, 2 + 6 for `NexusServers`, 2 + 2 for `ModGrouping`, 4 for `DisplayFilter`) passes against **`development`'s** `EnumParser` (the probe copied the working tree, not a230bf0's refactored `EnumParser`). Expected values match the enums read from `Stardrop/Models/Data/Enums/`:
- `NexusServers`: `[Description("Nexus CDN")] NexusCDN, Chicago, Paris, Amsterdam, Prague, [Description("Los Angeles")] LosAngeles, Miami, Singapore`
- `ModGrouping`: `None, Folder, [Description("Content Pack")] ContentPack, [Description("Folder (Condensed)")] FolderCondensed`
- `DisplayFilter`: `None, ShowEnabled, ShowDisabled, RequireConfig`

### SHA pins (HARD-05 / D-13)
Resolved with `git ls-remote` on 2026-12-21. For annotated tags the peeled (`^{}`) commit is given. Each SHA was also checked for `runs.using` in its `action.yml`.

| Action | Used today | Pin (node24) | Tag comment | Alternative within current major (node20) |
|--------|-----------|--------------|-------------|--------------------------------------------|
| `actions/checkout` | `@v4` | `3d3c42e5aac5ba805825da76410c181273ba90b1` | `# v7.0.1` | `34e114876b0b11c390a56381ad16ebd13914f8d5` v4.3.1 (4.4.0 = `11d5960a326750d5838078e36cf38b85af677262`) |
| `actions/setup-dotnet` | `@v4` | `0f4a354dd5547a28c70b7853dbd95d5b67886e73` | `# v6.1.0` | `67a3573c9a986a3f9c594539f4ab511d57bb3ce9` v4.3.1 |
| `actions/upload-artifact` | `@v4` | `cf430e030ddbb5b0abf93d22962f4752f3646cd9` | `# v7.0.2` | `ea165f8d65b6e75b540449e92b4886f43607fa02` v4.6.2 |
| `actions/download-artifact` | `@v4` | `9000827ccba6bdab643e8b6fd33ac0654aef8333` | `# v8.0.2` | `d3f86a106a0bac45b974a628896c90dbdf5c8093` v4.3.0 |
| `actions/github-script` | `@v7` | `3a2844b7e9c422d3c10d287c895573f7108da1b3` | `# v9.0.0` | `f28e40c7f34bde8b3046d885e986cb6290c5673b` v7.1.0 |
| `softprops/action-gh-release` | `@v2` | `b8fc24e13ab96efed5a0dd7ec0e96411a26065e3` | `# v3.1.0` | `3bb12739c298aeb8a4eeaf626c5b8d85266b0e65` v2.6.2 |
| `Nexus-Mods/upload-action` | `@main` | `63b8e77630af2d367f4c5bb27a5f5f926485d427` | `# main as of 2026-12-21 (latest tag v1.0.0-beta.11)` | none; no stable tag exists |
| `danielpalme/ReportGenerator-GitHub-Action` (only if chosen over the tool) | - | `fd404d06b34ea07a99ad9bf691bfc0b2cb9fcdb4` | `# v5.6.3` | - |

Release-notes facts checked: `download-artifact` v5 changed single-artifact-by-ID extraction paths; v8 stops unzipping non-zipped downloads and defaults hash mismatches to an error `[CITED: github.com/actions/download-artifact/releases]`; the existing usage (no `name`, `merge-multiple: true`, zip artifacts) is not among the listed breaks. `softprops/action-gh-release` v3.0.0's one listed breaking change is Node 20 to 24; the inputs used in `package-and-release.yml` are not mentioned as changed `[CITED: github.com/softprops/action-gh-release/releases]`. Mixed `upload-artifact` v7 + `download-artifact` v8 interoperability is `[ASSUMED]` (A9). The `Nexus-Mods` SHA is a moving branch head: record it in a comment so a future bump is a deliberate act.

Workflows containing `uses:` lines to pin: `build.yml` (checkout, setup-dotnet), `package.yml` (checkout x6, upload-artifact x6, plus new setup-dotnet), `package-and-release.yml` (checkout, download-artifact, softprops), `nexus-mods-upload.yml` (checkout x4, download-artifact x4, Nexus-Mods x4), `validate-issue-logs.yml` (github-script). `package-and-upload.yml`, `version-build.yml`, `nightly-build.yml` call local reusable workflows only; `pr-target-action.yml` has no `uses:`.

## CI Gate Analysis (CI-02) - all nine workflows

`[VERIFIED: read all nine files]`

| Workflow | Triggers | Reaches `build.yml`? |
|----------|----------|----------------------|
| `build.yml` | push `stable`, PR, `workflow_call`, `workflow_dispatch` | is the gate |
| `package-and-release.yml` | `workflow_call`, `workflow_dispatch` | Yes: job `verify-build: uses: ./.github/workflows/build.yml`; `package`, `release`, `upload-to-nexusmods` all `needs: [verify-build, ...]` |
| `package-and-upload.yml` | `workflow_call`, `workflow_dispatch` | Yes: same `verify-build`; `package` and `upload-to-nexusmods` need it |
| `version-build.yml` | push tags `v*.*.*` | Yes via `package-and-release.yml` |
| `nightly-build.yml` | schedule, dispatch | Yes via `package-and-release.yml` |
| `package.yml` | PR (label `generate packages`), `workflow_call`, `workflow_dispatch` | Only when called by the two above. A direct PR-label or manual dispatch builds zips as artifacts with no release/upload, so no publish path bypasses the gate; document this, no wiring needed |
| `nexus-mods-upload.yml` | `workflow_call`, `workflow_dispatch` | Only via the two above; a direct dispatch has no artifacts of its own run to upload |
| `validate-issue-logs.yml`, `pr-target-action.yml` | issues / PR | Not packaging; unrelated |

A reusable-workflow job is `failure` if any of its jobs fails, so `build` failing or being skipped because `test` failed makes `verify-build` fail and every dependent job is skipped. Out-of-scope observation: `pr-target-action.yml` interpolates `${{ github.base_ref }}` / `${{ github.head_ref }}` directly into a `run:` script (injection pattern with branch names); not changed by this phase, worth a later hardening item.

## State of the Art

| Old Approach | Current Approach | When Changed | Impact |
|--------------|------------------|--------------|--------|
| Actions on Node 20 (`@v4`) | node24 majors (checkout v6/v7, setup-dotnet v5/v6, upload v6+/v7, download v6+/v8, github-script v8/v9, gh-release v3) | Node 20 removed 2026-09 | Pin node24 releases; dry-run the release path |
| `dotnet-sdk` any version | .NET 8 is out of support (2026-11-10) | 2026-11-10 | Pin and freeze via global.json + flake.lock; upgrade out of scope |
| `coverlet.msbuild` required `--no-build` care | 10.x instruments `BeforeTargets="VSTest"` when `VSTestNoBuild` | coverlet 10.x | Both build-included and `--no-build` runs instrument |

**Deprecated/outdated:** `Stardrop.Tests/bin|obj|.idea` leftovers; `Nexus-Mods/upload-action@main` unpinned; `WORKING_DIRECTORY: "Stardrop"` directory targets.

## Assumptions Log

| # | Claim | Section | Risk if Wrong |
|---|-------|---------|---------------|
| A1 | "Destructive services refuse operating outside a temp root" is satisfied in Phase 1 by a harness-level guard (no production code change) | Code Examples (TempDirectory) | User may want a production-visible guard; would need a seam, i.e. Phase 3 work |
| A2 | `Microsoft.NET.Test.Sdk` 18.13.0 + `xunit.runner.visualstudio` 3.1.5 work with a real .NET 8 SDK/runtime | Standard Stack | `dotnet test` fails on SDK 8; fall back to Test.Sdk 17.14.1 (built and ran on SDK 10 in the probe) |
| A3 | `pkgs.dotnet-sdk_8` includes the 8.0 shared runtime and `${...}/share/dotnet` is the right `DOTNET_ROOT` | flake.nix | devShell cannot run tests; adjust with `dotnetCorePackages.combinePackages` or `dotnet_8.runtime` |
| A4 | Rider started outside the devShell cannot resolve SDK 8 and reports a missing-SDK error; started from direnv/devShell it works | Pitfall 2 | Developer friction only; document in CONTRIBUTING |
| A5 | Rider's xUnit adapter exposes `[Trait("Category", ...)]` as a filterable category | Pattern 2 | TINF-08 "in Rider" acceptance may need a different mechanism; CLI filter is verified |
| A6 | coverlet records non-zero hits on SDK 8 / Linux CI (it read 0 even for a trivial project under SDK 10 in this sandbox) | Pitfall 1 | Coverage summary shows 0%; Phase 1 does not fail but Phase 8 gating would be meaningless until fixed |
| A7 | `ContinuousIntegrationBuild=true` in CI has no effect on the self-contained single-file publish output | Directory.Build.props | Differing PDB paths only; drop the property if any doubt |
| A8 | Runner images may stop shipping SDK 8 after .NET 8 EOL, so `package.yml` needs `setup-dotnet` | Pitfall 5 | Unneeded but harmless step |
| A9 | node24 majors of artifact/release actions are drop-in for the existing usage; mixed upload v7 / download v8 interoperate | SHA table | Release/nightly workflow breaks; mitigated by dispatch dry run and the node20 fallback column |
| A10 | `core.hooksPath .githooks` (relative) resolves from the working-tree root for pre-commit, including from subdirectories and worktrees | Pattern 3 | Hook not found; use `git rev-parse --show-toplevel` inside the script (already done) and test from a subdirectory |

## Open Questions (RESOLVED)

1. **Cobertura on failed runs (SC5 / CI-05).**
   - Known: coverlet.msbuild writes none when a test fails (probed); TRX is still written.
   - Unclear: whether the user accepts narrowing SC5.
   - Recommendation: option A in Pitfall 3, and reword SC5 and CI-05 along with D-03's rewording. **Disposition (ROUTED to a user decision):** 01-05 Task 1 (`checkpoint:decision`, blocking-human) asks the user to choose option-narrow or option-keep-literal; 01-05 Task 2 records the chosen id in `01-05-ci05-decision.txt` and applies the matching CI-05/SC5 wording, gated per option. Plan 04 already builds the CI behaviour both options describe (TRX always, Cobertura on passing runs, summary states when none was produced).

2. **Bump to node24 action majors now, or pin node20 releases first?** D-13 only says "pin". Prior research (STACK.md line ~238) advised not mixing a version-bump sweep into the critical path, but that was written before the Node 20 removal evidence was read. Recommendation: pin the node24 releases in the table (they are exercised by the PR test/build jobs, except the release-only four), and run one `workflow_dispatch` prerelease dry run of `package-and-release.yml` on the fork after merging. Fallback: the node20 column. **Disposition (RESOLVED by plan choice):** 01-04 pins the node24 majors (recorded action-version decision, reversibility costly), keeps the node20 SHAs as a documented fallback, and its Task 2 human-check runs the nightly/prerelease dry run on the fork (assumption A9).

3. **nixpkgs branch for the flake.** Recommendation `nixos-26.11` (current stable branch that has `dotnet-sdk_8`); `flake.lock` freezes the revision. The user may prefer to follow whatever their system uses. **Disposition (RESOLVED by plan choice):** 01-03 Task 2 writes `flake.nix` with `inputs.nixpkgs.url = "github:NixOS/nixpkgs/nixos-26.11"`; 01-05 Task 3 (human-action) has the user generate `flake.lock`, and its gate requires `original.ref` = `nixos-26.11`. Switching branches stays a one-line user change at that checkpoint (01-05 Flagged Assumptions).

4. **Does the user want `*.json` under `Stardrop/i18n/` to trigger the hook** once Phase 2 adds key-parity tests? Not needed in Phase 1 (D-09 is explicit); note for Phase 2. **Disposition (DEFERRED to Phase 2):** Phase 1 implements D-09's extension list exactly (01-03 Task 1); whether `Stardrop/i18n/*.json` joins the hook's trigger list is decided when Phase 2 plans its translation key-parity tests.

5. **Sandbox limits for the executor.** The agent sandbox has only SDK 10, cannot run `nix`, and has a read-only NuGet HTTP cache path under `$HOME`. Local verification from the executor needs `cd` outside the repo + absolute csproj paths + `NUGET_PACKAGES`/`DOTNET_CLI_HOME` under `$TMPDIR` (this is how the probe ran); the authoritative SDK 8 run is a user checkpoint or the first CI run. **Disposition (RESOLVED by plan choice):** 01-01's "Executor verification environment" note applies this TMPDIR pattern to every dotnet verify command in Plans 01-02; nix steps are a user checkpoint (01-05 Task 3), and the authoritative SDK 8 runs are 01-05 Task 3 and the fork CI run (01-04 Task 1 human-check).

## Environment Availability

| Dependency | Required By | Available | Version | Fallback |
|------------|------------|-----------|---------|----------|
| .NET SDK 8 | `global.json`, tests, CI | not on this machine | only 10.0.404 (`dotnet --list-sdks`) | flake devShell (user step); CI `setup-dotnet` |
| .NET runtime 8 | test host | not on this machine | only Microsoft.NETCore.App 10.0.15 | `RollForward=Major` (probed) |
| nix | flake, `flake.lock` | CLI present (2.35.6), daemon socket blocked in agent sandbox | `~/.config/nix/nix.conf` has `experimental-features = nix-command flakes` | user runs `nix flake lock` / `nix develop` |
| nuget.org | restore | reachable with host allowed | - | - |
| github.com (`git ls-remote`) | SHA verification | reachable with host allowed | - | - |
| git, POSIX sh | hook | present | - | - |

**Missing with no fallback in the agent sandbox:** an SDK 8 run and `nix develop`; both are user checkpoints or CI.

## Validation Architecture

(`workflow.nyquist_validation` is `true` in `.planning/config.json`.)

### Test Framework
| Property | Value |
|----------|-------|
| Framework | xunit 2.9.3 on Microsoft.NET.Test.Sdk 18.13.0 (VSTest) |
| Config file | none (no `xunit.runner.json` needed); scope in `Stardrop.Tests.csproj` |
| Quick run command | `dotnet test Stardrop.Tests/Stardrop.Tests.csproj --filter "Category=Unit"` |
| Full suite command | `dotnet test Stardrop.Tests/Stardrop.Tests.csproj` |

### Phase Requirements to Test Map
| Req ID | Behavior | Test Type | Automated Command | File Exists? |
|--------|----------|-----------|-------------------|-------------|
| TINF-01 | Test project in sln, tests discovered | smoke | `dotnet sln Stardrop/Stardrop.sln list` shows the project; `dotnet test ... --list-tests` lists EnumParser + fixture tests | Wave 0 |
| TINF-02 | Tests run on SDK 8 | smoke | `nix develop -c dotnet test Stardrop.Tests/Stardrop.Tests.csproj` (user) and CI | Wave 0 |
| TINF-03 | Tests see internals | unit | `EnumParserTests` compile/run | Wave 0 |
| TINF-04 | Per-test root, guard refuses outside | unit | `dotnet test ... --filter "FullyQualifiedName~TempDirectory"` | Wave 0 |
| TINF-06 | Ignored output; stale dirs gone | smoke | after a run: `git status --porcelain` shows no `TestResults`/coverage entries; `test ! -e Stardrop.Tests/obj/project.assets.json` before restore | Wave 0 |
| TINF-07 | Scope = Models/Utilities/ViewModels/Services | smoke | run with `/p:CollectCoverage=true`, then assert Cobertura `filename=` attributes contain no `Views/` and lines-valid > 0 | Wave 0 |
| TINF-08 | Trait coverage | unit (meta) | `dotnet test ... --filter "FullyQualifiedName~MetaTests"` | Wave 0 |
| CI-01/02/05/06 | Triggers, gate, artifacts, explicit paths | static + CI | `grep -n 'dotnet \(build\|publish\|restore\)' .github/workflows/*.yml` shows only `.csproj` paths; actionlint if available; CI run | Wave 0 |
| CI-04 | Summary in job | CI | inspect run summary | n/a |
| HOOK-01/02/03 | Hook behaviours | script | throwaway-repo script with a stub `dotnet` (Pattern 3) | Wave 0 |
| HARD-01 | `global.json` pin | smoke | in repo root with SDK 10 only: `dotnet --version` fails with "compatible .NET SDK was not found" | Wave 0 |
| HARD-05 | All `uses:` pinned | static | `grep -nE 'uses: [^./][^ ]*@' .github/workflows/*.yml | grep -vE '@[0-9a-f]{40}( |$)'` returns nothing | Wave 0 |

### Sampling Rate
- **Per task commit:** `dotnet test Stardrop.Tests/Stardrop.Tests.csproj --filter "Category=Unit"` (hook does the same)
- **Per wave merge:** full suite plus the static greps above
- **Phase gate:** CI green on the fork (test + build), a deliberately failing test blocks `verify-build` consumers (dry run), coverage summary visible with non-zero covered lines

### Wave 0 Gaps
- [ ] `Stardrop.Tests/Stardrop.Tests.csproj`, `Infrastructure/`, `EnumParserTests.cs`, `TempDirectoryTests.cs`, `MetaTests.cs` - all new
- [ ] `.config/dotnet-tools.json` (tool manifest)
- [ ] hook test script (throwaway repo with stub `dotnet`)
- [ ] Framework install: not applicable (NuGet restore)

## Security Domain

`security_enforcement` is true, ASVS level 1, block on high.

### Applicable ASVS Categories

| ASVS Category | Applies | Standard Control |
|---------------|---------|-----------------|
| V2 Authentication | no | no auth in scope |
| V3 Session Management | no | - |
| V4 Access Control | yes (CI) | least-privilege `permissions: contents: read` on the test job/workflow; no secrets in the test job; `pull_request` not `pull_request_target` |
| V5 Input Validation | yes | path containment guard (`PathGuard`); hook handles arbitrary file names via `-z`; no shell interpolation of untrusted input in new steps |
| V6 Cryptography | no | none; supply chain via commit-SHA pins instead |
| V10/V14 Build & dependency integrity | yes | SHA-pinned actions, pinned NuGet versions, committed `flake.lock`, local-tool manifest |

### Known Threat Patterns for this stack

| Pattern | STRIDE | Standard Mitigation |
|---------|--------|---------------------|
| Mutable action refs (`@main`, `@v4`) replaced upstream | Tampering | Full-SHA pins with version comments (D-13) |
| Fork PR gaining secrets/write token | Elevation of privilege | `pull_request` event, `contents: read`, no secrets in `test` job |
| Script injection via `${{ ... }}` in `run:` | Tampering | Use env vars or inputs, not direct interpolation of branch/ref names; new steps interpolate only `github.workspace` and repo constants. Existing `pr-target-action.yml` pattern noted as out of scope |
| Test deleting real user data via path escape | Tampering / Denial | `TempDirectory` + `PathGuard` + sentinel before recursive delete |
| Hook executed from untrusted clone | Tampering | Hook is opt-in via `core.hooksPath`; nothing auto-enables it |
| Third-party package substitution | Tampering | Exact versions in csproj; seam legitimacy check unavailable for NuGet, compensated by nuspec review |

## Sources

### Primary (HIGH confidence)
- Local probes in a scratch copy of the repo (session scratchpad): build, `dotnet test`, filters, coverage scope, failing-test behaviour, `global.json` behaviour, solution resolution, ReportGenerator output files.
- Files read: `.github/workflows/*.yml` (all nine), `Stardrop/Stardrop.csproj`, `Stardrop/Stardrop.sln`, `.gitignore`, `.gitattributes`, `CONTRIBUTING.md`, `.planning/{REQUIREMENTS,ROADMAP,STATE,config}.md/json`, `.planning/research/{STACK,PITFALLS}.md`, `.planning/codebase/TESTING.md`, `git show a230bf0:Stardrop.Tests/*`.
- NuGet v3 flat container: versions, nuspec metadata, ReportGenerator nupkg TFM listing (api.nuget.org).
- `git ls-remote` on github.com for every action in the SHA table; raw `action.yml` for `runs.using`.
- coverlet MSBuild integration doc (github.com/coverlet-coverage/coverlet, Documentation/MSBuildIntegration.md); `coverlet.msbuild.targets` from the restored 10.1.1 package.
- raw.githubusercontent.com NixOS/nixpkgs (`all-packages.nix`, `pkgs/development/compilers/dotnet/default.nix`) on `nixos-26.11`, `nixos-26.05`, `nixos-25.11`, `nixos-unstable`.

### Secondary (MEDIUM confidence)
- blog.github.com changelog 2026-09-23 "Node 20 is no longer available in GitHub Actions" (does not state the behaviour for node20-declared actions).
- dotnet.microsoft.com support policy page (.NET 8 EOL 2026-11-10; .NET 10 through 2028-11-14).
- GitHub release pages for `softprops/action-gh-release` and `actions/download-artifact`.

### Tertiary (LOW confidence)
- None relied on without a tag; items depending on Rider UI or SDK 8 behaviour are in the Assumptions Log.

## Metadata

**Confidence breakdown:**
- Standard stack: MEDIUM-HIGH - versions verified on the registry; SDK 8 behaviour of Test SDK 18.13 not run.
- Architecture / CI design: HIGH for the gate analysis and path/pin facts (read and probed); MEDIUM for release-only action upgrades (not exercised).
- Pitfalls: HIGH for the six probed ones; MEDIUM for Rider and nix items (not runnable here).

**Research date:** 2026-12-21
**Valid until:** 2027-01-20 for action SHAs and package versions (30 days; actions move quickly); flake revision is frozen by `flake.lock` once generated.
