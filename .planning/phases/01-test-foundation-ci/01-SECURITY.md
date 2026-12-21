---
phase: "01"
slug: "test-foundation-ci"
status: verified
# threats_open = count of OPEN threats at or above workflow.security_block_on severity (the blocking gate)
threats_open: 0
asvs_level: 1
created: "2026-12-21"
---

# Phase 01 — Security

> Per-phase security contract: threat register, accepted risks, and audit trail.

---

## Trust Boundaries

| Boundary | Description | Data Crossing |
|----------|-------------|---------------|
| Test assembly → app internals | InternalsVisibleTo opens every internal type of Stardrop to Stardrop.Tests | Internal API surface |
| nuget.org → developer machine / CI | Test-time packages and the ReportGenerator tool are restored; their MSBuild targets run during build | Third-party code |
| global.json → SDK resolution | The pin decides which compiler/analyzers produce the build | Toolchain choice |
| Test process → developer's file system | Tests run with the developer's full user permissions; a path escape could delete real data | User files |
| Test process → app global state | Program.settings / Pathing defaults point at the real Stardrop data folder and stored Nexus key | Settings, Nexus API key (sensitive) |
| Cloned repository → developer's git client | A hook file in the repo could run code on commit if it were auto-enabled | Local code execution |
| Staged file names → hook shell | File names are attacker-influenced data | Untrusted strings |
| nixpkgs → developer machine | flake.nix / flake.lock decide which SDK build developers run | Toolchain binaries |
| Fork PR code → GitHub runner | Untrusted contributor code runs in the test job | GITHUB_TOKEN (read-only) |
| Third-party action repos → workflow runs | Action code runs with the job token and, in release jobs, with NEXUS_API_KEY and contents: write | Secrets, release write access (sensitive) |
| Test job artifacts → release job | Artifacts from the same run are downloaded into the release workspace | Build outputs |
| Planner/executor → requirement documents | Agents could silently narrow the scope the user signed off | Requirement wording |

---

## Threat Register

| Threat ID | Category | Component | Severity | Disposition | Mitigation | Status |
|-----------|----------|-----------|----------|-------------|------------|--------|
| T-01-01 | Elevation of privilege | Stardrop.csproj InternalsVisibleTo | low | mitigate | Granted only to `Stardrop.Tests` (Stardrop/Stardrop.csproj:55); no type widened to public | closed |
| T-01-02 | Tampering | global.json SDK pin | medium | mitigate | `8.0.100` + `rollForward: latestFeature`, `allowPrerelease: false` (global.json) | closed |
| T-01-03 | Tampering | Stardrop.Tests/obj stale restore files | low | mitigate | project.assets.json references xunit 2.9.3 | closed |
| T-01-04 | Tampering / DoS | TempDirectory delete/write helpers | high | mitigate | All helpers route through `PathGuard.EnsureInside` (Stardrop.Tests/Infrastructure/TempDirectory.cs); refusals pinned in PathGuardTests.cs | closed |
| T-01-05 | Tampering | Symlink inside a temp root | high | mitigate | PathGuard checks `LinkTarget` per component; `Dispose_RootContainingSymlinkToOutside_KeepsOutsideContent` (TempDirectoryTests.cs:81) | closed |
| T-01-06 | Information disclosure | Tests reading real settings / Nexus key | medium | mitigate | No `Program.helper`, `Program.settings`, `new Helper(` or `Pathing.` in Stardrop.Tests (grep: 0 hits) | closed |
| T-01-07 | Elevation of privilege | .githooks/pre-commit enablement | low | mitigate | Opt-in only; no `core.hooksPath` set by any build file, workflow or flake | closed |
| T-01-08 | Tampering | Hook handling of staged file names | low | mitigate | `git diff --cached --name-only -z`, matched only by `grep -E` (.githooks/pre-commit:20); no eval | closed |
| T-01-09 | Denial of service | Hook checked out with CRLF | low | mitigate | `.githooks/** text eol=lf` (.gitattributes:4); committed hook is CR-free | closed |
| T-01-10 | Tampering | flake.nix nixpkgs input | low | mitigate | nixos-26.11 channel; rev + narHash frozen in flake.lock | closed |
| T-01-11 | Elevation of privilege | build.yml test job on fork PRs | high | mitigate | Plain `pull_request`, `permissions: contents: read`, no secrets (build.yml:9,18-19) | closed |
| T-01-12 | Tampering | Mutable action refs in all workflows | high | mitigate | Since 8614dc6: GitHub workflow lockfile `.github/workflows/actions.lock` (all 9 workflows listed; 7 actions locked to the previously reviewed SHAs with owner_id/repo_id; `gh actions-lock --verify-local` passes). GitHub enforces the locked commit at run time per its workflow-dependency-lockfiles docs. Replaces the originally planned inline SHA pins. | closed |
| T-01-13 | Tampering | Expression injection in run steps | medium | mitigate | build.yml has no `${{ }}` interpolation | closed |
| T-01-14 | Tampering | test-results artifact in release workspace | low | mitigate | `pattern: release-artifacts-*` on every download-artifact step | closed |
| T-01-15 | Elevation of privilege | Packaging without tests via direct package.yml run | medium | accept | Direct runs only produce zip artifacts; documented in package.yml header | closed |
| T-01-16 | Tampering | pr-target-action.yml interpolates github.head_ref | medium | accept | Pre-existing; read-only token, no secrets; later hardening item | closed |
| T-01-17 | Tampering | Nexus-Mods/upload-action has no stable tag | medium | mitigate | `nexus-mods/upload-action@main` locked in actions.lock to `63b8e77630af2d367f4c5bb27a5f5f926485d427` (owner_id 17085531); a moved `main` keeps the locked commit, a dropped commit fails closed | closed |
| T-01-18 | Repudiation / Tampering | CI-05/SC5 wording in REQUIREMENTS.md / ROADMAP.md | medium | mitigate | Human decision recorded as `option-narrow` in 01-05-ci05-decision.txt | closed |
| T-01-19 | Tampering | flake.lock content | low | mitigate | 40-hex rev and narHash present in flake.lock | closed |
| T-01-SC | Tampering | NuGet packages and dotnet tools | high | mitigate | Exact versions in Stardrop.Tests.csproj (lines 20-23) and .config/dotnet-tools.json (ReportGenerator 5.6.3, rollForward false); plans 02, 03, 05 add no packages | closed |

