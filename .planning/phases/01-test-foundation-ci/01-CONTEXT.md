# Phase 1: Test Foundation & CI - Context

**Gathered:** 2026-12-21
**Status:** Ready for planning

<domain>
## Phase Boundary

By the end of this phase, any developer can run a real xUnit (v2.9.3) suite from Rider or `dotnet test` on .NET 8. A version-controlled pre-commit hook blocks commits whose unit tests fail. Every PR, and every push to `development` or `stable`, runs a test job in `build.yml` before any packaging or release. Coverage is collected over a committed scope (Services/Utilities/Models/ViewModels) and reported (TRX + Cobertura artifacts, ReportGenerator job summary), but it does not fail the build until Phase 8 (CI-03).

Requirements: TINF-01, TINF-02 (reworded, see D-03), TINF-03, TINF-04, TINF-06, TINF-07, TINF-08, CI-01, CI-02, CI-04, CI-05, CI-06, HOOK-01, HOOK-02, HOOK-03, HARD-01, HARD-05.

No production behaviour changes. The only expected change to the app project is `InternalsVisibleTo`, plus any shared settings moved into `Directory.Build.props`.

</domain>

<decisions>
## Implementation Decisions

### .NET SDK pinning & dev environment
- **D-01:** Add a `flake.nix` at the repo root with a devShell that provides `dotnet-sdk_8`, plus a `.envrc` (`use flake`) for direnv users. The user develops on NixOS and currently has only the .NET 10.0.404 SDK installed system-wide. The migration to a test structure must happen on .NET 8. Commit `flake.lock` too. — **Reversibility:** reversible
- **D-02:** `global.json` pins the .NET 8 SDK **strictly**: `8.0.x` with `rollForward: latestFeature`, NOT `latestMajor`. Building outside the devShell on a machine with only .NET 10 must fail loudly instead of silently using SDK 10. CI's `actions/setup-dotnet` (8.0.x) satisfies it.
- **D-03:** **TINF-02 and success criterion 1 are reworded.** The wording "runs on a machine with only the .NET 10 runtime" no longer holds as a build requirement. New meaning: tests build and run inside the flake devShell (.NET 8 SDK) and on CI's .NET 8 SDK. Keep `RollForward=Major` in `Stardrop.Tests.csproj` only, so already-built test binaries can still execute on a 10-only runtime (for example Rider's runner). The planner should update the TINF-02 text in `.planning/REQUIREMENTS.md` and criterion 1 in `.planning/ROADMAP.md` to match.

### Initial test content
- **D-04:** At the end of Phase 1 the suite contains (a) tests for the shared temp-directory fixture and its destructive-path guard (TINF-04), tagged appropriately, and (b) `EnumParserTests` ported from the `claude-refactor` commit `a230bf0` (`git show a230bf0:Stardrop.Tests/EnumParserTests.cs`). Adapt it as needed: it must not depend on `ILogger` or other types not present on `development`. Tag it `Category=Unit`.
- **D-05:** Do NOT port `ModConfigServiceTests`, `ModDiscoveryServiceTests`, `NexusWebsocketMessageTests`, `ILogger`/`NullLogger` or the services from `a230bf0` in this phase. They belong to seams and extraction work (Phases 2–4). `NexusWebsocketMessageTests` may fit Phase 2 characterization.
- **D-06:** Ignore the MSTest `Stardrop.Test/` project on the `stardrop-test-support` branch/worktree. xUnit is locked. That branch is reference material only.

### Pre-commit hook
- **D-07:** The hook runs only `Category=Unit` tests (`--filter Category=Unit`). Integration tests run in CI only.
- **D-08:** One POSIX `sh` script at `.githooks/pre-commit`, with no PowerShell variant. Git for Windows' bundled sh covers Windows users. Enable it with `git config core.hooksPath .githooks`, documented in `CONTRIBUTING.md` (HOOK-03).
- **D-09:** Skip rule per HOOK-02: run tests only when staged files include `*.cs`, `*.csproj`, `*.sln`, `*.props`, or `*.axaml`.
- **D-10:** `git commit --no-verify` is a documented, allowed escape hatch, because CI is the real gate. If `dotnet` is not on PATH, the hook **fails** with a hint to enter the devShell (`nix develop` / direnv). It does not silently skip.

### CI layout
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

</decisions>

<canonical_refs>
## Canonical References

**Downstream agents MUST read these before planning or implementing.**

