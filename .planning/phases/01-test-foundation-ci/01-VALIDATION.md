---
phase: "1"
slug: "test-foundation-ci"
# status lifecycle: draft (seeded by plan-phase) → validated (set by validate-phase §6)
# audit-milestone §5.5 distinguishes NOT-VALIDATED (draft) from PARTIAL (validated + nyquist_compliant: false) (#2117)
status: draft
nyquist_compliant: false
wave_0_complete: false
created: "2026-12-21"
---

# Phase 1 — Validation Strategy

> Per-phase validation contract for feedback sampling during execution.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | xunit 2.9.3 on Microsoft.NET.Test.Sdk 18.13.0 (VSTest), coverlet.msbuild 10.1.1 |
| **Config file** | none — Wave 0 installs `Stardrop.Tests/Stardrop.Tests.csproj` (scope + coverage settings live there) |
| **Quick run command** | `dotnet test Stardrop.Tests/Stardrop.Tests.csproj --filter "Category=Unit"` |
| **Full suite command** | `dotnet test Stardrop.Tests/Stardrop.Tests.csproj` |
| **Estimated runtime** | ~30 seconds (incl. build) |

---

## Sampling Rate

- **After every task commit:** Run `dotnet test Stardrop.Tests/Stardrop.Tests.csproj --filter "Category=Unit"` (once the test project exists)
- **After every plan wave:** Run the full suite plus the static workflow greps below
- **Before `/gsd-verify-work`:** Full suite must be green; CI green on the fork
- **Max feedback latency:** 60 seconds

---

## Per-Task Verification Map

Task IDs are filled in by the planner/executor; requirement-level map from RESEARCH.md:

| Requirement | Behavior | Test Type | Automated Command | File Exists | Status |
|-------------|----------|-----------|-------------------|-------------|--------|
| TINF-01 | Test project in sln, tests discovered | smoke | `dotnet sln Stardrop/Stardrop.sln list` + `dotnet test Stardrop.Tests/Stardrop.Tests.csproj --list-tests` | ❌ W0 | ⬜ pending |
| TINF-02 | Tests run on SDK 8 | smoke | `nix develop -c dotnet test Stardrop.Tests/Stardrop.Tests.csproj` (user) + CI | ❌ W0 | ⬜ pending |
| TINF-03 | Tests see internals | unit | `EnumParserTests` compile/run | ❌ W0 | ⬜ pending |
| TINF-04 | Per-test root; guard refuses outside paths | unit | `dotnet test Stardrop.Tests/Stardrop.Tests.csproj --filter "FullyQualifiedName~TempDirectory"` | ❌ W0 | ⬜ pending |
| TINF-06 | Output ignored; stale bin/obj gone | smoke | `git status --porcelain` after a run shows no TestResults/coverage | ❌ W0 | ⬜ pending |
| TINF-07 | Coverage scope excludes Views/App/Program | smoke | Cobertura `filename=` attributes contain no `Views/`; lines-valid > 0 | ❌ W0 | ⬜ pending |
| TINF-08 | Every test class carries a Category trait | unit (meta) | `dotnet test Stardrop.Tests/Stardrop.Tests.csproj --filter "FullyQualifiedName~MetaTests"` | ❌ W0 | ⬜ pending |
| CI-01/02/05/06 | Triggers, gate, artifacts, explicit paths | static + CI | `grep -n 'dotnet \(build\|publish\|restore\)' .github/workflows/*.yml` shows only `.csproj` paths | ❌ W0 | ⬜ pending |
| CI-04 | Coverage summary in job summary | CI | inspect run summary | n/a | ⬜ pending |
| HOOK-01/02/03 | Hook behaviours | script | throwaway-repo script with stub `dotnet` | ❌ W0 | ⬜ pending |
| HARD-01 | `global.json` pin | smoke | repo root with SDK 10 only: `dotnet --version` fails with "compatible .NET SDK was not found" | ❌ W0 | ⬜ pending |
| HARD-05 | All `uses:` SHA-pinned | static | `grep -nE 'uses: [^./][^ ]*@' .github/workflows/*.yml \| grep -vE '@[0-9a-f]{40}( \|$)'` returns nothing | ❌ W0 | ⬜ pending |

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

- [ ] `Stardrop.Tests/Stardrop.Tests.csproj`, `Infrastructure/`, `EnumParserTests.cs`, `TempDirectoryTests.cs`, `MetaTests.cs` — all new
- [ ] `.config/dotnet-tools.json` (ReportGenerator local tool manifest)
- [ ] Hook test script (throwaway repo with stub `dotnet`)
- [ ] Framework install: not applicable (NuGet restore)

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| Tests discovered and trait-filterable in Rider | TINF-01, TINF-08 | Rider UI not scriptable | Open `Stardrop/Stardrop.sln`, open Unit Tests window, group by Category |
| Tests run on pinned SDK 8 via flake | TINF-02, HARD-01 | Agent sandbox cannot run nix / SDK 8 | `nix develop -c dotnet test Stardrop.Tests/Stardrop.Tests.csproj` |
| Failing test blocks release workflows | CI-02 | Needs a real GitHub run | Push a deliberately failing test to fork; dry-run `package-and-release.yml` via `workflow_dispatch` |
| Coverage summary shows non-zero covered lines | CI-04, CI-05 | coverlet reported 0 covered lines in sandbox | Inspect first CI run's job summary |

---

## Validation Sign-Off

- [ ] All tasks have `<automated>` verify or Wave 0 dependencies
- [ ] Sampling continuity: no 3 consecutive tasks without automated verify
- [ ] Wave 0 covers all MISSING references
- [ ] No watch-mode flags
- [ ] Feedback latency < 60s
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
