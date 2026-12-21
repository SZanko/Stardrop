---
last_mapped_commit: 9c5e145bf55af07cd735cfadbc65c5aa5309fef4
last_mapped_at: 2026-12-21
---
# External Integrations

**Analysis Date:** 2026-12-21

## APIs & External Services

**Nexus Mods (primary integration):**
- REST API v1 - Mod metadata, file lists, file download links, endorsements, changelogs, file safety validation
  - Base URL: `https://api.nexusmods.com/v1/` (`_baseUrl` in `Stardrop/Utilities/External/NexusClient.cs`)
  - Client: `HttpClient` created by `NexusClient.CreateClient(apiKey)` in `Stardrop/Utilities/External/NexusClient.cs`
  - Auth: `apiKey` request header set from the user's Nexus API key; `User-Agent: Stardrop/<version> <OS version>`
  - Calls implemented in: `NexusClient.cs` (`GetModDetailsViaNXM`, `GetFileDownloadLink`, endorsements, changelogs, `ValidateFileSafety`, key validation)
- GraphQL API v2 - Collection revisions, collection download links, mod file scanning metadata
  - Endpoint: `https://api.nexusmods.com/v2/graphql` (`_graphQLBaseUrl` in `Stardrop/Utilities/External/NexusClient.cs`)
  - Client code: `Stardrop/Utilities/External/NexusClientCollections.cs`
  - Query/response models: `Stardrop/Models/Nexus/GraphQL/` (`QueryData.cs`, `CollectionRevision.cs`, `ScannedModFile.cs`)
  - The model file notes the v2 API is under active development; fields are parsed defensively. Numeric fields that arrive as strings are handled by `Stardrop/Models/Nexus/Converters/FlexibleNumberConverter.cs`.
- SSO login via WebSocket - Lets the user authorize Stardrop without copy-pasting a key
  - Endpoint: `wss://sso.nexusmods.com` (`ssoWebsocketURI` in `Stardrop/Utilities/NexusWebsocket.cs`)
  - Browser step opened at `https://www.nexusmods.com/sso?id=<uuid>&application=<slug>` (`NexusWebsocket.cs`)
  - Protocol: JSON messages with `ConnectionToken` and `ApiKey` fields (`Stardrop/Models/Nexus/Web/WebsocketResponseData.cs`, `NexusConnectionResult.cs`)
  - UI: `Stardrop/Views/NexusLogin.axaml(.cs)` and `Stardrop/Views/NexusInfo.axaml(.cs)`
- Manual API key entry - Fallback path in `Stardrop/Views/NexusLogin.axaml.cs`; user is pointed to `https://www.nexusmods.com/settings/api-keys` (string in `i18n/zh.json`, and the revoke text in the i18n files)
- Web links opened in the user's browser (via `Toolkit.OpenBrowser`):
  - `https://www.nexusmods.com/stardewvalley/mods/<id>` - mod pages, including the Stardrop mod page `https://www.nexusmods.com/stardewvalley/mods/10455` (`Stardrop/Views/MainWindow.axaml`, `Stardrop/ViewModels/MissingModsWindowViewModel.cs`)
  - `https://www.nexusmods.com/<domain>/mods/<id>?tab=files&file_id=<id>` and `https://next.nexusmods.com/<domain>/collections/<slug>` - built in `Stardrop/Models/Data/CollectionInstall.cs`

**NXM download links (`nxm://` protocol):**
- Stardrop accepts `nxm://stardewvalley/mods/<mod>/files/<file>?key=...&expires=...&user_id=...` links and `nxm://<domain>/collections/<slug>/revisions/<rev>` links
- Parsing: `NexusClient.NxmModPattern`, `NexusClient.NxmCollectionPattern`, `Stardrop/Utilities/External/NexusClientCollections.cs`, `Stardrop/Models/Nexus/Web/NXM.cs`
- Registration as the handler for `nxm://` is done per-OS:
  - Windows: writes to `HKEY_CURRENT_USER` (`Software\Classes`, `Software\RegisteredApplications`, Capabilities) in `Stardrop/Utilities/NXMProtocol.cs`
  - Linux and macOS: not registered by code in the inspected files
- Secondary instance hand-off: when a second Stardrop process is started with `--nxm <link>`, the link is queued into the links cache (`Pathing.GetLinksCachePath()`, `Data/Cache/Links.json`) by `HandleSecondaryInstance` in `Stardrop/Program.cs`

**GitHub (release checks and Stardrop self-update):**
- REST API - Latest release lookups
  - `https://api.github.com/repos/Floogen/Stardrop/releases/latest` (Stardrop updates) - `Stardrop/Utilities/External/GitHub.cs`
  - `https://api.github.com/repos/Pathoschild/SMAPI/releases/latest` (SMAPI updates) - `Stardrop/Utilities/External/GitHub.cs`
  - Auth: none (anonymous); `User-Agent: Stardrop - SDV Mod Manager`
