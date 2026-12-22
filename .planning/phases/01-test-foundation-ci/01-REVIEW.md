---
phase: 01-test-foundation-ci
reviewed: 2026-12-22T00:00:00Z
depth: standard
files_reviewed: 4
files_reviewed_list:
  - .claude/settings.json
  - .gitignore
  - Stardrop/ViewModels/FlexibleOptionWindowViewModel.cs
  - flake.nix
findings:
  critical: 0
  warning: 3
  info: 11
  total: 14
status: issues_found
---

# Phase 1: Code Review Report (incremental re-review since 5fc536a)

**Reviewed:** 2026-12-22
**Depth:** standard
**Files Reviewed:** 4
**Status:** issues_found

## Summary

This is an incremental re-review. Only four files changed between `5fc536a` and `8d89cea`, and I re-read all four in full (`git diff 5fc536a 8d89cea`):
- `.claude/settings.json` (new): adds `sandbox.excludedCommands: ["git commit *"]`.
- `.gitignore`: adds `out/`.
- `Stardrop/ViewModels/FlexibleOptionWindowViewModel.cs`: the four text properties become `string?` and `WindowWidth` becomes `double?`.
- `flake.nix`: the dev shell now also provides `act` and `gh`.

The prior report's 10 open findings (WR-01, WR-02, IN-01 to IN-08) concern files outside this scope. They are carried forward below unchanged, apart from IN-08's line reference, which moved because of the `flake.nix` edit (noted in that entry). `.planning/config.json` also changed in the range, but it is a planning artifact and out of scope.

**FlexibleOptionWindowViewModel call-site check.** I grepped the `.cs` and `.axaml` sources for every changed property.
- `Stardrop/Views/FlexibleOptionWindow.axaml.cs:29-49` only assigns `string` values and `windowWidth.Value`, so the setters take the wider types with no new warning.
- `Stardrop/Views/FlexibleOptionWindow.axaml.cs:64,68,72` passes the `string?` properties to `object.Equals(object?)`. That accepts null, so there is no new warning there either. `button.Content.Equals(...)` was already a possible null dereference on `Content` before this change, and the change does not touch it.
- The XAML bindings (`FlexibleOptionWindow.axaml:12,43,47-49`) are one-way reads. `Text` and `Content` take null without trouble, so the three text annotations are a correct fix. The old non-nullable declarations with no initializer raised CS8618 on each field.
- `WindowWidth` is the exception, see IN-09.

No critical issues. The only behavioural risk in the four files is the sandbox exclusion (WR-03).

## Warnings

### WR-01: `workflow_dispatch` on `nexus-mods-upload.yml` cannot work

**File:** `.github/workflows/nexus-mods-upload.yml:13-17`, `:34-37`
**Issue:** The workflow offers a standalone `workflow_dispatch` trigger. Each job then calls `actions/download-artifact` with `pattern: release-artifacts-*` and no `run-id` or `github-token`. Without those, the action only sees artifacts from the current run. A manually dispatched run produces none, so no zip is found and the upload step fails on the missing file. Only the `workflow_call` path, where the caller's run already holds the artifacts, works. This predates the phase, but the file was edited here and the trigger looks usable when it is not.
**Fix:** Either drop the `workflow_dispatch` trigger, or add a `run-id` input and pass `run-id: ${{ inputs.run-id }}` and `github-token: ${{ github.token }}` to `download-artifact` (with `actions: read` permission).

### WR-02: Rolling-release refresh is not atomic and can leave the release hidden

**File:** `.github/workflows/package-and-release.yml:128-129`
**Issue:** The "Refresh rolling release timestamp" step runs `gh release edit --draft=true` and then `--draft=false` as two separate calls. If the second call fails (rate limit, network error), the nightly release is left as a draft. It disappears from the public releases page, and its download links, which the release body advertises, return 404, until someone fixes it by hand. The second call also does not pass `--latest=false` explicitly. This is harmless today because only the nightly path uses it, with `is-prerelease: 'true'`, but it is fragile if a non-prerelease rolling tag is ever introduced.
**Fix:** Make the republish step the one that always runs, and retry it, for example:
```sh
gh release edit "${TAG}" --repo "${GITHUB_REPOSITORY}" --draft=true
for attempt in 1 2 3; do
  gh release edit "${TAG}" --repo "${GITHUB_REPOSITORY}" --draft=false --prerelease="${IS_PRERELEASE}" && exit 0
  sleep 5
done
exit 1
```

### WR-03: Committed `.claude/settings.json` takes `git commit` out of the sandbox for every clone

