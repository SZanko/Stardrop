---
last_mapped_commit: 9c5e145bf55af07cd735cfadbc65c5aa5309fef4
last_mapped_at: 2026-12-21
---
# Codebase Concerns

**Analysis Date:** 2026-12-21

## Tech Debt

**Oversized view code-behind classes:**
- Issue: The main window logic lives in very large code-behind files, mixing UI event handlers, file-system work, Nexus calls and update flow in one class.
- Files: `Stardrop/Views/MainWindow.axaml.cs` (3673 lines), `Stardrop/Views/MainWindowCollections.cs` (2170 lines), `Stardrop/ViewModels/MainWindowViewModel.cs` (1571 lines), `Stardrop/Views/SettingsWindow.axaml.cs` (582 lines)
- Impact: Changes to one feature (e.g. collections) routinely touch the same file as unrelated features; review and regression testing are hard. Business logic is not reachable from unit tests because it sits in code-behind.
- Fix approach: Move non-UI logic (install, update, collection reconciliation) out of code-behind into services under `Stardrop/Utilities/` or `Stardrop/Models/`, and keep handlers thin.

**Async-void event handlers and methods:**
- Issue: About 30 UI handlers are declared `async void` (e.g. `Stardrop/Views/MainWindow.axaml.cs` lines 325, 367, 453, 506, 591, 1137; `Stardrop/Views/CollectionsWindow.axaml.cs` lines 85, 102, 126). Two view-model methods are also `async void`: `UpdateEndorsements()` and `UpdateThumbnails()` in `Stardrop/ViewModels/MainWindowViewModel.cs` (lines 1085, 1099).
- Files: as listed above
- Impact: Exceptions thrown inside these methods are not observable by callers and can crash the process on the UI synchronization context; the view-model methods cannot be awaited in tests.
- Fix approach: Keep `async void` only for Avalonia event signatures. Wrap their bodies in try/catch that logs via `Program.helper.Log`, and convert the two view-model methods to `async Task`.

**Duplicate event handler overloads:**
- Issue: Several handlers exist twice with different signatures to satisfy both `RoutedEventArgs` and `EventArgs` callers, e.g. `SaveProfileChanges_Click`, `Smapi_Click`, `AddMod_Click` in `Stardrop/Views/MainWindow.axaml.cs` (lines 1334-1359).
- Files: `Stardrop/Views/MainWindow.axaml.cs`
- Impact: Duplicated bodies drift apart; a fix applied to one overload is silently missing from the other.
- Fix approach: Have one overload forward to the other, or bind both XAML and menu items to the same typed handler.

**Blocking `.Result` on a background loop:**
- Issue: The NXM link-listener loop in `Stardrop/Program.cs` (around line 205) calls `JsonSerializer.DeserializeAsync(...).Result` inside a `while (true)` loop and sleeps with `Thread.Sleep(500)` (line 246).
- Files: `Stardrop/Program.cs`
- Impact: Blocking on a task inside a thread-pool-adjacent loop can deadlock if a synchronization context is ever introduced; the unbounded `while (true)` also has no clean shutdown path.
- Fix approach: Make the loop `async Task` and `await` the deserialize call; use a `CancellationToken` for shutdown and `Task.Delay` instead of `Thread.Sleep`.

**Unused exception variables and inconsistent catch handling:**
- Issue: The codebase has about 88 broad `catch (Exception ...)` / bare `catch` sites. Many log and swallow, some assign an unused variable (e.g. `catch (JsonException ex)` in `Stardrop/Program.cs` ~line 213 discards the exception with no log).
- Files: throughout `Stardrop/` (e.g. `Stardrop/Program.cs`, `Stardrop/Views/MainWindow.axaml.cs`, `Stardrop/Utilities/External/NexusClient.cs`)
- Impact: Corrupt cache files are silently reset to empty (`links = new List<NXM>()`), hiding data loss from the user and from logs.
- Fix approach: Log every swallowed exception at the point of catch, and distinguish recoverable parse errors from genuine I/O failures.

