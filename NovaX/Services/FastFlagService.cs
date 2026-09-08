using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using NovaX.Models;

namespace NovaX.Services
{
    public class FastFlagService
    {
        private static FastFlagService? _instance;
        public static FastFlagService Instance => _instance ??= new FastFlagService();

        public Dictionary<string, object> CurrentFlags { get; private set; } = new(StringComparer.OrdinalIgnoreCase);

        public int CurrentFpsTarget { get; private set; } = 240;
        public bool IsPotatoMode { get; private set; } = false;
        public bool IsTelemetryBlocked { get; private set; } = true;
        public bool IsFutureLighting { get; private set; } = false;

        public event Action? OnFlagsUpdated;

        public FastFlagService()
        {
            LoadFlags();
        }

        public List<string> GetClientSettingsFilePaths()
        {
            var paths = new List<string>();
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

            // 1. Official Roblox
            paths.Add(Path.Combine(localAppData, "Roblox", "ClientSettings", "ClientAppSettings.json"));

            // 2. Roblox Versions directories
            string robloxVersionsDir = Path.Combine(localAppData, "Roblox", "Versions");
            if (Directory.Exists(robloxVersionsDir))
            {
                foreach (var dir in Directory.GetDirectories(robloxVersionsDir))
                {
                    paths.Add(Path.Combine(dir, "ClientSettings", "ClientAppSettings.json"));
                }
            }

            // 3. Bloxstrap
            paths.Add(Path.Combine(localAppData, "Bloxstrap", "Modifications", "ClientSettings", "ClientAppSettings.json"));

            // 4. Fishstrap
            paths.Add(Path.Combine(localAppData, "Fishstrap", "ClientSettings", "ClientAppSettings.json"));

            // 5. Voidstrap
            paths.Add(Path.Combine(localAppData, "Voidstrap", "ClientSettings", "ClientAppSettings.json"));

            return paths;
        }

        public void LoadFlags()
        {
            CurrentFlags.Clear();
            try
            {
                var paths = GetClientSettingsFilePaths();
                foreach (var path in paths)
                {
                    if (File.Exists(path))
                    {
                        string json = File.ReadAllText(path);
                        using var doc = JsonDocument.Parse(json);
                        foreach (var prop in doc.RootElement.EnumerateObject())
                        {
                            switch (prop.Value.ValueKind)
                            {
                                case JsonValueKind.String:
                                    CurrentFlags[prop.Name] = prop.Value.GetString() ?? "";
                                    break;
                                case JsonValueKind.Number:
                                    if (prop.Value.TryGetInt64(out long lVal))
                                        CurrentFlags[prop.Name] = lVal;
                                    else if (prop.Value.TryGetDouble(out double dVal))
                                        CurrentFlags[prop.Name] = dVal;
                                    break;
                                case JsonValueKind.True:
                                case JsonValueKind.False:
                                    CurrentFlags[prop.Name] = prop.Value.GetBoolean();
                                    break;
                            }
                        }
                        break;
                    }
                }

                // Parse FPS
                if (CurrentFlags.TryGetValue("DFIntTaskSchedulerTargetFps", out var fpsObj))
                {
                    if (int.TryParse(fpsObj.ToString(), out int fpsVal))
                    {
                        CurrentFpsTarget = fpsVal;
                    }
                }

                // Parse Potato mode
                IsPotatoMode = CurrentFlags.TryGetValue("FFlagDebugDisableDeferredShading", out var defObj) && defObj.ToString()?.ToLower() == "true";

                // Parse Telemetry
                IsTelemetryBlocked = CurrentFlags.TryGetValue("FStringCrashUploadToBacktracePercentage", out var telObj) && telObj.ToString() == "0";

                // Parse Future lighting
                IsFutureLighting = CurrentFlags.TryGetValue("FFlagDebugForceFutureIsBrightPhase3", out var futObj) && futObj.ToString()?.ToLower() == "true";
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"Notice while reading ClientAppSettings: {ex.Message}");
            }
        }

