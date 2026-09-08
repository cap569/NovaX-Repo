<div align="center">

# 🚀 NovaX V2 — Roblox Luau Executor UI

**A next-generation, high-performance, and ultra-sleek Roblox script execution interface built with WPF (.NET 9) and Monaco Editor.**

[![.NET 9.0](https://img.shields.io/badge/.NET-9.0_Windows-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Language: C#](https://img.shields.io/badge/C%23-13.0-239120?style=for-the-badge&logo=csharp&logoColor=white)](https://docs.microsoft.com/dotnet/csharp/)
[![UI: WPF](https://img.shields.io/badge/UI-WPF_XAML-0078D4?style=for-the-badge&logo=windows&logoColor=white)](https://learn.microsoft.com/visualstudio/designers/getting-started-with-wpf)
[![Monaco Editor](https://img.shields.io/badge/Editor-Monaco_Luau-007ACC?style=for-the-badge&logo=visualstudiocode&logoColor=white)](https://microsoft.github.io/monaco-editor/)
[![UNC Score](https://img.shields.io/badge/UNC_Compatibility-99%25-00c853?style=for-the-badge)](https://github.com/)
[![Status](https://img.shields.io/badge/Status-Working_%E2%9C%93-4ade80?style=for-the-badge)](#)

[Official Website](https://getnovaxv2.vercel.app) • [Discord Server](https://discord.gg/) • [Changelog](#-key-features--highlights)

</div>

---

## 🌟 Overview

**NovaX V2** is a Roblox script execution client designed from the ground up to provide seamless performance, modern glassmorphism aesthetics, and maximum stability. Built on Microsoft's latest **.NET 9 (WPF)** runtime and powered by a local **Monaco Editor** engine with Luau syntax support, NovaX sets a new standard for Roblox utility software.

---

## 🎨 Key Features & Highlights

### ⚡ Monaco Luau Editor (Local Engine)
- **High-Performance Luau Highlighting**: Built-in syntax coloring, auto-completion, and method definitions for Roblox global functions (`game:GetService`, `workspace`, `getgenv()`, `hookmetamethod`, `task.spawn`, etc.).
- **Dynamic Multi-Tab System**: Create, switch, and close unlimited script tabs with instant state persistence and auto-saving.
- **Developer Features**: Real-time minimap toggle, line numbering, customizable font size (11px – 24px), code folding, and bracket matching.

### 🌐 Real-Time Multi-Language Localization
Switch between **3 native languages** on the fly without restarting the application:
- 🇺🇸 **English** (Default)
- 🇪🇸 **Español**
- 🇧🇷 **Português (Brasil)**

### 📜 Script Hub & ScriptBlox Cloud Integration
- **20+ Built-in Premium Scripts**: Instant 1-click execution for *Infinite Yield FE, Dex Explorer V4, SimpleSpy V2.2, UNC Environment Check, Universal ESP, Fly GUI, Hydroxide*, plus top game hubs for *Blox Fruits (Redz & Hoho), Rivals, Fisch, Blade Ball, MM2, Doors, Arsenal, Da Hood*, and more.
- **Live ScriptBlox Search**: Search and fetch thousands of public verified scripts directly from the cloud.
- **🔑 Key vs ✨ Keyless Visual Badges**: Color-coded badges indicating whether a script requires a key system or is 100% keyless.
- **📂 Local Script Directory**: Automatically lists scripts placed inside the `scripts/` folder.

### 🔍 Universal Roblox & User Detection
- **Multi-Client Support**: Seamlessly detects standard `RobloxPlayerBeta.exe`, `Windows10Universal`, and custom launchers like **Bloxstrap**.
- **Dynamic User Profiling**: Automatically detects the active Roblox username and UserId in real time across any Windows PC with zero hardcoded values.

### 🎨 Modular Theme System
Choose between 4 custom-crafted aesthetic themes:
- 🌟 **NovaX Default** (Deep Space & Electric Blue glow)
- 🖤 **OLED Black** (True pitch black with high-contrast accents)
- 💜 **Purple Neon** (Cyberpunk synthwave glow)
- 🌊 **Midnight** (Deep ocean navy)

### 🖥️ Interactive Console & Logger
- Live execution output with color-coded tags (`[INFO]`, `[SUCCESS]`, `[WARN]`, `[ERROR]`, `[NOVAX]`).
- One-click log clearing and clipboard copying.

### ⚙️ Execution & Behavior Preferences
- **Always on Top (TopMost)**: Keep the window docked above the game.
- **Auto-Attach / Auto-Inject**: Automatically hook into the Roblox process as soon as it opens.
- **Clear on Execute**: Clean the editor workspace immediately after running a script.
- **FPS Unlocker**: Uncap Roblox client frame rates beyond 60 FPS for buttery-smooth gameplay.

---

## 📸 Interface Preview

```
+-----------------------------------------------------------------------------------+
|  NovaX v2.0  [● Attached]                                    [Discord] [Website] - □ ✕ |
+------------------+----------------------------------------------------------------+
|  NAVIGATION      |  [Main.lua ✕] [AutoFarm.lua ✕]  [+]                            |
|                  +----------------------------------------------------------------+
|  🏠 Dashboard    |  1 | -- NovaX V2 Luau Script Engine                            |
|  📝 Editor       |  2 | local Players = game:GetService("Players")                |
|  📜 Script Hub   |  3 | local LocalPlayer = Players.LocalPlayer                   |
|  🖥️ Console      |  4 | print("Hello, " .. LocalPlayer.Name)                      |
|  ⚙️ Settings     |  5 |                                                           |
|  👥 Credits      |                                                                |
|                  +----------------------------------------------------------------+
|  ENGINE STATUS   |  [🚀 Execute]  [🧹 Clear]    [📂 Open] [💾 Save] [📋 Copy] [💉 Attach]  |
|  PID: 18240      |                                                                |
+------------------+----------------------------------------------------------------+
```

---

## 🛠️ Injection Backend Architecture

NovaX V2 features a modular backend in [`Services/InjectionService.cs`](Services/InjectionService.cs) supporting multiple execution strategies:

### 1. Quorum API v2 Integration (Built-in)
NovaX comes integrated with **QuorumModule API v2** for automated memory hooking, library loading, and process heartbeat monitoring.

### 2. Named Pipe Communication (Standard)
NovaX sends script payloads via Windows Named Pipes to `\\.\pipe\NovaX_Pipe`:
```csharp
public string PipeName { get; set; } = "NovaX_Pipe";
```
To connect a custom injector or C++ DLL, open the pipe receiver on the DLL side:
```cpp
HANDLE hPipe = CreateNamedPipeA(
    "\\\\.\\pipe\\NovaX_Pipe",
    PIPE_ACCESS_DUPLEX,
    PIPE_TYPE_MESSAGE | PIPE_READMODE_MESSAGE | PIPE_WAIT,
    1, 1024 * 16, 1024 * 16, 0, NULL
);
```

### 3. Native P/Invoke / DLL Export (Optional)
You can directly bind custom C++ injection binaries:
```csharp
[DllImport("NovaX_Core.dll", CallingConvention = CallingConvention.Cdecl)]
public static extern bool Inject();

[DllImport("NovaX_Core.dll", CallingConvention = CallingConvention.Cdecl)]
public static extern void Execute(string script);
```

---

## 📁 Project Structure

```
NovaX_Executor/
├── NovaX/
│   ├── Assets/              # Vector icons, branding assets & images
│   ├── Monaco/              # Local Monaco editor HTML/JS engine
│   ├── Models/              # Data models (ScriptItem, Settings, TabItem, LogEntry)
│   ├── Services/
│   │   ├── ConfigService.cs        # Persistent JSON config management
│   │   ├── InjectionService.cs     # Roblox process attachment & pipe engine
│   │   ├── LocalizationService.cs  # Tri-lingual i18n engine (EN, ES, PT-BR)
│   │   ├── LogService.cs           # Centralized logging stream
│   │   ├── ScriptHubService.cs     # ScriptBlox API & curated script repository
│   │   └── ThemeService.cs         # Dynamic XAML color palette generator
│   ├── App.xaml             # Global styles, vector geometries & brush templates
│   ├── App.xaml.cs          # Crash handling & startup localization loader
│   ├── MainWindow.xaml      # Core UI layout, views, animated navigation & cards
│   └── MainWindow.xaml.cs   # Interaction logic, WebView2 bridging & watchers
└── README.md
```

---

## 🚀 Building & Running from Source

### Prerequisites
- **Windows 10 / 11 (64-bit)**
- **[.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)**
- **[Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)** (pre-installed on modern Windows)

### Compilation Steps

1. Clone or open the repository in terminal:
   ```powershell
   cd "NovaX"
   ```

2. Restore NuGet dependencies:
   ```powershell
   dotnet restore
   ```

3. Build the Release package:
   ```powershell
   dotnet build -c Release
   ```

4. Launch the compiled binary:
   ```powershell
   .\bin\Release\net9.0-windows\NovaX.exe
   ```

---

## 👥 Credits & Community

- **Lead Architect & Developer**: `jwzzk`
- **UI/UX & Engine Integration**: `NovaX Team`
- **Community**: Special thanks to all testers and contributors.

🔗 **Official Links**:
- 🌐 [Official Website](https://getnovaxv2.vercel.app)
- 💬 [Discord Community](https://discord.gg/)

---

<div align="center">
  <sub>Engineered with 💙 for the Roblox developer & scripting ecosystem.</sub>
</div>