*Status: open · closed · open — below high threshold (non-blocking)*
*Severity: critical > high > medium > low — only open threats at or above workflow.security_block_on count toward threats_open*
*Disposition: mitigate (implementation required) · accept (documented risk) · transfer (third-party)*

### Notes on T-01-12 / T-01-17

- Enforcement is documented by GitHub, not yet observed: 8614dc6 had not been pushed at audit time. After pushing, check that the first run's "Download action repository" lines show the locked SHAs.
- Nothing in the repo stops a new or edited workflow from leaving the lockfile (no `gh actions-lock --verify` job, no CODEOWNERS entry for actions.lock). Recommended hardening: add a lockfile verification workflow and a CODEOWNERS entry.
- The lockfile records `nexus-mods/upload-action` in lower case while workflows use `Nexus-Mods/upload-action`; `--verify-local` accepts it. A mismatch at run time would fail the upload, not run unpinned code.
- 01-04-PLAN.md (must_have, Task 2 gate), 01-04-SUMMARY.md threat flags and HARD-05 / D-13 still describe inline SHA pins and are out of date.

---

## Accepted Risks Log

| Risk ID | Threat Ref | Rationale | Accepted By | Date |
|---------|------------|-----------|-------------|------|
| AR-01-01 | T-01-15 | Direct package.yml runs produce zip artifacts only; releases and Nexus uploads always go through verify-build | Plan 01-04 | 2026-12-21 |
| AR-01-02 | T-01-16 | Pre-existing; pull_request with read-only token and no secrets limits impact; deferred to a later hardening item | Plan 01-04 | 2026-12-21 |

*Accepted risks do not resurface in future audit runs.*

---

## Security Audit Trail

| Audit Date | Threats Total | Closed | Open | Run By |
|------------|---------------|--------|------|--------|
| 2026-12-21 | 20 | 20 | 0 | /gsd-secure-phase 1 (orchestrator grep check + gsd-security-auditor for T-01-12, T-01-17) |

---

## Sign-Off

- [x] All threats have a disposition (mitigate / accept / transfer)
- [x] Accepted risks documented in Accepted Risks Log
- [x] `threats_open: 0` confirmed
- [x] `status: verified` set in frontmatter

**Approval:** verified 2026-12-21
