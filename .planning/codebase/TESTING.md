---
last_mapped_commit: 9c5e145bf55af07cd735cfadbc65c5aa5309fef4
last_mapped_at: 2026-12-21
---
# Testing Patterns

**Analysis Date:** 2026-12-21

## Test Framework

**Runner:**
- xUnit 2.7.0 with `Microsoft.NET.Test.Sdk` 17.9.0 and `xunit.runner.visualstudio` 2.5.7 (test project on the `claude-refactor` branch, commit `a230bf0`)
- Target: `net8.0`, `<Nullable>enable</Nullable>`, `<IsPackable>false</IsPackable>`
- Config: none beyond the `.csproj`. No `xunit.runner.json`.
- Test project directory: `/home/stefan/Dokumente/build/Stardrop/Stardrop.Tests/`. In the current working tree (`development`) this directory contains only ignored build output (`bin/`, `obj/`, `.idea/`). The `.csproj` and `*.cs` test sources are NOT present on disk here, and `Stardrop.Tests/` is git-ignored. The sources are recoverable with `git show a230bf0:Stardrop.Tests/<file>`.
- A second, MSTest-based test project exists on the `stardrop-test-support` worktree branch under `Stardrop.Test/` (`Stardrop.Test.csproj`, `MSTestSettings.cs`, `EnumParserTests.cs`, `ModConfigServiceTests.cs`). It is not the same project as the xUnit one. Pick one framework before adding tests; xUnit is the one that matches the `Stardrop.Tests` directory name used locally.

**Assertion Library:**
- xUnit built-in `Assert` only (`Assert.Equal`, `Assert.Null`, `Assert.Empty`, `Assert.Single`). No FluentAssertions or Shouldly.

**Mocking:**
- No mocking library (no Moq, NSubstitute). Dependencies are replaced with hand-written fakes.

**Run Commands:**
```bash
dotnet test Stardrop.Tests/Stardrop.Tests.csproj            # Run all tests
dotnet test Stardrop.Tests/Stardrop.Tests.csproj --filter "FullyQualifiedName~EnumParserTests"   # One class
dotnet test Stardrop.Tests/Stardrop.Tests.csproj --collect:"XPlat Code Coverage"                # Coverage (needs coverlet, not referenced)
```
- Watch mode: not configured. Use `dotnet watch test --project Stardrop.Tests/Stardrop.Tests.csproj`.
- Note: the `Stardrop.Tests.csproj` is absent from the current tree, so the first command fails until the project is restored from `claude-refactor`.

**CI:**
- `.github/workflows/build.yml` runs `dotnet restore` and `dotnet build` on `ubuntu-latest` with .NET 8.0.x. It does NOT run `dotnet test`. Tests are not gated in CI.

## Test File Organization

**Location:**
- Separate project: `Stardrop.Tests/` as a sibling of `Stardrop/`, referencing the app via `<ProjectReference Include="..\Stardrop\Stardrop.csproj" />`.
- Test classes sit at the root of the test project, flat, with no per-feature subfolders. Helpers go in `Stardrop.Tests/Fakes/`.

**Naming:**
- Test class: `<SubjectUnderTest>Tests` (`EnumParserTests`, `ModConfigServiceTests`, `ModDiscoveryServiceTests`, `NexusWebsocketMessageTests`).
- Test method: `Method_Scenario_ExpectedResult` (`GetDescription_NullEnum_ReturnsNull`, `GetConfigFiles_ConfigWithoutManifest_IsIgnored`).
- Namespace: `Stardrop.Tests` for all test classes.

**Structure:**
```
Stardrop.Tests/
├── Stardrop.Tests.csproj
├── AssemblyInfo.cs              # disables test parallelization (assembly-level)
├── EnumParserTests.cs
├── ModConfigServiceTests.cs
├── ModDiscoveryServiceTests.cs
├── NexusWebsocketMessageTests.cs
└── Fakes/
    └── NullLogger.cs
```

## Test Structure

**Suite organization:**
```csharp
using Stardrop.Utilities.Internal;
using Xunit;

namespace Stardrop.Tests;

public class EnumParserTests
{
    // --- null input ---

    [Fact]
    public void GetDescription_NullEnum_ReturnsNull()
    {
        NexusServers? value = null;
        Assert.Null(value.GetDescription());
    }

    // --- NexusServers: values WITH [Description] ---

    [Theory]
    [InlineData(NexusServers.NexusCDN, "Nexus CDN")]
    [InlineData(NexusServers.LosAngeles, "Los Angeles")]
    public void GetDescription_NexusServers_WithDescription_ReturnsAttributeText(NexusServers server, string expected)
    {
        Assert.Equal(expected, server.GetDescription());
    }
}
```
- Group cases with `// --- section ---` comments inside the class. Use `// ── Method name ──` banners for method groups in larger files (`ModConfigServiceTests.cs`).
- Use `[Fact]` for single cases and `[Theory]` with `[InlineData]` for tables of enum or input values.
- Use block-scoped or file-scoped namespace consistently with the test file (tests use file-scoped `namespace Stardrop.Tests;`; the app uses block-scoped. Keep the test style).