**Unrefactored TODOs:**
- Files and notes:
  - `Stardrop/Utilities/External/GitHub.cs` lines 56 and 140: "refactor this to use async"
  - `Stardrop/Views/MainWindow.axaml.cs` line 3128: "refactor this to use async"
  - `Stardrop/Utilities/External/NexusClient.cs` line 793: consider a dedicated GraphQL library instead of hand-built queries
  - `Stardrop/Models/Mod.cs` line 287: grouping approach and an option to disable grouping are undecided
  - `Stardrop/Views/MainWindow.axaml.cs` line 475: no option to disable update checks when a mod is installed
- Impact: Synchronous HTTP/IO paths on the UI thread can freeze the window during slow network calls.
- Fix approach: Address the async TODOs first, as they affect responsiveness.

**Per-call HttpClient instances:**
- Issue: `new HttpClient()` is created inside each method in `Stardrop/Utilities/External/GitHub.cs` (lines 20, 49, 80, 133), `Stardrop/Utilities/External/SMAPI.cs` (line 115), and `Stardrop/Utilities/External/NexusClient.cs` (line 71).
- Impact: Creating an HttpClient per request exhausts sockets under load and bypasses connection pooling; the NexusClient one is held by a long-lived static `Client` property, so its lifetime is unclear.
- Fix approach: Use a single shared `HttpClient` (or `IHttpClientFactory`) per API host, with explicit `Dispose` for per-call clients.

**Target framework and dependency age:**
- Issue: `Stardrop/Stardrop.csproj` targets `net8.0` and pins Avalonia `0.10.22` and `Avalonia.Desktop`/`Avalonia.ReactiveUI` at the same version. The migration to .NET 10 is in progress on a separate branch.
- Files: `Stardrop/Stardrop.csproj`
- Impact: Avalonia 0.10.x is out of mainstream support; upgrading it later will require API changes across all XAML and code-behind files.
- Fix approach: Complete the .NET 10 migration first, then plan the Avalonia 11.x upgrade as its own phase.

**Unpinned GitHub Action:**
- Issue: `.github/workflows/nexus-mods-upload.yml` references `Nexus-Mods/upload-action@main` (lines 39, 65, 91, 117).
- Impact: Any upstream change to that branch runs in the release pipeline with access to publishing credentials.
- Fix approach: Pin to a release tag or full commit SHA.

## Known Bugs

**Stale test-only fake data in production view models:**
- Symptoms: Sample `PortableModData` and `Uri` entries (`https://www.fakeurl.com/testMod`, `https://www.fakeSuccess.com`, etc.) are present in `Stardrop/ViewModels/DownloadPanelViewModel.cs` and `Stardrop/ViewModels/MissingModsWindowViewModel.cs`.
- Files: `Stardrop/ViewModels/DownloadPanelViewModel.cs`, `Stardrop/ViewModels/MissingModsWindowViewModel.cs`
- Trigger: Verify whether these seed methods are reachable outside design-time; if they are, the download panel shows fake items.
- Workaround: None recorded. Confirm they are design-time-only before relying on the panel.

**Uncommitted working-tree change:**
- Symptoms: `Stardrop/ViewModels/FlexibleOptionWindowViewModel.cs` has uncommitted modifications on branch `development`.
- Files: `Stardrop/ViewModels/FlexibleOptionWindowViewModel.cs`
- Trigger: Any build from a clean checkout will differ from the working copy.
- Workaround: Review and commit or discard before release.

## Security Considerations

**Nexus API key stored with reversible "obscuring":**
- Risk: The Nexus API key is AES-encrypted with a key and IV generated on the same machine, and both the ciphertext (`NexusDetails.Key` in `Settings.json`) and the key material (`Lock`/`Vector` in `Notion.json`, written by `Stardrop/Views/MainWindow.axaml.cs` lines 2132-2136) are stored in the user profile. Anyone with read access to the user's Stardrop data folder can decrypt the key. `Stardrop/Utilities/SimpleObscure.cs` is named and documented as obscuring, not protecting.
- Files: `Stardrop/Utilities/SimpleObscure.cs`, `Stardrop/Utilities/External/NexusClient.cs` (lines 36-55), `Stardrop/Models/Data/PairedKeys.cs`, `Stardrop/Views/MainWindow.axaml.cs` (lines 2109-2136)
- Current mitigation: Key is not written in plain text; cache file is in the user's home directory.
- Recommendations: Store the API key in the OS credential store (Windows Credential Manager, macOS Keychain, libsecret on Linux), or at minimum use DPAPI/ProtectedData on Windows. Remove the `Notion.json` naming, which obscures the purpose.