- Release asset download: the Stardrop installer/archive for the current OS and architecture is downloaded and extracted by `GitHub.cs` (platform-specific asset selection for Windows, macOS, and Linux x64/arm64)
- Browser: `https://github.com/Floogen/Stardrop/releases/latest` opened from `Stardrop/Views/MainWindow.axaml.cs` (line ~405)

**SMAPI (Stardew Modding API):**
- Launch: Stardrop starts SMAPI as a child process (`Stardrop/Utilities/External/SMAPI.cs`)
  - Linux: `/usr/bin/env bash -c "SMAPI_MODS_PATH='...' '<StardewValley path>'"`
  - macOS: `/usr/bin/open -a Terminal ... --args --mods-path "..."`
  - Windows: direct execution of `StardewModdingAPI.exe` (path from `Pathing.GetSmapiPath()`)
  - Environment variable `SMAPI_MODS_PATH` is injected into the process
- SMAPI mod compatibility web API - Mod metadata and compatibility lookup
  - `POST https://smapi.io/api/v3.0/mods` - `Stardrop/Utilities/External/SMAPI.cs` (`client.PostAsync`), JSON body built with `System.Text.Json`, `User-Agent: Stardrop/<version> <OS version>`
  - Models mirror SMAPI's Toolkit types: `Stardrop/Models/SMAPI/Web/` (`ModEntry.cs`, `ModSearchData.cs`, `ModSearchEntry.cs`, `ModEntryMetadata.cs`, `ModEntryVersion.cs`)
- SMAPI release page links: `https://smapi.io/release/<version>` opened in browser (`MainWindow.axaml.cs` ~line 1934); mod wiki-style links `https://smapi.io/mods#<name>` (`Stardrop/Models/SMAPI/ManifestDependency.cs`)
- SMAPI install instructions for Linux and macOS are referenced from the upstream SMAPI source (`MainWindow.axaml.cs` ~line 1884); no code calls the installer directly

**NuGet:**
- Package restore from `https://api.nuget.org` (default NuGet source, implicit; no `NuGet.config` in the repository)

## Data Storage

**Databases:**
- None. No database client, ORM, or connection string is used.

**Local file storage (all JSON, under `<home>/Stardrop/Data/`, resolved in `Stardrop/Utilities/Pathing.cs`):**
- `Settings.json` - User settings, including Nexus details (`Program.settings.NexusDetails`). Read in `Stardrop/Program.cs`, written in `Stardrop/Views/MainWindow.axaml.cs` (`Pathing.GetSettingsPath()`)
- `Cache/Versions.json`, `Cache/Data.json` - Local mod and version data cache (`MainWindowViewModel.cs`, `MainWindow.axaml.cs`)
- `Cache/Keys.json` - Cache for key/lookup data (`Pathing.GetKeyCachePath()`)
- `Cache/Notion.json` - Holds the paired encryption key and IV used to obscure the stored Nexus API key (see Authentication below). Contents are not documented here.
- `Cache/Links.json` - Queue of pending `nxm://` links
- `Collections/Cache/<sourceId>.json` and `Collections/Mods/<sourceId>/` - Collection metadata and downloaded collection content (`Pathing.GetCollectionCachePath`, `Stardrop/Utilities/Internal/CollectionCache.cs`)
- `Nexus/`, `Thumbnails/Nexus/` - Nexus working files and thumbnails
- `Profiles/` - Mod profile JSON files (`Stardrop/ViewModels/ProfileEditorViewModel.cs`)
- `Logs/` - Plain-text logs written by `Stardrop/Utilities/Helper.cs` (`nxm` log, startup data, errors)
- `Selected Mods/` - Selected-mods state

