# NovaX — Project Context

## Current Baseline

- Project: NovaX
- Current baseline: v2.3.5
- Main solution: `NovaX.sln`
- Main application: `NovaX/`
- Bootstrapper: `NovaX.Bootstrapper/`
- Website / gateway: `website/`
- Framework: .NET 9
- UI framework: WPF
- Platform target: x64
- Main executable: `NovaX.exe`

This file documents the current known project structure, historical decisions,
important implementation details, and areas that require preservation.

It is intended to complement `AGENTS.md`.

`AGENTS.md` explains HOW agents should modify the project.

`PROJECT_CONTEXT.md` explains WHAT the project currently contains and WHY some
systems should be handled carefully.


# 1. PROJECT OVERVIEW

NovaX is a Windows desktop application built with:

- WPF
- C#
- .NET 9
- WebView2
- Monaco Editor
- local and external backend integrations
- Bootstrapper / updater
- website / download gateway

The project is mature and already contains multiple interconnected systems.

Avoid treating it as a prototype.

Many systems have accumulated compatibility behavior, persistence logic,
localization, visual state handling, and updater assumptions.


# 2. CURRENT VERSION

Current project version:

`2.3.5`

Known version references include:

- `NovaX/NovaX.csproj`
- `website/version.json`
- UI version labels
- website changelog / metadata
- Bootstrapper version handling where applicable

Do not assume old documentation reflects the current version.

Historical files may still mention:

- 2.2.0
- 2.2.1
- earlier package sizes
- older backend/provider details

Current source code and current Git state take precedence.


# 3. MAIN APPLICATION

Main application directory:

`NovaX/`

Primary project file:

`NovaX/NovaX.csproj`

Known configuration:

- TargetFramework: `net9.0-windows`
- WPF enabled
- x64 target
- WebView2 package
- application icon from `Assets/app.ico`
- application manifest enabled
- version currently 2.3.5

Important project areas include:

- `Assets/`
- `Monaco/`
- `Models/`
- `Services/`
- `Scripts/`
- `MainWindow.xaml`
- `MainWindow.xaml.cs`
- `App.xaml`
- `App.xaml.cs`


# 4. MAIN WINDOW

`MainWindow.xaml` and `MainWindow.xaml.cs` contain a large amount of UI and
application behavior.

Historically, structural regressions have occurred in `MainWindow.xaml.cs`,
including duplicate event handlers and broken regions.

Therefore:

- avoid broad rewrites;
- avoid duplicating event handlers;
- inspect existing event subscriptions;
- preserve working XAML names and bindings;
- validate compilation after structural edits;
- check that no event is registered twice.

The main UI includes or has historically included:

- Dashboard
- Editor
- tabs
- navigation
- Settings
- Script Hub
- Workspace
- terminal/log areas
- FastFlag controls
- attach/injection controls
- visual themes
- glow effects


# 5. MONACO EDITOR

Monaco is embedded locally under:

`NovaX/Monaco/`

Primary known file:

`NovaX/Monaco/editor.html`

Historical work includes:

- Luau syntax highlighting
- Monarch tokenizer configuration
- theme-aware syntax colors
- real-time diagnostics / linter
- multi-tab editor behavior
- editor settings
- minimap
- word wrap
- font selection
- font size
- code folding
- bracket behavior

Monaco must not be replaced unless explicitly requested.

When changing Monaco:

- preserve current initialization flow;
- preserve WebView2 bridge behavior;
- preserve diagnostics;
- preserve editor themes;
- preserve tab persistence;
- preserve settings synchronization.


# 6. LUAU SYNTAX AND LINTER

Historical improvements included a Luau-aware tokenizer and diagnostics.

The linter should not be disabled globally simply because one syntax pattern
produces a false positive.

Preferred approach:

- identify the problematic token/parser rule;
- fix the specific rule;
- preserve valid Luau constructs;
- retain useful diagnostics.

Existing Monaco behavior may recognize Roblox/Luau globals and syntax.


# 7. THEMES

NovaX has a dynamic theme system.

Historically documented themes include:

- OLED Black
- Neon Purple
- Emerald
- Crimson
- Amber
- Sakura
- NovaX Blue
- Midnight

Theme behavior affects:

- backgrounds
- cards
- buttons
- editor theme
- syntax colors
- accent colors
- glow
- hover states
- sliders
- toggles

Theme changes must be tested across more than one theme.

Do not optimize a UI element only for OLED Black.


# 8. GLOW SYSTEM

Glow behavior has previously required multiple fixes.

Known historical issues:

- glow staying active when it should not;
- glow appearing instantly instead of transitioning;
- blur and opacity not scaling together correctly;
- theme-dependent visual inconsistencies.

Historical implementation introduced dynamic resources for:

- glow blur
- glow opacity
- intensity levels

Known intensity concepts:

- Subtle
- Normal
- Intense

Do not duplicate the glow system or create independent glow logic for a single
control unless necessary.


# 9. SETTINGS

Settings are persisted through the existing configuration system.

Known settings include or have historically included:

- Auto Inject
- Monaco font family
- font size
- minimap
- word wrap
- glow intensity
- theme
- language
- custom theme/accent color
- Discord RPC options
- FastFlag-related options
- multi-instance behavior

Important historical default:

`AutoInject = false`

Do not change this default unintentionally.


# 10. CONFIGURATION

Known relevant files/services historically include:

- `Models/SettingsModel.cs`
- `Services/ConfigService.cs`

Configuration compatibility matters.

When modifying settings:

- preserve old config parsing where practical;
- add safe defaults for missing keys;
- avoid breaking existing user JSON;
- avoid deleting or recreating config unnecessarily.


# 11. LOCALIZATION

NovaX has tri-lingual localization.

Known supported languages:

- English
- Español
- Português (Brasil)

Historical normalization included canonical handling of language values such as:

- `en`
- `es`
- `pt-BR`

Known service:

`NovaX/Services/LocalizationService.cs`

Important requirements:

- instant UI language switching where already supported;
- no restart requirement unless technically necessary;
- user-facing strings should use localization keys;
- new settings should receive translations;
- encoding must remain valid UTF-8.

Historical bugs included:

- mojibake
- double encoding
- broken accents
- incomplete translations
- mixed language labels

Always check Portuguese accents after localization changes.


# 12. UTF-8 / ENCODING

Encoding has been a recurring problem.

Known corrupted examples historically included:

- navigation labels
- bullets
- em dash
- Portuguese accents
- Spanish accents
- README text

Avoid automated encoding conversions unless necessary.

When editing `.cs`, `.xaml`, `.html`, `.js`, `.json`, or `.md`:

- preserve UTF-8;
- do not encode UTF-8 text again as Latin-1;
- inspect visible accented strings after bulk operations.


# 13. SERVICES

Historically documented services include:

- `AutoExecService.cs`
- `ConfigService.cs`
- `DiscordRpcService.cs`
- `FastFlagService.cs`
- `InjectionService.cs`
- `LocalizationService.cs`
- `LogService.cs`
- `MultiInstanceService.cs`
- `ProtocolService.cs`
- `RobloxManagerService.cs`
- `ScriptHubService.cs`
- `ThemeService.cs`

Current source code should always be checked because service names and behavior
may have changed since older documentation.


# 14. CURRENT EXECUTION PROVIDER

The v2.3.5 release metadata states that NovaX migrated to the Velocity API.

Current release metadata describes:

- Velocity API migration
- Level 8
- high UNC / sUNC compatibility
- improved provider state handling
- automatic Administrator elevation manifest
- improved Bootstrapper installation logic
- general stability improvements

Do not blindly rely on older documentation that describes Quorum as the active
runtime provider.

Some legacy binaries or references may remain in the repository.

Inspect current source before modifying provider integration.


# 15. NATIVE / RUNTIME FILES

`NovaX.csproj` currently includes native/runtime files copied into output.

Known examples include:

- native binaries
- version files
- Monaco assets
- scripts
- application assets

Generated output may differ from source layout.

Be careful when changing:

- copy-to-output behavior;
- copy-to-publish behavior;
- relative paths;
- bootstrapper extraction paths.


# 16. BOOTSTRAPPER

Bootstrapper directory:

`NovaX.Bootstrapper/`

The Bootstrapper is responsible for installation/update flow.

Historically important behavior includes:

- extracting NovaX files;
- verifying package/update information;
- preserving user configuration;
- maintaining install paths;
- launching NovaX;
- handling fallback packages;
- using update metadata;
- checking hashes;
- synchronization behavior.

A known architectural concept is the use of a canonical application directory
under AppData/bin.

Do not change installation directories without tracing every dependent path.


# 17. UPDATE METADATA

Known file:

`website/version.json`

Current metadata includes:

- version
- build date
- download URL
- update authentication URL
- SHA-256
- setup URL
- executable name
- changelog

The current version is 2.3.5.

Release preparation should verify that:

- version matches app version;
- SHA-256 matches the actual release ZIP;
- URLs are valid;
- executable name matches output;
- changelog matches the release.


