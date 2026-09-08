using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace NovaX.Services
{
    public class TabBackupItem
    {
        public string Title { get; set; } = "Script.lua";
        public string Code { get; set; } = "";
    }

    public class NovaXBackupBundle
    {
        public string AppVersion { get; set; } = "2.1.0";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public List<TabBackupItem> Tabs { get; set; } = new();
        public Dictionary<string, string> SavedScripts { get; set; } = new();
        public string SettingsJson { get; set; } = "{}";
    }

    public class BackupService
    {
        private static BackupService? _instance;
        public static BackupService Instance => _instance ??= new BackupService();

        public async Task<bool> ExportBackupAsync(string targetPath, List<TabBackupItem> currentTabs)
        {
            try
            {
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string scriptsDir = Path.Combine(localAppData, "NovaX", "scripts");
                string configPath = Path.Combine(localAppData, "NovaX", "config", "settings.json");

                var bundle = new NovaXBackupBundle
                {
                    AppVersion = "2.1.0",
                    CreatedAt = DateTime.UtcNow,
                    Tabs = currentTabs
                };

                if (File.Exists(configPath))
                {
                    bundle.SettingsJson = await File.ReadAllTextAsync(configPath);
                }

                if (Directory.Exists(scriptsDir))
                {
                    foreach (var file in Directory.GetFiles(scriptsDir, "*.*", SearchOption.AllDirectories))
                    {
                        try
                        {
                            string relPath = Path.GetRelativePath(scriptsDir, file);
                            string content = await File.ReadAllTextAsync(file);
                            bundle.SavedScripts[relPath] = content;
                        }
                        catch { }
                    }
                }

                string json = JsonSerializer.Serialize(bundle, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(targetPath, json);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<NovaXBackupBundle?> ImportBackupAsync(string sourcePath)
        {
            try
            {
                if (!File.Exists(sourcePath)) return null;

                string json = await File.ReadAllTextAsync(sourcePath);
                var bundle = JsonSerializer.Deserialize<NovaXBackupBundle>(json);
                if (bundle == null) return null;

                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string scriptsDir = Path.Combine(localAppData, "NovaX", "scripts");
                string configPath = Path.Combine(localAppData, "NovaX", "config", "settings.json");

                if (!Directory.Exists(scriptsDir)) Directory.CreateDirectory(scriptsDir);

                // Restore saved scripts
                foreach (var kvp in bundle.SavedScripts)
                {
                    try
                    {
                        string fullPath = Path.Combine(scriptsDir, kvp.Key);
                        string? dir = Path.GetDirectoryName(fullPath);
                        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                        await File.WriteAllTextAsync(fullPath, kvp.Value);
                    }
                    catch { }
                }

                // Restore settings
                if (!string.IsNullOrEmpty(bundle.SettingsJson) && bundle.SettingsJson != "{}")
                {
                    string? configDir = Path.GetDirectoryName(configPath);
                    if (!string.IsNullOrEmpty(configDir) && !Directory.Exists(configDir)) Directory.CreateDirectory(configDir);
                    await File.WriteAllTextAsync(configPath, bundle.SettingsJson);
                }

                return bundle;
            }
            catch
            {
                return null;
            }
        }
    }
}
