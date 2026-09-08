using System;
using System.Diagnostics;
using System.IO;
using System.Web;
using Microsoft.Win32;

namespace NovaX.Services
{
    public class ProtocolService
    {
        private static ProtocolService? _instance;
        public static ProtocolService Instance => _instance ??= new ProtocolService();

        public void RegisterProtocol()
        {
            try
            {
                string exePath = Process.GetCurrentProcess().MainModule?.FileName ?? "";
                if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath)) return;

                using var key = Registry.CurrentUser.CreateSubKey(@"Software\Classes\novax");
                if (key != null)
                {
                    key.SetValue("", "URL:NovaX Protocol");
                    key.SetValue("URL Protocol", "");

                    using var iconKey = key.CreateSubKey("DefaultIcon");
                    iconKey?.SetValue("", $"{exePath},0");

                    using var shellKey = key.CreateSubKey(@"shell\open\command");
                    shellKey?.SetValue("", $"\"{exePath}\" \"%1\"");
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"Could not register novax:// protocol: {ex.Message}");
            }
        }

        public bool TryParseProtocolUri(string rawUri, out string scriptCode, out string scriptUrl, out string title)
        {
            scriptCode = string.Empty;
            scriptUrl = string.Empty;
            title = "Imported Script";

            if (string.IsNullOrWhiteSpace(rawUri)) return false;

            try
            {
                if (!rawUri.StartsWith("novax://", StringComparison.OrdinalIgnoreCase)) return false;

                var uri = new Uri(rawUri);
                var query = HttpUtility.ParseQueryString(uri.Query);

                if (!string.IsNullOrEmpty(query["title"]))
                {
                    title = query["title"]!;
                }

                if (!string.IsNullOrEmpty(query["url"]))
                {
                    scriptUrl = query["url"]!;
                    return true;
                }

                if (!string.IsNullOrEmpty(query["code"]))
                {
                    scriptCode = query["code"]!;
                    return true;
                }

                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