### Project scope & requirements
- `.planning/PROJECT.md` — Core value, constraints, key decisions table
- `.planning/REQUIREMENTS.md` — TINF-*, CI-*, HOOK-*, HARD-01, HARD-05 text (update TINF-02 per D-03)
- `.planning/ROADMAP.md` §"Phase 1: Test Foundation & CI" — goal and success criteria (update criterion 1 per D-03)
- `.planning/STATE.md` §Decisions — xUnit 2.9.3 not v3; `coverlet.msbuild` only; real temp dirs, no `System.IO.Abstractions`

### Research
- `.planning/research/STACK.md` — package versions (xUnit 2.9.3, coverlet.msbuild 10.1.1), why not v3 / collector
- `.planning/research/PITFALLS.md` — known traps for test retrofit and CI
- `.planning/research/SUMMARY.md` — research synthesis

### Codebase maps
- `.planning/codebase/TESTING.md` — prior test layout from `claude-refactor`, naming (`Method_Scenario_ExpectedResult`), fakes folder, temp-dir pattern, parallelization caveat
- `.planning/codebase/CONVENTIONS.md` — C# style (block namespaces in app code, Allman, `_camelCase`, `is null`)
- `.planning/codebase/STRUCTURE.md` — repo layout

### Existing code to touch
- `.github/workflows/build.yml` — add test job, `development` push, explicit project paths
- `.github/workflows/package-and-upload.yml`, `package-and-release.yml`, `package.yml`, `version-build.yml`, `nightly-build.yml`, `nexus-mods-upload.yml`, `validate-issue-logs.yml`, `pr-target-action.yml` — SHA pins; check the gate path
- `Stardrop/Stardrop.sln`, `Stardrop/Stardrop.csproj` — add test project, `InternalsVisibleTo`
- `.gitignore` — `TestResults/`, coverage output, report folders
- `CONTRIBUTING.md` — currently only a log-file note; add hook setup and devShell instructions
- `git show a230bf0:Stardrop.Tests/EnumParserTests.cs` — test to port (D-04)

</canonical_refs>

<code_context>
## Existing Code Insights

### Reusable Assets
- `a230bf0` (`claude-refactor`): `Stardrop.Tests.csproj`, `AssemblyInfo.cs`, `EnumParserTests.cs`. These are starting points, but bump them to xUnit 2.9.3 and add coverlet.msbuild.
- `Stardrop/Utilities/Internal/EnumParser.cs` — pure helper, the first test target.

### Established Patterns
- Test naming `Method_Scenario_ExpectedResult`, class `<Subject>Tests`, helpers in `Stardrop.Tests/Fakes/`, xUnit `Assert` only (no FluentAssertions).
- Temp dirs via `Directory.CreateTempSubdirectory`, cleaned in `finally`. The TINF-04 fixture formalizes this.
- Global statics (`Program.settings`, `Pathing`) are process-wide. The serial `LegacyStatics` collection is TINF-05, Phase 3. Don't rely on parallelization being disabled globally.

### Integration Points
- `Stardrop.Tests/` currently holds only stale, git-ignored `bin/`, `obj/`, `.idea/`. Delete these (TINF-06) before creating the project.
- `build.yml` uses `WORKING_DIRECTORY: "Stardrop"` with ambiguous `dotnet build "Stardrop"`. Replace it with explicit `Stardrop/Stardrop.csproj` / `Stardrop.Tests/Stardrop.Tests.csproj` (CI-06). The other workflows also publish with a `--framework "net8.0"` path.
- Remotes: `origin` = Floogen/Stardrop (upstream), `myfork` = SZanko/Stardrop.

</code_context>

<specifics>
## Specific Ideas

- The user works on NixOS. A reproducible `nix develop` shell on .NET 8 is the expected way to build and test locally.
- The hook's failure message for a missing `dotnet` should tell the user to enter the devShell.

</specifics>

<deferred>
## Deferred Ideas

- Porting the `ModConfigService`/`ModDiscoveryService`/`ILogger` work from `claude-refactor` → Phases 3–4 (seams/extraction).
- `NexusWebsocketMessageTests` from `a230bf0` → candidate for Phase 2 characterization.
- A PowerShell hook variant → not planned. Revisit only if a Windows contributor needs it.

</deferred>

---

*Phase: 01-test-foundation-ci*
*Context gathered: 2026-12-21*