# 18. UPDATE INTEGRITY

The update flow has used SHA-256 validation.

Do not remove integrity verification as a shortcut.

When producing a new release:

- build the final package;
- calculate the hash from the final package;
- update `version.json`;
- re-check the hash after any repackaging.

Never calculate the hash and then modify the ZIP afterward.


# 19. WEBSITE

Website directory:

`website/`

Historically important files include:

- `index.html`
- `download.html`
- `novaxweb.html`
- `novaxweb.js`
- `script.js`
- `middleware.js`
- `vercel.json`
- `version.json`
- `api/token.js`
- `api/download.js`
- update-token endpoints where present
- `downloads/`

The website serves both presentation and distribution/update functions.

Do not treat it as only a static landing page.


# 20. DOWNLOAD GATEWAY

A security pass was previously performed on the download gateway.

Important historical protections:

- `NOVAX_GATEWAY_SECRET` from environment only;
- fail-closed if missing;
- HMAC-SHA256 tokens;
- versioned token format;
- issued-at and expiry;
- exact resource binding;
- random nonce;
- timing-safe signature comparison;
- resource allowlist;
- path basename validation;
- path traversal protection;
- server-side final authorization;
- no User-Agent authentication bypass;
- method restrictions;
- same-origin preference.

Historical token format:

`v1.<iat>.<exp>.<resource>.<nonce>.<signature>`

Do not downgrade these protections.


# 21. GATEWAY SECURITY TESTS

A previous gateway security pass documented 10 successful tests, including:

- missing secret fail-closed behavior;
- HTTP method guard;
- valid token generation;
- malformed token rejection;
- tampered signature rejection;
- expired token rejection;
- resource mismatch rejection;
- random token rejection;
- spoofed Bootstrapper User-Agent rejection;
- JSON syntax validation.

When touching gateway code, rerun equivalent checks.


# 22. SECRETS

Known environment variable:

`NOVAX_GATEWAY_SECRET`

Never commit its value.

Do not place production secrets inside:

- JS files;
- JSON files;
- Markdown;
- app config;
- GitHub repo;
- build scripts.

Use environment configuration.


# 23. WEBSITE DOWNLOADS

Known distribution files historically include:

- `NovaX_Setup.exe`
- `NovaX_Latest.zip`

These may exist under:

`website/downloads/`

Be careful with Git size and generated binaries.

Do not accidentally commit duplicate build folders.


# 24. PUBLISH DIRECTORIES

Repository may contain directories such as:

- `boot_publish_singlefile`
- `boot_publish_v235`
- `NovaX_Publish`
- `Bootstrapper_Publish`
- `publish_temp`

These are likely generated or release-output directories.

Before modifying or deleting them:

- inspect contents;
- check whether current release tooling depends on them;
- check `.gitignore`;
- check whether they are intentionally tracked.

Do not assume every publish directory can be deleted.


# 25. README STATUS

The repository README contains useful architectural history but is outdated in
some places.

It still contains older version references and older provider information.

Use it for:

- project layout;
- feature history;
- naming conventions;
- historical architecture.

Do not use it as the sole source of truth for:

- current version;
- current provider;
- package sizes;
- current release state.


# 26. HISTORICAL PATCH — V2.2.0

`PATCH_V2_2_PROGRESS.md` documents important completed work.

Known completed areas:

- encoding/mojibake repair;
- Monaco Luau syntax highlighting;
- Settings ComboBox styling;
- glow intensity;
- theme integration;
- localization completion;
- website encoding audit;
- custom hex validation;
- Release build validation.

Historical build result:

- NovaX: 0 errors / 0 warnings
- Bootstrapper: 0 errors / 0 warnings

This file is historical context, not a current task list.


# 27. HISTORICAL PATCH — V2.2.1

`PATCH_V2_2_1_PROGRESS.md` documents:

- glow intensity completion;
- language normalization;
- localization completion;
- Auto Inject OFF default;
- version bump;
- dashboard changelog;
- website changelog;
- structural fixes in `MainWindow.xaml.cs`;
- clean app and Bootstrapper builds.

Performance work was deferred at that point.

Do not interpret old pending items as automatically still pending.


# 28. PERFORMANCE

UI performance has been a concern historically.

Potential areas to inspect:

- UI thread blocking;
- repeated visual tree updates;
- excessive animations;
- expensive glow rendering;
- WebView2 messaging frequency;
- repeated config writes;
- frequent theme/resource recalculation;
- unnecessary polling;
- repeated API calls.