        public void SetTargetFps(int targetFps)
        {
            CurrentFpsTarget = targetFps;
            if (targetFps >= 9999 || targetFps <= 0)
            {
                CurrentFlags["DFIntTaskSchedulerTargetFps"] = 99999;
            }
            else
            {
                CurrentFlags["DFIntTaskSchedulerTargetFps"] = targetFps;
            }
            SaveAll();
            LogService.Instance.Success($"[FastFlags] Set FPS target to {(targetFps >= 9999 || targetFps <= 0 ? "Unlimited" : targetFps + " FPS")}");
        }

        public void SetPotatoMode(bool enabled)
        {
            IsPotatoMode = enabled;
            if (enabled)
            {
                CurrentFlags["FFlagDebugDisableDeferredShading"] = "True";
                CurrentFlags["DFFlagDisablePostFx"] = "True";
                CurrentFlags["FIntRenderShadowMapBias"] = "0";
                CurrentFlags["FFlagGlobalWindRendering"] = "False";
            }
            else
            {
                CurrentFlags.Remove("FFlagDebugDisableDeferredShading");
                CurrentFlags.Remove("DFFlagDisablePostFx");
                CurrentFlags.Remove("FIntRenderShadowMapBias");
                CurrentFlags.Remove("FFlagGlobalWindRendering");
            }
            SaveAll();
            LogService.Instance.Success($"[FastFlags] Potato Performance Mode: {(enabled ? "Enabled" : "Disabled")}");
        }

        public void SetTelemetryBlock(bool enabled)
        {
            IsTelemetryBlocked = enabled;
            if (enabled)
            {
                CurrentFlags["FStringCrashUploadToBacktracePercentage"] = "0";
                CurrentFlags["FStringCrashUploadToBacktraceBlackholeToken"] = "0";
                CurrentFlags["FFlagDebugDisableTelemetry"] = "True";
            }
            else
            {
                CurrentFlags.Remove("FStringCrashUploadToBacktracePercentage");
                CurrentFlags.Remove("FStringCrashUploadToBacktraceBlackholeToken");
                CurrentFlags.Remove("FFlagDebugDisableTelemetry");
            }
            SaveAll();
            LogService.Instance.Success($"[FastFlags] Telemetry Blocker: {(enabled ? "Enabled" : "Disabled")}");
        }

        public void SetFutureLighting(bool enabled)
        {
            IsFutureLighting = enabled;
            if (enabled)
            {
                CurrentFlags["FFlagDebugForceFutureIsBrightPhase3"] = "True";
            }
            else
            {
                CurrentFlags.Remove("FFlagDebugForceFutureIsBrightPhase3");
            }
            SaveAll();
            LogService.Instance.Success($"[FastFlags] Future Lighting: {(enabled ? "Enabled" : "Disabled")}");
        }

        public string GetRawJson()
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            return JsonSerializer.Serialize(CurrentFlags, options);
        }

        public bool ApplyRawJson(string json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                CurrentFlags.Clear();
                foreach (var prop in doc.RootElement.EnumerateObject())
                {
                    switch (prop.Value.ValueKind)
                    {
                        case JsonValueKind.String:
                            CurrentFlags[prop.Name] = prop.Value.GetString() ?? "";
                            break;
                        case JsonValueKind.Number:
                            if (prop.Value.TryGetInt64(out long lVal))
                                CurrentFlags[prop.Name] = lVal;
                            else if (prop.Value.TryGetDouble(out double dVal))
                                CurrentFlags[prop.Name] = dVal;
                            break;
                        case JsonValueKind.True:
                        case JsonValueKind.False:
                            CurrentFlags[prop.Name] = prop.Value.GetBoolean();
                            break;
                    }
                }
                SaveAll();
                LogService.Instance.Success("[FastFlags] Applied custom JSON configuration");
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[FastFlags] Invalid JSON syntax: {ex.Message}");
                return false;
            }
        }

        public void SaveAll()
        {
            try
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                string json = JsonSerializer.Serialize(CurrentFlags, options);

                var paths = GetClientSettingsFilePaths();
                int savedCount = 0;

                foreach (var path in paths)
                {
                    try
                    {
                        string? dir = Path.GetDirectoryName(path);
                        if (!string.IsNullOrEmpty(dir))
                        {
                            Directory.CreateDirectory(dir);
                            File.WriteAllText(path, json);
                            savedCount++;
                        }
                    }
                    catch { }
                }

                OnFlagsUpdated?.Invoke();
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[FastFlags] Save failed: {ex.Message}");
            }
        }
    }
}
