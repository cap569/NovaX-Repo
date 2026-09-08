<div align="center">

# ðŸš€ NovaX V2.2.1 â€” Roblox Luau Executor Suite

**A next-generation, ultra-lightweight, and high-performance Roblox script execution suite built with WPF (.NET 9), Monaco Editor, Discord RPC 2.0, Anti-Bypass Web Gateway, and standalone Bootstrapper.**

[![.NET 9.0](https://img.shields.io/badge/.NET-9.0_Windows-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Version](https://img.shields.io/badge/Version-v2.2.1_Release-00c853?style=for-the-badge)](https://getnovaxv2.vercel.app)
[![License](https://img.shields.io/badge/License-Proprietary_%2F_Closed_Source-red?style=for-the-badge)](#-license--terms)
[![UI: WPF](https://img.shields.io/badge/UI-WPF_XAML-0078D4?style=for-the-badge&logo=windows&logoColor=white)](https://learn.microsoft.com/visualstudio/designers/getting-started-with-wpf)
[![Monaco Editor](https://img.shields.io/badge/Editor-Monaco_Luau-007ACC?style=for-the-badge&logo=visualstudiocode&logoColor=white)](https://microsoft.github.io/monaco-editor/)
[![Discord RPC](https://img.shields.io/badge/Discord_RPC-Active_2.0-5865F2?style=for-the-badge&logo=discord&logoColor=white)](https://discord.com)
[![UNC Score](https://img.shields.io/badge/UNC_Compatibility-90.4%25-00c853?style=for-the-badge)](https://github.com/)

[ðŸŒ Official Website](https://getnovaxv2.vercel.app) â€¢ [ðŸ’¬ Discord](https://discord.com/users/1401784659452493844) â€¢ [â¬‡ï¸ Download](https://linkvertise.com/7112555/TNk09WKFUKsr?o=sharing)

</div>

---

## ðŸŒŸ What's New in v2.2.1

- ðŸ’¡ **Neon Glow Dynamic Intensity Scaling:** Restored real-time blur radius and opacity scaling across all themes (`Subtle`, `Normal`, `Intense`).
- ðŸŒ **Tri-Lingual Synchronization:** Canonical normalization (`en`, `es`, `pt-BR`) with instant resource dictionary swapping across the UI without restarting.
- ðŸ”¤ **Complete Monaco v2.2.x Localization:** Added complete dictionary keys for Font Family, Minimap, Word Wrap, Glow Intensity, and Custom Hex in EN, ES, and PT-BR.
- âš™ï¸ **Default Settings Safety:** `AutoInject` now defaults to `false` (disabled) out-of-the-box for enhanced startup safety.
- ðŸ“‹ **Integrated v2.2.1 Changelog:** Updated in-app Dashboard and official Web Portal changelogs with hotfix release details.
- âš¡ **Streamlined Bootstrapper & Binaries:** Updated `NovaX_Setup.exe` (8.2 MB) and `NovaX_Latest.zip` (7.2 MB) packages.

---

## ðŸ“ Project Architecture

```
NovaX_Executor/
â”œâ”€â”€ NovaX/                          # Main Desktop Executor (WPF / C# / .NET 9)
â”‚   â”œâ”€â”€ Assets/                     # Vector icons and brand logos
â”‚   â”‚   â”œâ”€â”€ app.ico
â”‚   â”‚   â”œâ”€â”€ novax_logo.png
â”‚   â”‚   â””â”€â”€ novax_logo_transparent.png
â”‚   â”œâ”€â”€ Lib/                        # Native execution binaries
â”‚   â”‚   â””â”€â”€ QuorumAPI.dll           # Latest Quorum execution backend
â”‚   â”œâ”€â”€ Monaco/                     # Local Monaco Editor engine (HTML/JS)
â”‚   â”‚   â””â”€â”€ editor.html             # Monaco Luau instance
â”‚   â”œâ”€â”€ Models/                     # Data schemas & settings models
â”‚   â”‚   â”œâ”€â”€ AutoExecItemModel.cs
â”‚   â”‚   â”œâ”€â”€ FastFlagModel.cs
â”‚   â”‚   â”œâ”€â”€ LauncherItemModel.cs
â”‚   â”‚   â”œâ”€â”€ LogItemModel.cs
â”‚   â”‚   â”œâ”€â”€ ScriptItemModel.cs
â”‚   â”‚   â”œâ”€â”€ SettingsModel.cs        # Persistent config with Discord RPC schema
â”‚   â”‚   â”œâ”€â”€ TabItemModel.cs
â”‚   â”‚   â””â”€â”€ WorkspaceItemModel.cs
â”‚   â”œâ”€â”€ Scripts/                    # Built-in local script repository
â”‚   â”‚   â””â”€â”€ AutoExecute/            # Auto-injected scripts
â”‚   â”œâ”€â”€ Services/                   # Application services
â”‚   â”‚   â”œâ”€â”€ AutoExecService.cs      # Auto-execution watcher & runner
â”‚   â”‚   â”œâ”€â”€ ConfigService.cs        # JSON settings manager
â”‚   â”‚   â”œâ”€â”€ DiscordRpcService.cs    # Discord IPC Named Pipe engine
â”‚   â”‚   â”œâ”€â”€ FastFlagService.cs      # Roblox FastFlag injector
â”‚   â”‚   â”œâ”€â”€ InjectionService.cs     # Memory injection & execution controller
â”‚   â”‚   â”œâ”€â”€ LocalizationService.cs  # Tri-lingual i18n engine (EN / ES / PT-BR)
â”‚   â”‚   â”œâ”€â”€ LogService.cs           # Centralized terminal stream
â”‚   â”‚   â”œâ”€â”€ MultiInstanceService.cs # Multi-client Mutex unlocker
â”‚   â”‚   â”œâ”€â”€ ProtocolService.cs      # novax:// Windows URI handler
â”‚   â”‚   â”œâ”€â”€ RobloxManagerService.cs # Client version detection & launcher
â”‚   â”‚   â”œâ”€â”€ ScriptHubService.cs     # ScriptBlox Online API & local repository
â”‚   â”‚   â””â”€â”€ ThemeService.cs         # Dynamic XAML palette generator
â”‚   â”œâ”€â”€ App.xaml / App.xaml.cs      # Lifecycle & exception handling
â”‚   â”œâ”€â”€ MainWindow.xaml / .cs       # Main UI, tabs, navigation & WebView2 bridge
â”‚   â””â”€â”€ NovaX.csproj                # .NET 9 project configuration
â”‚
â”œâ”€â”€ NovaX.Bootstrapper/             # Standalone Installer & Updater
â”‚   â”œâ”€â”€ Assets/                     # Embedded NovaX_Latest.zip payload
â”‚   â”œâ”€â”€ Services/
â”‚   â”‚   â”œâ”€â”€ BootstrapperService.cs  # Extraction, verification & auto-launch
â”‚   â”‚   â””â”€â”€ BootstrapperLocalizationService.cs # Multi-lingual bootstrapper strings
â”‚   â”œâ”€â”€ MainWindow.xaml / .cs       # Neon progress UI & notice view
â”‚   â””â”€â”€ NovaX.Bootstrapper.csproj   # Single-file lightweight publisher
â”‚
â”œâ”€â”€ website/                        # Modern Landing Portal & API
â”‚   â”œâ”€â”€ api/                        # Serverless backend functions
â”‚   â”‚   â”œâ”€â”€ download.js             # Token-authenticated download streamer
â”‚   â”‚   â””â”€â”€ token.js                # HMAC-SHA256 token signer
â”‚   â”œâ”€â”€ downloads/                  # Distribution binaries (Setup & Zip)
â”‚   â”‚   â”œâ”€â”€ NovaX_Setup.exe         # Standalone installer (8.2 MB)
â”‚   â”‚   â””â”€â”€ NovaX_Latest.zip        # Portable release package (7.2 MB)
â”‚   â”œâ”€â”€ index.html                  # Official landing page & changelogs
â”‚   â”œâ”€â”€ download.html               # Anti-Bypass Linkvertise gateway
â”‚   â”œâ”€â”€ novaxweb.html               # Web-based script studio
â”‚   â”œâ”€â”€ middleware.js               # Vercel Edge anti-bypass router
â”‚   â”œâ”€â”€ version.json                # Live update endpoint
â”‚   â””â”€â”€ vercel.json                 # Security headers & serverless routing
â”‚
â”œâ”€â”€ NovaX.sln                       # Visual Studio Solution
â””â”€â”€ README.md
```

---

## ðŸ–¥ï¸ Core Executor Features

### âš¡ Monaco Luau Editor (OLED Black & Themes)
- **Full Luau Syntax Highlighting** with comprehensive Roblox globals (`game:GetService`, `getgenv()`, `hookmetamethod`, `task.spawn`, etc.).
- **Real-Time AST Syntax Linter**: Instant inline red markers for missing brackets, typos, and unclosed strings.
- **Dynamic Multi-Tab System**: Horizontal mouse-wheel tab scrolling, auto-resizing script headers, and instant tab persistence.
- **Developer Suite**: Minimap toggle, word wrap, code folding, bracket pair colorization, line numbers, and font slider (11pxâ€“24px).

### ðŸŽ® Discord Rich Presence 2.0
- **Official Bot Integration:** Connects seamlessly to Discord IPC (`\\.\pipe\discord-ipc-0` through `9`).
- **Live Status:** Displays *"Playing NovaX V2"*, elapsed session timer, script activity, and transparent logo.
- **Active Game Detection:** Automatically discovers and displays the active Roblox experience.
- **Full In-App Customization:** Customize details, state text, client IDs, and art asset keys directly from Settings.

### ðŸš© FastFlag Engine & Optimizations
- Visual FastFlag manager with automated `ClientAppSettings.json` synchronization across all Roblox versions.
- **1-Click Presets**: FPS Unlock (60, 144, 240, 360, Unlimited), Potato Mode (Max FPS), Telemetry/Analytics Blocker, and Future Lighting (Phase 3).

### ðŸ“œ Script Hub & ScriptBlox Cloud
- **20+ Curated Scripts**: *Infinite Yield FE, Dex Explorer V4, SimpleSpy V2.2, UNC Check, Universal ESP, Fly GUI, Hydroxide*, and popular game hubs (*Blox Fruits, Rivals, Fisch, Blade Ball, MM2, Doors*).
- **ScriptBlox Online API**: Live real-time search across thousands of community scripts with 1-click execution.

### ðŸ”„ Auto-Execute & Workspace Manager
- Built-in workspace drawer with instant file search, folder creation, script editing, and deletion.
- Auto-Execute watcher executes scripts inside `workspace/autoexec/` on every game attach.

### ðŸŒ Multi-Language Localization
Switch between **3 native languages** instantly:
- ðŸ‡ºðŸ‡¸ **English**
- ðŸ‡ªðŸ‡¸ **EspaÃ±ol**
- ðŸ‡§ðŸ‡· **PortuguÃªs (Brasil)**

---

## ðŸ”’ Security & Anti-Bypass Gateway

The NovaX distribution website (`getnovaxv2.vercel.app`) implements a robust, multi-tier security gateway:

1. **Vercel Edge Middleware:** Intercepts direct requests to `NovaX_Setup.exe` and redirects unauthenticated traffic to the Linkvertise checkpoint.
2. **HMAC-SHA256 Signed Tokens:** Generates time-limited, single-use download tokens upon Linkvertise completion.
3. **Protected Streaming:** Downloads are delivered through secure serverless streaming (`/api/download?token=...`).

---

## â¬‡ï¸ Official Download

| Package | Size | Description | Link |
|---|---|---|---|
| **NovaX Setup (Bootstrapper)** | **`8.20 MB`** | Standalone installer with auto-update | [Download Installer](https://linkvertise.com/7112555/TNk09WKFUKsr?o=sharing) |
| **NovaX Latest (Portable Zip)** | **`7.20 MB`** | Full portable binary package | [Direct Release](https://getnovaxv2.vercel.app) |

---

## âš¡ Installation & Quick Start
 
1. **Download:** Grab the official `NovaX_Setup.exe` from the [Download Portal](https://linkvertise.com/7112555/TNk09WKFUKsr?o=sharing).
2. **Install:** Run `NovaX_Setup.exe`. The bootstrapper will automatically verify your environment (WebView2 & .NET runtimes), unpack the required binaries, and launch the executor.
3. **Execute:** Launch Roblox, click **Attach** in NovaX, and start running your favourite Luau scripts from the Editor or the Script Hub!
 
---
 
## ðŸ“œ License & Terms
 
NovaX is **proprietary, closed-source software**. 
- All rights are reserved by the **NovaX Team**.
- Unauthorized decompilation, reverse engineering, redistribution of binary assets, or commercial resale without explicit permission is strictly prohibited.

---

## ðŸ‘¥ Credits & Community

- **Lead Developer**: `jwzzk`
- **UI/UX & Engine Integration**: `NovaX Team`
- **Discord Bot**: `NovaX V2 (#1541885330506911784)`

ðŸ”— **Official Links**:
- ðŸŒ [Official Website](https://getnovaxv2.vercel.app)
- ðŸ’¬ [Discord Community](https://discord.com/users/1401784659452493844)
- â¬‡ï¸ [Download Portal](https://linkvertise.com/7112555/TNk09WKFUKsr?o=sharing)

---

<div align="center">
  <sub>Engineered with ðŸ’™ for high-performance Luau execution and Roblox development.</sub>
</div>