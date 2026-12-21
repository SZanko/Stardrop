---
status: testing
phase: 01-test-foundation-ci
source: [01-VERIFICATION.md]
started: 2026-12-21T16:32:00Z
updated: 2026-12-21T16:32:00Z
---

## Current Test

number: 1
name: Rider discovers and runs the test suite
expected: |
  Open Stardrop/Stardrop.sln in Rider (started from nix develop, or with its .NET CLI path set to the devShell SDK). Stardrop.Tests appears in the Unit Tests window, all 40 tests are discovered and run green, and a Category=Unit trait filter selects them.
awaiting: user response

## Tests

### 1. Rider discovers and runs the test suite
expected: Stardrop.Tests appears in Rider's Unit Tests window, all 40 tests are discovered and pass, and a Category=Unit filter selects them.
result: [pending]

### 2. First GitHub run of build.yml
expected: Push the branch or open a PR against development. The test job runs before build, and build starts only after test succeeds. The test-results artifact holds the TRX, the Cobertura file and the report. A ReportGenerator coverage summary appears in the job summary. Line coverage is low (about 0.38%) and the job is still green.
result: [pending]

### 3. A failing test blocks packaging
expected: On a throwaway branch, add a failing [Fact] with Category=Unit, push, and trigger package-and-release.yml. The test job fails, build is skipped, verify-build fails, and the package, release and upload jobs do not start. The test-results artifact still holds the TRX, and the job summary says no Cobertura was produced.
result: [pending]

### 4. Pre-commit hook against the real SDK 8
expected: Inside nix develop, with the hook enabled, staging a .cs change with a failing Unit test makes git commit fail with "unit tests failed; commit blocked". A docs-only commit succeeds without running dotnet. Outside nix develop (SDK 10 only), the hook rejects the commit with the "enter the dev shell" message.
result: [pending]

## Summary

total: 4
passed: 0
issues: 0
pending: 4
skipped: 0
blocked: 0

## Gaps
