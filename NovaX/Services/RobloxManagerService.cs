using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using NovaX.Models;

namespace NovaX.Services
{
    public class RobloxPackageInfo
    {
        public string Name { get; set; } = string.Empty;
        public string Checksum { get; set; } = string.Empty;
        public long CompressedSize { get; set; }
        public long UncompressedSize { get; set; }
    }

    public class RobloxBuildManifest
    {
        public string VersionHash { get; set; } = string.Empty;
        public List<RobloxPackageInfo> Packages { get; set; } = new();
        public long TotalCompressedSize => Packages.Sum(p => p.CompressedSize);
        public long TotalUncompressedSize => Packages.Sum(p => p.UncompressedSize);
        public bool IsValid => Packages.Count > 0;
    }

    public class RobloxManagerService
    {
        private static RobloxManagerService? _instance;
        public static RobloxManagerService Instance => _instance ??= new RobloxManagerService();

        public ObservableCollection<LauncherItemModel> Launchers { get; } = new();

        public string InstalledRobloxVersion { get; private set; } = "Checking...";
        public string LatestRobloxVersion { get; private set; } = "Checking...";
        public string RobloxCompatibilityStatus { get; private set; } = "Ready & Compatible";
        public bool IsRobloxRunning { get; private set; } = false;
        public string ActiveRobloxInfo { get; private set; } = "Not Running";

        public event Action? OnStatusUpdated;

        private readonly HttpClient _httpClient;
        private CancellationTokenSource? _activeInstallCts;

        public RobloxManagerService()
        {
            _httpClient = new HttpClient();
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "NovaX-Executor/2.1");
            _httpClient.Timeout = TimeSpan.FromSeconds(20);

            InitializeLaunchersList();
            Task.Run(async () =>
            {
                await RefreshAllAsync();
            });
        }

        private void InitializeLaunchersList()
        {
            Launchers.Clear();

            // 1. Roblox Official
            Launchers.Add(new LauncherItemModel
            {
                Id = "roblox_official",
                Name = "Roblox Official",
                Tagline = "Standard Roblox Client",
                Description = "The official client executable developed and maintained by Roblox Corporation.",
                DownloadUrl = "https://www.roblox.com/download/client",
                ReleasesUrl = "https://www.roblox.com/download/client",
                IconPathData = "M5,3H19A2,2 0 0,1 21,5V19A2,2 0 0,1 19,21H5A2,2 0 0,1 3,19V5A2,2 0 0,1 5,3M13.25,7.25L7.25,8.86L8.86,14.86L14.86,13.25L13.25,7.25Z",
                AccentColor = "#3b82f6"
            });

            // 2. Bloxstrap
            Launchers.Add(new LauncherItemModel
            {
                Id = "bloxstrap",
                Name = "Bloxstrap",
                Tagline = "Feature-packed Open Source Bootstrapper",
                Description = "FastFlags editor, Discord Rich Presence, Multi-Instance, custom fonts, cursor and sound modifications.",
                DownloadUrl = "https://github.com/bloxstraplabs/bloxstrap/releases/latest",
                ReleasesUrl = "https://github.com/bloxstraplabs/bloxstrap/releases",
                GitHubRepo = "bloxstraplabs/bloxstrap",
                IconPathData = "M12,2A10,10 0 0,0 2,12A10,10 0 0,0 12,22A10,10 0 0,0 22,12A10,10 0 0,0 12,2M12,4A8,8 0 0,1 20,12A8,8 0 0,1 12,20A8,8 0 0,1 4,12A8,8 0 0,1 12,4M11,6V11H6V13H11V18H13V13H18V11H13V6H11Z",
                AccentColor = "#06b6d4"
            });

            // 3. Fishstrap
            Launchers.Add(new LauncherItemModel
            {
                Id = "fishstrap",
                Name = "Fishstrap",
                Tagline = "Modern Lightweight Bootstrapper",
                Description = "High performance, clean UI, FastFlags integration and instant Roblox launching.",
                DownloadUrl = "https://github.com/Fish-Strap/Fishstrap/releases/latest",
                ReleasesUrl = "https://github.com/Fish-Strap/Fishstrap/releases",
                GitHubRepo = "Fish-Strap/Fishstrap",
                IconPathData = "M2,12C4.5,10 8,8.5 12,8.5C16,8.5 19.5,10 22,12C19.5,14 16,15.5 12,15.5C8,15.5 4.5,14 2,12M12,10A2,2 0 0,0 10,12A2,2 0 0,0 12,14A2,2 0 0,0 14,12A2,2 0 0,0 12,10Z",
                AccentColor = "#10b981"
            });

            // 4. Froststrap
            Launchers.Add(new LauncherItemModel
            {
                Id = "froststrap",
                Name = "Froststrap",
                Tagline = "Speed & Performance Focused",
                Description = "Customized launcher tuned for minimal latency, FPS unlocking, and smooth gameplay.",
                DownloadUrl = "https://github.com/Froststrap/Froststrap/releases/latest",
                ReleasesUrl = "https://github.com/Froststrap/Froststrap/releases",
                GitHubRepo = "Froststrap/Froststrap",
                IconPathData = "M12,2L14.5,7.5L20.5,8L16,12.5L17.5,18.5L12,15.5L6.5,18.5L8,12.5L3.5,8L9.5,7.5L12,2Z",
                AccentColor = "#8b5cf6"
            });

            // 5. Voidstrap
            Launchers.Add(new LauncherItemModel
            {
                Id = "voidstrap",
                Name = "Voidstrap",
                Tagline = "Developer & Scripting Optimized",
                Description = "Optimized bootstrapper engineered with fast inject hooks and developer tweaks.",
                DownloadUrl = "https://github.com/Voidstrap/Voidstrap/releases/latest",
                ReleasesUrl = "https://github.com/Voidstrap/Voidstrap/releases",
                GitHubRepo = "Voidstrap/Voidstrap",
                IconPathData = "M12,2A10,10 0 0,1 22,12A10,10 0 0,1 12,22A10,10 0 0,1 2,12A10,10 0 0,1 12,2M12,4A8,8 0 0,0 4,12A8,8 0 0,0 12,20A8,8 0 0,0 20,12A8,8 0 0,0 12,4M12,6A6,6 0 0,1 18,12A6,6 0 0,1 12,18A6,6 0 0,1 6,12A6,6 0 0,1 12,6Z",
                AccentColor = "#ec4899"
            });
        }

