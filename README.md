<div align="center">

# 🚀 NovaX V2.4.0 — Roblox Luau Executor Suite

**A next-generation, ultra-lightweight, and high-performance Roblox script execution suite built with WPF (.NET 9), Monaco Editor, Discord RPC 2.0, Anti-Bypass Web Gateway, and standalone Bootstrapper.**

[![.NET 9.0](https://img.shields.io/badge/.NET-9.0_Windows-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Version](https://img.shields.io/badge/Version-v2.4.0_Release-00c853?style=for-the-badge)](https://getnovaxv2.vercel.app)
[![License](https://img.shields.io/badge/License-Proprietary_%2F_Closed_Source-red?style=for-the-badge)](#-license--terms)
[![UI: WPF](https://img.shields.io/badge/UI-WPF_XAML-0078D4?style=for-the-badge&logo=windows&logoColor=white)](https://learn.microsoft.com/visualstudio/designers/getting-started-with-wpf)
[![Monaco Editor](https://img.shields.io/badge/Editor-Monaco_Luau-007ACC?style=for-the-badge&logo=visualstudiocode&logoColor=white)](https://microsoft.github.io/monaco-editor/)
[![Discord RPC](https://img.shields.io/badge/Discord_RPC-Active_2.0-5865F2?style=for-the-badge&logo=discord&logoColor=white)](https://discord.com)
[![UNC Score](https://img.shields.io/badge/UNC_Compatibility-90.4%25-00c853?style=for-the-badge)](https://github.com/)

[🌐 Official Website](https://getnovaxv2.vercel.app) • [💬 Discord](https://discord.com/users/1401784659452493844) • [⬇️ Download](https://linkvertise.com/7112555/TNk09WKFUKsr?o=sharing)

</div>

---

## 🌟 What's New in v2.4.0

- ⚡ **Velocity API Migration:** Updated the execution provider for the v2.3.5 release.
- 🛡️ **Administrator Elevation:** Added automatic Administrator elevation through the application manifest.
- 🔄 **Provider State Handling:** Improved runtime provider state handling and general stability.
- 📦 **Bootstrapper Improvements:** Improved installation and update logic.
- 🧩 **Editor & UI Foundation Preserved:** Monaco/Luau, localization, themes, settings, glow system, and the existing NovaX visual identity remain part of the current project.

---

## 📁 Project Architecture

```
NovaX_Executor/
├── NovaX/                          # Main Desktop Executor (WPF / C# / .NET 9)
│   ├── Assets/                     # Vector icons and brand logos
│   │   ├── app.ico
│   │   ├── novax_logo.png
│   │   └── novax_logo_transparent.png
│   ├── Lib/                        # Native execution binaries
│   │   └── QuorumAPI.dll           # Legacy/runtime dependency; inspect current provider integration before modifying
│   ├── Monaco/                     # Local Monaco Editor engine (HTML/JS)
│   │   └── editor.html             # Monaco Luau instance
│   ├── Models/                     # Data schemas & settings models
│   │   ├── AutoExecItemModel.cs
│   │   ├── FastFlagModel.cs
│   │   ├── LauncherItemModel.cs
│   │   ├── LogItemModel.cs
│   │   ├── ScriptItemModel.cs
│   │   ├── SettingsModel.cs        # Persistent config with Discord RPC schema
│   │   ├── TabItemModel.cs
│   │   └── WorkspaceItemModel.cs
│   ├── Scripts/                    # Built-in local script repository
│   │   └── AutoExecute/            # Auto-injected scripts
│   ├── Services/                   # Application services
│   │   ├── AutoExecService.cs      # Auto-execution watcher & runner
│   │   ├── ConfigService.cs        # JSON settings manager
│   │   ├── DiscordRpcService.cs    # Discord IPC Named Pipe engine
│   │   ├── FastFlagService.cs      # Roblox FastFlag injector
│   │   ├── InjectionService.cs     # Memory injection & execution controller
│   │   ├── LocalizationService.cs  # Tri-lingual i18n engine (EN / ES / PT-BR)
│   │   ├── LogService.cs           # Centralized terminal stream
│   │   ├── MultiInstanceService.cs # Multi-client Mutex unlocker
│   │   ├── ProtocolService.cs      # novax:// Windows URI handler
│   │   ├── RobloxManagerService.cs # Client version detection & launcher
│   │   ├── ScriptHubService.cs     # ScriptBlox Online API & local repository
│   │   └── ThemeService.cs         # Dynamic XAML palette generator
│   ├── App.xaml / App.xaml.cs      # Lifecycle & exception handling
│   ├── MainWindow.xaml / .cs       # Main UI, tabs, navigation & WebView2 bridge
│   └── NovaX.csproj                # .NET 9 project configuration
│
├── NovaX.Bootstrapper/             # Standalone Installer & Updater
│   ├── Assets/                     # Embedded NovaX_Latest.zip payload
│   ├── Services/
│   │   ├── BootstrapperService.cs  # Extraction, verification & auto-launch
│   │   └── BootstrapperLocalizationService.cs # Multi-lingual bootstrapper strings
│   ├── MainWindow.xaml / .cs       # Neon progress UI & notice view
│   └── NovaX.Bootstrapper.csproj   # Single-file lightweight publisher
│
├── website/                        # Modern Landing Portal & API
│   ├── api/                        # Serverless backend functions
│   │   ├── download.js             # Token-authenticated download streamer
│   │   └── token.js                # HMAC-SHA256 token signer
│   ├── downloads/                  # Distribution binaries (Setup & Zip)
│   │   ├── NovaX_Setup.exe         # Standalone installer
│   │   └── NovaX_Latest.zip        # Portable release package
│   ├── index.html                  # Official landing page & changelogs
│   ├── download.html               # Anti-Bypass Linkvertise gateway
│   ├── novaxweb.html               # Web-based script studio
│   ├── middleware.js               # Vercel Edge anti-bypass router
│   ├── version.json                # Live update endpoint
│   └── vercel.json                 # Security headers & serverless routing
│
├── NovaX.sln                       # Visual Studio Solution
└── README.md
```

---

## 🖥️ Core Executor Features

### ⚡ Monaco Luau Editor (OLED Black & Themes)
- **Full Luau Syntax Highlighting** with comprehensive Roblox globals (`game:GetService`, `getgenv()`, `hookmetamethod`, `task.spawn`, etc.).
- **Real-Time AST Syntax Linter**: Instant inline red markers for missing brackets, typos, and unclosed strings.
- **Dynamic Multi-Tab System**: Horizontal mouse-wheel tab scrolling, auto-resizing script headers, and instant tab persistence.
- **Developer Suite**: Minimap toggle, word wrap, code folding, bracket pair colorization, line numbers, and font slider (11px–24px).

### 🎮 Discord Rich Presence 2.0
- **Official Bot Integration:** Connects seamlessly to Discord IPC (`\\.\pipe\discord-ipc-0` through `9`).
- **Live Status:** Displays *"Playing NovaX V2"*, elapsed session timer, script activity, and transparent logo.
- **Active Game Detection:** Automatically discovers and displays the active Roblox experience.
- **Full In-App Customization:** Customize details, state text, client IDs, and art asset keys directly from Settings.

### 🚩 FastFlag Engine & Optimizations
- Visual FastFlag manager with automated `ClientAppSettings.json` synchronization across all Roblox versions.
- **1-Click Presets**: FPS Unlock (60, 144, 240, 360, Unlimited), Potato Mode (Max FPS), Telemetry/Analytics Blocker, and Future Lighting (Phase 3).

### 📜 Script Hub & ScriptBlox Cloud
- **20+ Curated Scripts**: *Infinite Yield FE, Dex Explorer V4, SimpleSpy V2.2, UNC Check, Universal ESP, Fly GUI, Hydroxide*, and popular game hubs (*Blox Fruits, Rivals, Fisch, Blade Ball, MM2, Doors*).
- **ScriptBlox Online API**: Live real-time search across thousands of community scripts with 1-click execution.

### 🔄 Auto-Execute & Workspace Manager
- Built-in workspace drawer with instant file search, folder creation, script editing, and deletion.
- Auto-Execute watcher executes scripts inside `workspace/autoexec/` on every game attach.

### 🌍 Multi-Language Localization
Switch between **3 native languages** instantly:
- 🇺🇸 **English**
- 🇪🇸 **Español**
- 🇧🇷 **Português (Brasil)**

---

## 🔒 Security & Anti-Bypass Gateway

The NovaX distribution website (`getnovaxv2.vercel.app`) implements a robust, multi-tier security gateway:

1. **Vercel Edge Middleware:** Intercepts direct requests to `NovaX_Setup.exe` and redirects unauthenticated traffic to the Linkvertise checkpoint.
2. **HMAC-SHA256 Signed Tokens:** Generates time-limited, single-use download tokens upon Linkvertise completion.
3. **Protected Streaming:** Downloads are delivered through secure serverless streaming (`/api/download?token=...`).

---

## ⬇️ Official Download

| Package | Release | Description | Link |
|---|---|---|---|
| **NovaX Setup (Bootstrapper)** | **Current release** | Standalone installer with auto-update | [Download Installer](https://linkvertise.com/7112555/TNk09WKFUKsr?o=sharing) |
| **NovaX Latest (Portable Zip)** | **Current release** | Full portable binary package | [Direct Release](https://getnovaxv2.vercel.app) |

---

## ⚡ Installation & Quick Start
 
1. **Download:** Grab the official `NovaX_Setup.exe` from the [Download Portal](https://linkvertise.com/7112555/TNk09WKFUKsr?o=sharing).
2. **Install:** Run `NovaX_Setup.exe`. The bootstrapper will automatically verify your environment (WebView2 & .NET runtimes), unpack the required binaries, and launch the executor.
3. **Execute:** Launch Roblox, click **Attach** in NovaX, and start running your favourite Luau scripts from the Editor or the Script Hub!
 
---
 
## 📜 License & Terms
 
NovaX is **proprietary, closed-source software**. 
- All rights are reserved by the **NovaX Team**.
- Unauthorized decompilation, reverse engineering, redistribution of binary assets, or commercial resale without explicit permission is strictly prohibited.

---

## 👥 Credits & Community

- **Lead Developer**: `jwzzk`
- **UI/UX & Engine Integration**: `NovaX Team`
- **Discord Bot**: `NovaX V2 (#1541885330506911784)`

🔗 **Official Links**:
- 🌐 [Official Website](https://getnovaxv2.vercel.app)
- 💬 [Discord Community](https://discord.com/users/1401784659452493844)
- ⬇️ [Download Portal](https://linkvertise.com/7112555/TNk09WKFUKsr?o=sharing)

---

<div align="center">
  <sub>Engineered with 💙 for high-performance Luau execution and Roblox development.</sub>
</div>
