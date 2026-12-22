# Contributing to Stardrop

## Reporting issues

If reporting an issue with Stardrop, please ensure that a copy of Stardrop's log is attached.

The log file can be found via Stardrop's menu under `View` > `Log File`.

## Development environment

The repository ships a Nix flake with a dev shell that provides the .NET 8 SDK. Enter it with:

```sh
nix develop
```

Or run `direnv allow` once. The provided `.envrc` (`use flake`) then loads the dev shell whenever you enter the repository:

```sh
direnv allow
```

`global.json` pins SDK 8.0.100 with `rollForward: latestFeature`. Inside the repository any 8.0.x SDK works. SDK 9 and 10 are refused with "A compatible .NET SDK was not found". This is intentional, so everyone builds with the same SDK line.

Without Nix, install any .NET 8 SDK.

Rider: start it from the dev shell (`nix develop -c rider`, or from a direnv-enabled shell), or point Rider's .NET CLI path at the dev shell's SDK. Otherwise Rider reports a missing SDK.

The test project sets `RollForward=Major`, so already-built test binaries also run on a machine that only has a newer runtime such as .NET 10. This applies to the test project only.

## Running tests

Full suite:

```sh
dotnet test Stardrop.Tests/Stardrop.Tests.csproj
```

Unit tests only (this is what the pre-commit hook runs):

```sh
dotnet test Stardrop.Tests/Stardrop.Tests.csproj --filter "Category=Unit"
```

Integration tests only:

```sh
dotnet test Stardrop.Tests/Stardrop.Tests.csproj --filter "Category=Integration"
```

Every test class must carry `[Trait(Traits.Category, Traits.Unit)]` or the Integration equivalent. `MetaTests` enforces this, because a filter that matches nothing still exits 0 and an untagged test would silently be skipped.

Coverage:

```sh
dotnet test Stardrop.Tests/Stardrop.Tests.csproj -p:CollectCoverage=true
```

This writes `Stardrop.Tests/TestResults/coverage/coverage.cobertura.xml` over the committed scope: Models, Utilities, ViewModels and Services. Views, App, Program, `*.axaml.cs` and generated code are excluded.

Optional local summary (the local tool manifest is added by the CI plan):

```sh
dotnet tool restore
dotnet reportgenerator -reports:Stardrop.Tests/TestResults/coverage/coverage.cobertura.xml -targetdir:TestResults/report -reporttypes:TextSummary
```

All test and coverage output is git-ignored.

Tests that touch the file system use `TempDirectory` (`Stardrop.Tests/Infrastructure`), which refuses paths outside its per-test root.

## Translations

`TranslationParityTests` checks every `Stardrop/i18n/*.json` file against `default.json`. New keys are added to `default.json` first (project convention), so they show up as missing in every other language.

The committed baseline `Stardrop.Tests/Fixtures/i18n/parity-baseline.json` records the known gaps per language (keys a translation lacks, and stale keys it has that `default.json` no longer has). The test fails on any gap or stale key that is not in the baseline. It also fails when a recorded gap has been filled or a stale key removed but its baseline entry is still there, so the baseline only shrinks unless someone changes it on purpose.

Regenerate the baseline with:

```sh
STARDROP_UPDATE_I18N_BASELINE=1 dotnet test Stardrop.Tests/Stardrop.Tests.csproj --filter "FullyQualifiedName~TranslationParityTests"
```

That run always fails after writing the file. Review `git diff` of the baseline, then run the tests again without the variable and commit the baseline together with the translation change. The switch is refused when `CI=true`.

These rules have no baseline and always apply: the file is a valid JSON object (comments and trailing commas are allowed, as in the app), every value is a non-empty string, and no key repeats, not even in a different case.

## Pre-commit hook

The repository contains an opt-in pre-commit hook in `.githooks/`. Nothing enables it automatically. Enable it once per clone with a single command:

```sh
git config core.hooksPath .githooks
```

What it does:

- It runs only when the staged files include `*.cs`, `*.csproj`, `*.sln`, `*.props` or `*.axaml` (deletions count). Docs-only and `.planning/` commits skip it.
- It runs the `Category=Unit` tests and blocks the commit when they fail.
- It tests the working tree as it is on disk, including unstaged edits to staged files. It never touches your index or working tree.
- If `dotnet` is missing, or is present but cannot find the .NET 8 SDK pinned by `global.json` (for example only SDK 10 outside the dev shell), it fails and asks you to enter the dev shell (`nix develop` or `direnv allow`).
- Escape hatch: `git commit --no-verify` skips the hook. This is allowed, because CI is the real gate.
- Windows users run the hook through the `sh` bundled with Git for Windows.

Disable it again with:

```sh
git config --unset core.hooksPath
```

Test the hook itself (no .NET needed, it uses a stub `dotnet`):

```sh
sh .githooks/tests/pre-commit.test.sh
```

## Continuous integration

- Every pull request and every push to `development` or `stable` runs the test job in `.github/workflows/build.yml` before the build job.
- Release, version and nightly packaging all run `build.yml` first, so a failing test blocks them. A `package.yml` run started directly (the "generate packages" PR label or a manual dispatch) is not test-gated; it only produces zip artifacts and publishes nothing.
- Coverage is reported in the job summary but does not fail the build yet. The coverage gate is planned for a later phase.
- Pull requests from forks run with a read-only token and no secrets.
