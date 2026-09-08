using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using NovaX.Models;

namespace NovaX.Services
{
    public class ConfigService
    {
        private static ConfigService? _instance;
        public static ConfigService Instance => _instance ??= new ConfigService();

        private readonly string _configFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");
        public SettingsModel Settings { get; private set; } = new SettingsModel();

        public bool IsFreshInstall { get; private set; } = false;
        public bool ShouldShowWelcome => IsFreshInstall && !Settings.HasCompletedWelcome && !Settings.FirstRunCompleted;

        public ConfigService()
        {
            Load();
        }

        public void MarkWelcomeCompleted()
        {
            Settings.HasCompletedWelcome = true;
            Settings.FirstRunCompleted = true;
            IsFreshInstall = false;
            Save();
        }

        public static string[] GetCandidatePaths()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

            return new[]
            {
                Path.Combine(baseDir, "config.json"),
                Path.Combine(userProfile, "Downloads", "NovaX V2.2.3", "config.json"),
                Path.Combine(userProfile, "Downloads", "NovaX V2.2.2", "config.json"),
                Path.Combine(userProfile, "Downloads", "NovaX V2.2.1", "config.json"),
                Path.Combine(userProfile, "Downloads", "NovaX V2.2", "config.json"),
                Path.Combine(userProfile, "Downloads", "NovaX V2.1", "config.json"),
                Path.Combine(localAppData, "NovaX", "bin", "config.json"),
                Path.Combine(localAppData, "NovaX", "config.json"),
                Path.Combine(localAppData, "NovaX", "config", "settings.json")
            };
        }

        public static bool HasExistingUserData()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

                foreach (var p in GetCandidatePaths())
                {
                    if (File.Exists(p)) return true;
                }

                string[] sessionFiles = new[]
                {
                    Path.Combine(baseDir, "tabs_session.json"),
                    Path.Combine(localAppData, "NovaX", "tabs_session.json"),
                    Path.Combine(localAppData, "NovaX", "session.json")
                };
                foreach (var s in sessionFiles)
                {
                    if (File.Exists(s)) return true;
                }

                string[] userDirs = new[]
                {
                    Path.Combine(baseDir, "scripts"),
                    Path.Combine(baseDir, "workspace"),
                    Path.Combine(localAppData, "NovaX", "scripts"),
                    Path.Combine(localAppData, "NovaX", "workspace")
                };
                foreach (var d in userDirs)
                {
                    if (Directory.Exists(d) && Directory.EnumerateFileSystemEntries(d).Any())
                    {
                        return true;
                    }
                }
            }
            catch { }

            return false;
        }

        public void Load()
        {
            try
            {
                bool hasUserData = HasExistingUserData();
                string[] paths = GetCandidatePaths();
                bool loadedAny = false;

                foreach (var p in paths)
                {
                    if (File.Exists(p))
                    {
                        try
                        {
                            string json = File.ReadAllText(p);
                            if (!string.IsNullOrWhiteSpace(json))
                            {
                                var loaded = JsonSerializer.Deserialize<SettingsModel>(json);
                                if (loaded != null)
                                {
                                    Settings = loaded;
                                    loadedAny = true;
                                    break;
                                }
                            }
                        }
                        catch { }
                    }
                }

                if (!loadedAny)
                {
                    Settings = new SettingsModel();
                    IsFreshInstall = !hasUserData;
                }
                else
                {
                    IsFreshInstall = false;
                }

                // If upgrading from an existing installation or user data exists, preserve existing user state
                if (loadedAny || hasUserData)
                {
                    Settings.HasCompletedWelcome = true;
                    Settings.FirstRunCompleted = true;
                }

                Save();
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"Failed to load config: {ex.Message}");
                Settings = new SettingsModel();
                IsFreshInstall = false;
            }
        }

        public void Save()
        {
            try
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                string json = JsonSerializer.Serialize(Settings, options);

                string[] paths = GetCandidatePaths();
                foreach (var p in paths)
                {
                    try
                    {
                        string dir = Path.GetDirectoryName(p)!;
                        if (Directory.Exists(dir))
                        {
                            File.WriteAllText(p, json);
                        }
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"Failed to save config: {ex.Message}");
            }
        }
    }
}
