# Phase 1: Test Foundation & CI - Discussion Log

> **Audit trail only.** Do not use as input to planning, research, or execution agents.
> Decisions are captured in CONTEXT.md — this log preserves the alternatives considered.

**Date:** 2026-12-21
**Phase:** 01-test-foundation-ci
**Areas discussed:** SDK pinning (user-raised), Initial test content, Pre-commit hook behaviour, CI layout & upstream

---

## SDK pinning & dev environment

User request (free text): "can you maybe set flake dotnet version to 8 I want to have this migration into a test structure on dotnet 8". There is no flake.nix in the repo, and the local machine has only the .NET 10.0.404 SDK.

| Option | Description | Selected |
|--------|-------------|----------|
| flake.nix + strict global.json | devShell dotnet-sdk_8, global.json 8.0.x rollForward latestFeature | ✓ |
| flake.nix + lenient global.json | rollForward latestMajor | |
| flake.nix only | no global.json | |

| Option | Description | Selected |
|--------|-------------|----------|
| Reword TINF-02 | Strict pin wins; RollForward=Major kept in the test project only | ✓ |
| Keep TINF-02 as is | Use latestMajor after all | |

## Initial test content

| Option | Description | Selected |
|--------|-------------|----------|
| Infra + pure-helper tests | Fixture/guard tests + EnumParserTests from a230bf0 | ✓ |
| Port all claude-refactor tests | Also ILogger/services | |
| Smoke tests only | Trivial Unit + Integration | |

| Option | Description | Selected |
|--------|-------------|----------|
| Ignore MSTest branch | Reference only | ✓ |
| Convert to xUnit now | | |

## Pre-commit hook behaviour

| Question | Options | Selected |
|----------|---------|----------|
| Scope | Category=Unit only / Whole suite | Category=Unit only |
| Shell | POSIX sh / sh + PowerShell | POSIX sh |
| Edge cases | Allow bypass + fail on missing dotnet / Allow bypass + skip on missing dotnet | Allow bypass, fail on missing dotnet |

## CI layout & upstream

| Question | Options | Selected |
|----------|---------|----------|
| Job structure | Separate test job, build needs it / Steps inside build job | Separate test job |
| SHA pins | All actions in all workflows / Only added or touched | All actions |
| Target | Fork first, upstream later / Fork only | Fork first, upstream later |

## Claude's Discretion

- Destructive-path guard design, coverage-scope location, Directory.Build.props contents, ReportGenerator invocation, solution layout.

## Deferred Ideas

- Porting the claude-refactor services/ILogger → Phases 3–4
- NexusWebsocketMessageTests → Phase 2 candidate
- PowerShell hook variant → not planned
