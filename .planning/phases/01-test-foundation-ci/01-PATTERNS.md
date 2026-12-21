# Phase 1: Test Foundation & CI - Pattern Map

**Mapped:** 2026-12-21
**Files analyzed:** 24 (new/modified)
**Analogs found:** 9 / 24 (the rest are greenfield infrastructure; RESEARCH.md skeletons apply)

All analog paths below are git-tracked (checked via `git ls-files` / `git show a230bf0:`), none are gitignored mirrors.

## File Classification

| New/Modified File | Role | Data Flow | Closest Analog | Match Quality |
|---|---|---|---|---|
| `Stardrop.Tests/Stardrop.Tests.csproj` | config | build | `a230bf0:Stardrop.Tests/Stardrop.Tests.csproj` | exact (bump versions) |
| `Stardrop.Tests/EnumParserTests.cs` | test | transform | `a230bf0:Stardrop.Tests/EnumParserTests.cs` | exact (port) |
| `Stardrop.Tests/Infrastructure/Traits.cs` | utility | n/a | none (RESEARCH Pattern 2) | no analog |
| `Stardrop.Tests/Infrastructure/TempDirectory.cs`, `PathGuard.cs` | utility | file-I/O | none (RESEARCH "Temp directory fixture") | no analog |
| `Stardrop.Tests/TempDirectoryTests.cs`, `MetaTests.cs` | test | file-I/O / reflection | `EnumParserTests.cs` (structure only) | role-match |
| `Stardrop/Stardrop.csproj` (modify) | config | build | itself | exact |
| `Directory.Build.props`, `global.json` | config | build | none | no analog |
| `Stardrop/Stardrop.sln` (modify) | config | build | itself | exact |
| `.config/dotnet-tools.json` | config | tool | none | no analog |
| `flake.nix`, `flake.lock`, `.envrc` | config | dev env | none | no analog |
| `.githooks/pre-commit` | script | request-response (exit code) | none (RESEARCH Pattern 3) | no analog |
| `.gitattributes` (modify) | config | n/a | itself (`*.sh text eol=lf`) | exact |
| `.gitignore` (modify) | config | n/a | itself | exact |
| `CONTRIBUTING.md` (modify) | docs | n/a | itself | exact |
| `.github/workflows/build.yml` (modify) | CI workflow | event-driven | itself | exact |
| `.github/workflows/package.yml` (modify) | CI workflow | batch | itself | exact |
| `.github/workflows/package-and-release.yml`, `nexus-mods-upload.yml` (modify) | CI workflow | batch | itself | exact |
| `.github/workflows/validate-issue-logs.yml` (modify) | CI workflow | event-driven | itself | exact (SHA pin only) |
| `.planning/REQUIREMENTS.md`, `ROADMAP.md` (modify) | docs | n/a | n/a | n/a (reword TINF-02, SC1, SC5/CI-05) |

## Pattern Assignments

### `Stardrop.Tests/Stardrop.Tests.csproj` (config)

**Analog:** `git show a230bf0:Stardrop.Tests/Stardrop.Tests.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <IsPackable>false</IsPackable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.9.0" />
    <PackageReference Include="xunit" Version="2.7.0" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.5.7">
      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
      <PrivateAssets>all</PrivateAssets>
    </PackageReference>
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\Stardrop\Stardrop.csproj" />
  </ItemGroup>
</Project>
```
Deltas (from RESEARCH Pattern 1, probed): bump to Test.Sdk 18.13.0 / xunit 2.9.3 / runner 3.1.5 (`PrivateAssets=all`); add `coverlet.msbuild` 10.1.1; add `IsTestProject`, `RollForward=Major` (this csproj only), and the coverlet `Include`/`ExcludeByFile`/`ExcludeByAttribute`/`CoverletOutputFormat`/`CoverletOutput` PropertyGroup. No Threshold. Do not add `coverlet.collector`. Do not use `dotnet new xunit`.

### `Stardrop.Tests/EnumParserTests.cs` (test, transform)

