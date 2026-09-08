using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;
using NovaX.Bootstrapper.Services;

namespace NovaX.Bootstrapper
{
    public partial class MainWindow : Window
    {
        private bool _isBootstrapping = false;
        private string? _pendingExePath = null;
        private bool _hasLaunched = false;

        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            ApplyLocalization();
            StartBootstrapSequence();
        }

        private void ApplyLocalization()
        {
            var loc = BootstrapperLocalizationService.Instance;
            txtTitle.Text = loc.Get("App_Title", "NovaX Bootstrapper V2.3.5");
            txtTagline.Text = loc.Get("Tagline", "NEXT-GEN LUAU EXECUTION ENGINE");
            btnMinimize.ToolTip = loc.Get("ToolTip_Minimize", "Minimize");
            btnClose.ToolTip = loc.Get("ToolTip_Close", "Close");
            txtRetryBtn.Text = loc.Get("Btn_Retry", "Retry");

            txtNoticeTitle.Text = loc.Get("Notice_Title", "NovaX V2.3.5 Ready!");
            txtNoticeDesc.Text = loc.Get("Notice_Desc", "NovaX V2.3.5 has been installed and saved to your Downloads folder for easy access.");
            txtNoticeBtnLaunch.Text = loc.Get("Notice_Btn_Launch", "Open NovaX V2.3.5");
        }

        private async void StartBootstrapSequence()
        {
            if (_isBootstrapping) return;
            _isBootstrapping = true;

            panelProgress.Visibility = Visibility.Visible;
            panelNotice.Visibility = Visibility.Collapsed;
            gridErrorAction.Visibility = Visibility.Collapsed;

            var loc = BootstrapperLocalizationService.Instance;
            var bootService = BootstrapperService.Instance;

            try
            {
                // Step 1: Initializing
                SetStatus(loc.Get("Step_Init", "Initializing NovaX bootstrap environment..."), 15);
                await Task.Delay(250);

                // Step 2: Auto-detect & Auto-install dependencies (WebView2 Runtime & VC++ Redistributable)
                SetStatus(loc.Get("Step_WebView2", "Checking dependencies & WebView2 Runtime..."), 25);
                await Task.Run(async () => await bootService.EnsureDependenciesAsync((msg, pct) =>
                {
                    SetStatus(msg, pct);
                }));
                await Task.Delay(200);

                // Step 3: Verify Folders & Integrity
                SetStatus(loc.Get("Step_Integrity", "Verifying NovaX core files & workspace directories..."), 40);
                await Task.Run(() => bootService.EnsureDirectories());
                await Task.Delay(200);

                // Step 4: Check for Remote Updates and Sync
                SetStatus(loc.Get("Step_CheckingUpdates", "Checking for latest NovaX updates..."), 50);
                string? exePath = await Task.Run(() => bootService.CheckAndUpdateNovaXAsync((msg, pct) =>
                {
                    SetStatus(msg, pct);
                }));

                // Step 5: Sync Protocols & FastFlags
                SetStatus(loc.Get("Step_Protocols", "Syncing FastFlags & engine protocols..."), 95);
                await Task.Delay(200);

                if (string.IsNullOrEmpty(exePath))
                {
                    SetStatus(loc.Get("Status_Error_NotFound", "Error: NovaX.exe binary not found."), 90, isError: true);
                    gridErrorAction.Visibility = Visibility.Visible;
                    _isBootstrapping = false;
                    return;
                }

                SetStatus(loc.Get("Step_Ready", "Ready! Launching NovaX V2.3.5..."), 100);
                await Task.Delay(300);

                _pendingExePath = exePath;

                // Step 6: Show Completion Notice Card before closing
                await ShowCompletionNoticeAsync(exePath);
            }
            catch (Exception ex)
            {
                SetStatus(string.Format(loc.Get("Status_Error_Generic", "Bootstrap error: {0}"), ex.Message), 90, isError: true);
                gridErrorAction.Visibility = Visibility.Visible;
                _isBootstrapping = false;
            }
        }

        private async Task ShowCompletionNoticeAsync(string exePath)
        {
            var loc = BootstrapperLocalizationService.Instance;
            var bootService = BootstrapperService.Instance;

            panelProgress.Visibility = Visibility.Collapsed;
            panelNotice.Visibility = Visibility.Visible;

            string downloadsFolder = bootService.GetUserDownloadsNovaXPath();
            txtNoticePath.Text = downloadsFolder;

            // Countdown: 3 -> 2 -> 1 -> Launch
            for (int i = 3; i >= 1; i--)
            {
                if (_hasLaunched) return;
                txtAutoLaunchCountdown.Text = string.Format(loc.Get("Notice_Auto_Countdown", "Auto-launching in {0}s..."), i);
                await Task.Delay(1000);
            }

            if (!_hasLaunched)
            {
                ExecuteLaunchAndExit(exePath);
            }
        }

        private void BtnLaunchNotice_Click(object sender, RoutedEventArgs e)
        {
            if (_hasLaunched) return;
            string targetExe = !string.IsNullOrEmpty(_pendingExePath) && File.Exists(_pendingExePath)
                ? _pendingExePath
                : Path.Combine(BootstrapperService.Instance.GetAppBinDirectory(), "NovaX.exe");
            ExecuteLaunchAndExit(targetExe);
        }

        private async void ExecuteLaunchAndExit(string exePath)
        {
            if (_hasLaunched) return;

            var bootService = BootstrapperService.Instance;
            string canonicalExe = Path.Combine(bootService.GetAppBinDirectory(), "NovaX.exe");
            string targetExe = File.Exists(canonicalExe) ? canonicalExe : exePath;

            if (string.IsNullOrEmpty(targetExe) || !File.Exists(targetExe))
            {
                targetExe = bootService.FindNovaXExecutable() ?? "";
            }

            if (string.IsNullOrEmpty(targetExe) || !File.Exists(targetExe))
            {
                return;
            }

            _hasLaunched = true;
            bool launched = bootService.LaunchNovaX(targetExe);
            if (!launched)
            {
                _hasLaunched = false;
                return;
            }

            var fadeAnim = new DoubleAnimation
            {
                From = 1.0,
                To = 0.0,
                Duration = TimeSpan.FromMilliseconds(250),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
            };

            BeginAnimation(OpacityProperty, fadeAnim);
            await Task.Delay(260);
            Application.Current.Shutdown();
        }

        private void SetStatus(string message, double percentage, bool isError = false)
        {
            Dispatcher.Invoke(() =>
            {
                txtStatus.Text = message;
                txtStatus.Foreground = isError ? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(239, 68, 68)) : new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(203, 213, 225));
                txtPercent.Text = $"{(int)percentage}%";

                double trackWidth = 474;
                double targetWidth = (percentage / 100.0) * trackWidth;

                var anim = new DoubleAnimation
                {
                    To = targetWidth,
                    Duration = TimeSpan.FromMilliseconds(220),
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
                };

                pbIndicator.BeginAnimation(WidthProperty, anim);
            });
        }

        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                DragMove();
            }
        }

        private void BtnMinimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        private void BtnRetry_Click(object sender, RoutedEventArgs e)
        {
            StartBootstrapSequence();
        }
    }
}