**File:** `.claude/settings.json:2-4`
**Issue:** `sandbox.excludedCommands: ["git commit *"]` runs any matching command outside the OS sandbox. The file is tracked, so everyone who clones the repository and opens it in Claude Code inherits the exclusion, not just the author. `git commit` is not inert. This repo sets `core.hooksPath` to `.githooks`, so each commit executes `.githooks/pre-commit`, and through it `dotnet test`. That runs the whole test project, including MSBuild targets and test code, with full filesystem and network access. The hook and the test sources are repo content, so a branch or PR checkout that edits them gets unsandboxed code execution on the next agent-driven commit. The exclusion also matches by command prefix, so it is wider than "a plain commit": `git commit -m x` followed by anything chained on the same line depends on how the matcher treats compound commands, which I could not confirm. The likely reason for the exclusion is that the hook needs `dotnet`, the nix store and the network (NuGet restore), which the sandbox blocks. That reason is valid, but a shared, committed setting is the wrong place for it.
**Fix:** Move the exclusion to the untracked `.claude/settings.local.json`, so each developer opts in knowingly. If it must stay shared, narrow it to the exact invocation the workflow uses, for example `"git commit -m *"`, and document in `CONTRIBUTING.md` why commits run unsandboxed and that the hook is trusted code. Alternatively, allow the specific hosts and paths `dotnet test` needs in the sandbox config instead of leaving the sandbox.

## Info

### IN-01: The hook's own test script is still not run in CI

**File:** `.github/workflows/build.yml:28-52`
**Issue:** Carried forward from the earlier report. `.githooks/tests/pre-commit.test.sh` needs only `git` and `sh`, and it takes seconds. Nothing runs it, so it will drift. The earlier rename bug was exactly the sort of problem it catches, and it only got fixed through a manual run.
**Fix:** Add a step to the `test` job:
```yaml
    - name: Hook tests
      run: sh .githooks/tests/pre-commit.test.sh
```

### IN-02: The hook's file filter misses other build-affecting files

**File:** `.githooks/pre-commit:20`
**Issue:** The filter matches only `.cs`, `.csproj`, `.sln`, `.props` and `.axaml`. Changes to `global.json`, `.config/dotnet-tools.json`, `*.targets`, `*.xaml` themes, `*.resx` and the `i18n/*.json` content can also change the build or the test outcome, yet they skip the hook. This is not a bug, because CI is the real gate, but `CONTRIBUTING.md` and the header comment suggest broader coverage than there is.
**Fix:** Extend the pattern, for example `\.(cs|csproj|sln|props|targets|axaml|xaml|resx)$|(^|/)global\.json$`. Alternatively state the exact list in the header comment so it is clear this is intentional.

### IN-03: `GITHUB_ENV` write in the Nexus workflow accepts a multi-line tag

**File:** `.github/workflows/nexus-mods-upload.yml:31-32` (repeated at `:58-59`, `:85-86`, `:112-113`)
**Issue:** `echo "CLEANED_VERSION=${TAG#v}" >> $GITHUB_ENV` is unquoted on the redirect target. More importantly, a `tag` containing a newline (possible when `workflow_dispatch` is driven through the API) writes extra `NAME=value` lines into `GITHUB_ENV`. Those apply to the later steps, including the one that receives `secrets.NEXUS_API_KEY`. Dispatching needs write access, so the practical impact is small, but the pattern is the one GitHub's hardening guide calls out. The same step is also copy-pasted four times.
**Fix:** Reject anything that is not a plain version, and quote the target:
```yaml
run: |
  TAG="${CLEANED_VERSION}"
  case "${TAG}" in *[!A-Za-z0-9._+-]*) echo "Invalid tag" >&2; exit 1;; esac
  echo "CLEANED_VERSION=${TAG#v}" >> "$GITHUB_ENV"
```

### IN-04: `validate-issue-logs.yml` has no concurrency guard and the log pattern is loose

**File:** `.github/workflows/validate-issue-logs.yml:10`, `:26`
**Issue:** Carried forward unchanged. The `opened` and `edited` events can fire close together, and nothing serializes the runs. Both can see no nag comment and post a duplicate. The pattern `pastebin\.com\/(?:raw\/)?[A-Za-z0-9]{6,}` also accepts site pages such as `pastebin.com/archive` or `pastebin.com/signup` as a valid log, which clears the `needs log` label.
**Fix:** Add `concurrency: { group: validate-issue-logs-${{ github.event.issue.number }}, cancel-in-progress: false }`. Tighten the ID to the 8-character form `[A-Za-z0-9]{8}\b`, or exclude the reserved page names.

### IN-05: `CONTRIBUTING.md` is stale about the tool manifest

**File:** `CONTRIBUTING.md:61`
**Issue:** The text says "the local tool manifest is added by the CI plan", but `.config/dotnet-tools.json` is already committed in this phase and `coverage-summary.sh` uses it.
**Fix:** Drop the parenthetical, for example "Optional local summary (uses the committed `.config/dotnet-tools.json`):".

### IN-06: Symlink tests report green when they do nothing on Windows

**File:** `Stardrop.Tests/PathGuardTests.cs:81-85`, `:96-100`; `Stardrop.Tests/TempDirectoryTests.cs:83-87`
**Issue:** `if (OperatingSystem.IsWindows()) { return; }` makes the test pass without asserting anything. That inflates the pass count and hides the missing coverage.
**Fix:** Linux CI is the target, so this is cosmetic. If it matters, gate the tests with a custom `SkippableFact`-style attribute, or accept the early return and keep the comment.

### IN-07: `PathGuard` and `TempDirectory` only partly follow "fail closed with UnsafePathException"

