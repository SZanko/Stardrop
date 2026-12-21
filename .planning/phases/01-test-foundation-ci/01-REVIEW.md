---
phase: 01-test-foundation-ci
reviewed: 2026-12-21T00:00:00Z
depth: standard
files_reviewed: 26
files_reviewed_list:
  - .config/dotnet-tools.json
  - .envrc
  - .gitattributes
  - .githooks/pre-commit
  - .githooks/tests/pre-commit.test.sh
  - .github/scripts/coverage-summary.sh
  - .github/workflows/build.yml
  - .github/workflows/nexus-mods-upload.yml
  - .github/workflows/package-and-release.yml
  - .github/workflows/package.yml
  - .github/workflows/validate-issue-logs.yml
  - .gitignore
  - CONTRIBUTING.md
  - Directory.Build.props
  - Stardrop.Tests/EnumParserTests.cs
  - Stardrop.Tests/Infrastructure/PathGuard.cs
  - Stardrop.Tests/Infrastructure/TempDirectory.cs
  - Stardrop.Tests/Infrastructure/Traits.cs
  - Stardrop.Tests/Infrastructure/UnsafePathException.cs
  - Stardrop.Tests/MetaTests.cs
  - Stardrop.Tests/PathGuardTests.cs
  - Stardrop.Tests/Stardrop.Tests.csproj
  - Stardrop.Tests/TempDirectoryTests.cs
  - Stardrop/Stardrop.csproj
  - Stardrop/Stardrop.sln
  - flake.nix
  - global.json
findings:
  critical: 0
  warning: 3
  info: 6
  total: 9
status: issues_found
---

# Phase 1: Code Review Report

**Reviewed:** 2026-12-21
**Depth:** standard
**Files Reviewed:** 26 (flake.lock omitted as generated)
**Status:** issues_found

## Summary

I reviewed the test project (xUnit v2, coverlet.msbuild), its path-safety infrastructure, the pre-commit hook and its stub-based test script, the coverage summary script, the CI workflow changes and the build and dev-shell plumbing (`global.json`, `Directory.Build.props`, `flake.nix`, `.sln`).

I found no blocker. The test infrastructure is careful: the sibling-prefix check, the symlink walk, the sentinel-guarded delete and the retry on dispose all behave correctly when traced. The workflow SHA pins and the new `pattern: release-artifacts-*` filter on `download-artifact` are correct, and the pattern is needed. Without it, `build.yml` would now upload a `test-results` artifact that `merge-multiple` would pull into the release set. I could not check the pinned action SHAs because the sandbox blocks network access.

The three warnings are:
- A real hole in the pre-commit hook's file filter.
- Two shell-injection sinks in the release and Nexus workflows. They sit on lines that were not changed in this phase, but both files were touched here and are in scope.

No `dotnet` commands were run, because of the SDK pin in this sandbox. Everything about build and test behaviour comes from reading the code.

## Warnings

### WR-01: Pre-commit hook skips the tests when a source file is renamed away from a code extension

**File:** `.githooks/pre-commit:19`
**Issue:** The hook lists staged files with `git diff --cached --name-only -z --diff-filter=ACDMRT`. With rename detection on (the default), a staged rename reports only the new path. I reproduced this in a scratch repo. After `git mv A.cs A.txt`, the command prints only `A.txt`, so the `\.(cs|csproj|sln|props|axaml)$` match fails and the hook exits 0. Code was removed from the build but no tests ran. The header comment and `CONTRIBUTING.md` say deletions count, and the `cs_deleted_failing` test covers only a plain `git rm`, not a rename. The same hole exists when a `.csproj` or `.axaml` file is renamed to another extension.
**Fix:**
```sh
if ! git diff --cached --name-only --no-renames -z --diff-filter=ACDMRT | tr '\0' '\n' | grep -E -q '\.(cs|csproj|sln|props|axaml)$'; then
```
With `--no-renames` the output includes both `A.cs` (deleted) and `A.txt` (added). Add a `cs_renamed_away_failing` case to `pre-commit.test.sh` (stage `git mv src/Old.cs src/Old.txt` with `STUB_DOTNET_EXIT=1` and expect the commit to be blocked).

### WR-02: Script injection through `inputs.tag` in the Nexus upload workflow (unquoted, inlined into `run`)

**File:** `.github/workflows/nexus-mods-upload.yml:31`, `:58`, `:85`, `:112`
**Issue:** Each "Clean version" step does `TAG=${{ env.CLEANED_VERSION }}`. GitHub expands `${{ }}` before the shell parses the script, so the tag text becomes shell source. The value comes from `inputs.tag`, which is a free-text `workflow_dispatch` input or the caller's `github.ref_name`. Git ref names may legally contain `;`, `$`, `(`, `)`, `&`, `|` and `"`. A tag such as `v1;cmd` or `v1$(cmd)` runs `cmd` in a job that later receives `secrets.NEXUS_API_KEY`. The assignment is also unquoted, so a tag with `${IFS}` splits. Exploiting this needs write access to dispatch the workflow or push a tag, so the severity is limited. It is still the exact pattern GitHub's hardening guide warns about, and the file is touched by this phase.
**Fix:** Read the value from the environment (already set at workflow level) instead of inlining it:
```yaml
- name: Clean version
  run: |
    TAG="${CLEANED_VERSION}"
    echo "CLEANED_VERSION=${TAG#v}" >> "$GITHUB_ENV"
```
Do this in all four jobs.

