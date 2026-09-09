using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace NovaX.Bootstrapper.Services
{
    public class BootstrapperService
    {
        private static BootstrapperService? _instance;
        public static BootstrapperService Instance => _instance ??= new BootstrapperService();

        private const string VersionEndpoint = "https://getnovaxv2.vercel.app/version.json";
        public const string CurrentTargetVersion = "2.4.0";
        public const string CurrentExpectedSha256 = "b5c177fbbe40b897df1da8b2f93d5a6ebf02db6a738014de7a93a7ad74516563";
        public const string DefaultDownloadUrl = "https://getnovaxv2.vercel.app/downloads/NovaX_Latest.zip";

        private string GetCredentialFilePath()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
#if NOVAX_DEV_NO_PAIRING
            string configDir = Path.Combine(localAppData, "NovaX-Dev", "config");
#else
            string configDir = Path.Combine(localAppData, "NovaX", "config");
#endif
            if (!Directory.Exists(configDir)) Directory.CreateDirectory(configDir);
            return Path.Combine(configDir, "auth.dat");
        }

        private string? LoadInstallationCredential()
        {
            try
            {
                string path = GetCredentialFilePath();
                if (!File.Exists(path)) return null;

                byte[] protectedBytes = File.ReadAllBytes(path);
                byte[] rawBytes = ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.CurrentUser);
                string cred = System.Text.Encoding.UTF8.GetString(rawBytes);
                return string.IsNullOrWhiteSpace(cred) ? null : cred.Trim();
            }
            catch
            {
                return null;
            }
        }

        private void SaveInstallationCredential(string credential)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(credential)) return;
                string path = GetCredentialFilePath();
                byte[] rawBytes = System.Text.Encoding.UTF8.GetBytes(credential.Trim());
                byte[] protectedBytes = ProtectedData.Protect(rawBytes, null, DataProtectionScope.CurrentUser);
                File.WriteAllBytes(path, protectedBytes);
            }
            catch { }
        }

        private async Task<string?> PerformBrowserPairingAsync(HttpClient client, Action<string, double> onProgress)
        {
            var loc = BootstrapperLocalizationService.Instance;
            try
            {
                var baseUri = new Uri(VersionEndpoint);
                string pairStartUrl = new Uri(baseUri, "/api/pair-start").ToString();
                string pairClaimUrl = new Uri(baseUri, "/api/pair-claim").ToString();

                using var startReq = new HttpRequestMessage(HttpMethod.Post, pairStartUrl);
                var startResp = await client.SendAsync(startReq);
                if (!startResp.IsSuccessStatusCode) return null;

                string startJson = await startResp.Content.ReadAsStringAsync();
                using var startDoc = JsonDocument.Parse(startJson);

                if (!startDoc.RootElement.TryGetProperty("pairId", out var pidElem) ||
                    !startDoc.RootElement.TryGetProperty("claimSecret", out var secElem))
                {
                    return null;
                }

                string pairId = pidElem.GetString() ?? "";
                string claimSecret = secElem.GetString() ?? "";
                if (string.IsNullOrEmpty(pairId) || string.IsNullOrEmpty(claimSecret)) return null;

                // Open browser for user approval using ONLY pairId
                string pairWebUrl = new Uri(baseUri, $"/pair.html?code={Uri.EscapeDataString(pairId)}").ToString();
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = pairWebUrl,
                        UseShellExecute = true
                    };
                    Process.Start(psi);
                }
                catch
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = "cmd.exe",
                            Arguments = $"/c start \"\" \"{pairWebUrl}\"",
                            CreateNoWindow = true,
                            UseShellExecute = false
                        });
                    }
                    catch { }
                }

                onProgress(loc.Get("Step_WaitingPairing", "Waiting for browser pairing approval..."), 45);

                // Bounded polling loop: maximum 2 minutes (24 iterations * 5 seconds)
                for (int i = 0; i < 24; i++)
                {
                    await Task.Delay(5000);

                    try
                    {
                        var claimPayload = new { pairId = pairId, claimSecret = claimSecret };
                        using var claimReq = new HttpRequestMessage(HttpMethod.Post, pairClaimUrl)
                        {
                            Content = new StringContent(JsonSerializer.Serialize(claimPayload), System.Text.Encoding.UTF8, "application/json")
                        };

                        var claimResp = await client.SendAsync(claimReq);
                        if (claimResp.IsSuccessStatusCode)
                        {
                            string claimJson = await claimResp.Content.ReadAsStringAsync();
                            using var claimDoc = JsonDocument.Parse(claimJson);
                            if (claimDoc.RootElement.TryGetProperty("installationCredential", out var icElem))
                            {
                                string cred = icElem.GetString() ?? "";
                                if (!string.IsNullOrEmpty(cred))
                                {
                                    SaveInstallationCredential(cred);
                                    return cred;
                                }
                            }
                        }
                    }
                    catch { }
                }
            }
            catch { }
            return null;
        }

        public string GetAppBinDirectory()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
