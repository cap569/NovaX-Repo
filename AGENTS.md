# NovaX — Agent Instructions

## Project Status

- Project: NovaX
- Current baseline: v2.3.5
- Main solution: `NovaX.sln`
- Main application: `NovaX/`
- Bootstrapper: `NovaX.Bootstrapper/`
- Website: `website/`
- Current stable Git baseline: v2.3.5

This is an existing, working project.

DO NOT treat NovaX as a greenfield project.
DO NOT rebuild working systems merely because another implementation looks cleaner.

The primary goal is to improve NovaX while preserving existing behavior,
visual identity, architecture, and compatibility.


# 1. CORE DEVELOPMENT RULE

Always follow:

INSPECT → PRESERVE → FIX → POLISH → TEST → VALIDATE

### INSPECT
Before changing code:

- Inspect the relevant files.
- Understand the current implementation.
- Search for related code before creating new systems.
- Identify dependencies between components.
- Check whether the requested functionality already partially exists.

### PRESERVE
Preserve working functionality whenever possible.

Do not unnecessarily rewrite:

- Dashboard
- Settings
- Monaco Editor integration
- Theme system
- Localization system
- Linter
- Bootstrapper
- Existing animations
- Existing UI components
- Existing configuration handling

Prefer small, targeted changes.

### FIX
Fix the root cause of the issue.

Avoid:

- temporary hacks
- duplicate implementations
- unnecessary fallback systems
- hardcoded values when an existing system already handles them
- replacing entire components to fix one bug

### POLISH
After the functional fix:

- check UI consistency
- check animations
- check spacing
- check localization
- check theme compatibility
- remove debugging artifacts
- remove dead code introduced by the change

### TEST
Test affected functionality.

When applicable:

- build the solution
- inspect compiler errors/warnings
- test relevant UI states
- test configuration persistence
- test localization
- test theme switching
- test application startup
- test Bootstrapper behavior

### VALIDATE
Before declaring the task complete:

- review the diff
- verify unrelated functionality was not modified
- verify no regression was introduced
- verify version information when preparing releases
- verify no generated/build artifacts were accidentally added to Git


# 2. DO NOT REWRITE WORKING SYSTEMS

A previous implementation being "simpler" or "cleaner" is NOT sufficient
reason to replace an existing NovaX system.

Before performing a large refactor, determine whether the requested task can
be solved with a targeted modification.

Large architectural changes require a clear technical reason.

If uncertain, preserve the existing implementation.


# 3. UI / UX

NovaX already has an established visual identity.

Preserve it.

Do not redesign screens unless explicitly requested.

Pay special attention to:

- Dashboard
- Settings
- editor area
- navigation
- cards
- buttons
- toggles
- sliders
- glow effects
- hover states
- transitions
- theme behavior

Animations should feel smooth and intentional.

Avoid effects appearing instantly when they are expected to transition.

Do not introduce excessive animations or visual effects.


# 4. GLOW / VISUAL EFFECTS

Glow behavior has previously required fixes.

When modifying glow-related code:

- inspect existing implementation first
- avoid persistent glow when the element is inactive
- respect animations/transitions
- verify hover/active/inactive states
- verify theme compatibility
- avoid duplicated glow layers

Do not globally rewrite the glow system to fix a local issue.


# 5. MONACO EDITOR

The Monaco Editor integration is an important existing component.

DO NOT replace Monaco.

When changing editor behavior, preserve:

- editor initialization
- syntax highlighting
- Luau/Lua support
- themes
- editor settings
- tab behavior
- existing configuration
- existing linter integration

If syntax highlighting is incorrect, fix language/tokenization/theme behavior
instead of replacing the editor.


# 6. LUAU / LINTER

NovaX contains Luau/Lua-related editor functionality.

When modifying it:

- preserve existing syntax highlighting
- preserve diagnostics/linter behavior
- avoid incorrectly treating valid Luau syntax as errors
- avoid disabling diagnostics globally just to hide false positives

Prefer fixing the specific parser/tokenizer/linter issue.


# 7. LOCALIZATION

NovaX supports localization.

When adding or changing user-facing text:

- search for the localization system first
- do not hardcode user-facing strings when a localization entry should exist
- update supported languages where applicable
- verify PT-BR strings
- verify English strings
- check for missing localization keys

Be especially careful with encoding.

Avoid:

- mojibake
- double UTF-8 encoding
- corrupted Portuguese characters
- broken accents

Examples of characters that must remain correct:

á à â ã é ê í ó ô õ ú ç Á É Í Ó Ú Ç


# 8. SETTINGS / CONFIGURATION

Preserve existing settings behavior and configuration compatibility.

Before adding a new setting:

1. inspect how current settings are stored
2. reuse the existing configuration system
3. provide a sensible default
4. verify persistence after restart

Do not silently change defaults of existing settings unless requested.

Historically important behavior:

- Auto Inject should default to OFF unless current project requirements
  explicitly specify otherwise.


# 9. BOOTSTRAPPER

Bootstrapper project:

`NovaX.Bootstrapper/`

Treat Bootstrapper changes as potentially release-critical.

Preserve the established update/install workflow.

Important concepts from previous development include:

- canonical application files under AppData/bin
- synchronization/update behavior
- preservation of user configuration
- preservation of tabs/config where currently implemented
- version verification
- package/build fallback behavior where currently implemented
- integrity/hash verification where currently implemented
- launching `NovaX.exe`

Do not change paths or update semantics without inspecting the current
implementation.

Never delete user configuration as part of a normal update unless explicitly
required.


# 10. WEBSITE

Website project:

`website/`

Keep website changes isolated from desktop application changes whenever
possible.

For download/update systems:

- preserve validation
- preserve path safety
- preserve token validation
- preserve allowlists
- preserve anti-path-traversal protections
- do not weaken security to simplify development

Previous security work may include concepts such as:

- HMAC-SHA256
- nonce validation
- timing-safe comparison
- download type allowlists
- protection against direct/invalid downloads
- path traversal protection

Inspect the current implementation before assuming these mechanisms still
work exactly as previously documented.


# 11. SECURITY

Never intentionally weaken an existing security check merely to make a
feature work.

Do not:

- expose secrets
- commit tokens
- commit API keys
- commit credentials
- log sensitive tokens
- remove validation without replacement
- bypass integrity checks as a permanent fix

If secrets are found in tracked files, report them before proceeding.


# 12. GIT

Git is the source of truth for change history.

Before large changes:

- inspect `git status`
- understand the current baseline

Keep changes focused.

Do not include unrelated files in a task.

Never commit:

- temporary files
- debug dumps
- unnecessary binaries
- generated build directories
- credentials
- secrets

Check `.gitignore` before adding generated files.


# 13. VERSIONING

Current baseline:

`v2.3.5`

Do NOT downgrade version numbers.

Do not automatically increment the version for ordinary development fixes
unless the task is explicitly preparing a new release.

When preparing a release, check all locations containing version information
and keep them consistent.


# 14. RELEASES

For a release task:

1. inspect current Git state
2. determine target version
3. implement requested changes
4. build
5. resolve relevant build errors
6. test affected functionality
7. review diff
8. update version references
9. update changelog/release notes when applicable
10. verify generated release files
11. verify Git does not contain unintended build artifacts

Never claim a release is ready if the build failed.


# 15. BUILD ARTIFACTS

Directories with names such as:

- `publish`
- `publish_temp`
- `NovaX_Publish`
- `Bootstrapper_Publish`
- `boot_publish_*`

may contain generated output.

Do not assume they belong in source control.

Inspect `.gitignore` and repository history before tracking them.


# 16. EXISTING PROJECT DOCUMENTATION

Before working on related systems, inspect relevant documentation in the
repository, including when applicable:

- `README.md`
- `PATCH_V2_2_PROGRESS.md`
- `PATCH_V2_2_1_PROGRESS.md`
- `GATEWAY_SECURITY_PROGRESS.md`

These files contain historical context.

However:

CURRENT SOURCE CODE + CURRENT GIT STATE + CURRENT USER REQUEST

take precedence over old progress documents.

Do not revert newer behavior merely because an older progress document
describes something differently.


# 17. DEBUGGING

When debugging:

1. reproduce or understand the failure
2. identify the responsible component
3. inspect relevant code paths
4. determine root cause
5. apply the smallest reliable fix
6. build/test
7. inspect for regression

Do not make random changes until the symptom disappears.

Do not suppress exceptions globally.

Do not remove error handling simply to make errors invisible.


# 18. PERFORMANCE

NovaX has previously had UI/performance concerns.

When working on performance:

- measure/identify likely bottlenecks first
- avoid unnecessary UI refreshes
- avoid unnecessary allocations in hot paths
- avoid repeated expensive operations
- avoid blocking the UI thread
- inspect animations/effects if UI responsiveness is affected

Do not sacrifice important functionality for tiny theoretical optimizations.


# 19. AGENT BEHAVIOR

Agents working on NovaX must:

- read before editing
- search before creating
- preserve before replacing
- explain major architectural changes
- keep changes scoped to the request
- build/test when possible
- report what was changed
- report what was tested
- report remaining known issues

Agents must NOT assume permission to perform unrelated cleanup.


# 20. BEFORE MODIFYING MULTIPLE SYSTEMS

If a task would require broad changes across unrelated systems, first produce
a short implementation plan.

Example:

1. Files/components affected
2. Existing behavior
3. Proposed modifications
4. Risks
5. Validation/build procedure

Then proceed with focused implementation.


# 21. COMPLETION FORMAT

At the end of a substantial task, provide:

## Changed
Brief list of actual changes.

## Preserved
Important existing systems intentionally left intact.

## Validation
Build/tests/checks performed.

## Remaining
Known issues, untested areas, or follow-up work.

Do not say "fully fixed", "production ready", or equivalent unless validation
supports that claim.


# 22. PRIORITY ORDER

When instructions conflict, use:

1. Explicit current user request
2. Safety/security requirements
3. This `AGENTS.md`
4. Current source code and architecture
5. Current repository documentation
6. Historical progress notes

When uncertain, ASK or preserve the current behavior instead of guessing.


# NovaX Golden Rule

Understand the existing implementation before touching it.

A successful NovaX update should make the requested functionality better
without making unrelated functionality different.