**File:** `Stardrop.Tests/Infrastructure/PathGuard.cs:74`; `Stardrop.Tests/Infrastructure/TempDirectory.cs:16-20`
**Issue:**
- `EnsureLinkStaysInside` catches only `IOException`. `ResolveLinkTarget` can also throw `UnauthorizedAccessException`, and the guard's callers (and tests) expect `UnsafePathException`. A candidate containing `\0` makes `Path.GetFullPath` throw `ArgumentException` instead.
- The `TempDirectory` constructor leaks the created directory if `File.WriteAllText` for the sentinel throws.
- `Dispose` rethrows after 3 failed attempts. A cleanup failure on Windows (antivirus or file locks) can fail a test that otherwise passed.

None of these is reachable from the current tests.
**Fix:** Catch `UnauthorizedAccessException` alongside `IOException` in `EnsureLinkStaysInside`. In the `TempDirectory` constructor, wrap the sentinel write in `try/catch` and delete `Root` on failure. In `Dispose`, consider swallowing the final failure and writing a warning instead of throwing.

### IN-08: Nix dev shell depends on `pkgs.dotnet-sdk_8` surviving in nixos-26.11 (unverified)

**File:** `flake.nix:16`, `:20` (was `:15-16` before the dev-shell edit; the finding itself is unchanged)
**Issue:** .NET 8 reached end of support on 2026-11-10, and nixpkgs sometimes marks or removes end-of-life SDKs on new release branches. I could not evaluate the flake offline. The commit log says the lock was verified, so this is a forward-looking risk rather than a defect. `build.yml` also uses `dotnet-version: 8.0.x`, which stays installable.
**Fix:** If `nix develop` starts failing on an insecure or removed package, either allow the EOL package explicitly or follow the project's .NET upgrade plan and update `global.json` and the flake together.

### IN-09: `FlexibleOptionWindowViewModel.WindowWidth` was made `double?` without a nullable use

**File:** `Stardrop/ViewModels/FlexibleOptionWindowViewModel.cs:24-25`
**Issue:** The three button-text annotations fix real CS8618 warnings. The `double?` change on `WindowWidth` does not. The field starts at 300, and the only writer (`FlexibleOptionWindow.axaml.cs:49`) assigns `windowWidth.Value` after an `is not null` check, so the value is never null. The widened type has two costs:
- `FlexibleOptionWindow.axaml:12` binds `Width="{Binding WindowWidth}"`. Avalonia's `Width` is a non-nullable `double` whose default is `NaN`. Binding `null` to it is a binding conversion error, not a width reset, so any future code that sets `null` fails silently at runtime instead of at compile time.
- `WarningWindowViewModel.WindowWidth` (`WarningWindowViewModel.cs:27`) is a plain `double` and is set from the same kind of `windowWidth.Value` call. The two sibling view models now disagree for no reason.

No behaviour changes today, because nothing sets null. The `MessageText` annotation also does not match `MessageWindowViewModel.MessageText` (`MessageWindowViewModel.cs:8`), which stays a non-nullable `string`. I did not check whether that sibling still raises CS8618.
**Fix:** Revert to `private double _windowWidth = 300;` and `public double WindowWidth { get { return _windowWidth; } set { this.RaiseAndSetIfChanged(ref _windowWidth, value); } }`. Keep the `string?` changes. The project goal is fewer nulls, and this change adds one.

### IN-10: `flake.nix` description and formatting are out of step with the new packages

**File:** `flake.nix:2`, `:15-16`
**Issue:**
- `description = "Stardrop dev shell (.NET 8 SDK)"` no longer describes the shell, which now also carries `act` and `gh`.
- Lines 15 and 16 have trailing whitespace (`[ ` and `dotnet-sdk_8 `).
- `act` runs workflows in containers, but the shell provides no Docker or Podman. The tool will fail on a machine that does not already have a container runtime, and nothing documents that requirement. `CONTRIBUTING.md` and the hook header say nothing about `act` or `gh`.
- `gh` and `act` are not needed for the build or the tests, so the dev shell has grown beyond "build and test Stardrop".

**Fix:** Update the description (for example "Stardrop dev shell (.NET 8 SDK, act, gh)"), strip the trailing spaces, and add one line to `CONTRIBUTING.md` saying `act` needs a running container runtime. If `act` and `gh` are personal conveniences, put them in a separate `devShells.tools` output instead of `default`.

### IN-11: `.gitignore` `out/` pattern is unanchored

**File:** `.gitignore:340`
**Issue:** `out/` has no leading slash, so it matches a directory named `out` at any depth, for example a future `Stardrop/Assets/out/` or `docs/out/`. Git would then silently ignore new files there. Nothing tracked is affected today (`git ls-files` shows no path under an `out/` directory). The comment above the block says "dev shell and test/coverage output", but `out/` is not tied to a producer I could find (`grep out/` in `.github/workflows` finds nothing), so it is unclear which tool writes it.
**Fix:** If it is a repo-root output folder, use `/out/`. Name the producing command in a comment next to it.

---

_Reviewed: 2026-12-22_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
