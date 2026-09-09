using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;

namespace NovaX.Services
{
    public class AutoUpdateService
    {
        private static AutoUpdateService? _instance;
        public static AutoUpdateService Instance => _instance ??= new AutoUpdateService();

        public const string CurrentVersion = "2.4.0";
        private const string VersionEndpoint = "https://getnovaxv2.vercel.app/version.json";

        public event Action<string>? OnUpdateStatusChanged;

        private bool _isUpdating = false;

        public async Task CheckAndApplyUpdateAsync(Func<Task>? onBeforeShutdown = null)
        {
            if (_isUpdating) return;

            // Check if automatic updates are enabled by user
            if (!ConfigService.Instance.Settings.AutoUpdateEnabled)
            {
                LogService.Instance.Info("[AutoUpdater] Automatic updates are disabled in Settings.");
                return;
            }

            try
            {
                LogService.Instance.Info($"[AutoUpdater] Checking for updates (current version: v{CurrentVersion})...");

                using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10.0) };
                var resp = await client.GetAsync(VersionEndpoint);
                if (!resp.IsSuccessStatusCode)
                {
                    LogService.Instance.Info("[AutoUpdater] Remote version check returned non-success status. Skipping update.");
                    return;
                }

                string json = await resp.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(json);

                string remoteVer = doc.RootElement.TryGetProperty("version", out var v) ? v.GetString() ?? "" : "";
                string downloadUrl = doc.RootElement.TryGetProperty("downloadUrl", out var dl) ? dl.GetString() ?? "" : "";
                string expectedSha256 = doc.RootElement.TryGetProperty("sha256", out var sh) ? sh.GetString() ?? "" : "";

                if (string.IsNullOrWhiteSpace(remoteVer) || string.IsNullOrWhiteSpace(downloadUrl))
                {
                    LogService.Instance.Info("[AutoUpdater] Incomplete remote version metadata. Skipping update.");
                    return;
                }

                if (!IsNewerVersion(remoteVer, CurrentVersion))
                {
                    LogService.Instance.Info($"[AutoUpdater] NovaX is up to date (v{CurrentVersion}).");
                    return;
                }

                LogService.Instance.Info($"[AutoUpdater] Newer version detected: v{remoteVer} (current: v{CurrentVersion}). Starting automatic update...");
                _isUpdating = true;
                OnUpdateStatusChanged?.Invoke($"Updating NovaX to v{remoteVer}...");

                // Step 1: Download update package to temporary location
                string tempZip = Path.Combine(Path.GetTempPath(), $"novax_update_v{remoteVer}_{Guid.NewGuid():N}.zip");
                try
                {
                    using (var downloadResp = await client.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead))
                    {
                        downloadResp.EnsureSuccessStatusCode();
                        using var stream = await downloadResp.Content.ReadAsStreamAsync();
                        using var fs = new FileStream(tempZip, FileMode.Create, FileAccess.Write, FileShare.None);
                        await stream.CopyToAsync(fs);
                    }
                }
                catch (Exception dlEx)
                {
                    LogService.Instance.Warn($"[AutoUpdater] Download failed: {dlEx.Message}. Preserving current installation.");
                    try { if (File.Exists(tempZip)) File.Delete(tempZip); } catch { }
                    _isUpdating = false;
                    return;
                }

