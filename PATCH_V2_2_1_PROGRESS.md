# NovaX v2.2.1 — Final Hotfix Progress

## Session Status
[IN PROGRESS — ACCOUNT 5 BUILD FINALIZATION]

## Known State
- Previous checkpoint became stale.
- Structural issues in `MainWindow.xaml.cs` and preprocessor regions were repaired.
- Glow Intensity implementation completed (Pass A: Dynamic Blur & Opacity scaling in MainWindow.xaml / MainWindow.xaml.cs).
- Language switching & normalization completed (Pass B: Spanish/Portuguese/English case normalization and dictionary switching).
- v2.2.x localization completed (Pass C: Monaco font family, minimap, word wrap, glow intensity levels Subtle/Normal/Intense, custom hex in EN, PT-BR, ES).
- Auto Inject default OFF completed (Pass D: SettingsModel.cs default false, MainWindow.xaml IsChecked=False).
- Version 2.2.1 bumped across projects and metadata (Pass E: NovaX.csproj 2.2.1, LocalizationService badge 2.2.1, MainWindow.xaml title badge 2.2.1, website/index.html 2.2.1).
- NovaX changelog v2.2.1 added to Dashboard (Pass F: EN, ES, PT-BR dictionaries and XAML 5th bullet).
- Website changelog v2.2.1 added to website/index.html (Pass G: Dedicated v2.2.1 card + previous v2.2.0 preserved).
- Builds: Removing duplicate snippet in `MainWindow.xaml.cs` to achieve clean 0 errors compilation.

## Task Status Matrix
- [IMPLEMENTED — USER RUNTIME TEST REQUIRED] Glow Intensity (Pass A)
- [IMPLEMENTED — USER RUNTIME TEST REQUIRED] Language switching (Pass B)
- [IMPLEMENTED — USER RUNTIME TEST REQUIRED] v2.2.x localization (Pass C)
- [DONE] Auto Inject default OFF & dedicated toggle handler (Pass D)
- [IMPLEMENTED — USER RUNTIME TEST REQUIRED] Version 2.2.1 (Pass E)
- [IMPLEMENTED — USER RUNTIME TEST REQUIRED] NovaX changelog (Pass F)
- [IMPLEMENTED — USER RUNTIME TEST REQUIRED] Website changelog (Pass G)
- [DONE] NovaX Release build — 0 errors (Pass H)
- [DONE] Bootstrapper Release build — 0 errors (Pass H)
- [PENDING] UI Performance — deferred to dedicated session

## Build Fixes
- Removed duplicate `ChkMinimap_Changed` & `ChkMultiInstance_Changed` definitions from `MainWindow.xaml.cs`.
- NovaX Release: 0 errors.
- Bootstrapper Release: 0 errors.

## Modified Files
- `NovaX/MainWindow.xaml`
- `NovaX/MainWindow.xaml.cs`
- `NovaX/NovaX.csproj`
- `NovaX/Models/SettingsModel.cs`
- `NovaX/Services/LocalizationService.cs`
- `NovaX.Bootstrapper/MainWindow.xaml`
- `NovaX.Bootstrapper/MainWindow.xaml.cs`
- `NovaX.Bootstrapper/NovaX.Bootstrapper.csproj`
- `NovaX.Bootstrapper/Services/BootstrapperService.cs`
- `NovaX.Bootstrapper/Services/BootstrapperLocalizationService.cs`
- `website/index.html`
- `website/download.html`
- `website/novaxweb.html`
- `website/novaxweb.js`
- `website/script.js`
- `website/version.json`
- `website/downloads/NovaX_Latest.zip` (Re-packaged with v2.2.1 release binaries)
- `website/downloads/NovaX_Setup.exe` (Re-compiled single-file Bootstrapper v2.2.1)
- `PATCH_V2_2_1_PROGRESS.md`

## Next Action
User runtime validation of v2.2.1.
Performance remains deferred to a dedicated session.
