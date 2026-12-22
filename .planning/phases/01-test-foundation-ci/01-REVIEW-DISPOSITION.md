---
phase: 01
review: 01-REVIEW.md
titles: json
findings:
  - id: WR-01
    severity: warning
    disposition: open
    title: "`workflow_dispatch` on `nexus-mods-upload.yml` cannot work"
  - id: WR-02
    severity: warning
    disposition: open
    title: "Rolling-release refresh is not atomic and can leave the release hidden"
  - id: IN-01
    severity: info
    disposition: open
    title: "The hook's own test script is still not run in CI"
  - id: IN-02
    severity: info
    disposition: open
    title: "The hook's file filter misses other build-affecting files"
  - id: IN-03
    severity: info
    disposition: open
    title: "`GITHUB_ENV` write in the Nexus workflow accepts a multi-line tag"
  - id: IN-04
    severity: info
    disposition: open
    title: "`validate-issue-logs.yml` has no concurrency guard and the log pattern is loose"
  - id: IN-05
    severity: info
    disposition: open
    title: "`CONTRIBUTING.md` is stale about the tool manifest"
  - id: IN-06
    severity: info
    disposition: open
    title: "Symlink tests report green when they do nothing on Windows"
  - id: IN-07
    severity: info
    disposition: open
    title: "`PathGuard` and `TempDirectory` only partly follow \"fail closed with UnsafePathException\""
  - id: IN-08
    severity: info
    disposition: open
    title: "Nix dev shell depends on `pkgs.dotnet-sdk_8` surviving in nixos-26.11 (unverified)"
  - id: WR-03
    severity: warning
    disposition: open
    title: "Tracked .claude/settings.json excludes `git commit *` from the sandbox for every clone"
  - id: IN-09
    severity: info
    disposition: open
    title: "FlexibleOptionWindowViewModel.WindowWidth changed to `double?` without need"
  - id: IN-10
    severity: info
    disposition: open
    title: "flake.nix description stale, trailing whitespace, act needs undocumented container runtime"
  - id: IN-11
    severity: info
    disposition: open
    title: "Unanchored `out/` in .gitignore"
open: 14
total: 14
recorded: 2026-12-22T00:00:00.000Z
---

# Phase 01: Code Review Disposition

| Finding | Severity | Disposition | Source |
|---------|----------|-------------|--------|
| WR-01 | warning | open | - |
| WR-02 | warning | open | - |
| IN-01 | info | open | - |
| IN-02 | info | open | - |
| IN-03 | info | open | - |
| IN-04 | info | open | - |
| IN-05 | info | open | - |
| IN-06 | info | open | - |
| IN-07 | info | open | - |
| IN-08 | info | open | - |
| WR-03 | warning | open | - |
| IN-09 | info | open | - |
| IN-10 | info | open | - |
| IN-11 | info | open | - |

Dispositions: `open` (recorded, not yet triaged), `fixed`, `skipped`, `deferred`.
Set `deferred` by hand and put the reason in the Source cell; both are preserved. A `|` in the reason is kept as prose and escaped on the next run.
Re-running the gate keeps every row it can. A row the current review no longer reports is kept and its Source cell flagged, so a finding does not leave this record silently. ONE exception: when a finding id is REUSED by a different finding, the earlier decision cannot keep a row — the id is taken — and it is dropped. A RECORDED decision (anything but `open`) is named on the console when that happens; a row still at `open` is replaced silently, because `open` records no decision to lose.