**API key in error logs risk:**
- Risk: `NexusClient.CreateClient(apiKey)` sends the key as a `apiKey` header (`Stardrop/Utilities/External/NexusClient.cs` line 73). Any code path that logs a full `HttpRequestMessage`, exception or response could record it. The debug log path is `Pathing.GetLogsFolderPath()` (`Stardrop/Utilities/Pathing.cs`), and logs are attached to issue reports (`.github/workflows/validate-issue-logs.yml` exists for this purpose).
- Files: `Stardrop/Utilities/External/NexusClient.cs`, `Stardrop/Utilities/Helper.cs`
- Current mitigation: No explicit redaction was found in the logging helper.
- Recommendations: Add redaction for the `apiKey` header and any `api_key` JSON field before writing logs.

**Shell command construction with interpolated paths:**
- Risk: Several process launches build shell strings from file paths.
  - `Stardrop/Views/MainWindow.axaml.cs` (~line 1744 onward): Windows update script is built as `cmd /C` with `move "..."`, `robocopy "..."`, `rmdir /s /q "..."` from extracted release paths; paths containing `&`, `"` or `%` break or inject commands.
  - `Stardrop/Views/MainWindow.axaml.cs` (~line 1797): Linux restart runs `/usr/bin/env bash -c "chmod +x '<path>' ; '<path>'"`; a single quote in the install path breaks out of the quoting.
  - `Stardrop/Utilities/External/SMAPI.cs` (lines 24-40): Linux SMAPI launch uses `bash -c "SMAPI_MODS_PATH='<mods path>' '<smapi path>'"`; a single quote in the mods folder path breaks the command.
- Files: as listed above
- Current mitigation: Paths are generated by the app, not directly user-typed, so exploit surface is limited to paths the user chooses (e.g. the mods folder in settings).
- Recommendations: Use `ProcessStartInfo.ArgumentList` with separate arguments instead of a shell string, and avoid `bash -c` entirely.

**Opening external URLs:**
- Risk: `Stardrop/Utilities/Toolkit.cs` `OpenBrowser` passes URLs to `xdg-open`/`open`/`UseShellExecute` on Windows. Collection-derived links are validated for http/https (`Toolkit.cs` and `Stardrop/ViewModels/WarningWindowViewModel.cs` line 75), but the Windows path sets `FileName = url` directly.
- Files: `Stardrop/Utilities/Toolkit.cs`
- Current mitigation: http/https check before opening.
- Recommendations: Ensure every caller goes through the validator and that the Windows branch receives only validated `Uri` values with `Uri.UriSchemeHttp/Https`.

**Unpinned third-party actions with release credentials:**
- Risk: See the `@main` pin issue above. The Nexus upload job runs with secrets.
- Files: `.github/workflows/nexus-mods-upload.yml`
- Recommendations: Pin SHAs and restrict secret scope per job.

## Performance Bottlenecks

**Synchronous and per-item HTTP on the UI thread:**
- Problem: Mod update checks, endorsements and thumbnail loading are driven from `async void` methods in `Stardrop/ViewModels/MainWindowViewModel.cs` (`UpdateEndorsements` line 1085, `UpdateThumbnails` line 1099) and from handlers in `Stardrop/Views/MainWindow.axaml.cs`, with a `new HttpClient` per call.
- Files: `Stardrop/ViewModels/MainWindowViewModel.cs`, `Stardrop/Utilities/External/NexusClient.cs`, `Stardrop/Utilities/External/SMAPI.cs`
- Cause: No shared client, no batching, no cancellation tokens observed on these paths; each item is a separate request.
- Improvement path: Batch Nexus GraphQL queries (already partially supported in `Stardrop/Utilities/External/NexusClientCollections.cs`), share one client, and cancel in-flight work when the window closes.

