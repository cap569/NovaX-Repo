using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using NovaX.Bootstrapper.Services;

namespace NovaX.Bootstrapper
{
    public partial class MainWindow : Window
    {
        private enum BootstrapperActionState { Install, Update, Launch }

        private bool _isBootstrapping = false;
        private string? _pendingExePath = null;
        private bool _hasLaunched = false;
        private BootstrapperActionState _actionState = BootstrapperActionState.Install;

        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            RefreshInstallationState();
            ApplyLocalization();
        }

        private void RefreshInstallationState()
        {
            var bootService = BootstrapperService.Instance;
            string binDir = bootService.GetAppBinDirectory();
            string localExe = Path.Combine(binDir, "NovaX.exe");
            string localVersionFile = Path.Combine(binDir, "version.json");
            string localReleaseShaFile = Path.Combine(binDir, "release_sha.dat");

            if (!File.Exists(localExe))
            {
                _actionState = BootstrapperActionState.Install;
                return;
            }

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

            string localInstalledSha = "";
            try
            {
                if (File.Exists(localReleaseShaFile))
                    localInstalledSha = File.ReadAllText(localReleaseShaFile).Trim().ToLowerInvariant();
            }
            catch { }

            bool isOutdated = currentLocalVer != BootstrapperService.CurrentTargetVersion ||
                              !string.Equals(localInstalledSha, BootstrapperService.CurrentExpectedSha256, StringComparison.OrdinalIgnoreCase);

            _actionState = isOutdated ? BootstrapperActionState.Update : BootstrapperActionState.Launch;
        }

        private void ApplyLocalization()
        {
            var loc = BootstrapperLocalizationService.Instance;
#if NOVAX_DEV_NO_PAIRING
            txtTitle.Text = "NovaX Bootstrapper v2.4.0 DEV";
            txtTagline.Text = "PAIRING DISABLED - LOCAL DEV BUILD";
#else
            txtTitle.Text = loc.Get("App_Title", "NovaX Bootstrapper V2.4.0");
            txtTagline.Text = loc.Get("Tagline", "NEXT-GEN LUAU EXECUTION ENGINE");
#endif
            btnMinimize.ToolTip = loc.Get("ToolTip_Minimize", "Minimize");
            btnClose.ToolTip = loc.Get("ToolTip_Close", "Close");
            txtRetryBtn.Text = loc.Get("Btn_Retry", "Retry");

            // Sync language radio buttons
            if (rbLangEn != null) rbLangEn.IsChecked = loc.CurrentLanguage == "en";
            if (rbLangPt != null) rbLangPt.IsChecked = loc.CurrentLanguage == "pt-BR";
            if (rbLangEs != null) rbLangEs.IsChecked = loc.CurrentLanguage == "es";

            txtNoticeTitle.Text = loc.Get("Notice_Title", "NovaX V2.4.0 Ready!");
            txtNoticeDesc.Text = loc.Get("Notice_Desc", "NovaX V2.4.0 has been installed and saved to your Downloads folder for easy access.");
            txtNoticeBtnLaunch.Text = loc.Get("Notice_Btn_Launch", "Open NovaX V2.4.0");
            txtRepair.Text = loc.Get("Btn_Repair", "Repair");

            if (!_isBootstrapping)
            {
                switch (_actionState)
                {
                    case BootstrapperActionState.Install:
                        txtMainAction.Text = loc.Get("Btn_Install", "Install");
                        if (iconMainAction != null && TryFindResource("GeoDownload") is System.Windows.Media.Geometry geoDl)
                            iconMainAction.Data = geoDl;
                        txtStatus.Text = loc.Get("Status_NotInstalled", "Ready to install NovaX V2.4.0");
                        btnRepair.Visibility = Visibility.Collapsed;
                        break;
                    case BootstrapperActionState.Update:
                        txtMainAction.Text = loc.Get("Btn_Update", "Update");
                        if (iconMainAction != null && TryFindResource("GeoRefresh") is System.Windows.Media.Geometry geoRef)
                            iconMainAction.Data = geoRef;
                        txtStatus.Text = loc.Get("Status_UpdateAvailable", "Update available for NovaX V2.4.0");
                        btnRepair.Visibility = Visibility.Collapsed;
                        break;
                    case BootstrapperActionState.Launch:
                        txtMainAction.Text = loc.Get("Btn_Launch", "Launch");
                        if (iconMainAction != null && TryFindResource("GeoPlay") is System.Windows.Media.Geometry geoPlay)
                            iconMainAction.Data = geoPlay;
                        txtStatus.Text = loc.Get("Status_Installed", "NovaX V2.4.0 is installed and ready");
                        btnRepair.Visibility = Visibility.Visible;
                        break;
                }
            }
        }

        private void RbLang_Click(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton rb && rb.Tag is string lang)
            {
                BootstrapperLocalizationService.Instance.SetLanguage(lang);
                ApplyLocalization();
            }
        }

        private void BtnMainAction_Click(object sender, RoutedEventArgs e)
        {
            if (_actionState == BootstrapperActionState.Launch)
            {
                string targetExe = Path.Combine(BootstrapperService.Instance.GetAppBinDirectory(), "NovaX.exe");
                ExecuteLaunchAndExit(targetExe);
            }
            else
            {
                if (badgePercent != null) badgePercent.Visibility = Visibility.Visible;
                btnMainAction.IsEnabled = false;
                btnRepair.IsEnabled = false;
                StartBootstrapSequence();
            }
        }

        private void BtnRepair_Click(object sender, RoutedEventArgs e)
        {
            if (badgePercent != null) badgePercent.Visibility = Visibility.Visible;
            btnMainAction.IsEnabled = false;
            btnRepair.IsEnabled = false;
            StartBootstrapSequence();
        }

        private async void StartBootstrapSequence()
        {
            if (_isBootstrapping) return;
            _isBootstrapping = true;

            panelProgress.Visibility = Visibility.Visible;
            panelNotice.Visibility = Visibility.Collapsed;
            gridErrorAction.Visibility = Visibility.Collapsed;
            if (badgePercent != null) badgePercent.Visibility = Visibility.Visible;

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
                    btnMainAction.IsEnabled = true;
                    btnRepair.IsEnabled = true;
                    return;
                }

                SetStatus(loc.Get("Step_Ready", "Ready! Launching NovaX V2.4.0..."), 100);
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
                btnMainAction.IsEnabled = true;
                btnRepair.IsEnabled = true;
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