Measure or trace before performing broad optimization.


# 29. DISCORD RPC

NovaX historically includes Discord Rich Presence support.

Known service:

`DiscordRpcService.cs`

Settings may include:

- client/application ID
- details text
- state text
- art assets
- elapsed timer
- current game/activity

Preserve settings compatibility when modifying RPC.


# 30. SCRIPT HUB

Known service:

`ScriptHubService.cs`

Historically supports:

- local curated scripts;
- remote script search;
- ScriptBlox-related functionality.

Be careful with:

- API changes;
- null/error responses;
- async UI updates;
- malformed remote data;
- encoding.


# 31. AUTO EXECUTE

NovaX includes Auto Execute functionality.

Known historical locations include:

- service logic;
- script directory;
- settings toggle;
- game attach flow.

Do not confuse:

- Auto Inject
- Auto Execute

They may be distinct features and should not share settings unintentionally.


# 32. FASTFLAGS

NovaX historically includes FastFlag management.

Known behavior includes:

- ClientAppSettings synchronization;
- FPS presets;
- performance presets;
- telemetry-related presets;
- lighting-related presets.

Be cautious when changing Roblox paths or version detection logic.


# 33. MULTI INSTANCE

A MultiInstance service historically exists.

Changes here may interact with:

- process lifecycle;
- Roblox process state;
- mutex behavior;
- UI toggles;
- startup behavior.

Do not modify without checking attach/launch flows.


# 34. PROTOCOL HANDLER

NovaX historically has a custom URI protocol:

`novax://`

Known service:

`ProtocolService.cs`

If modifying startup or installer registration:

- preserve URI registration;
- verify quoting;
- verify executable path escaping;
- verify Windows registry behavior.


# 35. WEBVIEW2

WebView2 is a core dependency for Monaco and potentially other embedded web UI.

Do not remove or replace it casually.

When Monaco fails to load, inspect:

- runtime availability;
- navigation path;
- local HTML path;
- WebMessage bridge;
- file permissions;
- initialization timing.


# 36. BUILD PROCEDURE

At minimum, relevant release validation should include:

```powershell
dotnet build NovaX/NovaX.csproj -c Release
dotnet build NovaX.Bootstrapper/NovaX.Bootstrapper.csproj -c Release
```

When preparing final release output, use the existing publish commands/settings
from the project rather than inventing new ones without checking current
configuration.

A successful compilation does not replace runtime UI testing.


# 37. RUNTIME VALIDATION

For UI-affecting work, validate manually when possible:

- application startup;
- Dashboard;
- Settings;
- theme switching;
- language switching;
- Monaco loading;
- tab behavior;
- config persistence;
- glow behavior;
- Bootstrapper update/install flow;
- website/download flow where affected.


# 38. RELEASE CHECKLIST

Before a release:

- ensure working tree is understood;
- build app;
- build Bootstrapper;
- perform relevant runtime tests;
- verify version numbers;
- update changelog;
- publish release binaries;
- create final ZIP;
- calculate SHA-256;
- update `version.json`;
- verify Setup executable;
- verify Bootstrapper installs/updates correctly;
- verify download URLs;
- inspect Git diff;
- ensure no secrets entered Git.


# 39. GIT BASELINE

The v2.3.5 baseline should remain recoverable through Git.

Use commits for focused changes.

Recommended pattern:

- one logical change per commit where practical;
- do not mix release binaries and unrelated source changes;
- tag stable releases;
- keep main in a buildable state when possible.


# 40. DOCUMENTATION PRIORITY

When determining the current state, use this priority:

1. current user instruction;
2. current source code;
3. current Git state;
4. `AGENTS.md`;
5. `PROJECT_CONTEXT.md`;
6. current release metadata;
7. README;
8. historical patch notes.

Historical documentation should help explain why something exists, not override
newer code.


# 41. KNOWN CURRENT BASELINE FACTS

As of v2.3.5:

- NovaX targets .NET 9 / Windows;
- WPF is the desktop UI;
- build target is x64;
- Monaco remains the editor;
- localization remains important;
- the Bootstrapper remains part of the release process;
- website/update metadata remains part of distribution;
- version metadata reports v2.3.5;
- current release notes reference Velocity API migration;
- Administrator elevation behavior was improved;
- Bootstrapper installation logic was improved.


# 42. GOLDEN PRINCIPLE

NovaX has several years/versions of accumulated behavior.

Before replacing anything, determine why it currently exists.

Before removing anything, determine what depends on it.

Before declaring a fix complete, verify that the application still behaves as
expected outside the modified area.