                // Step 2: Fail-Closed SHA-256 Validation
                bool shaValid = false;
                if (!string.IsNullOrWhiteSpace(expectedSha256) && expectedSha256.Trim().Length == 64)
                {
                    using var sha = SHA256.Create();
                    using var fsCheck = File.OpenRead(tempZip);
                    byte[] hashBytes = sha.ComputeHash(fsCheck);
                    string actualHash = Convert.ToHexString(hashBytes).ToLowerInvariant();
                    if (string.Equals(actualHash, expectedSha256.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        shaValid = true;
                        LogService.Instance.Info($"[AutoUpdater] SHA-256 verification passed: {actualHash}");
                    }
                    else
                    {
                        LogService.Instance.Warn($"[AutoUpdater] SHA-256 mismatch! Expected: {expectedSha256.Trim().ToLowerInvariant()}, Actual: {actualHash}. Rejecting update.");
                    }
                }
                else
                {
                    LogService.Instance.Warn("[AutoUpdater] Invalid expected SHA-256 in release metadata. Rejecting update.");
                }

                if (!shaValid)
                {
                    try { if (File.Exists(tempZip)) File.Delete(tempZip); } catch { }
                    _isUpdating = false;
                    return;
                }

                // Step 3: Extract to staging folder to verify integrity before replacing application files
                string stageDir = Path.Combine(Path.GetTempPath(), $"novax_stage_{Guid.NewGuid():N}");
                try
                {
                    Directory.CreateDirectory(stageDir);
                    ZipFile.ExtractToDirectory(tempZip, stageDir, true);

                    // Verify critical application files exist in update package
                    string stagedExe = Path.Combine(stageDir, "NovaX.exe");
                    string stagedDll = Path.Combine(stageDir, "NovaX.dll");
                    if (!File.Exists(stagedExe) && !File.Exists(stagedDll))
                    {
                        LogService.Instance.Warn("[AutoUpdater] Staged update package missing core executable files. Aborting update.");
                        try { Directory.Delete(stageDir, true); } catch { }
                        try { File.Delete(tempZip); } catch { }
                        _isUpdating = false;
                        return;
                    }
                }
                catch (Exception stageEx)
                {
                    LogService.Instance.Warn($"[AutoUpdater] Staging extraction failed: {stageEx.Message}. Preserving current installation.");
                    try { if (Directory.Exists(stageDir)) Directory.Delete(stageDir, true); } catch { }
                    try { if (File.Exists(tempZip)) File.Delete(tempZip); } catch { }
                    _isUpdating = false;
                    return;
                }

                // Step 4: Write updated version.json and release_sha.dat into staging directory
                try
                {
                    File.WriteAllText(Path.Combine(stageDir, "version.json"), json);
                    File.WriteAllText(Path.Combine(stageDir, "release_sha.dat"), expectedSha256.Trim().ToLowerInvariant());
                }
                catch { }

                // Step 5: Prepare Safe Application Helper Script
                string appDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
                int currentPid = Environment.ProcessId;
                string scriptPath = Path.Combine(Path.GetTempPath(), $"novax_apply_update_{Guid.NewGuid():N}.cmd");

                // Note: robocopy with /E copies all staged application files and directories into appDir.
                // It NEVER deletes user-created files, user tabs_session.json, user config.json, or custom scripts!
                string scriptContent = $@"@echo off
setlocal
chcp 65001 >nul
timeout /t 1 /nobreak >nul

:WAIT_PROCESS
tasklist /fi ""PID eq {currentPid}"" 2>nul | findstr /i ""{currentPid}"" >nul
if not errorlevel 1 (
    timeout /t 1 /nobreak >nul
    goto WAIT_PROCESS
)

:: Apply application files without wiping directory or user data
robocopy ""{stageDir}"" ""{appDir}"" /E /XO /NP /R:3 /W:1 >nul

:: Cleanup staging and temp zip
rd /s /q ""{stageDir}"" 2>nul
del /f /q ""{tempZip}"" 2>nul

:: Launch updated NovaX
start """" ""{Path.Combine(appDir, "NovaX.exe")}""

:: Self delete script
(goto) 2>nul & del ""%~f0""
";

                File.WriteAllText(scriptPath, scriptContent);

                LogService.Instance.Success($"[AutoUpdater] Update v{remoteVer} ready. Restarting NovaX to apply update...");

                // Ensure existing user flags are persisted prior to update so new version never treats this as a fresh install
                try
                {
                    ConfigService.Instance.Settings.HasCompletedWelcome = true;
                    ConfigService.Instance.Settings.FirstRunCompleted = true;
                    ConfigService.Instance.Save();
                }
                catch { }

                // Execute pre-shutdown callback (saves user tabs, settings, etc.)
                if (onBeforeShutdown != null)
                {
                    try { await onBeforeShutdown(); } catch { }
                }

                // Launch updater script hidden
                var psi = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c \"{scriptPath}\"",
                    CreateNoWindow = true,
                    UseShellExecute = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };

                Process.Start(psi);

                // Shutdown current instance cleanly
                Application.Current.Dispatcher.Invoke(() =>
                {
                    Application.Current.Shutdown();
                });
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"[AutoUpdater] Unexpected update error: {ex.Message}. Preserving current installation.");
                _isUpdating = false;
            }
        }

        public static bool IsNewerVersion(string remote, string local)
        {
            if (string.IsNullOrWhiteSpace(remote)) return false;
            if (string.IsNullOrWhiteSpace(local)) return true;

            string rClean = remote.Trim().TrimStart('v', 'V');
            string lClean = local.Trim().TrimStart('v', 'V');

            if (Version.TryParse(rClean, out var rVer) && Version.TryParse(lClean, out var lVer))
            {
                return rVer > lVer;
            }

            var rParts = rClean.Split('.');
            var lParts = lClean.Split('.');
            int maxLen = Math.Max(rParts.Length, lParts.Length);

            for (int i = 0; i < maxLen; i++)
            {
                int rNum = i < rParts.Length && int.TryParse(rParts[i], out int rp) ? rp : 0;
                int lNum = i < lParts.Length && int.TryParse(lParts[i], out int lp) ? lp : 0;

                if (rNum > lNum) return true;
                if (rNum < lNum) return false;
            }

            return false;
        }
    }
}
