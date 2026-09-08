using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace NovaX
{
    public partial class App : Application
    {
        public static string[] StartupArgs { get; private set; } = Array.Empty<string>();

        protected override void OnStartup(StartupEventArgs e)
        {
            StartupArgs = e.Args;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
            DispatcherUnhandledException += App_DispatcherUnhandledException;
            TaskScheduler.UnobservedTaskException += (s, args) =>
            {
                LogCrash(args.Exception);
                args.SetObserved();
            };

            try
            {
                string wsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "workspace");
                if (Directory.Exists(wsDir))
                {
                    string rclLog = Path.Combine(wsDir, "rcl.log");
                    if (File.Exists(rclLog))
                    {
                        try { File.Delete(rclLog); } catch { }
                    }
                }
            }
            catch { }

            string lang = Services.ConfigService.Instance.Settings.Language ?? "en";
            Services.LocalizationService.Instance.ApplyLanguage(lang);

            Services.ProtocolService.Instance.RegisterProtocol();

            base.OnStartup(e);
        }

        private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            LogCrash(e.Exception);
            e.Handled = true;
        }

        private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception ex)
            {
                LogCrash(ex);
            }
        }

        private void LogCrash(Exception ex)
        {
            try
            {
                string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log");
                string log = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] CRASH: {ex.Message}\nStackTrace:\n{ex.StackTrace}\n\n";
                File.AppendAllText(logPath, log);
            }
            catch { }
        }
    }
}