#if NOVAX_DEV_NO_PAIRING
            string binDir = Path.Combine(localAppData, "NovaX-Dev", "bin");
#else
            string binDir = Path.Combine(localAppData, "NovaX", "bin");
#endif
            if (!Directory.Exists(binDir)) Directory.CreateDirectory(binDir);
            return binDir;
        }

        public string GetUserDownloadsNovaXPath()
        {
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
#if NOVAX_DEV_NO_PAIRING
            string downloadsDir = Path.Combine(userProfile, "Downloads", $"NovaX V{CurrentTargetVersion}-Dev");
#else
            string downloadsDir = Path.Combine(userProfile, "Downloads", $"NovaX V{CurrentTargetVersion}");
#endif
            return downloadsDir;
        }

        public bool CheckWebView2Installed()
        {
            try
            {
                string[] regPaths = new[]
                {
                    @"SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-F500-42F6-A9ED-669BEF94B808}",
                    @"SOFTWARE\Microsoft\EdgeUpdate\Clients\{F3017226-F500-42F6-A9ED-669BEF94B808}",
                    @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Microsoft Edge WebView",
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Microsoft Edge WebView"
                };

                foreach (var path in regPaths)
                {
                    using var key = Registry.LocalMachine.OpenSubKey(path) ?? Registry.CurrentUser.OpenSubKey(path);
                    if (key != null)
                    {
                        var pv = key.GetValue("pv")?.ToString() ?? key.GetValue("Version")?.ToString();
                        if (!string.IsNullOrEmpty(pv) && pv != "0.0.0.0")
                        {
                            return true;
                        }
                    }
                }

                string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
                string edgeDir = Path.Combine(programFiles, "Microsoft", "EdgeWebView", "Application");
                if (Directory.Exists(edgeDir)) return true;

                return false;
            }
            catch
            {
                return true;
            }
        }

        public bool CheckVCRedistInstalled()
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\VisualStudio\14.0\VC\Runtimes\x64");
                if (key != null)
                {
                    var installed = key.GetValue("Installed");
                    if (installed != null && Convert.ToInt32(installed) == 1)
                    {
                        return true;
                    }
                }
                using var key32 = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Microsoft\VisualStudio\14.0\VC\Runtimes\x64");
                if (key32 != null)
                {
                    var installed = key32.GetValue("Installed");
                    if (installed != null && Convert.ToInt32(installed) == 1)
                    {
                        return true;
                    }
                }
                return false;
            }
            catch
            {
                return true;
            }
        }

        public async Task EnsureDependenciesAsync(Action<string, double> onProgress)
        {
            var loc = BootstrapperLocalizationService.Instance;

            // 1. Check & Auto-Install Microsoft Edge WebView2
            if (!CheckWebView2Installed())
            {
                try
                {
                    onProgress(loc.Get("Step_DownloadingWebView2", "Downloading & installing Microsoft Edge WebView2..."), 25);
                    string tempInstaller = Path.Combine(Path.GetTempPath(), $"MicrosoftEdgeWebview2Setup_{Guid.NewGuid():N}.exe");

                    using (var client = new HttpClient { Timeout = TimeSpan.FromSeconds(35) })
                    {
                        var bytes = await client.GetByteArrayAsync("https://go.microsoft.com/fwlink/p/?LinkId=2124703");
                        await File.WriteAllBytesAsync(tempInstaller, bytes);
                    }

                    if (File.Exists(tempInstaller))
                    {
                        var psi = new ProcessStartInfo
                        {
                            FileName = tempInstaller,
                            Arguments = "/silent /install",
                            UseShellExecute = true
                        };
                        var proc = Process.Start(psi);
                        if (proc != null)
                        {
                            await Task.Run(() => proc.WaitForExit(45000));
                        }
                        try { File.Delete(tempInstaller); } catch { }
                    }
                }
                catch { }
            }

            // 2. Check & Auto-Install Visual C++ 2015-2022 Runtime
            if (!CheckVCRedistInstalled())
            {
                try
                {
                    onProgress(loc.Get("Step_DownloadingVCRedist", "Downloading & installing Visual C++ Runtime..."), 32);
                    string tempInstaller = Path.Combine(Path.GetTempPath(), $"VC_redist_x64_{Guid.NewGuid():N}.exe");

                    using (var client = new HttpClient { Timeout = TimeSpan.FromSeconds(35) })
                    {
                        var bytes = await client.GetByteArrayAsync("https://aka.ms/vs/17/release/vc_redist.x64.exe");
                        await File.WriteAllBytesAsync(tempInstaller, bytes);
                    }

                    if (File.Exists(tempInstaller))
                    {
                        var psi = new ProcessStartInfo
                        {
                            FileName = tempInstaller,
                            Arguments = "/quiet /norestart",
                            UseShellExecute = true
                        };
                        var proc = Process.Start(psi);
                        if (proc != null)
                        {
                            await Task.Run(() => proc.WaitForExit(45000));
                        }
                        try { File.Delete(tempInstaller); } catch { }
                    }
                }
                catch { }
            }
        }

        public void EnsureDirectories()
        {
            try
            {
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string novaXDir = Path.Combine(localAppData, "NovaX");
                string binDir = Path.Combine(novaXDir, "bin");
                string scriptsDir = Path.Combine(novaXDir, "scripts");
                string autoExecDir = Path.Combine(scriptsDir, "AutoExecute");
                string configDir = Path.Combine(novaXDir, "config");

                if (!Directory.Exists(novaXDir)) Directory.CreateDirectory(novaXDir);
                if (!Directory.Exists(binDir)) Directory.CreateDirectory(binDir);
                if (!Directory.Exists(scriptsDir)) Directory.CreateDirectory(scriptsDir);
                if (!Directory.Exists(autoExecDir)) Directory.CreateDirectory(autoExecDir);
                if (!Directory.Exists(configDir)) Directory.CreateDirectory(configDir);

                string downloadsNovaX = GetUserDownloadsNovaXPath();
                if (!Directory.Exists(downloadsNovaX)) Directory.CreateDirectory(downloadsNovaX);
            }
            catch { }
        }

        private static void TerminateRunningNovaXProcesses()
        {
            try
            {
                foreach (var proc in Process.GetProcessesByName("NovaX"))
                {
                    try
                    {
                        proc.Kill();
                        proc.WaitForExit(2000);
                    }
                    catch { }
                }
            }
            catch { }
        }

        public async Task<string?> CheckAndUpdateNovaXAsync(Action<string, double> onProgress)
        {
            var loc = BootstrapperLocalizationService.Instance;
            string binDir = GetAppBinDirectory();
            string localExe = Path.Combine(binDir, "NovaX.exe");
            string localVersionFile = Path.Combine(binDir, "version.json");
            string localReleaseShaFile = Path.Combine(binDir, "release_sha.dat");

            string currentLocalVer = "";
            if (File.Exists(localVersionFile))
            {
                try
                {
                    using var ldoc = JsonDocument.Parse(File.ReadAllText(localVersionFile));
                    currentLocalVer = ldoc.RootElement.TryGetProperty("version", out var lv) ? lv.GetString() ?? "" : "";
                }
                catch { }
            }

            // Read locally stored release ZIP SHA256 (written only after a successful verified install)
            string localInstalledSha = "";
            try
            {
                if (File.Exists(localReleaseShaFile))
                    localInstalledSha = File.ReadAllText(localReleaseShaFile).Trim().ToLowerInvariant();
            }
            catch { }

            // Installation is outdated if exe missing, version is not target version, or installed SHA does not match expected SHA
            bool isOutdated = !File.Exists(localExe) ||
                              currentLocalVer != CurrentTargetVersion ||
                              !string.Equals(localInstalledSha, CurrentExpectedSha256, StringComparison.OrdinalIgnoreCase);

            bool updateInstalled = false;

            // 1. Try remote update from Vercel / CDN with private authorization token and SHA-256 check
            try
            {
                using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(60.0) };

                var resp = await client.GetAsync(VersionEndpoint);
                if (resp.IsSuccessStatusCode)
                {
                    string json = await resp.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(json);
                    string remoteVer = doc.RootElement.TryGetProperty("version", out var v) ? v.GetString() ?? CurrentTargetVersion : CurrentTargetVersion;
                    string updateAuthUrl = doc.RootElement.TryGetProperty("updateAuthUrl", out var ua) ? ua.GetString() ?? "" : "";
                    string remoteSha = doc.RootElement.TryGetProperty("sha256", out var sh) ? sh.GetString() ?? "" : "";
                    string downloadUrl = doc.RootElement.TryGetProperty("downloadUrl", out var dl) ? dl.GetString() ?? DefaultDownloadUrl : DefaultDownloadUrl;

                    string cleanRemoteSha = remoteSha?.Trim().ToLowerInvariant() ?? "";
                    bool remoteShaValid = !string.IsNullOrWhiteSpace(cleanRemoteSha) && cleanRemoteSha.Length == 64;

                    if (remoteShaValid)
                    {
                        bool needsRemoteUpdate = !File.Exists(localExe) ||
                                                 (!string.IsNullOrEmpty(remoteVer) && remoteVer != currentLocalVer) ||
                                                 string.IsNullOrEmpty(localInstalledSha) ||
                                                 !string.Equals(localInstalledSha, cleanRemoteSha, StringComparison.OrdinalIgnoreCase);

                        if (needsRemoteUpdate)
                        {
                            string effectiveDownloadUrl = "";

                            // Request temporary updater authorization token if auth endpoint is provided
                            if (!string.IsNullOrEmpty(updateAuthUrl))
                            {
                                try
                                {
                                    string? installCred = LoadInstallationCredential();
                                    if (string.IsNullOrEmpty(installCred))
                                    {
#if NOVAX_DEV_NO_PAIRING
                                        // DEV build only: skip pairing and continue locally
                                        installCred = "DEV_LOCAL_BYPASS_TOKEN";
#else
                                        // First-run: initiate browser pairing to obtain installation credential
                                        installCred = await PerformBrowserPairingAsync(client, onProgress);
#endif
                                    }

                                    if (!string.IsNullOrEmpty(installCred))
                                    {
                                        using var authReq = new HttpRequestMessage(HttpMethod.Post, updateAuthUrl);
                                        authReq.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", installCred);

                                        var authResp = await client.SendAsync(authReq);
                                        if (authResp.IsSuccessStatusCode)
                                        {
                                            string authJson = await authResp.Content.ReadAsStringAsync();
                                            using var authDoc = JsonDocument.Parse(authJson);
                                            if (authDoc.RootElement.TryGetProperty("downloadEndpoint", out var ep))
                                            {
                                                string epStr = ep.GetString() ?? "";
                                                if (!string.IsNullOrWhiteSpace(epStr))
                                                {
                                                    if (epStr.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                                                    {
                                                        effectiveDownloadUrl = epStr;
                                                    }
                                                    else
                                                    {
                                                        var baseUri = new Uri(VersionEndpoint);
                                                        effectiveDownloadUrl = new Uri(baseUri, epStr).ToString();
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                                catch { }
                            }

#if NOVAX_DEV_NO_PAIRING
                            // DEV build: use verified embedded package directly for isolated local testing
                            effectiveDownloadUrl = "";
#else
                            // Fall back to direct downloadUrl or DefaultDownloadUrl if auth token was not obtained
                            if (string.IsNullOrEmpty(effectiveDownloadUrl))
                            {
                                effectiveDownloadUrl = !string.IsNullOrEmpty(downloadUrl) ? downloadUrl : DefaultDownloadUrl;
                            }
#endif

                            if (!string.IsNullOrEmpty(effectiveDownloadUrl))
                            {
                                onProgress(string.Format(loc.Get("Step_DownloadingUpdate", "Downloading latest NovaX update ({0}%)..."), 0), 50);

                                string tempFile = Path.Combine(Path.GetTempPath(), $"novax_update_{Guid.NewGuid():N}.zip");
                                if (File.Exists(tempFile)) { try { File.Delete(tempFile); } catch { } }

                                try
                                {
                                    using (var downloadResp = await client.GetAsync(effectiveDownloadUrl, HttpCompletionOption.ResponseHeadersRead))
                                    {
                                        downloadResp.EnsureSuccessStatusCode();
                                        long totalBytes = downloadResp.Content.Headers.ContentLength ?? -1;

                                        using var stream = await downloadResp.Content.ReadAsStreamAsync();
                                        using var fs = new FileStream(tempFile, FileMode.Create, FileAccess.Write, FileShare.None);

                                        byte[] buffer = new byte[81920];
                                        long totalRead = 0;
                                        int read;

                                        while ((read = await stream.ReadAsync(buffer, 0, buffer.Length)) > 0)
                                        {
                                            await fs.WriteAsync(buffer, 0, read);
                                            totalRead += read;

                                            if (totalBytes > 0)
                                            {
                                                double pct = (double)totalRead / totalBytes * 100.0;
                                                double barPct = 50.0 + (pct * 0.35);
                                                onProgress(string.Format(loc.Get("Step_DownloadingUpdate", "Downloading latest NovaX update ({0}%)..."), (int)pct), barPct);
                                            }
                                        }
                                    }

                                    // SHA-256 Fail-Closed Check: downloaded package must match remote version.json SHA exactly
                                    bool integrityPassed = false;
                                    string actualHash = "";
                                    using (var sha = SHA256.Create())
                                    using (var fsCheck = File.OpenRead(tempFile))
                                    {
                                        byte[] hashBytes = sha.ComputeHash(fsCheck);
                                        actualHash = Convert.ToHexString(hashBytes).ToLowerInvariant();
                                        if (string.Equals(actualHash, cleanRemoteSha, StringComparison.OrdinalIgnoreCase))
                                        {
                                            integrityPassed = true;
                                        }
                                    }

                                    if (integrityPassed)
                                    {
                                        onProgress(loc.Get("Step_Extracting", "Installing update files..."), 88);

                                        TerminateRunningNovaXProcesses();

                                        using var dlArchive = ZipFile.OpenRead(tempFile);
                                        SafeExtractApplicationArchive(dlArchive, binDir);

                                        File.WriteAllText(localVersionFile, json);
                                        File.WriteAllText(localReleaseShaFile, actualHash);
                                        updateInstalled = true;
                                        isOutdated = false;
                                    }
                                }
                                finally
                                {
                                    try { if (File.Exists(tempFile)) File.Delete(tempFile); } catch { }
                                }
                            }
                        }
                        else
                        {
                            // Already up to date
                            isOutdated = false;
                        }
                    }
                }
            }
            catch
            {
                // Network unavailable
            }

            // 2. Extract from verified embedded payload if installation is missing or outdated
            if (isOutdated && !updateInstalled)
            {
                try
                {
                    var asm = typeof(BootstrapperService).Assembly;
                    using var resStream = asm.GetManifestResourceStream("NovaX.Bootstrapper.Assets.NovaX_Latest.zip");
                    if (resStream != null)
                    {
                        using var memStream = new MemoryStream();
                        resStream.CopyTo(memStream);
                        memStream.Position = 0;

                        bool embeddedVerified = false;
                        using (var sha = SHA256.Create())
                        {
                            byte[] hashBytes = sha.ComputeHash(memStream);
                            string actualHash = Convert.ToHexString(hashBytes).ToLowerInvariant();
                            if (string.Equals(actualHash, CurrentExpectedSha256, StringComparison.OrdinalIgnoreCase))
                            {
                                embeddedVerified = true;
                            }
                        }

                        if (embeddedVerified)
                        {
                            memStream.Position = 0;
                            onProgress(loc.Get("Step_Extracting", "Installing update files..."), 85);

                            TerminateRunningNovaXProcesses();

                            using var archive = new ZipArchive(memStream, ZipArchiveMode.Read);
                            SafeExtractApplicationArchive(archive, binDir);

                            File.WriteAllText(localVersionFile, $"{{\"version\":\"{CurrentTargetVersion}\"}}");
                            File.WriteAllText(localReleaseShaFile, CurrentExpectedSha256);
                            updateInstalled = true;
                        }
                    }
                }
                catch { }
            }

            // AppData/bin is canonical — sync TO Downloads, then return canonical path directly
            if (File.Exists(localExe))
            {
                SyncToUserDownloads(localExe);
                return Path.GetFullPath(localExe);
            }

            // Last resort: find any available executable
            return FindNovaXExecutable();
        }

        public void SyncToUserDownloads(string sourceExe)
        {
            try
            {
                string sourceDir = Path.GetDirectoryName(sourceExe)!;
                string downloadsNovaX = GetUserDownloadsNovaXPath();
                if (!Directory.Exists(downloadsNovaX)) Directory.CreateDirectory(downloadsNovaX);

                // Avoid self-copy when sourceDir is already the downloads directory
                if (Directory.Exists(sourceDir) &&
                    !string.Equals(Path.GetFullPath(sourceDir), Path.GetFullPath(downloadsNovaX), StringComparison.OrdinalIgnoreCase))
                {
                    CopyDirectory(sourceDir, downloadsNovaX);
                }

                // Ensure bidirectional sync for config.json and tabs.json
                string appDataBin = GetAppBinDirectory();
                string appDataConfig = Path.Combine(appDataBin, "config.json");
                string downloadsConfig = Path.Combine(downloadsNovaX, "config.json");

                if (File.Exists(downloadsConfig) && !File.Exists(appDataConfig))
                {
                    File.Copy(downloadsConfig, appDataConfig, true);
                }
                else if (File.Exists(appDataConfig) && !File.Exists(downloadsConfig))
                {
                    File.Copy(appDataConfig, downloadsConfig, true);
                }
            }
            catch { }
        }

        private static void CopyDirectory(string sourceDir, string targetDir)
        {
            Directory.CreateDirectory(targetDir);
            foreach (var file in Directory.GetFiles(sourceDir))
            {
                string fileName = Path.GetFileName(file);
                string targetFilePath = Path.Combine(targetDir, fileName);

                // Preserve user-configured settings and tabs if already present in target directory
                if ((fileName.Equals("config.json", StringComparison.OrdinalIgnoreCase) || 
                     fileName.Equals("tabs.json", StringComparison.OrdinalIgnoreCase)) && 
                    File.Exists(targetFilePath))
                {
                    continue;
                }

                File.Copy(file, targetFilePath, true);
            }
            foreach (var subDir in Directory.GetDirectories(sourceDir))
            {
                string targetSubDir = Path.Combine(targetDir, Path.GetFileName(subDir));
                CopyDirectory(subDir, targetSubDir);
            }
        }

        public string? FindNovaXExecutable()
        {
            string appDataBin = GetAppBinDirectory();
            string canonicalExe = Path.Combine(appDataBin, "NovaX.exe");
            if (File.Exists(canonicalExe))
            {
                return Path.GetFullPath(canonicalExe);
            }

            string downloadsNovaX = GetUserDownloadsNovaXPath();
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;

            string[] candidates = new[]
            {
                Path.Combine(appDataBin, "NovaX.exe"),      // canonical — always preferred
                Path.Combine(downloadsNovaX, "NovaX.exe"),  // current V2.4.0
                Path.Combine(baseDir, "NovaX.exe")
            };

            foreach (var path in candidates)
            {
                if (File.Exists(path))
                {
                    return Path.GetFullPath(path);
                }
            }

            return null;
        }

        public bool LaunchNovaX(string exePath)
        {
            try
            {
                string canonicalExe = Path.Combine(GetAppBinDirectory(), "NovaX.exe");
                string targetExe = File.Exists(canonicalExe) ? canonicalExe : exePath;

                if (string.IsNullOrEmpty(targetExe) || !File.Exists(targetExe))
                {
                    targetExe = FindNovaXExecutable() ?? "";
                }

                if (string.IsNullOrEmpty(targetExe) || !File.Exists(targetExe))
                {
                    return false;
                }

                var psi = new ProcessStartInfo
                {
                    FileName = targetExe,
                    WorkingDirectory = Path.GetDirectoryName(targetExe) ?? GetAppBinDirectory(),
                    UseShellExecute = true
                };

                Process.Start(psi);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void SafeExtractApplicationArchive(ZipArchive archive, string destinationDir)
        {
            string canonicalDestDir = Path.GetFullPath(destinationDir);
            string destPrefix = canonicalDestDir.EndsWith(Path.DirectorySeparatorChar.ToString())
                ? canonicalDestDir
                : canonicalDestDir + Path.DirectorySeparatorChar;

            Directory.CreateDirectory(canonicalDestDir);

            foreach (var entry in archive.Entries)
            {
                string rawRelative = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
                string fullDestPath = Path.GetFullPath(Path.Combine(canonicalDestDir, rawRelative));

                // Zip Slip / Path traversal protection for all entries (files and directories)
                if (!fullDestPath.StartsWith(destPrefix, StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(fullDestPath, canonicalDestDir, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException($"ZIP entry traversal detected: '{entry.FullName}' escapes '{canonicalDestDir}'.");
                }

                // Directory entry
                if (string.IsNullOrEmpty(entry.Name))
                {
                    Directory.CreateDirectory(fullDestPath);
                    continue;
                }

                // Protect user data files from ever being overwritten
                if (string.Equals(entry.Name, "tabs_session.json", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(entry.Name, "config.json", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(entry.Name, "session.json", StringComparison.OrdinalIgnoreCase))
                {
                    if (File.Exists(fullDestPath)) continue;
                }

                string? parentDir = Path.GetDirectoryName(fullDestPath);
                if (!string.IsNullOrEmpty(parentDir) && !Directory.Exists(parentDir))
                {
                    Directory.CreateDirectory(parentDir);
                }

                // Clear read-only attribute if target file exists to ensure successful overwrite
                if (File.Exists(fullDestPath))
                {
                    try
                    {
                        var attrs = File.GetAttributes(fullDestPath);
                        if (attrs.HasFlag(FileAttributes.ReadOnly))
                        {
                            File.SetAttributes(fullDestPath, attrs & ~FileAttributes.ReadOnly);
                        }
                    }
                    catch { }
                }

                entry.ExtractToFile(fullDestPath, overwrite: true);
            }
        }
    }
}
