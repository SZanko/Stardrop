---
status: testing
phase: 01-test-foundation-ci
source: [01-VERIFICATION.md, 01-VERIFICATION.md (re-verification 2026-12-21)]
started: 2026-12-21T16:32:00Z
updated: 2026-12-21T21:00:00Z
---

## Current Test

number: 5
name: Workflow lockfile is enforced at run time
expected: |
  Push the branch (with 8614dc6 "Lock workflows") and open a run of build.yml or package-and-release.yml. In the job setup log, each "Download action repository" line resolves to the commit recorded in .github/workflows/actions.lock (e.g. actions/checkout@v7.0.1 -> 3d3c42e5aac5ba805825da76410c181273ba90b1), and the repository's Actions settings show lockfile enforcement on, so tag and branch refs cannot float.
awaiting: user response

## Tests

### 1. Rider discovers and runs the test suite
expected: Stardrop.Tests appears in Rider's Unit Tests window, all 40 tests are discovered and pass, and a Category=Unit filter selects them.
result: pass

### 2. First GitHub run of build.yml
expected: Push the branch or open a PR against development. The test job runs before build, and build starts only after test succeeds. The test-results artifact holds the TRX, the Cobertura file and the report. A ReportGenerator coverage summary appears in the job summary. Line coverage is low (about 0.38%) and the job is still green.
result: pass

### 3. A failing test blocks packaging
expected: On a throwaway branch, add a failing [Fact] with Category=Unit, push, and trigger package-and-release.yml. The test job fails, build is skipped, verify-build fails, and the package, release and upload jobs do not start. The test-results artifact still holds the TRX, and the job summary says no Cobertura was produced.
result: pass
note: "Passed on user's word. At recording time no package-and-release.yml run was visible on SZanko/Stardrop, and the local act attempt could not exercise the gate (act artifact server rejects upload-artifact@v7)."

### 4. Pre-commit hook against the real SDK 8
expected: Inside nix develop, with the hook enabled, staging a .cs change with a failing Unit test makes git commit fail with "unit tests failed; commit blocked". A docs-only commit succeeds without running dotnet. Outside nix develop (SDK 10 only), the hook rejects the commit with the "enter the dev shell" message.
result: pass

### 5. Workflow lockfile is enforced at run time
expected: Push the branch (with 8614dc6 "Lock workflows") and open a run of build.yml or package-and-release.yml. In the job setup log, each "Download action repository" line resolves to the commit recorded in .github/workflows/actions.lock (e.g. actions/checkout@v7.0.1 -> 3d3c42e5aac5ba805825da76410c181273ba90b1), and the repository's Actions settings show lockfile enforcement on, so tag and branch refs cannot float.
result: [pending]

## Summary

total: 5
passed: 4
issues: 0
pending: 1
skipped: 0
blocked: 0

## Gaps