**Setup and teardown:**
- No xUnit fixtures or `IClassFixture` in use. Setup is per-test or via a static constructor when global state must be set:
```csharp
static ModConfigServiceTests()
{
    Pathing.SetHomePath(Path.Combine(Path.GetTempPath(), "Stardrop_Tests"));
}
```
- Factory helpers build the subject under test: `private static ModConfigService MakeService(Settings? settings = null)`.
- Filesystem tests create isolated temp directories and clean up in `finally`:
```csharp
var root = Directory.CreateTempSubdirectory("cfg_empty");
try
{
    Assert.Empty(MakeService().GetConfigFiles(root));
}
finally { root.Delete(true); }
```
Always create a unique subdirectory name per test (`cfg_empty`, `cfg_with_manifest`) and delete it recursively.

**Assertion patterns:**
- Exact value: `Assert.Equal(expected, actual)`; case-insensitive string comparison with `ignoreCase: true`.
- Collections: `Assert.Empty`, `Assert.Single`, then index into the result.
- Null: `Assert.Null`.

## Mocking and Fakes

**Framework:** None. Use hand-written fakes in `Stardrop.Tests/Fakes/`.

**Logger fake** (`Stardrop.Tests/Fakes/NullLogger.cs`):
```csharp
internal sealed class NullLogger : ILogger
{
    public void Log(string message, Helper.Status status = Helper.Status.Debug,
        string caller = "", int line = 0, string path = "") { }

    public void Log(object messageObj, Helper.Status status = Helper.Status.Debug,
        string caller = "", int line = 0, string path = "") { }
}
```
Inject it wherever a service takes an `ILogger`:
```csharp
var discovery = new ModDiscoveryService(new NullLogger(), s);
return new ModConfigService(new NullLogger(), s, discovery);
```

**What to mock (fake):**
- Logging (`ILogger`, via `NullLogger`).
- Filesystem-heavy or network-bound collaborators, by passing a constructed real collaborator with safe inputs when a fake is not yet written (as `ModDiscoveryService` is constructed for `ModConfigService`).
- Settings: construct `new Settings()` and tweak the fields the test needs.

**What NOT to mock:**
- Pure helpers and enum/description logic (`EnumParser`), JSON converters, and the `NXM` parser: test them directly with real inputs.
- Real filesystem paths for discovery/config code: use `Directory.CreateTempSubdirectory` instead of a fake file system.

**Global state caveat:**
- `Program.settings`, `Program.helper`, and `Pathing` are process-wide static state (`Stardrop/Program.cs`, `Stardrop/Utilities/Pathing.cs`). Tests that set them race with each other, so the assembly disables parallelization:
```csharp
// Stardrop.Tests/AssemblyInfo.cs
[assembly: CollectionBehavior(DisableTestParallelization = true)]
```
Keep this attribute. Any new test that sets `Pathing.SetHomePath` or mutates `Program.settings` must restore it or rely on the static constructor pattern above.

## Fixtures and Factories

**Test data:**
- Inline literals for small inputs (`File.WriteAllText(path, "{}")`).
- Enum cases via `[InlineData]`.
- JSON payloads written to temp files or passed as string literals for DTO deserialization tests (`NexusWebsocketMessageTests.cs`).

**Location:**
- Shared fakes: `Stardrop.Tests/Fakes/`. No shared fixture files or JSON sample directory exists.

## Coverage

**Requirements:** None enforced. No coverlet package, threshold, or CI coverage step.

**View Coverage:**
```bash
dotnet test Stardrop.Tests/Stardrop.Tests.csproj --collect:"XPlat Code Coverage"
# Requires adding coverlet.collector to the test project first
```

## Test Types

**Unit Tests:**
- Present and the only type of test in the repository. Scope: enum description parsing (`EnumParserTests`), mod config file discovery (`ModConfigServiceTests`), mod discovery (`ModDiscoveryServiceTests`), and Nexus websocket message parsing (`NexusWebsocketMessageTests`). Subjects live in `Stardrop/Utilities/Internal/` and `Stardrop/Models/`.

**Integration Tests:**
- Not present. Tests touch the real filesystem through temp directories but do not hit Nexus or SMAPI APIs.

**E2E Tests:**
- Not used. No Avalonia headless UI tests are present; ViewModels in `Stardrop/ViewModels/` are not covered.

## Common Patterns

**Async testing:**
- Not yet established in the existing suite. For async subjects (`Task<T>` in `Stardrop/Utilities/External/NexusClient.cs`), declare the test method as `public async Task` and `await` the call. Do not use `.Result` or `.Wait()`.

**Error testing:**
- Assert the non-throwing contract: the codebase returns `null`/`false` on failure and logs (see CONVENTIONS.md), so tests should assert `Assert.Null` / `Assert.False` and not `Assert.Throws`, unless the subject explicitly throws.
- Malformed input: feed `"{}"` or invalid JSON through the parser and assert the empty/null outcome.

## Guidance for Adding Tests

- Place new test classes flat in `Stardrop.Tests/` named `<Subject>Tests.cs`, namespace `Stardrop.Tests`.
- Put reusable doubles in `Stardrop.Tests/Fakes/`, implementing the production interface (for example `ILogger`).
- Make the subject `internal` in production and rely on the existing public surface, or add `InternalsVisibleTo` to `Stardrop/Stardrop.csproj` if tests need internal access. No `InternalsVisibleTo` is configured today.
- Use temp directories for filesystem code and delete them in `finally`.
- Do not add tests that depend on a live Nexus API key or a running SMAPI install.

---

*Testing analysis: 2026-12-21*
