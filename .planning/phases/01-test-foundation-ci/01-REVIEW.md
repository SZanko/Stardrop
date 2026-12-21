---
phase: 01-test-foundation-ci
reviewed: 2026-12-21T00:00:00Z
depth: standard
files_reviewed: 8
files_reviewed_list:
  - .githooks/pre-commit
  - .githooks/tests/pre-commit.test.sh
  - .github/workflows/actions.lock
  - .github/workflows/build.yml
  - .github/workflows/nexus-mods-upload.yml
  - .github/workflows/package-and-release.yml
  - .github/workflows/package.yml
  - .github/workflows/validate-issue-logs.yml
findings:
  critical: 0
  warning: 2
  info: 8
  total: 10
status: issues_found
---

# Phase 1: Code Review Report (incremental re-review since 7ede783)

**Reviewed:** 2026-12-21
**Depth:** standard
**Files Reviewed:** 8
**Status:** issues_found

## Summary

This is an incremental re-review. The previous report covered the phase up to `7ede783`. Here I re-read the eight listed files in full, in the context of the changes made since:
- `76708e7`: the pre-commit hook now runs the tests when a staged rename moves a `.cs` file away.
- `a9bd9c7`: the tag and prerelease inputs reach the `run` scripts as environment variables.
- `8614dc6`: inline SHA pins were replaced by tag or branch refs plus `.github/workflows/actions.lock`.

**Resolved since the last report:**
- **WR-01 (rename hole in the hook).** Fixed. The hook now uses `--no-renames` with `--diff-filter=ACDMT`. The new `cs_renamed_away_failing` case covers it. I ran `sh .githooks/tests/pre-commit.test.sh` and all 16 cases pass.
- **WR-02 (Nexus upload `TAG=${{ ... }}` injection).** Fixed. All four jobs now read `TAG="${CLEANED_VERSION}"` from the environment.
- **WR-03 (inline expressions in `package-and-release.yml`).** Fixed. The release body uses `${TAG}` and the timestamp refresh uses `IS_PRERELEASE` from `env:`.

**Lockfile coverage check (no gap found).** I counted every `uses:` reference in `.github/workflows/*.yml` against `actions.lock`:

| Action | References | Matches lock |
|---|---|---|
| `actions/checkout` | 13 | yes |
| `actions/download-artifact` | 5 | yes |
| `actions/github-script` | 1 | yes |
| `actions/setup-dotnet` | 8 | yes |
| `actions/upload-artifact` | 7 | yes |
| `softprops/action-gh-release` | 1 | yes |
| `Nexus-Mods/upload-action@main` | 4 | yes |

All third-party actions appear in the lock, and every workflow file has an entry. The four workflows that only call local reusable workflows are listed with `[]`.

The lock does not do anything on its own. Whether it is enforced depends on the repository's Actions setting, which I could not see from the checkout. Confirm that enforcement is switched on.

Findings that applied only to files no longer in this re-review's scope (WR old IN-01, IN-03, IN-04, IN-06) are not repeated here. They still stand in the earlier report's text if they are not otherwise resolved.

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


## Carried Forward (files unchanged since 7ede783, not re-reviewed)

These findings from the previous report concern files outside this re-review's scope. They are still open and keep new IDs here.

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

**File:** `flake.nix:15-16`
**Issue:** .NET 8 reached end of support on 2026-11-10, and nixpkgs sometimes marks or removes end-of-life SDKs on new release branches. I could not evaluate the flake offline. The commit log says the lock was verified, so this is a forward-looking risk rather than a defect. `build.yml` also uses `dotnet-version: 8.0.x`, which stays installable.
**Fix:** If `nix develop` starts failing on an insecure or removed package, either allow the EOL package explicitly or follow the project's .NET upgrade plan and update `global.json` and the flake together.

---

_Reviewed: 2026-12-21_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

---

_Reviewed: 2026-12-21_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
