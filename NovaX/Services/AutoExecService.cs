using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using NovaX.Models;

namespace NovaX.Services
{
    public class AutoExecService
    {
        private static AutoExecService? _instance;
        public static AutoExecService Instance => _instance ??= new AutoExecService();

        public ObservableCollection<AutoExecItemModel> AutoExecScripts { get; } = new();

        public string AutoExecDirectory { get; private set; }

        public event Action? OnScriptsChanged;

        public AutoExecService()
        {
            AutoExecDirectory = Path.Combine(ScriptHubService.Instance.ScriptsDirectory, "AutoExecute");
            EnsureDirectoryExists();
            RefreshScripts();
        }

        public void EnsureDirectoryExists()
        {
            try
            {
                if (!Directory.Exists(AutoExecDirectory))
                {
                    Directory.CreateDirectory(AutoExecDirectory);
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"AutoExec directory notice: {ex.Message}");
            }
        }

        public void RefreshScripts()
        {
            EnsureDirectoryExists();
            AutoExecScripts.Clear();

            try
            {
                var files = Directory.GetFiles(AutoExecDirectory, "*.*", SearchOption.TopDirectoryOnly)
                    .Where(f => f.EndsWith(".lua", StringComparison.OrdinalIgnoreCase) ||
                                f.EndsWith(".luau", StringComparison.OrdinalIgnoreCase) ||
                                f.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) ||
                                f.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(f => Path.GetFileName(f));

                foreach (var file in files)
                {
                    var fileInfo = new FileInfo(file);
                    bool isEnabled = !file.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase);

                    string cleanName = Path.GetFileName(file);
                    if (cleanName.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase))
                    {
                        cleanName = cleanName.Substring(0, cleanName.Length - ".disabled".Length);
                    }

                    string preview = "";
                    try
                    {
                        preview = File.ReadAllText(file);
                        if (preview.Length > 80) preview = preview.Substring(0, 80).Replace("\r", " ").Replace("\n", " ") + "...";
                    }
                    catch { }

                    AutoExecScripts.Add(new AutoExecItemModel
                    {
                        Name = cleanName,
                        FilePath = file,
                        IsEnabled = isEnabled,
                        SizeFormatted = $"{fileInfo.Length / 1024.0:F1} KB",
                        LastModifiedFormatted = fileInfo.LastWriteTime.ToString("MMM dd, HH:mm"),
                        ContentSnippet = preview
                    });
                }

                OnScriptsChanged?.Invoke();
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[AutoExec] Failed to scan scripts: {ex.Message}");
            }
        }

        public bool ToggleScript(AutoExecItemModel script)
        {
            try
            {
                if (!File.Exists(script.FilePath)) return false;

                string dir = Path.GetDirectoryName(script.FilePath)!;
                string newPath;

                if (script.IsEnabled)
                {
                    // Disable it by adding .disabled
                    newPath = script.FilePath.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase) 
                        ? script.FilePath 
                        : script.FilePath + ".disabled";
                }
                else
                {
                    // Enable it by removing .disabled
                    newPath = script.FilePath.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase)
                        ? script.FilePath.Substring(0, script.FilePath.Length - ".disabled".Length)
                        : script.FilePath;
                }

                if (script.FilePath != newPath)
                {
                    File.Move(script.FilePath, newPath, true);
                    script.FilePath = newPath;
                    LogService.Instance.Info($"[AutoExec] Script '{script.Name}' is now {(script.IsEnabled ? "Enabled" : "Disabled")}");
                    OnScriptsChanged?.Invoke();
                    return true;
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[AutoExec] Toggle failed: {ex.Message}");
            }
            return false;
        }

        public bool CreateScript(string name, string code = "")
        {
            try
            {
                name = name.Trim();
                if (!name.EndsWith(".lua", StringComparison.OrdinalIgnoreCase) &&
                    !name.EndsWith(".luau", StringComparison.OrdinalIgnoreCase))
                {
                    name += ".lua";
                }

                string target = Path.Combine(AutoExecDirectory, name);
                File.WriteAllText(target, string.IsNullOrWhiteSpace(code) ? "-- Auto-Execute Script\nprint(\"NovaX AutoExec: " + name + " loaded!\")\n" : code);
                RefreshScripts();
                LogService.Instance.Success($"[AutoExec] Created new script '{name}'");
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[AutoExec] Creation failed: {ex.Message}");
                return false;
            }
        }

        public bool DeleteScript(AutoExecItemModel script)
        {
            try
            {
                bool deleted = false;
                if (File.Exists(script.FilePath))
                {
                    File.Delete(script.FilePath);
                    deleted = true;
                }

                // Check and delete disabled variant if exists
                string disabledPath = script.FilePath.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase)
                    ? script.FilePath
                    : script.FilePath + ".disabled";
                if (File.Exists(disabledPath))
                {
                    File.Delete(disabledPath);
                    deleted = true;
                }

                string cleanPath = script.FilePath.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase)
                    ? script.FilePath.Substring(0, script.FilePath.Length - ".disabled".Length)
                    : script.FilePath;
                if (File.Exists(cleanPath))
                {
                    File.Delete(cleanPath);
                    deleted = true;
                }

                if (deleted)
                {
                    AutoExecScripts.Remove(script);
                    LogService.Instance.Info($"[AutoExec] Deleted script '{script.Name}'");
                    OnScriptsChanged?.Invoke();
                    return true;
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[AutoExec] Delete failed: {ex.Message}");
            }
            return false;
        }

        public void OpenFolder()
        {
            try
            {
                EnsureDirectoryExists();
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = AutoExecDirectory,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[AutoExec] Failed to open folder: {ex.Message}");
            }
        }
    }
}