        public async Task RefreshAllAsync()
        {
            try
            {
                CheckInstalledLaunchers();
                DetectLocalRobloxVersion();
                await FetchLatestRobloxVersionAsync();
                await FetchAllGitHubReleasesAsync();
                CheckRunningProcess();
                OnStatusUpdated?.Invoke();
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"RobloxManager refresh notice: {ex.Message}");
            }
        }

        public void CheckInstalledLaunchers()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

            foreach (var launcher in Launchers)
            {
                switch (launcher.Id)
                {
                    case "roblox_official":
                        string robloxVersionsDir = Path.Combine(localAppData, "Roblox", "Versions");
                        string robloxExe = FindExecutableInVersions(robloxVersionsDir, "RobloxPlayerBeta.exe");
                        if (string.IsNullOrEmpty(robloxExe))
                        {
                            robloxVersionsDir = Path.Combine(programFilesX86, "Roblox", "Versions");
                            robloxExe = FindExecutableInVersions(robloxVersionsDir, "RobloxPlayerBeta.exe");
                        }
                        if (string.IsNullOrEmpty(robloxExe))
                        {
                            robloxVersionsDir = Path.Combine(programFiles, "Roblox", "Versions");
                            robloxExe = FindExecutableInVersions(robloxVersionsDir, "RobloxPlayerBeta.exe");
                        }

                        launcher.IsInstalled = !string.IsNullOrEmpty(robloxExe);
                        launcher.InstalledPath = robloxExe;
                        launcher.InstalledVersion = InstalledRobloxVersion;
                        break;

                    case "bloxstrap":
                        string bloxstrapPath = Path.Combine(localAppData, "Bloxstrap", "Bloxstrap.exe");
                        if (!File.Exists(bloxstrapPath)) bloxstrapPath = Path.Combine(programFiles, "Bloxstrap", "Bloxstrap.exe");
                        if (!File.Exists(bloxstrapPath)) bloxstrapPath = Path.Combine(programFilesX86, "Bloxstrap", "Bloxstrap.exe");

                        launcher.IsInstalled = File.Exists(bloxstrapPath);
                        launcher.InstalledPath = launcher.IsInstalled ? bloxstrapPath : "";
                        launcher.InstalledVersion = launcher.IsInstalled ? GetFileVersion(bloxstrapPath) : "Not Detected";
                        break;

                    case "fishstrap":
                        string fishstrapPath = Path.Combine(localAppData, "Fishstrap", "Fishstrap.exe");
                        if (!File.Exists(fishstrapPath)) fishstrapPath = Path.Combine(appData, "Fishstrap", "Fishstrap.exe");

                        launcher.IsInstalled = File.Exists(fishstrapPath);
                        launcher.InstalledPath = launcher.IsInstalled ? fishstrapPath : "";
                        launcher.InstalledVersion = launcher.IsInstalled ? GetFileVersion(fishstrapPath) : "Not Detected";
                        break;

                    case "froststrap":
                        string froststrapPath = Path.Combine(localAppData, "Froststrap", "Froststrap.exe");
                        if (!File.Exists(froststrapPath)) froststrapPath = Path.Combine(appData, "Froststrap", "Froststrap.exe");

                        launcher.IsInstalled = File.Exists(froststrapPath);
                        launcher.InstalledPath = launcher.IsInstalled ? froststrapPath : "";
                        launcher.InstalledVersion = launcher.IsInstalled ? GetFileVersion(froststrapPath) : "Not Detected";
                        break;

                    case "voidstrap":
                        string voidstrapPath = Path.Combine(localAppData, "Voidstrap", "Voidstrap.exe");
                        if (!File.Exists(voidstrapPath)) voidstrapPath = Path.Combine(appData, "Voidstrap", "Voidstrap.exe");

                        launcher.IsInstalled = File.Exists(voidstrapPath);
                        launcher.InstalledPath = launcher.IsInstalled ? voidstrapPath : "";
                        launcher.InstalledVersion = launcher.IsInstalled ? GetFileVersion(voidstrapPath) : "Not Detected";
                        break;
                }
            }
        }

        private string GetFileVersion(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    var info = FileVersionInfo.GetVersionInfo(filePath);
                    string ver = info.ProductVersion ?? info.FileVersion ?? "";
                    if (!string.IsNullOrWhiteSpace(ver))
                    {
                        ver = ver.Trim();
                        if (ver.Contains('+')) ver = ver.Split('+')[0];
                        if (!ver.StartsWith("v", StringComparison.OrdinalIgnoreCase) && char.IsDigit(ver[0]))
                        {
                            ver = "v" + ver;
                        }
                        return ver;
                    }
                }
            }
            catch { }
            return "Installed";
        }

        private string FindExecutableInVersions(string rootDir, string exeName)
        {
            try
            {
                if (!Directory.Exists(rootDir)) return "";

                var versionDirs = Directory.GetDirectories(rootDir);
                foreach (var dir in versionDirs)
                {
                    string candidate = Path.Combine(dir, exeName);
                    if (File.Exists(candidate)) return candidate;
                }
            }
            catch { }
            return "";
        }

        public void DetectLocalRobloxVersion()
        {
            try
            {
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string robloxVersionsDir = Path.Combine(localAppData, "Roblox", "Versions");

                if (Directory.Exists(robloxVersionsDir))
                {
                    var versionDirs = Directory.GetDirectories(robloxVersionsDir)
                        .Select(d => Path.GetFileName(d))
                        .Where(name => name.StartsWith("version-", StringComparison.OrdinalIgnoreCase))
                        .OrderByDescending(name => Directory.GetLastWriteTime(Path.Combine(robloxVersionsDir, name)))
                        .ToList();

                    if (versionDirs.Count > 0)
                    {
                        InstalledRobloxVersion = versionDirs[0];
                        var official = Launchers.FirstOrDefault(l => l.Id == "roblox_official");
                        if (official != null) official.InstalledVersion = InstalledRobloxVersion;
                        return;
                    }
                }

                InstalledRobloxVersion = "Not Detected";
            }
            catch
            {
                InstalledRobloxVersion = "Not Detected";
            }
        }

        public async Task FetchLatestRobloxVersionAsync()
        {
            try
            {
                string url = "https://clientsettingscdn.roblox.com/v2/client-version/WindowsPlayer";
                string json = await _httpClient.GetStringAsync(url);

                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("clientVersionUpload", out var verProp))
                {
                    LatestRobloxVersion = verProp.GetString() ?? "Unknown";
                    var official = Launchers.FirstOrDefault(l => l.Id == "roblox_official");
                    if (official != null) official.LatestReleaseVersion = LatestRobloxVersion;
                    return;
                }

                if (doc.RootElement.TryGetProperty("version", out var vProp))
                {
                    LatestRobloxVersion = vProp.GetString() ?? "Unknown";
                    var official = Launchers.FirstOrDefault(l => l.Id == "roblox_official");
                    if (official != null) official.LatestReleaseVersion = LatestRobloxVersion;
                    return;
                }
            }
            catch
            {
                try
                {
                    string fallback = await _httpClient.GetStringAsync("https://setup.rbxcdn.com/version");
                    if (!string.IsNullOrWhiteSpace(fallback))
                    {
                        LatestRobloxVersion = fallback.Trim();
                        var official = Launchers.FirstOrDefault(l => l.Id == "roblox_official");
                        if (official != null) official.LatestReleaseVersion = LatestRobloxVersion;
                        return;
                    }
                }
                catch { }

                LatestRobloxVersion = "Offline";
            }
        }

        public async Task FetchAllGitHubReleasesAsync()
        {
            foreach (var launcher in Launchers)
            {
                if (!string.IsNullOrEmpty(launcher.GitHubRepo))
                {
                    try
                    {
                        string apiUrl = $"https://api.github.com/repos/{launcher.GitHubRepo}/releases/latest";
                        string json = await _httpClient.GetStringAsync(apiUrl);
                        using var doc = JsonDocument.Parse(json);
                        if (doc.RootElement.TryGetProperty("tag_name", out var tagProp))
                        {
                            launcher.LatestReleaseVersion = tagProp.GetString() ?? "Latest";
                        }
                    }
                    catch
                    {
                        launcher.LatestReleaseVersion = "Latest (GitHub)";
                    }
                }
            }
        }

        public void CheckRunningProcess()
        {
            try
            {
                var procs = Process.GetProcessesByName("RobloxPlayerBeta");
                if (procs.Length == 0) procs = Process.GetProcessesByName("RobloxPlayer");
                if (procs.Length == 0) procs = Process.GetProcessesByName("Windows10Universal");

                if (procs.Length > 0)
                {
                    IsRobloxRunning = true;
                    ActiveRobloxInfo = $"Running (PID: {procs[0].Id})";
                }
                else
                {
                    IsRobloxRunning = false;
                    ActiveRobloxInfo = "Not Running";
                }
            }
            catch
            {
                IsRobloxRunning = false;
                ActiveRobloxInfo = "Not Running";
            }
        }

        public bool Launch(LauncherItemModel launcher)
        {
            try
            {
                if (!string.IsNullOrEmpty(launcher.InstalledPath) && File.Exists(launcher.InstalledPath))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = launcher.InstalledPath,
                        UseShellExecute = true
                    });
                    LogService.Instance.Success($"[Roblox Manager] Launched {launcher.Name}");
                    return true;
                }

                if (launcher.Id == "roblox_official")
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "roblox-player:",
                        UseShellExecute = true
                    });
                    LogService.Instance.Success("[Roblox Manager] Launched Roblox via protocol handler");
                    return true;
                }

                LogService.Instance.Warn($"[Roblox Manager] {launcher.Name} executable not found on disk");
                return false;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[Roblox Manager] Failed to launch {launcher.Name}: {ex.Message}");
                return false;
            }
        }

        public void OpenDownload(LauncherItemModel launcher)
        {
            try
            {
                if (!string.IsNullOrEmpty(launcher.DownloadUrl))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = launcher.DownloadUrl,
                        UseShellExecute = true
                    });
                    LogService.Instance.Info($"[Roblox Manager] Opened download page for {launcher.Name}");
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[Roblox Manager] Could not open URL: {ex.Message}");
            }
        }

        public void OpenAllReleases(LauncherItemModel launcher)
        {
            try
            {
                string targetUrl = !string.IsNullOrEmpty(launcher.ReleasesUrl) ? launcher.ReleasesUrl : launcher.DownloadUrl;
                if (!string.IsNullOrEmpty(targetUrl))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = targetUrl,
                        UseShellExecute = true
                    });
                    LogService.Instance.Info($"[Roblox Manager] Opened releases page for {launcher.Name}");
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[Roblox Manager] Could not open releases URL: {ex.Message}");
            }
        }

        /// <summary>
        /// Validates whether a specific build version exists on Roblox CDN by fetching its official manifest.
        /// </summary>
        public async Task<RobloxBuildManifest?> FetchBuildManifestAsync(string versionHash)
        {
            try
            {
                versionHash = SanitizeVersionHash(versionHash);
                if (string.IsNullOrEmpty(versionHash)) return null;

                string manifestUrl = $"https://setup.rbxcdn.com/{versionHash}-rbxPkgManifest.txt";
                string manifestText = await _httpClient.GetStringAsync(manifestUrl);

                if (string.IsNullOrWhiteSpace(manifestText)) return null;

                var manifest = new RobloxBuildManifest { VersionHash = versionHash };
                var lines = manifestText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

                // Line 0 is usually "v0", following blocks of 4 lines represent:
                // filename, checksum, compressed_size, uncompressed_size
                int start = lines.Length > 0 && lines[0].StartsWith("v") ? 1 : 0;

                for (int i = start; i + 3 < lines.Length; i += 4)
                {
                    string pkgName = lines[i].Trim();
                    string checksum = lines[i + 1].Trim();
                    long.TryParse(lines[i + 2].Trim(), out long compressedSize);
                    long.TryParse(lines[i + 3].Trim(), out long uncompressedSize);

                    manifest.Packages.Add(new RobloxPackageInfo
                    {
                        Name = pkgName,
                        Checksum = checksum,
                        CompressedSize = compressedSize,
                        UncompressedSize = uncompressedSize
                    });
                }

                return manifest.IsValid ? manifest : null;
            }
            catch
            {
                return null;
            }
        }

        public string SanitizeVersionHash(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;
            string clean = input.Trim();
            if (!clean.StartsWith("version-", StringComparison.OrdinalIgnoreCase))
            {
                clean = "version-" + clean;
            }
            return clean.ToLowerInvariant();
        }

        public void CancelActiveInstallation()
        {
            _activeInstallCts?.Cancel();
        }

        /// <summary>
        /// Complete multi-package extraction engine that installs any Roblox build directly into %localappdata%\Roblox\Versions.
        /// </summary>
        public async Task<(bool success, string message)> InstallCustomRobloxVersionAsync(
            string versionHash,
            bool launchAfterInstall = true,
            Action<string>? statusCallback = null,
            Action<double>? progressCallback = null)
        {
            _activeInstallCts?.Cancel();
            _activeInstallCts = new CancellationTokenSource();
            var ct = _activeInstallCts.Token;

            try
            {
                versionHash = SanitizeVersionHash(versionHash);
                if (string.IsNullOrWhiteSpace(versionHash))
                    return (false, "Please specify a valid version hash.");

                statusCallback?.Invoke($"Validating build manifest for {versionHash}...");
                progressCallback?.Invoke(5);

                var manifest = await FetchBuildManifestAsync(versionHash);
                if (manifest == null || !manifest.IsValid)
                {
                    return (false, $"Build '{versionHash}' was not found on the Roblox CDN. Please check the hash.");
                }

                ct.ThrowIfCancellationRequested();

                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string targetVersionDir = Path.Combine(localAppData, "Roblox", "Versions", versionHash);
                string tempDownloadDir = Path.Combine(Path.GetTempPath(), "NovaX_RobloxPackages", versionHash);

                Directory.CreateDirectory(targetVersionDir);
                Directory.CreateDirectory(tempDownloadDir);

                long totalBytesToDownload = manifest.TotalCompressedSize;
                long totalBytesDownloaded = 0;

                // Priority packages to download and extract (excluding Studio or unnecessary tools if Player build)
                var packagesToDownload = manifest.Packages
                    .Where(p => !p.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (packagesToDownload.Count == 0)
                {
                    // Fallback to basic standard zip
                    packagesToDownload.Add(new RobloxPackageInfo { Name = "RobloxApp.zip", CompressedSize = 130000000 });
                }

                statusCallback?.Invoke($"Downloading {packagesToDownload.Count} packages ({totalBytesToDownload / 1024 / 1024:F0} MB)...");

                for (int i = 0; i < packagesToDownload.Count; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    var pkg = packagesToDownload[i];

                    string pkgUrl = $"https://setup.rbxcdn.com/{versionHash}-{pkg.Name}";
                    string localZipPath = Path.Combine(tempDownloadDir, pkg.Name);

                    statusCallback?.Invoke($"[{i + 1}/{packagesToDownload.Count}] Downloading {pkg.Name}...");

                    using (var response = await _httpClient.GetAsync(pkgUrl, HttpCompletionOption.ResponseHeadersRead, ct))
                    {
                        if (response.IsSuccessStatusCode)
                        {
                            using var contentStream = await response.Content.ReadAsStreamAsync(ct);
                            using var fileStream = new FileStream(localZipPath, FileMode.Create, FileAccess.Write, FileShare.None, 16384, true);

                            var buffer = new byte[16384];
                            int read;
                            while ((read = await contentStream.ReadAsync(buffer, 0, buffer.Length, ct)) > 0)
                            {
                                await fileStream.WriteAsync(buffer, 0, read, ct);
                                totalBytesDownloaded += read;

                                if (totalBytesToDownload > 0)
                                {
                                    double pct = 5.0 + (75.0 * totalBytesDownloaded / totalBytesToDownload);
                                    if (pct > 80) pct = 80;
                                    progressCallback?.Invoke(pct);
                                    statusCallback?.Invoke($"[{i + 1}/{packagesToDownload.Count}] {pkg.Name} ({totalBytesDownloaded / 1024 / 1024:F1}MB / {totalBytesToDownload / 1024 / 1024:F1}MB)");
                                }
                            }
                        }
                    }
                }

                // Extraction Phase
                statusCallback?.Invoke("Extracting packages into Roblox directory...");
                progressCallback?.Invoke(85);

                for (int i = 0; i < packagesToDownload.Count; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    var pkg = packagesToDownload[i];
                    string localZipPath = Path.Combine(tempDownloadDir, pkg.Name);

                    if (File.Exists(localZipPath))
                    {
                        string extractSubDir = targetVersionDir;

                        // Route package contents to correct subdirectories
                        if (pkg.Name.StartsWith("content-", StringComparison.OrdinalIgnoreCase))
                        {
                            string sub = pkg.Name.Replace("content-", "").Replace(".zip", "");
                            extractSubDir = Path.Combine(targetVersionDir, "content", sub);
                        }
                        else if (pkg.Name.StartsWith("extracontent-", StringComparison.OrdinalIgnoreCase))
                        {
                            string sub = pkg.Name.Replace("extracontent-", "").Replace(".zip", "");
                            extractSubDir = Path.Combine(targetVersionDir, "ExtraContent", sub);
                        }
                        else if (pkg.Name.Equals("shaders.zip", StringComparison.OrdinalIgnoreCase))
                        {
                            extractSubDir = Path.Combine(targetVersionDir, "shaders");
                        }
                        else if (pkg.Name.Equals("ssl.zip", StringComparison.OrdinalIgnoreCase))
                        {
                            extractSubDir = Path.Combine(targetVersionDir, "ssl");
                        }

                        Directory.CreateDirectory(extractSubDir);

                        try
                        {
                            ZipFile.ExtractToDirectory(localZipPath, extractSubDir, overwriteFiles: true);
                        }
                        catch (Exception ex)
                        {
                            LogService.Instance.Warn($"Extraction notice for {pkg.Name}: {ex.Message}");
                        }
                    }
                }

                progressCallback?.Invoke(95);
                statusCallback?.Invoke("Finalizing client configuration...");

                // Clean temporary download files
                try
                {
                    if (Directory.Exists(tempDownloadDir))
                    {
                        Directory.Delete(tempDownloadDir, true);
                    }
                }
                catch { }

                // Check player binary
                string robloxExe = Path.Combine(targetVersionDir, "RobloxPlayerBeta.exe");
                if (!File.Exists(robloxExe))
                {
                    // If RobloxPlayerBeta is inside a subfolder, bring it to root
                    var found = Directory.GetFiles(targetVersionDir, "RobloxPlayerBeta.exe", SearchOption.AllDirectories);
                    if (found.Length > 0 && !File.Exists(robloxExe))
                    {
                        File.Copy(found[0], robloxExe, true);
                    }
                }

                progressCallback?.Invoke(100);
                statusCallback?.Invoke("Build installed successfully!");

                await RefreshAllAsync();

                if (launchAfterInstall && File.Exists(robloxExe))
                {
                    Process.Start(new ProcessStartInfo { FileName = robloxExe, UseShellExecute = true });
                    LogService.Instance.Success($"[Roblox Manager] Launched installed custom build: {versionHash}");
                }

                return (true, $"Version {versionHash} installed successfully!");
            }
            catch (OperationCanceledException)
            {
                return (false, "Installation canceled by user.");
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[Roblox Manager] Custom build installation error: {ex.Message}");
                return (false, $"Installation failed: {ex.Message}");
            }
        }

        public void KillRobloxProcesses()
        {
            try
            {
                string[] targets = { "RobloxPlayerBeta", "RobloxPlayer", "Windows10Universal", "Bloxstrap", "Fishstrap", "Froststrap", "Voidstrap" };
                int killedCount = 0;

                foreach (var name in targets)
                {
                    var procs = Process.GetProcessesByName(name);
                    foreach (var p in procs)
                    {
                        try
                        {
                            p.Kill();
                            p.WaitForExit(1000);
                            killedCount++;
                        }
                        catch { }
                    }
                }

                InjectionService.Instance.SetDisconnected();
                CheckRunningProcess();
                OnStatusUpdated?.Invoke();

                if (killedCount > 0)
                {
                    LogService.Instance.Success($"[Roblox Manager] Terminated {killedCount} active Roblox process(es)");
                }
                else
                {
                    LogService.Instance.Info("[Roblox Manager] No active Roblox processes to terminate");
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[Roblox Manager] Kill process failed: {ex.Message}");
            }
        }

        public int ClearRobloxCache()
        {
            int deletedFiles = 0;
            try
            {
                string tempDir = Path.GetTempPath();
                string robloxTemp = Path.Combine(tempDir, "Roblox");

                if (Directory.Exists(robloxTemp))
                {
                    var files = Directory.GetFiles(robloxTemp, "*.*", SearchOption.AllDirectories);
                    foreach (var file in files)
                    {
                        try
                        {
                            File.Delete(file);
                            deletedFiles++;
                        }
                        catch { }
                    }
                }

                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string httpCache = Path.Combine(localAppData, "Roblox", "http");
                if (Directory.Exists(httpCache))
                {
                    var files = Directory.GetFiles(httpCache, "*.*", SearchOption.AllDirectories);
                    foreach (var file in files)
                    {
                        try
                        {
                            File.Delete(file);
                            deletedFiles++;
                        }
                        catch { }
                    }
                }

                LogService.Instance.Success($"[Roblox Manager] Cleaned Roblox cache ({deletedFiles} temporary files removed)");
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"[Roblox Manager] Cache clean notice: {ex.Message}");
            }
            return deletedFiles;
        }

        public void OpenRobloxDirectory()
        {
            try
            {
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string robloxDir = Path.Combine(localAppData, "Roblox", "Versions");
                if (!Directory.Exists(robloxDir))
                {
                    robloxDir = Path.Combine(localAppData, "Roblox");
                }

                if (Directory.Exists(robloxDir))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "explorer.exe",
                        Arguments = robloxDir,
                        UseShellExecute = true
                    });
                    LogService.Instance.Info("[Roblox Manager] Opened Roblox Versions directory");
                }
                else
                {
                    LogService.Instance.Warn("[Roblox Manager] Roblox directory not found");
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[Roblox Manager] Failed to open folder: {ex.Message}");
            }
        }
    }
}