### WR-03: Same inline-expression injection in `package-and-release.yml`

**File:** `.github/workflows/package-and-release.yml:93` and `:127-128`
**Issue:**
- Line 93 (`Compose default release body`) writes `${{ env.TAG }}` directly into a shell `echo "..."`. A tag containing `"` or `$(...)` breaks out of the string. `env.TAG` is `inputs.tag` or `github.ref_name`.
- Lines 127-128 (`Refresh rolling release timestamp`) inline `${{ inputs.is-prerelease }}`. That input is an unconstrained `string` on the `workflow_call` path, so a caller can pass arbitrary text. The job has `contents: write` and a `GH_TOKEN`.
- The neighbouring `Retarget rolling tag` step already does this correctly with `"${TAG}"`.
**Fix:** Use shell variables for both:
```yaml
echo "![Downloads](https://img.shields.io/github/downloads/Floogen/Stardrop/${TAG}/Stardrop-linux-x64.zip?label=Linux+Downloads) ..."
```
For the prerelease flag, pass it through `env: IS_PRERELEASE: ${{ inputs.is-prerelease }}` and use `--prerelease="${IS_PRERELEASE}"`. Alternatively declare `is-prerelease` as `type: boolean` on the `workflow_call` path.

## Info

### IN-01: `CONTRIBUTING.md` is stale about the tool manifest

**File:** `CONTRIBUTING.md:61`
**Issue:** The text says "the local tool manifest is added by the CI plan", but `.config/dotnet-tools.json` is already committed in this phase and `coverage-summary.sh` uses it.
**Fix:** Drop the parenthetical, for example "Optional local summary (uses the committed `.config/dotnet-tools.json`):".

### IN-02: The hook's own test script is not run in CI

**File:** `.githooks/tests/pre-commit.test.sh`, `.github/workflows/build.yml`
**Issue:** The 13-case hook test is only run by hand, so it will drift, and WR-01 shows it already misses cases. It needs no .NET and takes seconds.
**Fix:** Add `- name: Hook tests` with `run: sh .githooks/tests/pre-commit.test.sh` to the `test` job in `build.yml`.

### IN-03: Symlink tests report green when they do nothing on Windows

**File:** `Stardrop.Tests/PathGuardTests.cs:81-85`, `:96-100`; `Stardrop.Tests/TempDirectoryTests.cs:83-87`
**Issue:** `if (OperatingSystem.IsWindows()) { return; }` makes the test pass without asserting anything. That inflates the pass count and hides the missing coverage.
**Fix:** Linux CI is the target, so this is cosmetic. If it matters, gate the tests with a custom `SkippableFact`-style attribute, or accept the early return and keep the comment.

### IN-04: `PathGuard` and `TempDirectory` only partly follow "fail closed with UnsafePathException"

**File:** `Stardrop.Tests/Infrastructure/PathGuard.cs:74`; `Stardrop.Tests/Infrastructure/TempDirectory.cs:16-20`
**Issue:**
- `EnsureLinkStaysInside` catches only `IOException`. `ResolveLinkTarget` can also throw `UnauthorizedAccessException`, and the guard's callers (and tests) expect `UnsafePathException`. A candidate containing `\0` makes `Path.GetFullPath` throw `ArgumentException` instead.
- The `TempDirectory` constructor leaks the created directory if `File.WriteAllText` for the sentinel throws.
- `Dispose` rethrows after 3 failed attempts. A cleanup failure on Windows (antivirus or file locks) can fail a test that otherwise passed.

None of these is reachable from the current tests.
**Fix:** Catch `UnauthorizedAccessException` alongside `IOException` in `EnsureLinkStaysInside`. In the `TempDirectory` constructor, wrap the sentinel write in `try/catch` and delete `Root` on failure. In `Dispose`, consider swallowing the final failure and writing a warning instead of throwing.

### IN-05: `validate-issue-logs.yml` has no concurrency guard and the log regex is loose

**File:** `.github/workflows/validate-issue-logs.yml:26`
**Issue:**
- The `opened` and `edited` events can fire close together, and nothing serializes them, so two runs can both see no nag comment and post duplicates.
- `[A-Za-z0-9]{6,}` after `pastebin.com/` also accepts site pages such as `pastebin.com/archive` or `pastebin.com/signup` as a "log".
**Fix:** Add `concurrency: { group: validate-issue-logs-${{ github.event.issue.number }}, cancel-in-progress: false }`. Optionally exclude the reserved path names, or require a pastebin ID length of exactly 8.

### IN-06: Nix dev shell depends on `pkgs.dotnet-sdk_8` surviving in nixos-26.11 (unverified)

**File:** `flake.nix:15-16`
**Issue:** .NET 8 reached end of support on 2026-11-10, and nixpkgs sometimes marks or removes end-of-life SDKs on new release branches. I could not evaluate the flake offline. The commit log says the lock was verified, so this is a forward-looking risk rather than a defect. `build.yml` also uses `dotnet-version: 8.0.x`, which stays installable.
**Fix:** If `nix develop` starts failing on an insecure or removed package, either allow the EOL package explicitly or follow the project's .NET upgrade plan and update `global.json` and the flake together.

---

_Reviewed: 2026-12-21_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