**Analog:** `git show a230bf0:Stardrop.Tests/EnumParserTests.cs` (passes unchanged against `development`'s `EnumParser`, per RESEARCH probe: 17 cases).

Header/shape to copy (lines 1-17):
```csharp
using Stardrop.Models.Data.Enums;
using Stardrop.Utilities.Internal;
using Xunit;

namespace Stardrop.Tests;

public class EnumParserTests
{
    [Fact]
    public void GetDescription_NullEnum_ReturnsNull()
    {
        NexusServers? value = null;
        Assert.Null(value.GetDescription());
    }

    [Theory]
    [InlineData(NexusServers.NexusCDN, "Nexus CDN")]
    [InlineData(NexusServers.LosAngeles, "Los Angeles")]
    public void GetDescription_NexusServers_WithDescription_ReturnsAttributeText(NexusServers server, string expected)
    { Assert.Equal(expected, server.GetDescription()); }
```
Changes only: convert `namespace Stardrop.Tests;` to block-scoped `namespace Stardrop.Tests { ... }` (CLAUDE.md), add `using Stardrop.Tests.Infrastructure;` and `[Trait(Traits.Category, Traits.Unit)]` on the class. Keep naming `Method_Scenario_ExpectedResult`, `Assert` only. Target under test: `Stardrop/Utilities/Internal/EnumParser.cs` (`internal static class EnumParser`, `GetDescription(this Enum? value)`), which is why `InternalsVisibleTo` is required.

### `Stardrop/Stardrop.csproj` (modify)

**Analog:** itself. File has a UTF-8 BOM and TAB indentation (`^I`, `^I^I`). Preserve both. Add alongside the other `ItemGroup`s:
```xml
	<ItemGroup>
		<InternalsVisibleTo Include="Stardrop.Tests" />
	</ItemGroup>
```
If `Nullable` moves to `Directory.Build.props`, remove only line 5 `<Nullable>enable</Nullable>` (leave TargetFramework/Version/OutputType). Edit with an approach that keeps the BOM (do not rewrite via a tool that strips it).

### `Stardrop.Tests/Infrastructure/{Traits,TempDirectory,PathGuard}.cs` (utility)

No codebase analog. Use RESEARCH "Pattern 2" and "Temp directory fixture" skeletons, converted to project style: block namespace `Stardrop.Tests.Infrastructure`, Allman braces, `_camelCase` private fields, `is null`. Real temp dirs via `Directory.CreateTempSubdirectory("stardrop-tests-")` per TESTING.md convention; sentinel file guards `Dispose`. Do not construct `Helper`/`Program.helper`; do not disable parallelization globally (a230bf0's `AssemblyInfo.cs` does; do not port it).

### `Stardrop.Tests/TempDirectoryTests.cs`, `MetaTests.cs` (test)

Use `EnumParserTests` for structure (class `<Subject>Tests`, `Method_Scenario_ExpectedResult`, `Assert` only). For fixture tests, implement `IDisposable` on the test class with a `TempDirectory` field (xUnit creates a new instance per test, so the root is per-test). `MetaTests` reflects over the test assembly and fails if a class with `[Fact]`/`[Theory]` lacks a `Category` trait of `Unit` or `Integration`. Both tagged `Category=Unit`.

### `.gitattributes` (modify)

**Analog:** itself (current content):
```
# Auto detect text files and perform LF normalization
*    text=auto
*.sh text      eol=lf
```
Add `.githooks/* text eol=lf` (extensionless hook would otherwise get CRLF under `core.autocrlf=true`). Stage the hook with exec bit: `git update-index --chmod=+x .githooks/pre-commit`.

### `.githooks/pre-commit` (script)

No analog in repo. Copy RESEARCH Pattern 3 verbatim (POSIX sh, `set -eu`, `git diff --cached --name-only -z --diff-filter=ACDMRT | tr '\0' '\n' | grep -E -q '\.(cs|csproj|sln|props|axaml)$'`, `command -v dotnet` check with devShell hint then exit 1, `dotnet test Stardrop.Tests/Stardrop.Tests.csproj --filter "Category=Unit"`). Verify with a throwaway-repo script using a stub `dotnet`.

### `.github/workflows/build.yml` (CI workflow)

**Analog:** itself (current, lines 1-34):
```yaml
name: Build
on:
  push:
    branches: [ "stable" ]
  pull_request:
    types: [ opened, edited, reopened, synchronize ]
  workflow_call:
  workflow_dispatch:
env:
  WORKING_DIRECTORY: "Stardrop"
jobs:
  build:
    runs-on: ubuntu-latest
    steps:
    - uses: actions/checkout@v4
    - name: Setup .NET
      uses: actions/setup-dotnet@v4
      with:
        dotnet-version: 8.0.x
    - name: Restore dependencies
      run: dotnet restore "${{ env.WORKING_DIRECTORY }}"
    - name: Build
      run: dotnet build "${{ env.WORKING_DIRECTORY }}" --no-restore
```
Edits: add `"development"` to `push.branches` (D-12); replace `WORKING_DIRECTORY` with `APP_PROJECT: "Stardrop/Stardrop.csproj"` and `TEST_PROJECT` (CI-06, because `dotnet build Stardrop` resolves to the `.sln` once the test project joins it); add workflow-level `permissions: contents: read`; add `test` job and `needs: test` on `build`. Use the full job from RESEARCH Pattern 4. Keep the existing 4-space-indented `- uses:` style, and keep `name: Setup .NET` step naming. Pin all `uses:` to SHAs with trailing `# vX.Y.Z` per RESEARCH SHA table.

### `.github/workflows/package.yml` (CI workflow)

**Analog:** itself. Lines 28 and publish lines (48, 79, 108, 141, 174, 194):
```yaml
  WORKING_DIRECTORY: "Stardrop"
  dotnet publish "${{ env.WORKING_DIRECTORY }}" --output "..." --configuration "${{ env.CONFIGURATION }}" --runtime "osx-arm64" --framework "net8.0" --self-contained
```
Replace with `Stardrop/Stardrop.csproj` in all six publishes (rename the env var, e.g. `APP_PROJECT`). Add `actions/setup-dotnet` (8.0.x, pinned) after each of the six `actions/checkout@v4` (lines 39, 70, 101, 134, 167, 187) since package.yml has none. Pin the six `actions/upload-artifact@v4` (lines 60, 91, 124, 157, 177, 197). Artifact names are `release-artifacts-<os>-<arch>`.

### `.github/workflows/package-and-release.yml`, `nexus-mods-upload.yml` (CI workflow)

**Analog:** themselves. `nexus-mods-upload.yml` has `actions/checkout@v4` (lines 33, 59, 85, ...), `actions/download-artifact@v4` (34, 60, 86, ...) and `Nexus-Mods/upload-action@main` (39, 65, 91, ...) x4 each. Pin each to SHA; add `pattern: release-artifacts-*` beside `merge-multiple: true` on every `download-artifact` step (Pitfall 6). `package-and-release.yml` keeps `verify-build: uses: ./.github/workflows/build.yml` as the gate; no rewiring needed (CI gate table in RESEARCH confirmed all paths reach build.yml). Preserve the `permissions: contents: write` and `concurrency` blocks.

### `.github/workflows/validate-issue-logs.yml`

Pin `actions/github-script@v7` (line 17) to the SHA from the table; nothing else.

### `.gitignore`, `CONTRIBUTING.md`

`.gitignore`: add `.direnv/` and verify `TestResults/` (already covered at line ~37 per RESEARCH). Delete stale `Stardrop.Tests/bin`, `obj`, `.idea` before creating the csproj (untracked, ignored). `CONTRIBUTING.md` currently only holds the log-file note (2 lines); append sections: devShell (`nix develop` / `direnv allow`), run tests, `git config core.hooksPath .githooks`, `--no-verify` escape hatch.

## Shared Patterns

### Test conventions
**Source:** `.planning/codebase/TESTING.md` and `a230bf0` tests. Class `<Subject>Tests`, `Method_Scenario_ExpectedResult`, xUnit `Assert` only, helpers in `Stardrop.Tests/Fakes/` or `Infrastructure/`, every test class carries `[Trait(Traits.Category, ...)]`.

### C# style for new files
**Source:** `.claude/CLAUDE.md`. Block-scoped namespaces, Allman, 4-space, `_camelCase` fields, `is null`, interpolated strings. App-project files keep BOM; new test files need no BOM.

### Workflow style
**Source:** existing `build.yml`. 4-space steps with `- uses:` inline, `ubuntu-latest`, explicit `.csproj` paths, `dotnet-version: 8.0.x`, SHA pin + `# vX.Y.Z` comment on every third-party `uses:`; test job uses `pull_request` only, `contents: read`, no secrets, `if: always()` artifact upload.

### SHA pins
**Source:** RESEARCH SHA table (checkout `3d3c42e5...` v7.0.1, setup-dotnet `0f4a354d...` v6.1.0, upload-artifact `cf430e03...` v7.0.2, download-artifact `9000827c...` v8.0.2, github-script `3a2844b7...` v9.0.0, softprops `b8fc24e1...` v3.1.0, Nexus-Mods `63b8e776...`). Full SHAs are in 01-RESEARCH.md; copy from there. Fallback node20 column if dry run fails.

## No Analog Found

| File | Role | Data Flow | Reason |
|---|---|---|---|
| `flake.nix`, `.envrc`, `flake.lock` | config | dev env | No Nix in repo; use RESEARCH skeleton (`flake.lock` generation is a user checkpoint, nix is blocked in agent sandbox; `git add` flake files before `nix develop`) |
| `global.json` | config | build | Must be `"version": "8.0.100"` + `rollForward: latestFeature`, NOT `8.0.x` (probed; 8.0.x is silently ignored) |
| `Directory.Build.props` | config | build | Minimal: `Nullable` only (optionally `ContinuousIntegrationBuild`, risk A7) |
| `.config/dotnet-tools.json` | config | tool | `dotnet new tool-manifest` + reportgenerator 5.6.3 |
| `.githooks/pre-commit` | script | exit-code | No hooks exist; RESEARCH Pattern 3 |
| `TempDirectory`/`PathGuard`/`Traits` | utility | file-I/O | No test infrastructure on `development`; RESEARCH skeletons (not compiled yet) |

## Metadata

**Analog search scope:** `git ls-tree a230bf0` (Stardrop.Tests), `.github/workflows/*`, `Stardrop/Stardrop.csproj`, `Stardrop/Utilities/Internal/EnumParser.cs`, `.gitattributes`, `CONTRIBUTING.md`
**Files scanned:** ~15
**Pattern extraction date:** 2026-12-21