**Large collection reconciliation:**
- Problem: Collection install and update build full in-memory lists and dictionaries for every mod (`Stardrop/Models/Data/CollectionInstall.cs`, 477 lines; `Stardrop/Utilities/Internal/CollectionReferenceMatcher.cs`, 231 lines).
- Files: as listed
- Cause: Matching is done by repeated scans over the collection manifest and the installed mod list.
- Improvement path: Index installed mods by Nexus mod and file IDs once per operation.

**Full-folder rescans on profile changes:**
- Problem: Profile switches and grid refreshes re-read the mods folder and manifests.
- Files: `Stardrop/Utilities/Internal/ManifestParser.cs`, `Stardrop/Views/MainWindow.axaml.cs`
- Cause: No cached manifest index observed.
- Improvement path: Cache parsed manifests keyed by file path and last-write time.

## Fragile Areas

**Main window code-behind:**
- Files: `Stardrop/Views/MainWindow.axaml.cs`, `Stardrop/Views/MainWindow.axaml`
- Why fragile: Event wiring, lock/unlock state (`SetLockState`), sentinel timers (`_nxmSentinelTimer_Tick` line 506, `_lockSentinelTimer_Tick` line 591) and profile selection all share mutable fields. Ordering of `ProfileComboBox_SelectionChanged` relative to save handlers is not enforced.
- Safe modification: Make a small change in one handler, then exercise profile switching, install, and NXM link handling manually before merging.
- Test coverage: No automated tests cover these paths.

**Mutable static state:**
- Files and state:
  - `Stardrop/Program.cs`: `settings`, `helper`, `translation`, `onBootStartSMAPI`, `nxmLink` (lines 29-35)
  - `Stardrop/Utilities/External/NexusClient.cs`: `public static NexusClient? Client` (line 26) and `ClientChanged` event (line 29)
  - `Stardrop/Utilities/External/SMAPI.cs`: `IsRunning` and `Process` (lines 21-22)
  - `Stardrop/Utilities/Pathing.cs`: `defaultGamePath`, `defaultModPath`, `defaultHomePath` (lines 14-16)
  - `Stardrop/Utilities/Internal/ThemeManager.cs`: `_defaultsFileText`, `_hasCheckedForDefaultsFile` (lines 26-27)
- Why fragile: Global mutable state is written from many windows; initialization order (Pathing before Helper before settings) is implicit.
- Safe modification: Do not add new statics. Pass dependencies through constructors when touching these areas.

**Cross-process NXM link handoff:**
- Files: `Stardrop/Program.cs` (link-cache loop), `Stardrop/Utilities/NXMProtocol.cs` (578 lines, writes registry entries on Windows lines 100-130 and reads them back at lines 365-380), `Stardrop/Utilities/NexusWebsocket.cs`
- Why fragile: Links are passed through a JSON file (`Links.json`) with `FileShare.None` and polled every 500 ms; registry protocol registration depends on the executable path. Corrupt or locked files reset the queue silently.
- Safe modification: Test with a second instance running, and with the file locked, before changing the format.
- Test coverage: None.

**Archive extraction and update packaging:**
- Files: `Stardrop/ViewModels/MainWindowViewModel.cs` (~line 594) and `Stardrop/Views/MainWindow.axaml.cs` (~line 3305) call `entry.WriteToFile(..., ExtractFullPath = false, Overwrite = true)` via SharpCompress; the update flow then moves files from the extracted folder over the install folder (see Security above).
- Why fragile: `Overwrite = true` replaces existing files without a backup; a partially failed update leaves the install mixed between versions.
- Safe modification: Extract to a staging folder and swap only after the full archive is verified.

**Theme loading:**
- Files: `Stardrop/Utilities/Internal/ThemeManager.cs`, `Stardrop/Themes/*.xaml`, `Stardrop/Themes/Contributors/`
- Why fragile: Themes are loaded from external XAML at runtime; a malformed contributor theme can fail the app's resource dictionary merge.
- Safe modification: Validate XAML resource keys against `Stardrop/Themes/Defaults.xaml` before accepting a theme.