**Game data (read-only from Stardrop's perspective):**
- Stardew Valley error logs: `~/.config/StardewValley/ErrorLogs` (Linux) or `%APPDATA%/StardewValley/ErrorLogs` (Windows) - `Stardrop/Utilities/Pathing.cs`
- Installed mods folder and each mod's `manifest.json` and `config.json` - read/write through `Stardrop/ViewModels/MainWindowViewModel.cs` and `Stardrop/Models/Mod.cs`
- SMAPI's `SMAPI-config.json` override is handled in `Stardrop/Views/MainWindow.axaml.cs` (`_smapiConfigOverrideName`)

**File Storage:**
- Local filesystem only. Mod archives are extracted with SharpCompress (`Stardrop/Utilities/` and `Stardrop/Models/Data/CollectionInstall.cs`).

**Caching:**
- Local JSON caches only (see above). No Redis, memcached, or remote cache.

## Authentication & Identity

**Nexus Mods (only auth provider):**
- Method: Nexus API key, obtained either by SSO over WebSocket (`wss://sso.nexusmods.com`) or pasted manually
- Storage: the key is encrypted with AES using a per-install key and IV stored in `Cache/Notion.json`, and the ciphertext is saved in `Settings.json` under `NexusDetails.Key`
  - Implementation: `Stardrop/Utilities/SimpleObscure.cs` (`Aes.Create()`), `Stardrop/Views/MainWindow.axaml.cs` (lines ~2109-2136 and ~2768), `Stardrop/Utilities/External/NexusClient.cs` (`GetCachedKey`)
  - Caveat: the key and IV live beside the ciphertext on the same machine, so this is obfuscation rather than protection against a local attacker with file access
- Validation: key is checked against the Nexus API on login (`NexusClient.CreateClient` and the validate call in `NexusClient.cs`)
- Logout / reset: `Stardrop/Views/NexusInfo.axaml.cs` overwrites `Notion.json` with an empty `PairedKeys`
- Revocation: users revoke keys at `https://www.nexusmods.com/settings/api-keys`

**No other auth providers.** No OAuth client, no Azure AD, no Firebase, no Steam login.

## Monitoring & Observability

**Error Tracking:**
- None. No Sentry, Application Insights, Bugsnag, or similar SDK is referenced.

**Logs:**
- Local file logging via `Stardrop/Utilities/Helper.cs` (class `Helper`, instantiated in `Stardrop/Program.cs`) to `Data/Logs/`
- Log file names per session type (for example `nxm` for the protocol handler log at `Program.cs` line ~66)
- Startup banner records OS, settings directory, version, and working directory

## CI/CD & Deployment

**Hosting:**
- GitHub repository: `Floogen/Stardrop` (references in `README.md`, `.github/ISSUE_TEMPLATE/config.yml`, and in-app links)
- Nexus Mods mod page 10455 is the distribution channel for the mod-manager and mod-pack uploads

**CI Pipelines (GitHub Actions, `.github/workflows/`):**
- `build.yml` - restore, build (`dotnet build --no-restore`), on `ubuntu-latest`/`macos-latest`
- `version-build.yml`, `nightly-build.yml` - versioned and nightly builds
- `package.yml`, `package-and-release.yml`, `package-and-upload.yml` - `dotnet publish --self-contained` for `win-x64`, `win-arm64`, `osx-x64`, `osx-arm64`, `linux-x64`, `linux-arm64` with `--framework net8.0`; artifacts uploaded with `actions/upload-artifact@v4` and `actions/download-artifact@v4`
- `nexus-mods-upload.yml` - Uploads packages to Nexus Mods via `Nexus-Mods/upload-action@main`, using the file group IDs in repository variables
- `pr-target-action.yml`, `validate-issue-logs.yml` - PR and issue automation (`actions/github-script@v7` for the latter)
- Release creation: `softprops/action-gh-release@v2`

**Secrets and variables referenced by CI (names only):**
- Secret: `secrets.NEXUS_API_KEY` (6 references; used for Nexus Mods upload steps)
- Variables: `vars.NEXUS_WINDOWS_FILE_GROUP_ID`, `vars.NEXUS_MAC_FILE_GROUP_ID`, `vars.NEXUS_MAC_ARM_FILE_GROUP_ID`, `vars.NEXUS_LINUX_FILE_GROUP_ID`

## Environment Configuration

**Required environment variables:**
- None required to build or run the app.
- Optional/system: `SMAPI_MODS_PATH` (set by Stardrop when launching SMAPI). `HOME` / `APPDATA` determine the data folder via `Pathing`.
- CI: `NEXUS_API_KEY` secret for uploads.

**Secrets location:**
- Nexus API key: encrypted in `<home>/Stardrop/Data/Settings.json` (`NexusDetails.Key`), with key material in `<home>/Stardrop/Data/Cache/Notion.json`
- CI secrets: GitHub Actions repository secrets (`NEXUS_API_KEY`)
- No `.env` file is used by the application. (Existence of `.env*` files was not inspected for contents.)

## Webhooks & Callbacks

**Incoming:**
- Custom URI scheme `nxm://` (see above). Delivered to Stardrop by the OS when the user clicks a Nexus "Mod Manager Download" button; handled by the secondary-instance path in `Stardrop/Program.cs` (`HandleSecondaryInstance`).
- Command-line flags: `--start-smapi`, `--nxm <link>` (`Stardrop/Program.cs`)
- No HTTP listener or webhook server is started by the application.

**Outgoing:**
- Nexus Mods REST v1, GraphQL v2, and SSO WebSocket (see above)
- GitHub REST (release lookups and downloads)
- smapi.io REST (POST `/api/v3.0/mods`)
- Browser navigation to Nexus, GitHub, and smapi.io pages via `Toolkit.OpenBrowser` (`Stardrop/Utilities/Toolkit.cs`)

---

*Integration audit: 2026-12-21*