## Scaling Limits

**Mod list size:**
- Current capacity: Not measured in the repository.
- Limit: Grid virtualization and per-row thumbnail/endorsement updates in `MainWindowViewModel` run over the full mod collection; large mod sets (hundreds of entries) multiply the per-item HTTP cost noted above.
- Scaling path: Load thumbnails and endorsement status lazily for visible rows only.

**Nexus API rate limits:**
- Current capacity: No rate-limit handling observed in `Stardrop/Utilities/External/NexusClient.cs` or `NexusClientCollections.cs`.
- Limit: Bulk update checks and collection installs can exceed Nexus per-day/per-minute quotas and fail mid-operation.
- Scaling path: Read rate-limit response headers, back off, and resume from the last completed item.

## Dependencies at Risk

**Avalonia 0.10.22:**
- Risk: Old major line; security and platform fixes are not backported to it.
- Impact: Blocks newer .NET targets and Avalonia tooling.
- Migration plan: Upgrade to Avalonia 11.x after the .NET 10 migration; expect changes to `Avalonia.Controls.DataGrid` usage and `Projektanker.Icons.Avalonia` (5.13.0).

**SharpCompress 0.48.1 and CommandLineParser 2.9.1:**
- Risk: Both are used on untrusted input (archives from mod downloads and collection files).
- Impact: Vulnerabilities in archive parsing would affect every installed mod archive.
- Migration plan: Keep on current versions, enable Dependabot or equivalent, and review changelogs on each bump.

**Microsoft.Win32.Registry 5.0.0:**
- Risk: Pinned to a .NET 5 era package; built into modern .NET runtimes.
- Impact: Possible version conflicts after the .NET 10 migration.
- Migration plan: Remove the explicit reference once the target is .NET 10.

## Missing Critical Features

**No automated test project source:**
- Problem: `Stardrop.Tests/` exists on disk but contains only `bin/` and `obj/` build output; no `.cs` test files are tracked in git.
- Blocks: Regression checks for install, update, collection matching, NXM parsing and settings migration cannot be automated.

**No rollback for failed self-update:**
- Problem: The self-update flow in `Stardrop/Views/MainWindow.axaml.cs` moves the new release over the running install and deletes the extraction folder without a backup copy.
- Blocks: Recovery from a failed or interrupted update without reinstalling.

## Test Coverage Gaps

**Core install and update logic:**
- What's not tested: Mod archive extraction (`MainWindowViewModel.cs` ~line 594), install state transitions (`Stardrop/Models/Data/InstallState.cs` consumers), collection install planning (`Stardrop/Models/Data/CollectionInstall.cs`, `Stardrop/Models/Data/CollectionUpdatePlan.cs`).
- Files: `Stardrop/ViewModels/MainWindowViewModel.cs`, `Stardrop/Models/Data/CollectionInstall.cs`, `Stardrop/Models/Data/CollectionUpdatePlan.cs`
- Risk: Silent corruption of the mods folder or duplicate installs go unnoticed.
- Priority: High

**NXM protocol parsing and queueing:**
- What's not tested: `Stardrop/Utilities/NXMProtocol.cs` link parsing, `Stardrop/Models/Data/NXMLinkResult.cs` handling, `Stardrop/Models/Nexus/Web/NXM.cs`.
- Files: as listed
- Risk: Malformed or duplicate links are queued or dropped incorrectly.
- Priority: High

**Settings and profile serialization:**
- What's not tested: `Stardrop/Utilities/JsonTools.cs`, `Stardrop/Models/Settings.cs`, `Stardrop/Models/Profile.cs`, `Stardrop/Models/ProfileExternal.cs`.
- Risk: Format changes between versions could lose profile data.
- Priority: Medium

**Localization:**
- What's not tested: `Stardrop/Utilities/Translation.cs` fallbacks across the 17 files in `Stardrop/i18n/`; missing keys fall back silently.
- Priority: Low

---

*Concerns audit: 2026-12-21*
