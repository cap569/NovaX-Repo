using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;
using NovaX.Models;
using NovaX.Services;

namespace NovaX
{
    public partial class MainWindow : Window
    {
        private bool _isEditorReady = false;
        private bool _isNavigating = false;
        private string _activeCategory = "All";
        private int _tabCounter = 1;
        private DispatcherTimer? _robloxMonitorTimer;
        private string? _cachedRobloxUsername = null;
        private bool _isFetchingRobloxUser = false;
        private ICollectionView? _consoleCollectionView;

        private readonly string _tabsSessionFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tabs.json");
        private DispatcherTimer? _tabAutoSaveTimer;

        public ObservableCollection<TabItemModel> Tabs { get; set; } = new();
        public TabItemModel? ActiveTab => Tabs.FirstOrDefault(t => t.IsActive);

        public MainWindow()
        {
            InitializeComponent();
            DataContext = this;

            ApplySavedWindowBounds();

            Loaded += MainWindow_Loaded;
            Closing += async (s, e) =>
            {
                await SaveTabsSessionAsync();
                SaveWindowBounds();
                InjectionService.Instance.StopCommunication();
            };
            SizeChanged += (s, e) => DebounceSaveWindowBounds();
            StateChanged += (s, e) => DebounceSaveWindowBounds();
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true, CharSet = System.Runtime.InteropServices.CharSet.Auto)]
        private static extern IntPtr LoadImage(IntPtr hinst, string lpszName, uint uType, int cxDesired, int cyDesired, uint fuLoad);

        private const int WM_SETICON = 0x80;
        private const int ICON_SMALL = 0;
        private const int ICON_BIG = 1;
        private const uint IMAGE_ICON = 1;
        private const uint LR_LOADFROMFILE = 0x00000010;

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            try
            {
                var helper = new System.Windows.Interop.WindowInteropHelper(this);
                IntPtr hwnd = helper.Handle;

                string icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "app.ico");
                if (File.Exists(icoPath))
                {
                    IntPtr hIconBig = LoadImage(IntPtr.Zero, icoPath, IMAGE_ICON, 32, 32, LR_LOADFROMFILE);
                    if (hIconBig != IntPtr.Zero)
                    {
                        SendMessage(hwnd, WM_SETICON, (IntPtr)ICON_BIG, hIconBig);
                    }

                    IntPtr hIconSmall = LoadImage(IntPtr.Zero, icoPath, IMAGE_ICON, 16, 16, LR_LOADFROMFILE);
                    if (hIconSmall != IntPtr.Zero)
                    {
                        SendMessage(hwnd, WM_SETICON, (IntPtr)ICON_SMALL, hIconSmall);
                    }
                }

                try
                {
                    Icon = System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/Assets/app.ico", UriKind.Absolute));
                }
                catch { }
            }
            catch { }
        }

        private void InitTabAutoSaveTimer()
        {
            _tabAutoSaveTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(800)
            };
            _tabAutoSaveTimer.Tick += async (s, e) =>
            {
                _tabAutoSaveTimer.Stop();
                await SaveTabsSessionAsync();
            };
        }

        private void TriggerTabAutoSave()
        {
            if (_tabAutoSaveTimer == null) return;
            _tabAutoSaveTimer.Stop();
            _tabAutoSaveTimer.Start();
        }

        public async Task SaveTabsSessionAsync()
        {
            try
            {
                if (ActiveTab != null && _isEditorReady)
                {
                    string currentCode = await GetEditorCodeAsync();
                    if (currentCode != null)
                    {
                        ActiveTab.Content = currentCode;
                    }
                }

                var sessionData = new TabSessionData
                {
                    ActiveTabId = ActiveTab?.Id,
                    Tabs = Tabs.Select(t => new TabSessionItem
                    {
                        Id = t.Id,
                        Title = t.Title,
                        Content = t.Content ?? "",
                        FilePath = t.FilePath,
                        IsActive = t.IsActive
                    }).ToList()
                };

                var options = new JsonSerializerOptions { WriteIndented = true };
                string json = JsonSerializer.Serialize(sessionData, options);
                await File.WriteAllTextAsync(_tabsSessionFilePath, json);
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"Failed to save tabs session: {ex.Message}");
            }
        }

        public void LoadTabsSession()
        {
            try
            {
                if (File.Exists(_tabsSessionFilePath))
                {
                    string json = File.ReadAllText(_tabsSessionFilePath);
                    var session = JsonSerializer.Deserialize<TabSessionData>(json);
                    if (session != null && session.Tabs != null && session.Tabs.Count > 0)
                    {
                        Tabs.Clear();
                        foreach (var item in session.Tabs)
                        {
                            Tabs.Add(new TabItemModel
                            {
                                Id = item.Id ?? Guid.NewGuid().ToString(),
                                Title = string.IsNullOrWhiteSpace(item.Title) ? "Script.lua" : item.Title,
                                Content = item.Content ?? "",
                                FilePath = item.FilePath,
                                IsActive = item.IsActive
                            });
                        }

                        var active = Tabs.FirstOrDefault(t => t.Id == session.ActiveTabId) 
                                     ?? Tabs.FirstOrDefault(t => t.IsActive) 
                                     ?? Tabs.First();

                        foreach (var t in Tabs) t.IsActive = (t == active);

                        RenderTabs();
                        LogService.Instance.Info($"Restored {Tabs.Count} editor tab(s) from previous session.");
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"Failed to load tabs session: {ex.Message}");
            }

            Tabs.Clear();
            AddNewTab("-- NovaX V2.4.0\nprint(\"Welcome to NovaX V2.4.0!\")\n", "Main.lua");
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            InitTabAutoSaveTimer();

            _consoleCollectionView = CollectionViewSource.GetDefaultView(LogService.Instance.Logs);
            if (_consoleCollectionView != null)
            {
                _consoleCollectionView.Filter = FilterConsoleItem;
            }
            icConsoleLogs.ItemsSource = _consoleCollectionView ?? (System.Collections.IEnumerable)LogService.Instance.Logs;
            if (chkAutoScroll != null)
            {
                chkAutoScroll.IsChecked = ConfigService.Instance.Settings.ConsoleAutoScroll;
            }

            LogService.Instance.OnLogAdded += (item) =>
            {
                Dispatcher.Invoke(() =>
                {
                    if (chkAutoScroll?.IsChecked == true)
                    {
                        scrollConsole?.ScrollToEnd();
                    }
                    UpdateDiagnosticsCounters();
                    if (_isAppFullyLoaded && (viewConsole == null || viewConsole.Visibility != Visibility.Visible))
                    {
                        IncrementConsoleBadge();
                    }
                });
            };
            UpdateDiagnosticsCounters();

            // Initialize Discord RPC and Global HotKeys
            try
            {
                DiscordRpcService.Instance.Start();
                DiscordRpcService.Instance.SetCurrentView("Home", ActiveTab?.Title);

                HotKeyService.Instance.Initialize(this);
                HotKeyService.Instance.OnExecuteRequested += () => Dispatcher.Invoke(() => BtnExecute_Click(this, new RoutedEventArgs()));
                HotKeyService.Instance.OnClearRequested += () => Dispatcher.Invoke(() => BtnClear_Click(this, new RoutedEventArgs()));
            }
            catch { }

            ScriptHubService.Instance.OnScriptBloxLoaded += () =>
            {
                Dispatcher.Invoke(() =>
                {
                    ApplyScriptFilter();
                });
            };
            ApplyScriptFilter();

            icRobloxLaunchers.ItemsSource = RobloxManagerService.Instance.Launchers;
            RobloxManagerService.Instance.OnStatusUpdated += () => Dispatcher.Invoke(UpdateRobloxManagerUi);
            UpdateRobloxManagerUi();

            InjectionService.Instance.StateChanged += OnInjectionStateChanged;

            LocalizationService.Instance.OnLanguageChanged += () =>
            {
                Dispatcher.Invoke(() =>
                {
                    OnInjectionStateChanged(InjectionService.Instance.State, "");
                    UpdateRobloxManagerUi();
                });
            };

            LoadSettingsToUI();

            UpdateRobloxProcessStatus();
            _robloxMonitorTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(1500)
            };
            _robloxMonitorTimer.Tick += (s, ev) => UpdateRobloxProcessStatus();
            _robloxMonitorTimer.Start();

            // Automatic Update Check on startup
            _ = Task.Run(async () =>
            {
                await Task.Delay(2000);
                await AutoUpdateService.Instance.CheckAndApplyUpdateAsync(async () =>
                {
                    await Dispatcher.InvokeAsync(async () =>
                    {
                        await SaveTabsSessionAsync();
                        ConfigService.Instance.Save();
                    });
                });
            });

            LoadTabsSession();

            LogService.Instance.System("NovaX V2 Dashboard Initialized.");
            LogService.Instance.Info("Official Website: https://getnovaxv2.vercel.app");
            LogService.Instance.Info("Monaco Local Engine loaded.");
            LogService.Instance.Info("ScriptBlox API integration ready.");

            if (ConfigService.Instance.Settings.IsScriptDrawerOpen && colScriptDrawer != null)
            {
                colScriptDrawer.Width = new GridLength(220);
                LoadWorkspaceTree();
            }

            if (App.StartupArgs != null && App.StartupArgs.Length > 0)
            {
                foreach (var arg in App.StartupArgs)
                {
                    if (ProtocolService.Instance.TryParseProtocolUri(arg, out string code, out string url, out string title))
                    {
                        if (!string.IsNullOrEmpty(code))
                        {
                            AddNewTab(code, $"{title}.lua");
                            rbNavEditor.IsChecked = true;
                            ShowToast($"Loaded '{title}' via NovaX Link!", ToastType.Success);
                        }
                        else if (!string.IsNullOrEmpty(url))
                        {
                            _ = LoadScriptFromUrlAsync(url, title);
                        }
                    }
                }
            }

            AnimateView(viewHome);

            // Show Welcome overlay only for genuinely fresh installs.
            // ConfigService.ShouldShowWelcome is false for any existing/upgraded user.
            if (ConfigService.Instance.ShouldShowWelcome)
            {
                _ = Dispatcher.InvokeAsync(() => ShowWelcomeOverlay(), DispatcherPriority.Loaded);
            }

            await InitializeMonacoEditorAsync();

            _isAppFullyLoaded = true;
            ClearConsoleBadge();
        }

        private async Task LoadScriptFromUrlAsync(string url, string title)
        {
            try
            {
                using var client = new HttpClient();
                client.Timeout = TimeSpan.FromSeconds(10);
                string code = await client.GetStringAsync(url);
                Dispatcher.Invoke(() =>
                {
                    AddNewTab(code, $"{title}.lua");
                    rbNavEditor.IsChecked = true;
                    ShowToast($"Downloaded '{title}' via NovaX Link!", ToastType.Success);
                });
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"Failed to download script from {url}: {ex.Message}");
            }
        }

        #region NovaX Editor Tabs System

        private void RenderTabs()
        {
            if (tabsContainer == null) return;
            tabsContainer.Children.Clear();

            var primaryBrush = Application.Current.Resources["PrimaryBrush"] as Brush ?? new SolidColorBrush(Color.FromRgb(38, 132, 255));
            var cyanAccentBrush = Application.Current.Resources["CyanAccentBrush"] as Brush ?? primaryBrush;
            var cardBgBrush = Application.Current.Resources["CardBgBrush"] as Brush ?? new SolidColorBrush(Color.FromRgb(8, 20, 43));
            var cardInnerBadgeBrush = Application.Current.Resources["CardInnerBadgeBrush"] as Brush ?? new SolidColorBrush(Color.FromRgb(18, 43, 89));
            var borderBrush = Application.Current.Resources["BorderBrush"] as Brush ?? new SolidColorBrush(Color.FromRgb(26, 47, 84));
            var primaryColor = Application.Current.Resources["PrimaryColor"] is Color c ? c : Color.FromRgb(38, 132, 255);
            var geoCode = Application.Current.Resources["GeoCode"] as Geometry;

            foreach (var tab in Tabs)
            {
                var tabBorder = new Border
                {
                    CornerRadius = new CornerRadius(13),
                    Margin = new Thickness(0, 0, 6, 0),
                    Padding = new Thickness(10, 4, 8, 4),
                    Cursor = Cursors.Hand,
                    Tag = tab
                };

                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var codeIcon = new System.Windows.Shapes.Path
                {
                    Data = geoCode,
                    Width = 14,
                    Height = 14,
                    Stretch = Stretch.Uniform,
                    Fill = tab.IsActive ? cyanAccentBrush : new SolidColorBrush(Color.FromRgb(100, 116, 139)),
                    Margin = new Thickness(0, 0, 7, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(codeIcon, 0);
                grid.Children.Add(codeIcon);

                var titleText = new TextBlock
                {
                    Text = tab.Title,
                    FontSize = 11,
                    FontWeight = tab.IsActive ? FontWeights.Bold : FontWeights.SemiBold,
                    Foreground = tab.IsActive ? new SolidColorBrush(Colors.White) : new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                    VerticalAlignment = VerticalAlignment.Center,
                    MaxWidth = 115,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(0, 0, 8, 0)
                };
                Grid.SetColumn(titleText, 1);
                grid.Children.Add(titleText);

                if (tab.IsActive)
                {
                    tabBorder.Background = cardInnerBadgeBrush;
                    tabBorder.BorderBrush = primaryBrush;
                    tabBorder.BorderThickness = new Thickness(1.2);
                    double gBlur = Application.Current?.Resources["NeonGlowBlur"] is double gb ? gb * 0.7 : 12;
                    double gOpac = Application.Current?.Resources["NeonGlowOpacity"] is double go ? Math.Min(0.9, go * 0.6) : 0.4;
                    tabBorder.Effect = new System.Windows.Media.Effects.DropShadowEffect
                    {
                        Color = primaryColor,
                        BlurRadius = gBlur,
                        ShadowDepth = 0,
                        Opacity = gOpac
                    };
                }
                else
                {
                    var idleBg = cardBgBrush;
                    var idleBorder = borderBrush;
                    tabBorder.Background = idleBg;
                    tabBorder.BorderBrush = idleBorder;
                    tabBorder.BorderThickness = new Thickness(1);

                    tabBorder.MouseEnter += (s, e) =>
                    {
                        tabBorder.Background = cardInnerBadgeBrush;
                        tabBorder.BorderBrush = cyanAccentBrush;
                        titleText.Foreground = new SolidColorBrush(Colors.White);
                        codeIcon.Fill = cyanAccentBrush;
                    };
                    tabBorder.MouseLeave += (s, e) =>
                    {
                        tabBorder.Background = idleBg;
                        tabBorder.BorderBrush = idleBorder;
                        titleText.Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184));
                        codeIcon.Fill = new SolidColorBrush(Color.FromRgb(100, 116, 139));
                    };
                }

                if (Tabs.Count > 1)
                {
                    var closeCircle = new Border
                    {
                        Width = 16,
                        Height = 16,
                        CornerRadius = new CornerRadius(8),
                        Background = Brushes.Transparent,
                        VerticalAlignment = VerticalAlignment.Center,
                        Cursor = Cursors.Hand,
                        Margin = new Thickness(2, 0, 0, 0)
                    };

                    var closeBtn = new TextBlock
                    {
                        Text = "✕",
                        FontSize = 9,
                        FontWeight = FontWeights.Bold,
                        Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139)),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };

                    closeCircle.Child = closeBtn;

                    closeCircle.MouseEnter += (s, e) =>
                    {
                        closeCircle.Background = new SolidColorBrush(Color.FromArgb(60, 239, 68, 68));
                        closeBtn.Foreground = new SolidColorBrush(Color.FromRgb(248, 113, 113));
                    };
                    closeCircle.MouseLeave += (s, e) =>
                    {
                        closeCircle.Background = Brushes.Transparent;
                        closeBtn.Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139));
                    };
                    closeCircle.MouseDown += (s, e) =>
                    {
                        e.Handled = true;
                        CloseTab(tab);
                    };

                    Grid.SetColumn(closeCircle, 2);
                    grid.Children.Add(closeCircle);
                }

                tabBorder.Child = grid;
                tabBorder.MouseDown += async (s, e) =>
                {
                    if (e.LeftButton == MouseButtonState.Pressed)
                    {
                        await SwitchToTabAsync(tab);
                    }
                };

                var contextMenu = new ContextMenu();

                var miRename = new MenuItem { Header = "Rename Tab" };
                miRename.Click += (s, e) => RenameTab(tab);

                var miDuplicate = new MenuItem { Header = "Duplicate Tab" };
                miDuplicate.Click += async (s, e) =>
                {
                    string content = tab.IsActive ? await GetEditorCodeAsync() : tab.Content;
                    AddNewTab(content, $"{Path.GetFileNameWithoutExtension(tab.Title)}_copy.lua");
                    await SaveTabsSessionAsync();
                    ShowToast("Tab duplicated!", ToastType.Copy);
                };

                var miClose = new MenuItem { Header = "Close Tab" };
                miClose.Click += (s, e) => CloseTab(tab);

                var miCloseOthers = new MenuItem { Header = "Close Other Tabs" };
                miCloseOthers.Click += async (s, e) =>
                {
                    var others = Tabs.Where(t => t != tab).ToList();
                    foreach (var o in others) Tabs.Remove(o);
                    await SwitchToTabAsync(tab);
                    RenderTabs();
                    await SaveTabsSessionAsync();
                    ShowToast("Closed other tabs", ToastType.Clear);
                };

                var miSave = new MenuItem { Header = "Save Tab to File..." };
                miSave.Click += async (s, e) =>
                {
                    await SwitchToTabAsync(tab);
                    BtnSaveFile_Click(s, e);
                };

                contextMenu.Items.Add(miRename);
                contextMenu.Items.Add(miDuplicate);
                contextMenu.Items.Add(new Separator());
                contextMenu.Items.Add(miClose);
                contextMenu.Items.Add(miCloseOthers);
                contextMenu.Items.Add(new Separator());
                contextMenu.Items.Add(miSave);

                tabBorder.ContextMenu = contextMenu;

                tabsContainer.Children.Add(tabBorder);
            }
        }

        private void RenameTab(TabItemModel tab)
        {
            if (webViewEditor != null) webViewEditor.Visibility = Visibility.Hidden;

            var dialog = new Window
            {
                Title = "Rename Tab",
                Width = 380,
                SizeToContent = SizeToContent.Height,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                ShowInTaskbar = false
            };

            var border = new Border
            {
                Background = Application.Current.Resources["CardBgBrush"] as Brush ?? new SolidColorBrush(Color.FromRgb(7, 19, 41)),
                BorderBrush = Application.Current.Resources["PrimaryBrush"] as Brush ?? Brushes.DodgerBlue,
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(20)
            };

            var sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = "Enter New Tab Name:",
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold,
                FontSize = 13,
                Margin = new Thickness(0, 0, 0, 12)
            });

            var tb = new TextBox
            {
                Text = tab.Title,
                Background = new SolidColorBrush(Color.FromRgb(3, 7, 18)),
                Foreground = Brushes.White,
                BorderBrush = Application.Current.Resources["BorderBrush"] as Brush ?? new SolidColorBrush(Color.FromArgb(80, 38, 132, 255)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 7, 10, 7),
                FontSize = 12.5,
                CaretBrush = Application.Current.Resources["CyanAccentBrush"] as Brush ?? Brushes.Cyan
            };
            sp.Children.Add(tb);

            var btnPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 16, 0, 0)
            };

            var btnOk = new Button
            {
                Content = "OK",
                MinWidth = 80,
                Padding = new Thickness(18, 7, 18, 7),
                Margin = new Thickness(0, 0, 10, 0),
                Cursor = Cursors.Hand,
                Style = Application.Current.Resources["PrimaryActionButton"] as Style
            };
            btnOk.Click += async (s, e) =>
            {
                if (!string.IsNullOrWhiteSpace(tb.Text))
                {
                    tab.Title = tb.Text.Trim();
                    RenderTabs();
                    await SaveTabsSessionAsync();
                    ShowToast($"Tab renamed to '{tab.Title}'", ToastType.Success);
                }
                dialog.Close();
            };

            var btnCancel = new Button
            {
                Content = "Cancel",
                MinWidth = 80,
                Padding = new Thickness(18, 7, 18, 7),
                Cursor = Cursors.Hand,
                Style = Application.Current.Resources["GlassActionButton"] as Style
            };
            btnCancel.Click += (s, e) => dialog.Close();

            dialog.Closed += (s, e) =>
            {
                if (viewEditor.Visibility == Visibility.Visible && webViewEditor != null)
                {
                    webViewEditor.Visibility = Visibility.Visible;
                }
            };

            btnPanel.Children.Add(btnOk);
            btnPanel.Children.Add(btnCancel);
            sp.Children.Add(btnPanel);
            border.Child = sp;
            dialog.Content = border;

            tb.SelectAll();
            dialog.Loaded += (s, e) => tb.Focus();
            dialog.ShowDialog();
        }

        private async Task SwitchToTabAsync(TabItemModel targetTab)
        {
            if (targetTab == ActiveTab) return;

            if (ActiveTab != null)
            {
                if (_isEditorReady)
                {
                    string currentCode = await GetEditorCodeAsync();
                    if (currentCode != null)
                    {
                        ActiveTab.Content = currentCode;
                    }
                }
                ActiveTab.IsActive = false;
            }

            targetTab.IsActive = true;
            RenderTabs();

            SetEditorCode(targetTab.Content);
            await SaveTabsSessionAsync();
            DiscordRpcService.Instance.SetActiveTabName(targetTab.Title);
        }

        public async void AddNewTab(string? initialCode = null, string? title = null)
        {
            if (ActiveTab != null && _isEditorReady)
            {
                string currentCode = await GetEditorCodeAsync();
                if (currentCode != null)
                {
                    ActiveTab.Content = currentCode;
                }
            }

            string tabTitle = title ?? ("Script " + (_tabCounter++) + ".lua");
            string content = initialCode ?? "-- NovaX V2\nprint(\"Welcome to NovaX V2!\")\n";

            foreach (var t in Tabs) t.IsActive = false;

            var newTab = new TabItemModel
            {
                Title = tabTitle,
                Content = content,
                IsActive = true
            };

            Tabs.Add(newTab);
            RenderTabs();

            _ = Dispatcher.InvokeAsync(() =>
            {
                scrollTabs?.ScrollToRightEnd();
            }, System.Windows.Threading.DispatcherPriority.Loaded);

            if (_isEditorReady)
            {
                SetEditorCode(content);
            }
            await SaveTabsSessionAsync();
            DiscordRpcService.Instance.SetActiveTabName(newTab.Title);
        }

        private void ScrollTabs_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (sender is ScrollViewer sv && sv.ScrollableWidth > 0)
            {
                e.Handled = true;
                double step = -Math.Sign(e.Delta) * 55.0;
                sv.ScrollToHorizontalOffset(Math.Clamp(sv.HorizontalOffset + step, 0, sv.ScrollableWidth));
            }
        }

        private async void CloseTab(TabItemModel tab)
        {
            if (Tabs.Count <= 1) return;

            if (ActiveTab != null && _isEditorReady)
            {
                string currentCode = await GetEditorCodeAsync();
                if (currentCode != null)
                {
                    ActiveTab.Content = currentCode;
                }
            }

            int index = Tabs.IndexOf(tab);
            bool wasActive = tab.IsActive;

            Tabs.Remove(tab);

            if (wasActive)
            {
                int newIndex = Math.Max(0, index - 1);
                var nextTab = Tabs[newIndex];
                nextTab.IsActive = true;
                SetEditorCode(nextTab.Content);
                DiscordRpcService.Instance.SetActiveTabName(nextTab.Title);
            }

            RenderTabs();
            await SaveTabsSessionAsync();
        }

        private void BtnAddTab_Click(object sender, RoutedEventArgs e)
        {
            AddNewTab();
        }

        #endregion

        #region Monaco Editor & WebView2 (Local Engine)

        private async Task InitializeMonacoEditorAsync()
        {
            try
            {
                await webViewEditor.EnsureCoreWebView2Async(null);

                webViewEditor.CoreWebView2.Settings.IsScriptEnabled = true;
                webViewEditor.CoreWebView2.Settings.AreDefaultContextMenusEnabled = true;
                webViewEditor.CoreWebView2.Settings.IsWebMessageEnabled = true;

                webViewEditor.CoreWebView2.WebMessageReceived += (s, args) =>
                {
                    try
                    {
                        string raw = args.TryGetWebMessageAsString();
                        if (string.IsNullOrEmpty(raw))
                        {
                            raw = args.WebMessageAsJson;
                        }
                        if (string.IsNullOrEmpty(raw)) return;

                        if (raw.StartsWith("\"") && raw.EndsWith("\""))
                        {
                            try { raw = JsonSerializer.Deserialize<string>(raw) ?? raw; } catch { }
                        }

                        using var doc = System.Text.Json.JsonDocument.Parse(raw);
                        if (doc.RootElement.TryGetProperty("type", out var typeProp))
                        {
                            string type = typeProp.GetString() ?? "";
                            if (type == "cursor")
                            {
                                int line = doc.RootElement.GetProperty("line").GetInt32();
                                int col = doc.RootElement.GetProperty("col").GetInt32();
                                Dispatcher.Invoke(() =>
                                {
                                    if (txtEditorLineCol != null) txtEditorLineCol.Text = $"Ln {line}, Col {col}";
                                });
                            }
                            else if (type == "content")
                            {
                                int len = doc.RootElement.GetProperty("length").GetInt32();
                                string? fullText = null;
                                if (doc.RootElement.TryGetProperty("text", out var textProp))
                                {
                                    fullText = textProp.GetString();
                                }

                                Dispatcher.Invoke(() =>
                                {
                                    if (txtEditorCharCount != null) txtEditorCharCount.Text = $"{len} chars • UTF-8";
                                    if (ActiveTab != null && fullText != null)
                                    {
                                        ActiveTab.Content = fullText;
                                    }
                                    TriggerTabAutoSave();
                                });
                            }
                            else if (type == "markers")
                            {
                                int errors = doc.RootElement.GetProperty("errors").GetInt32();
                                int warnings = doc.RootElement.GetProperty("warnings").GetInt32();
                                Dispatcher.Invoke(() =>
                                {
                                    _editorErrors = errors;
                                    _editorWarnings = warnings;
                                    UpdateDiagnosticsCounters();
                                });
                            }
                            else if (type == "editor_ready")
                            {
                                Dispatcher.Invoke(async () =>
                                {
                                    _isEditorReady = true;
                                    if (editorLoadingOverlay != null) editorLoadingOverlay.Visibility = Visibility.Collapsed;
                                    SyncMonacoTheme();
                                    if (ActiveTab != null) SetEditorCode(ActiveTab.Content);
                                    // Apply saved font family
                                    try
                                    {
                                        string savedFont = ConfigService.Instance.Settings.EditorFontFamily ?? "JetBrains Mono";
                                        await webViewEditor.CoreWebView2.ExecuteScriptAsync($"(function(){{ if(window.editor) window.editor.updateOptions({{ fontFamily: '{savedFont}, monospace' }}); }})()");
                                    }
                                    catch { }
                                });
                            }
                        }
                    }
                    catch { }
                };

                webViewEditor.CoreWebView2.NavigationCompleted += (s, args) =>
                {
                    _isEditorReady = true;
                    Dispatcher.Invoke(() =>
                    {
                        editorLoadingOverlay.Visibility = Visibility.Collapsed;
                        if (ActiveTab != null)
                        {
                            SetEditorCode(ActiveTab.Content);
                        }

                        SyncMonacoTheme();

                        // Apply saved font family on editor load
                        try
                        {
                            string savedFont = ConfigService.Instance.Settings.EditorFontFamily ?? "JetBrains Mono";
                            _ = webViewEditor.CoreWebView2.ExecuteScriptAsync($"(function(){{ if(window.editor) window.editor.updateOptions({{ fontFamily: '{savedFont}, monospace' }}); }})()");
                        }
                        catch { }

                        string bridgeScript = @"(function() {
                            function attachHooks() {
                                var ed = window.editor || window.editorInstance;
                                if (!ed) { setTimeout(attachHooks, 100); return; }
                                function sendCursor() {
                                    var pos = ed.getPosition();
                                    if (pos && window.chrome && window.chrome.webview) {
                                        window.chrome.webview.postMessage(JSON.stringify({ type: 'cursor', line: pos.lineNumber, col: pos.column }));
                                    }
                                }
                                ed.onDidChangeCursorPosition(sendCursor);
                                ed.onDidChangeCursorSelection(sendCursor);
                                ed.onMouseDown(function() { setTimeout(sendCursor, 10); });
                                ed.onDidChangeModelContent(function() {
                                    if (window.chrome && window.chrome.webview) {
                                        window.chrome.webview.postMessage(JSON.stringify({ type: 'content', length: ed.getValue().length }));
                                    }
                                    if (typeof validateLuau === 'function') {
                                        validateLuau();
                                    }
                                });
                                sendCursor();
                                if (typeof validateLuau === 'function') {
                                    validateLuau();
                                }
                            }
                            attachHooks();
                        })();";
                        webViewEditor.CoreWebView2.ExecuteScriptAsync(bridgeScript);
                    });
                    LogService.Instance.Success("NovaX Monaco Editor (Local Engine) ready!");
                };

                string localHtml = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Monaco", "editor.html");
                if (File.Exists(localHtml))
                {
                    webViewEditor.CoreWebView2.Navigate(new Uri(localHtml).AbsoluteUri);
                }
                else
                {
                    webViewEditor.CoreWebView2.Navigate("https://cap569.github.io/Monaco3/");
                }

                _ = Task.Delay(3000).ContinueWith(_ =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        if (editorLoadingOverlay.Visibility == Visibility.Visible)
                        {
                            editorLoadingOverlay.Visibility = Visibility.Collapsed;
                            _isEditorReady = true;
                        }
                    });
                });
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"Monaco initialization error: {ex.Message}");
                editorLoadingOverlay.Visibility = Visibility.Collapsed;
            }
        }

        private async Task<string> GetEditorCodeAsync()
        {
            if (!_isEditorReady || webViewEditor.CoreWebView2 == null)
            {
                return ActiveTab?.Content ?? "";
            }

            try
            {
                string scriptToEval = @"
                    (function() {
                        if (typeof window.getEditorText === 'function') { return window.getEditorText(); }
                        if (typeof GetText === 'function') { return GetText(); }
                        if (typeof window.editor !== 'undefined' && typeof window.editor.getValue === 'function') { return window.editor.getValue(); }
                        return '';
                    })()
                ";
                string resultJson = await webViewEditor.CoreWebView2.ExecuteScriptAsync(scriptToEval);
                if (!string.IsNullOrEmpty(resultJson))
                {
                    string unescaped = JsonSerializer.Deserialize<string>(resultJson) ?? "";
                    if (ActiveTab != null) ActiveTab.Content = unescaped;
                    return unescaped;
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"Error retrieving editor code: {ex.Message}");
            }

            return ActiveTab?.Content ?? "";
        }

        private async void SetEditorCode(string code)
        {
            if (ActiveTab != null) ActiveTab.Content = code;

            if (!_isEditorReady || webViewEditor.CoreWebView2 == null)
            {
                return;
            }

            try
            {
                string escaped = JavaScriptEncoder.Default.Encode(code);
                string scriptToEval = $@"
                    (function() {{
                        var text = ""{escaped}"";
                        if (typeof window.setEditorText === 'function') {{ window.setEditorText(text); return; }}
                        if (typeof SetText === 'function') {{ SetText(text); return; }}
                        if (typeof window.editor !== 'undefined' && typeof window.editor.setValue === 'function') {{ window.editor.setValue(text); return; }}
                    }})()
                ";
                await webViewEditor.CoreWebView2.ExecuteScriptAsync(scriptToEval);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"Error updating editor: {ex.Message}");
            }
        }

        private async void ClearEditorCode()
        {
            if (ActiveTab != null) ActiveTab.Content = "";
            if (_isEditorReady && webViewEditor.CoreWebView2 != null)
            {
                try
                {
                    string scriptToEval = @"
                        (function() {
                            if (typeof window.clearEditor === 'function') { window.clearEditor(); return; }
                            if (typeof ClearText === 'function') { ClearText(); return; }
                            if (typeof window.editor !== 'undefined' && typeof window.editor.setValue === 'function') { window.editor.setValue(''); return; }
                        })()
                    ";
                    await webViewEditor.CoreWebView2.ExecuteScriptAsync(scriptToEval);
                }
                catch { }
            }
        }

        #endregion

        #region Action Buttons (Execute, Clear, Open, Save, Copy, Attach)

        private async void BtnExecute_Click(object sender, RoutedEventArgs e)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            string code = await GetEditorCodeAsync();
            if (string.IsNullOrWhiteSpace(code))
            {
                LogService.Instance.Warn("Editor is empty. Nothing to execute.");
                ShowToast("Editor is empty. Type or load a script first!", ToastType.Warning);
                return;
            }

            if (!InjectionService.Instance.IsRobloxOpen() && InjectionService.Instance.State != AttachState.Attached)
            {
                ShowToast(LocalizationService.Instance.GetString("Toast_RobloxClosed_Exec", "Roblox is not running! Open the game to execute scripts."), ToastType.Warning);
                LogService.Instance.Warn("Cannot execute: Roblox is closed.");
                return;
            }

            if (txtEditorCharCount != null)
            {
                txtEditorCharCount.Text = $"{code.Length} chars • UTF-8";
            }

            bool success = await InjectionService.Instance.ExecuteScriptAsync(code);
            sw.Stop();

            if (success)
            {
                if (txtEditorLastExec != null)
                {
                    txtEditorLastExec.Text = $"Executed ({sw.ElapsedMilliseconds}ms)";
                }
                ShowToast("Script executed successfully!", ToastType.Execute);
                if (ConfigService.Instance.Settings.ClearOnExecute)
                {
                    ClearEditorCode();
                }
            }
            else
            {
                ShowToast("Execution failed. Attach to Roblox first.", ToastType.Error);
            }
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            ClearEditorCode();
            if (txtEditorCharCount != null) txtEditorCharCount.Text = "0 chars • UTF-8";
            ShowToast("Editor workspace cleared!", ToastType.Clear);
            LogService.Instance.Info("Editor cleared.");
        }

        private async void BtnOpenFile_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Lua Files (*.lua;*.luau;*.txt)|*.lua;*.luau;*.txt|All Files (*.*)|*.*",
                Title = "Open Script File"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    string content = await File.ReadAllTextAsync(dialog.FileName);
                    string fileName = System.IO.Path.GetFileName(dialog.FileName);
                    AddNewTab(content, fileName);
                    ShowToast($"Opened '{fileName}'", ToastType.Info);
                    LogService.Instance.Success($"Loaded script in new tab: {fileName}");
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"Failed to open file: {ex.Message}");
                }
            }
        }

        private async void BtnSaveFile_Click(object sender, RoutedEventArgs e)
        {
            string code = await GetEditorCodeAsync();

            var dialog = new SaveFileDialog
            {
                Filter = "Lua Script (*.lua)|*.lua|Luau Script (*.luau)|*.luau|Text Document (*.txt)|*.txt",
                DefaultExt = ".lua",
                FileName = ActiveTab?.Title ?? "Script.lua",
                Title = "Save Script As"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    await File.WriteAllTextAsync(dialog.FileName, code);
                    if (ActiveTab != null)
                    {
                        ActiveTab.Title = System.IO.Path.GetFileName(dialog.FileName);
                        RenderTabs();
                    }
                    ShowToast($"Saved script as '{System.IO.Path.GetFileName(dialog.FileName)}'", ToastType.Success);
                    LogService.Instance.Success($"Saved script to: {dialog.FileName}");
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"Failed to save file: {ex.Message}");
                }
            }
        }

        private async void BtnCopy_Click(object sender, RoutedEventArgs e)
        {
            string code = await GetEditorCodeAsync();
            if (!string.IsNullOrEmpty(code))
            {
                Clipboard.SetText(code);
                ShowToast("Script copied to clipboard!", ToastType.Copy);
                LogService.Instance.Success("Script copied to clipboard!");
            }
            else
            {
                ShowToast("Editor is empty to copy", ToastType.Warning);
                LogService.Instance.Warn("Nothing to copy.");
            }
        }

        private async void BtnAttach_Click(object sender, RoutedEventArgs e)
        {
            if (!InjectionService.Instance.IsRobloxOpen() && InjectionService.Instance.State != AttachState.Attached)
            {
                ShowToast(LocalizationService.Instance.GetString("Toast_RobloxClosed", "Roblox is not running! Please open Roblox before attaching."), ToastType.Warning);
                LogService.Instance.Warn("Roblox process not found. Please open Roblox first.");
                return;
            }

            await InjectionService.Instance.InjectAsync();
        }

        private void UpdateRobloxProcessStatus()
        {
            try
            {
                var procs = Process.GetProcessesByName("RobloxPlayerBeta");
                if (procs.Length == 0) procs = Process.GetProcessesByName("RobloxPlayer");
                if (procs.Length == 0) procs = Process.GetProcessesByName("Windows10Universal");

                var loc = LocalizationService.Instance;
                bool isRunning = procs.Length > 0;
                bool isAttached = InjectionService.Instance.IsAttached();

                if (isRunning)
                {
                    var proc = procs[0];
                    txtHomeRobloxProcess.Text = $"RobloxPlayerBeta (PID: {proc.Id})";
                    txtHomeRobloxProcess.Foreground = new SolidColorBrush(Color.FromRgb(74, 222, 128));

                    if (!string.IsNullOrEmpty(_cachedRobloxUsername))
                    {
                        txtHomeRobloxUser.Text = $"{_cachedRobloxUsername} (Detected)";
                        txtHomeRobloxUser.Foreground = new SolidColorBrush(Color.FromRgb(74, 222, 128));
                    }
                    else
                    {
                        txtHomeRobloxUser.Text = "Roblox Player (Detected)";
                        _ = FetchRobloxUsernameAsync();
                    }

                    if (isAttached || InjectionService.Instance.State == AttachState.Attached)
                    {
                        if (InjectionService.Instance.TargetPid == 0 || InjectionService.Instance.TargetPid == 1337)
                        {
                            InjectionService.Instance.TargetPid = proc.Id;
                        }

                        statusDot.Fill = new SolidColorBrush(Color.FromRgb(34, 197, 94));
                        txtStatus.Text = loc.Get("Header_Status_Connected", "Roblox Attached");
                        txtStatus.Foreground = new SolidColorBrush(Color.FromRgb(74, 222, 128));
                        txtPidStatus.Text = $"PID: {InjectionService.Instance.TargetPid} (Active)";
                        txtPidStatus.Foreground = new SolidColorBrush(Color.FromRgb(74, 222, 128));
                        txtAttachBtnLabel.Text = loc.Get("Editor_Attached", "Attached ✓");
                        if (txtMainAttachLabel != null) txtMainAttachLabel.Text = loc.Get("Editor_Attached", "Attached ✓");

                        txtHomeInjectStatus.Text = loc.Get("Status_Attached", "Attached & Ready");
                        txtHomeInjectStatus.Foreground = new SolidColorBrush(Color.FromRgb(74, 222, 128));

                        // Update Discord RPC game name from active Roblox window title
                        try
                        {
                            string? gameTitle = proc.MainWindowTitle;
                            if (!string.IsNullOrWhiteSpace(gameTitle))
                                DiscordRpcService.Instance.UpdatePresence(gameName: gameTitle);
                        }
                        catch { }
                    }
                    else if (InjectionService.Instance.State == AttachState.Disconnected)
                    {
                        statusDot.Fill = new SolidColorBrush(Color.FromRgb(245, 158, 11));
                        txtStatus.Text = "Roblox Ready";
                        txtStatus.Foreground = new SolidColorBrush(Color.FromRgb(245, 158, 11));
                        txtPidStatus.Text = $"PID: {proc.Id} (Click Attach)";
                        txtPidStatus.Foreground = new SolidColorBrush(Color.FromRgb(245, 158, 11));
                        txtAttachBtnLabel.Text = loc.Get("Editor_Attach", "Attach");
                        if (txtMainAttachLabel != null) txtMainAttachLabel.Text = loc.Get("Editor_Attach", "Attach");

                        txtHomeInjectStatus.Text = "Process Found (Ready)";
                        txtHomeInjectStatus.Foreground = new SolidColorBrush(Color.FromRgb(245, 158, 11));
                    }
                    else if (InjectionService.Instance.State == AttachState.Error)
                    {
                        statusDot.Fill = new SolidColorBrush(Color.FromRgb(239, 68, 68));
                        txtStatus.Text = loc.Get("Status_Failed", "Attach Failed");
                        txtStatus.Foreground = new SolidColorBrush(Color.FromRgb(239, 68, 68));
                        txtPidStatus.Text = $"PID: {proc.Id} (Attach Failed)";
                        txtPidStatus.Foreground = new SolidColorBrush(Color.FromRgb(239, 68, 68));
                        txtAttachBtnLabel.Text = loc.Get("Status_Retry", "Retry Attach");
                        if (txtMainAttachLabel != null) txtMainAttachLabel.Text = loc.Get("Status_Retry", "Retry Attach");

                        txtHomeInjectStatus.Text = loc.Get("Status_Failed", "Attach Failed");
                        txtHomeInjectStatus.Foreground = new SolidColorBrush(Color.FromRgb(239, 68, 68));
                    }
                }
                else
                {
                    if (InjectionService.Instance.State == AttachState.Attached)
                    {
                        InjectionService.Instance.SetDisconnected();
                    }

                    statusDot.Fill = new SolidColorBrush(Color.FromRgb(239, 68, 68));
                    txtStatus.Text = loc.Get("Header_Status_Disconnected", "Roblox Not Found");
                    txtStatus.Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184));
                    txtPidStatus.Text = "PID: Idle / Not Attached";
                    txtPidStatus.Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139));
                    txtAttachBtnLabel.Text = loc.Get("Editor_Attach", "Attach");
                    if (txtMainAttachLabel != null) txtMainAttachLabel.Text = loc.Get("Editor_Attach", "Attach");

                    txtHomeRobloxProcess.Text = "Not Detected / Idle";
                    txtHomeRobloxProcess.Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184));

                    txtHomeInjectStatus.Text = loc.Get("Status_Disconnected", "Disconnected");
                    txtHomeInjectStatus.Foreground = new SolidColorBrush(Color.FromRgb(239, 68, 68));

                    // Clear game name from Discord RPC when Roblox disconnects
                    DiscordRpcService.Instance.UpdatePresence(gameName: "");

                    if (!string.IsNullOrEmpty(_cachedRobloxUsername))
                    {
                        txtHomeRobloxUser.Text = $"{_cachedRobloxUsername} (Standby)";
                    }
                    else
                    {
                        txtHomeRobloxUser.Text = "Not in Game (Standby)";
                        _ = FetchRobloxUsernameAsync();
                    }
                    txtHomeRobloxUser.Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184));
                }
            }
            catch { }
        }

        private async Task FetchRobloxUsernameAsync()
        {
            if (_isFetchingRobloxUser) return;
            _isFetchingRobloxUser = true;

            await Task.Run(async () =>
            {
                try
                {
                    string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

                    var storageCandidates = new[]
                    {
                        Path.Combine(localAppData, "Roblox", "LocalStorage", "appStorage.json"),
                        Path.Combine(localAppData, "Bloxstrap", "LocalStorage", "appStorage.json")
                    };

                    foreach (var path in storageCandidates)
                    {
                        if (File.Exists(path))
                        {
                            try
                            {
                                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                                using var doc = await JsonDocument.ParseAsync(fs);
                                if (doc.RootElement.TryGetProperty("Username", out var userProp))
                                {
                                    string? u = userProp.GetString();
                                    if (!string.IsNullOrWhiteSpace(u))
                                    {
                                        _cachedRobloxUsername = u;
                                        return;
                                    }
                                }
                                if (doc.RootElement.TryGetProperty("DisplayName", out var dispProp))
                                {
                                    string? d = dispProp.GetString();
                                    if (!string.IsNullOrWhiteSpace(d))
                                    {
                                        _cachedRobloxUsername = d;
                                        return;
                                    }
                                }
                            }
                            catch { }
                        }
                    }

                    var logDirs = new[]
                    {
                        Path.Combine(localAppData, "Roblox", "logs"),
                        Path.Combine(localAppData, "Bloxstrap", "Logs")
                    };

                    foreach (var logsDir in logDirs)
                    {
                        if (Directory.Exists(logsDir))
                        {
                            var dirInfo = new DirectoryInfo(logsDir);
                            var latestLog = dirInfo.GetFiles("*.log")
                                .OrderByDescending(f => f.LastWriteTime)
                                .FirstOrDefault();

                            if (latestLog != null)
                            {
                                using var fs = new FileStream(latestLog.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                                using var reader = new StreamReader(fs);
                                string content = await reader.ReadToEndAsync();

                                var matchId = Regex.Match(content, @"(?:rbxuid|rbxid|userid)=(\d+)", RegexOptions.IgnoreCase);
                                if (matchId.Success)
                                {
                                    string userId = matchId.Groups[1].Value;
                                    using var client = new HttpClient();
                                    client.Timeout = TimeSpan.FromSeconds(3);
                                    var resp = await client.GetStringAsync($"https://users.roblox.com/v1/users/{userId}");
                                    using var doc = JsonDocument.Parse(resp);
                                    if (doc.RootElement.TryGetProperty("name", out var nameElem))
                                    {
                                        _cachedRobloxUsername = nameElem.GetString();
                                        return;
                                    }
                                }
                            }
                        }
                    }
                }
                catch { }
                finally
                {
                    _isFetchingRobloxUser = false;
                }
            });

            if (!string.IsNullOrEmpty(_cachedRobloxUsername))
            {
                Dispatcher.Invoke(() =>
                {
                    var procs = Process.GetProcessesByName("RobloxPlayerBeta");
                    if (procs.Length == 0) procs = Process.GetProcessesByName("Windows10Universal");

                    if (procs.Length > 0)
                    {
                        txtHomeRobloxUser.Text = $"{_cachedRobloxUsername} (Detected)";
                        txtHomeRobloxUser.Foreground = new SolidColorBrush(Color.FromRgb(74, 222, 128));
                    }
                    else
                    {
                        txtHomeRobloxUser.Text = $"{_cachedRobloxUsername} (Standby)";
                        txtHomeRobloxUser.Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184));
                    }
                });
            }
        }

        private void OnInjectionStateChanged(AttachState state, string message)
        {
            Dispatcher.Invoke(() =>
            {
                UpdateRobloxProcessStatus();

                var loc = LocalizationService.Instance;

                switch (state)
                {
                    case AttachState.Attached:
                        statusDot.Fill = new SolidColorBrush(Color.FromRgb(34, 197, 94));
                        if (statusDotGlow != null) statusDotGlow.Color = Color.FromRgb(34, 197, 94);
                        txtStatus.Text = loc.Get("Header_Status_Connected", "Roblox Attached");
                        txtStatus.Foreground = new SolidColorBrush(Color.FromRgb(140, 196, 255));
                        txtPidStatus.Text = $"PID: {InjectionService.Instance.TargetPid} (Active)";
                        txtPidStatus.Foreground = new SolidColorBrush(Color.FromRgb(34, 197, 94));
                        txtAttachBtnLabel.Text = loc.Get("Editor_Attached", "Attached ✓");
                        if (txtMainAttachLabel != null) txtMainAttachLabel.Text = loc.Get("Editor_Attached", "Attached ✓");

                        txtHomeInjectStatus.Text = loc.Get("Status_Attached", "Attached & Ready");
                        txtHomeInjectStatus.Foreground = new SolidColorBrush(Color.FromRgb(74, 222, 128));
                        ShowToast($"Connected to Roblox (PID: {InjectionService.Instance.TargetPid})", ToastType.Success);
                        break;

                    case AttachState.Attaching:
                        statusDot.Fill = new SolidColorBrush(Color.FromRgb(245, 158, 11));
                        if (statusDotGlow != null) statusDotGlow.Color = Color.FromRgb(245, 158, 11);
                        txtStatus.Text = loc.Get("Status_Attaching", "Attaching...");
                        txtStatus.Foreground = new SolidColorBrush(Color.FromRgb(245, 158, 11));
                        txtPidStatus.Text = loc.Get("Status_Attaching", "Attaching to Roblox...");
                        txtAttachBtnLabel.Text = loc.Get("Editor_Attaching", "Attaching...");
                        if (txtMainAttachLabel != null) txtMainAttachLabel.Text = loc.Get("Editor_Attaching", "Attaching...");

                        txtHomeInjectStatus.Text = loc.Get("Status_Attaching", "Attaching...");
                        txtHomeInjectStatus.Foreground = new SolidColorBrush(Color.FromRgb(245, 158, 11));
                        break;

                    case AttachState.Error:
                        statusDot.Fill = new SolidColorBrush(Color.FromRgb(239, 68, 68));
                        if (statusDotGlow != null) statusDotGlow.Color = Color.FromRgb(239, 68, 68);
                        string errorMsg = !string.IsNullOrWhiteSpace(message) ? message : loc.Get("Status_Failed", "Attach Failed");
                        txtStatus.Text = errorMsg;
                        txtStatus.Foreground = new SolidColorBrush(Color.FromRgb(239, 68, 68));
                        txtPidStatus.Text = errorMsg;
                        txtAttachBtnLabel.Text = loc.Get("Status_Retry", "Retry Attach");
                        if (txtMainAttachLabel != null) txtMainAttachLabel.Text = loc.Get("Status_Retry", "Retry Attach");

                        txtHomeInjectStatus.Text = errorMsg;
                        txtHomeInjectStatus.Foreground = new SolidColorBrush(Color.FromRgb(239, 68, 68));
                        ShowToast(errorMsg, ToastType.Error);
                        break;

                    default:
                        statusDot.Fill = new SolidColorBrush(Color.FromRgb(239, 68, 68));
                        if (statusDotGlow != null) statusDotGlow.Color = Color.FromRgb(239, 68, 68);
                        txtStatus.Text = loc.Get("Header_Status_Disconnected", "Roblox Not Found");
                        txtStatus.Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184));
                        txtPidStatus.Text = "PID: Idle / Not Attached";
                        txtPidStatus.Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139));
                        txtAttachBtnLabel.Text = loc.Get("Editor_Attach", "Attach");
                        if (txtMainAttachLabel != null) txtMainAttachLabel.Text = loc.Get("Editor_Attach", "Attach");

                        txtHomeInjectStatus.Text = loc.Get("Status_Disconnected", "Disconnected");
                        txtHomeInjectStatus.Foreground = new SolidColorBrush(Color.FromRgb(239, 68, 68));
                        break;
                }
            });
        }

        #endregion

        #region Script Hub Events & ScriptBlox

        private void FilterCategory_Checked(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded || rbFilterAll == null || icScriptsList == null) return;

            if (rbFilterAll.IsChecked == true) _activeCategory = "All";
            else if (rbFilterFavorites != null && rbFilterFavorites.IsChecked == true) _activeCategory = "Favorites";
            else if (rbFilterKeyless != null && rbFilterKeyless.IsChecked == true) _activeCategory = "Keyless";
            else if (rbFilterBloxFruits != null && rbFilterBloxFruits.IsChecked == true) _activeCategory = "BloxFruits";
            else if (rbFilterRivals != null && rbFilterRivals.IsChecked == true) _activeCategory = "Rivals";
            else if (rbFilterScriptBlox != null && rbFilterScriptBlox.IsChecked == true) _activeCategory = "ScriptBlox";
            else _activeCategory = "All";

            ApplyScriptFilter();
        }

        private void ApplyScriptFilter()
        {
            if (icScriptsList == null) return;

            var builtInAndLocal = ScriptHubService.Instance.Scripts?.ToList() ?? new List<ScriptItemModel>();
            var scriptBlox = ScriptHubService.Instance.ScriptBloxScripts?.ToList() ?? new List<ScriptItemModel>();
            var combined = builtInAndLocal.Concat(scriptBlox);

            string query = txtSearchScript?.Text.Trim().ToLowerInvariant() ?? "";

            var filtered = combined.Where(s =>
            {
                if (s == null) return false;

                bool categoryMatch = _activeCategory switch
                {
                    "Favorites" => s.IsFavorite,
                    "Keyless" => s.IsKeyless,
                    "BloxFruits" => (s.GameName != null && s.GameName.Contains("Blox Fruits", StringComparison.OrdinalIgnoreCase)) || (s.Title != null && s.Title.Contains("Blox Fruits", StringComparison.OrdinalIgnoreCase)),
                    "Rivals" => (s.GameName != null && s.GameName.Contains("Rivals", StringComparison.OrdinalIgnoreCase)) || (s.Title != null && s.Title.Contains("Rivals", StringComparison.OrdinalIgnoreCase)),
                    "Fisch" => (s.GameName != null && s.GameName.Contains("Fisch", StringComparison.OrdinalIgnoreCase)) || (s.Title != null && s.Title.Contains("Fisch", StringComparison.OrdinalIgnoreCase)),
                    "ScriptBlox" => s.IsScriptBlox,
                    "GameHubs" => s.Category == "GameHubs",
                    "BuiltIn" => s.IsBuiltIn && s.Category != "GameHubs",
                    "Local" => !s.IsBuiltIn && !s.IsScriptBlox,
                    _ => true
                };

                if (!categoryMatch) return false;

                if (string.IsNullOrEmpty(query)) return true;

                // Remote search can match indexed metadata beyond the visible title/game.
                // Keep those matches, but still honor the user's selected category above.
                if (s.IsScriptBlox && string.Equals(query, ScriptHubService.Instance.LoadedSearchQuery,
                    StringComparison.OrdinalIgnoreCase)) return true;

                return (s.Title != null && s.Title.ToLowerInvariant().Contains(query)) ||
                       (s.Description != null && s.Description.ToLowerInvariant().Contains(query)) ||
                       (s.GameName != null && s.GameName.ToLowerInvariant().Contains(query)) ||
                       (s.Category != null && s.Category.ToLowerInvariant().Contains(query));
            }).ToList();

            icScriptsList.ItemsSource = filtered;
        }

        private void BtnScriptFavorite_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is ScriptItemModel script)
            {
                bool isFav = ScriptHubService.Instance.ToggleFavorite(script);
                ApplyScriptFilter();
                ShowToast(isFav ? $"Added '{script.Title}' to Favorites!" : $"Removed '{script.Title}' from Favorites", isFav ? ToastType.Success : ToastType.Info);
            }
        }

        private void TxtSearchScript_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (txtSearchWatermark != null)
            {
                txtSearchWatermark.Visibility = string.IsNullOrEmpty(txtSearchScript.Text) ? Visibility.Visible : Visibility.Collapsed;
            }
            ApplyScriptFilter();
        }

        private async void TxtSearchScript_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                await SearchScriptBloxOnlineAsync();
            }
        }

        private async void BtnSearchScriptBlox_Click(object sender, RoutedEventArgs e)
        {
            await SearchScriptBloxOnlineAsync();
        }

        private async Task SearchScriptBloxOnlineAsync()
        {
            string query = txtSearchScript.Text.Trim();
            LogService.Instance.Info($"Searching ScriptBlox for: '{query}'...");
            await ScriptHubService.Instance.FetchScriptBloxScriptsAsync(query);
            ApplyScriptFilter();
            if (query == txtSearchScript.Text.Trim() && ScriptHubService.Instance.LastSearchStatus == ScriptSearchStatus.Success
                && !ScriptHubService.Instance.IsLoadingScriptBlox)
                LogService.Instance.Success($"Found {ScriptHubService.Instance.ScriptBloxScripts.Count} scripts from ScriptBlox.");
        }

        private async void BtnScriptExecute_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is ScriptItemModel script)
            {
                if (!InjectionService.Instance.IsRobloxOpen() && InjectionService.Instance.State != AttachState.Attached)
                {
                    ShowToast(LocalizationService.Instance.GetString("Toast_RobloxClosed_Exec", "Roblox is not running! Open the game to execute scripts."), ToastType.Warning);
                    LogService.Instance.Warn("Cannot execute: Roblox process not found.");
                    return;
                }

                LogService.Instance.Info($"Executing: {script.Title} ({script.GameName})...");
                bool success = await InjectionService.Instance.ExecuteScriptAsync(script.ScriptCode);
                if (success)
                {
                    ShowToast($"Executed: {script.Title}", ToastType.Execute);
                }
                else
                {
                    ShowToast("Attach to Roblox before running scripts.", ToastType.Warning);
                }
            }
        }

        private void BtnScriptLoad_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is ScriptItemModel script)
            {
                AddNewTab(script.ScriptCode, script.Title);
                rbNavEditor.IsChecked = true;
                ShowToast($"Loaded '{script.Title}' into Editor!", ToastType.Info);
                LogService.Instance.Success($"Loaded '{script.Title}' into new tab.");
            }
        }

        private void BtnScriptCopy_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is ScriptItemModel script)
            {
                if (!string.IsNullOrEmpty(script.ScriptCode))
                {
                    Clipboard.SetText(script.ScriptCode);
                    ShowToast($"Copied '{script.Title}' to clipboard!", ToastType.Copy);
                    LogService.Instance.Success($"Copied script to clipboard: {script.Title}");
                }
                else
                {
                    ShowToast("Script code is empty.", ToastType.Warning);
                }
            }
        }

        private async void BtnRefreshScripts_Click(object sender, RoutedEventArgs e)
        {
            ScriptHubService.Instance.LoadLocalAndBuiltInScripts();
            await ScriptHubService.Instance.FetchScriptBloxScriptsAsync(forceRefresh: true);
            ApplyScriptFilter();
            LogService.Instance.Info("Script Hub and ScriptBlox refreshed.");
        }

        private void BtnOpenScriptsFolder_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string dir = ScriptHubService.Instance.ScriptsDirectory;
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                Process.Start(new ProcessStartInfo("explorer.exe", dir) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"Could not open scripts folder: {ex.Message}");
            }
        }

        #endregion

        #region NovaX Workspace Explorer (Treeview & Context Menu)

        public ObservableCollection<WorkspaceItemModel> WorkspaceItems { get; set; } = new();
        private WorkspaceItemModel? _selectedWorkspaceItem;

        private void BtnToggleDrawer_Click(object sender, RoutedEventArgs e)
        {
            if (colScriptDrawer == null) return;
            bool isOpen = colScriptDrawer.Width.Value > 0;
            colScriptDrawer.Width = new GridLength(isOpen ? 0 : 220);
            ConfigService.Instance.Settings.IsScriptDrawerOpen = !isOpen;
            ConfigService.Instance.Save();

            if (!isOpen)
            {
                LoadWorkspaceTree();
            }
        }

        private void LoadWorkspaceTree(string filter = "")
        {
            try
            {
                if (trvWorkspace == null) return;
                string baseDir = ScriptHubService.Instance.ScriptsDirectory;
                if (!Directory.Exists(baseDir)) Directory.CreateDirectory(baseDir);

                string autoExecDir = Path.Combine(baseDir, "AutoExecute");
                if (!Directory.Exists(autoExecDir)) Directory.CreateDirectory(autoExecDir);

                string query = filter.Trim().ToLowerInvariant();
                WorkspaceItems.Clear();

                var rootItem = BuildDirectoryTree(baseDir, query);
                if (rootItem != null)
                {
                    foreach (var child in rootItem.Children)
                    {
                        WorkspaceItems.Add(child);
                    }
                }

                trvWorkspace.ItemsSource = WorkspaceItems;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"Workspace load error: {ex.Message}");
            }
        }

        private WorkspaceItemModel? BuildDirectoryTree(string dirPath, string filter)
        {
            try
            {
                var dirItem = new WorkspaceItemModel
                {
                    Name = Path.GetFileName(dirPath),
                    FullPath = dirPath,
                    IsDirectory = true,
                    IsExpanded = true
                };

                foreach (var subDir in Directory.GetDirectories(dirPath))
                {
                    var subItem = BuildDirectoryTree(subDir, filter);
                    if (subItem != null && (string.IsNullOrEmpty(filter) || subItem.Children.Count > 0 || subItem.Name.ToLowerInvariant().Contains(filter)))
                    {
                        dirItem.Children.Add(subItem);
                    }
                }

                foreach (var file in Directory.GetFiles(dirPath, "*.*"))
                {
                    string ext = Path.GetExtension(file).ToLowerInvariant();
                    if (ext == ".lua" || ext == ".luau" || ext == ".txt" || ext == ".disabled")
                    {
                        string fileName = Path.GetFileName(file);
                        if (string.IsNullOrEmpty(filter) || fileName.ToLowerInvariant().Contains(filter))
                        {
                            dirItem.Children.Add(new WorkspaceItemModel
                            {
                                Name = fileName,
                                FullPath = file,
                                IsDirectory = false
                            });
                        }
                    }
                }

                return dirItem;
            }
            catch
            {
                return null;
            }
        }

        private void TxtSearchDrawer_TextChanged(object sender, TextChangedEventArgs e)
        {
            LoadWorkspaceTree(txtSearchDrawer?.Text ?? "");
        }

        private void TrvWorkspace_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            _selectedWorkspaceItem = e.NewValue as WorkspaceItemModel;
        }

        private async void TrvWorkspace_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (_selectedWorkspaceItem != null && _selectedWorkspaceItem.IsFile && File.Exists(_selectedWorkspaceItem.FullPath))
            {
                string content = await File.ReadAllTextAsync(_selectedWorkspaceItem.FullPath);
                AddNewTab(content, _selectedWorkspaceItem.Name);
                ShowToast($"Opened '{_selectedWorkspaceItem.Name}'", ToastType.Info);
            }
        }

        private void TrvWorkspace_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
        {
            var item = (e.OriginalSource as FrameworkElement)?.DataContext as WorkspaceItemModel;
            if (item == null) return;
            _selectedWorkspaceItem = item;

            var cm = new ContextMenu();

            if (item.IsFile)
            {
                var miExec = new MenuItem
                {
                    Header = LocalizationService.Instance.GetString("Workspace_Execute", "Execute in NovaX")
                };
                miExec.Click += async (s, ev) =>
                {
                    if (!InjectionService.Instance.IsRobloxOpen() && InjectionService.Instance.State != AttachState.Attached)
                    {
                        ShowToast(LocalizationService.Instance.GetString("Toast_RobloxClosed_Exec", "Roblox is not running! Open the game to execute scripts."), ToastType.Warning);
                        LogService.Instance.Warn("Cannot execute: Roblox process not found.");
                        return;
                    }

                    if (File.Exists(item.FullPath))
                    {
                        string code = await File.ReadAllTextAsync(item.FullPath);
                        await InjectionService.Instance.ExecuteScriptAsync(code);
                        ShowToast($"Executing '{item.Name}' in NovaX...", ToastType.Execute);
                    }
                };

                var miOpen = new MenuItem
                {
                    Header = LocalizationService.Instance.GetString("Workspace_Open", "Open in Editor")
                };
                miOpen.Click += async (s, ev) =>
                {
                    if (File.Exists(item.FullPath))
                    {
                        string code = await File.ReadAllTextAsync(item.FullPath);
                        AddNewTab(code, item.Name);
                    }
                };

                var miSendWeb = new MenuItem
                {
                    Header = LocalizationService.Instance.GetString("Workspace_SendWeb", "Send to NovaX Web")
                };
                miSendWeb.Click += async (s, ev) =>
                {
                    if (File.Exists(item.FullPath))
                    {
                        string code = await File.ReadAllTextAsync(item.FullPath);
                        string url = $"https://getnovaxv2.vercel.app/novaxweb.html?title={Uri.EscapeDataString(item.Name)}&code={Uri.EscapeDataString(code)}";
                        Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
                        ShowToast($"Opening '{item.Name}' in NovaX Web...", ToastType.Success);
                    }
                };

                var miRename = new MenuItem
                {
                    Header = LocalizationService.Instance.GetString("Workspace_Rename", "Rename")
                };
                miRename.Click += (s, ev) => RenameWorkspaceItem(item);

                var miDelete = new MenuItem
                {
                    Header = LocalizationService.Instance.GetString("Workspace_Delete", "Delete")
                };
                miDelete.Click += (s, ev) => DeleteWorkspaceItem(item);

                cm.Items.Add(miExec);
                cm.Items.Add(miOpen);
                cm.Items.Add(miSendWeb);
                cm.Items.Add(new Separator());
                cm.Items.Add(miRename);
                cm.Items.Add(miDelete);
            }
            else
            {
                var miNewScript = new MenuItem
                {
                    Header = LocalizationService.Instance.GetString("Workspace_NewFile", "New Script")
                };
                miNewScript.Click += (s, ev) => CreateNewWorkspaceScript(item.FullPath);

                var miNewFolder = new MenuItem
                {
                    Header = LocalizationService.Instance.GetString("Workspace_NewFolder", "New Folder")
                };
                miNewFolder.Click += (s, ev) => CreateNewWorkspaceFolder(item.FullPath);

                var miOpenExplorer = new MenuItem
                {
                    Header = LocalizationService.Instance.GetString("Workspace_OpenFolder", "Open in Explorer")
                };
                miOpenExplorer.Click += (s, ev) =>
                {
                    if (Directory.Exists(item.FullPath))
                    {
                        Process.Start(new ProcessStartInfo { FileName = item.FullPath, UseShellExecute = true });
                    }
                };

                var miDeleteFolder = new MenuItem
                {
                    Header = LocalizationService.Instance.GetString("Workspace_Delete", "Delete Folder")
                };
                miDeleteFolder.Click += (s, ev) => DeleteWorkspaceItem(item);

                cm.Items.Add(miNewScript);
                cm.Items.Add(miNewFolder);
                cm.Items.Add(new Separator());
                cm.Items.Add(miOpenExplorer);
                cm.Items.Add(miDeleteFolder);
            }

            cm.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
            cm.IsOpen = true;
            e.Handled = true;
        }

        private void BtnWorkspaceMenu_Click(object sender, RoutedEventArgs e)
        {
            var cm = new ContextMenu();

            string baseDir = ScriptHubService.Instance.ScriptsDirectory;
            if (!Directory.Exists(baseDir)) Directory.CreateDirectory(baseDir);

            var miNewScript = new MenuItem { Header = LocalizationService.Instance.GetString("Workspace_NewFile", "New Script") };
            miNewScript.Click += (s, ev) => CreateNewWorkspaceScript(baseDir);

            var miNewFolder = new MenuItem { Header = LocalizationService.Instance.GetString("Workspace_NewFolder", "New Folder") };
            miNewFolder.Click += (s, ev) => CreateNewWorkspaceFolder(baseDir);

            var miRefresh = new MenuItem { Header = LocalizationService.Instance.GetString("Workspace_Refresh", "Refresh Files") };
            miRefresh.Click += (s, ev) =>
            {
                LoadWorkspaceTree(txtSearchDrawer?.Text ?? "");
                ShowToast("Workspace refreshed", ToastType.Info);
            };

            var miOpenExplorer = new MenuItem { Header = LocalizationService.Instance.GetString("Workspace_OpenFolder", "Open in Explorer") };
            miOpenExplorer.Click += (s, ev) =>
            {
                Process.Start(new ProcessStartInfo { FileName = baseDir, UseShellExecute = true });
            };

            cm.Items.Add(miNewScript);
            cm.Items.Add(miNewFolder);
            cm.Items.Add(new Separator());
            cm.Items.Add(miRefresh);
            cm.Items.Add(miOpenExplorer);

            cm.PlacementTarget = btnWorkspaceMenu;
            cm.IsOpen = true;
        }

        private void CreateNewWorkspaceScript(string targetDir)
        {
            try
            {
                if (!Directory.Exists(targetDir)) Directory.CreateDirectory(targetDir);
                string newFile = Path.Combine(targetDir, $"Script_{DateTime.Now:yyyyMMdd_HHmmss}.lua");
                File.WriteAllText(newFile, "-- NovaX Local Script\nprint(\"Hello from NovaX!\")\n");
                LoadWorkspaceTree(txtSearchDrawer?.Text ?? "");
                AddNewTab(File.ReadAllText(newFile), Path.GetFileName(newFile));
                ShowToast($"Created '{Path.GetFileName(newFile)}'", ToastType.Success);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"Failed to create script: {ex.Message}");
            }
        }

        private void CreateNewWorkspaceFolder(string parentDir)
        {
            if (webViewEditor != null) webViewEditor.Visibility = Visibility.Hidden;

            var dialog = new Window
            {
                Title = "New Folder",
                Width = 380,
                SizeToContent = SizeToContent.Height,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                ShowInTaskbar = false
            };

            var border = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(7, 19, 41)),
                BorderBrush = Application.Current.Resources["PrimaryBrush"] as Brush ?? Brushes.DodgerBlue,
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(20)
            };

            var sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = "Enter Folder Name:",
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold,
                FontSize = 13,
                Margin = new Thickness(0, 0, 0, 12)
            });

            var tb = new TextBox
            {
                Text = "NewFolder",
                Background = new SolidColorBrush(Color.FromRgb(3, 7, 18)),
                Foreground = Brushes.White,
                BorderBrush = Application.Current.Resources["BorderBrush"] as Brush ?? new SolidColorBrush(Color.FromArgb(80, 38, 132, 255)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 7, 10, 7),
                FontSize = 12.5,
                CaretBrush = Application.Current.Resources["CyanAccentBrush"] as Brush ?? Brushes.Cyan
            };
            sp.Children.Add(tb);

            var btnPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 16, 0, 0)
            };

            var btnOk = new Button
            {
                Content = "OK",
                MinWidth = 80,
                Padding = new Thickness(18, 7, 18, 7),
                Margin = new Thickness(0, 0, 10, 0),
                Cursor = Cursors.Hand,
                Style = Application.Current.Resources["PrimaryActionButton"] as Style
            };
            btnOk.Click += (s, e) =>
            {
                if (!string.IsNullOrWhiteSpace(tb.Text))
                {
                    string target = Path.Combine(parentDir, tb.Text.Trim());
                    if (!Directory.Exists(target))
                    {
                        Directory.CreateDirectory(target);
                        LoadWorkspaceTree(txtSearchDrawer?.Text ?? "");
                        ShowToast($"Created folder '{tb.Text.Trim()}'", ToastType.Success);
                    }
                }
                dialog.Close();
            };

            var btnCancel = new Button
            {
                Content = "Cancel",
                MinWidth = 80,
                Padding = new Thickness(18, 7, 18, 7),
                Cursor = Cursors.Hand,
                Style = Application.Current.Resources["GlassActionButton"] as Style
            };
            btnCancel.Click += (s, e) => dialog.Close();

            dialog.Closed += (s, e) =>
            {
                if (viewEditor.Visibility == Visibility.Visible && webViewEditor != null)
                {
                    webViewEditor.Visibility = Visibility.Visible;
                }
            };

            btnPanel.Children.Add(btnOk);
            btnPanel.Children.Add(btnCancel);
            sp.Children.Add(btnPanel);
            border.Child = sp;
            dialog.Content = border;

            tb.SelectAll();
            dialog.Loaded += (s, e) => tb.Focus();
            dialog.ShowDialog();
        }

        private void RenameWorkspaceItem(WorkspaceItemModel item)
        {
            if (webViewEditor != null) webViewEditor.Visibility = Visibility.Hidden;

            var dialog = new Window
            {
                Title = "Rename",
                Width = 380,
                SizeToContent = SizeToContent.Height,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                ShowInTaskbar = false
            };

            var border = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(7, 19, 41)),
                BorderBrush = Application.Current.Resources["PrimaryBrush"] as Brush ?? Brushes.DodgerBlue,
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(20)
            };

            var sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = "Enter New Name:",
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold,
                FontSize = 13,
                Margin = new Thickness(0, 0, 0, 12)
            });

            var tb = new TextBox
            {
                Text = item.Name,
                Background = new SolidColorBrush(Color.FromRgb(3, 7, 18)),
                Foreground = Brushes.White,
                BorderBrush = Application.Current.Resources["BorderBrush"] as Brush ?? new SolidColorBrush(Color.FromArgb(80, 38, 132, 255)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 7, 10, 7),
                FontSize = 12.5,
                CaretBrush = Application.Current.Resources["CyanAccentBrush"] as Brush ?? Brushes.Cyan
            };
            sp.Children.Add(tb);

            var btnPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 16, 0, 0)
            };

            var btnOk = new Button
            {
                Content = "OK",
                MinWidth = 80,
                Padding = new Thickness(18, 7, 18, 7),
                Margin = new Thickness(0, 0, 10, 0),
                Cursor = Cursors.Hand,
                Style = Application.Current.Resources["PrimaryActionButton"] as Style
            };
            btnOk.Click += (s, e) =>
            {
                if (!string.IsNullOrWhiteSpace(tb.Text) && tb.Text.Trim() != item.Name)
                {
                    string dir = Path.GetDirectoryName(item.FullPath) ?? "";
                    string newPath = Path.Combine(dir, tb.Text.Trim());
                    if (item.IsDirectory && Directory.Exists(item.FullPath))
                    {
                        Directory.Move(item.FullPath, newPath);
                        LoadWorkspaceTree(txtSearchDrawer?.Text ?? "");
                        ShowToast($"Renamed to '{tb.Text.Trim()}'", ToastType.Success);
                    }
                    else if (item.IsFile && File.Exists(item.FullPath))
                    {
                        File.Move(item.FullPath, newPath);
                        LoadWorkspaceTree(txtSearchDrawer?.Text ?? "");
                        ShowToast($"Renamed to '{tb.Text.Trim()}'", ToastType.Success);
                    }
                }
                dialog.Close();
            };

            var btnCancel = new Button
            {
                Content = "Cancel",
                MinWidth = 80,
                Padding = new Thickness(18, 7, 18, 7),
                Cursor = Cursors.Hand,
                Style = Application.Current.Resources["GlassActionButton"] as Style
            };
            btnCancel.Click += (s, e) => dialog.Close();

            dialog.Closed += (s, e) =>
            {
                if (viewEditor.Visibility == Visibility.Visible && webViewEditor != null)
                {
                    webViewEditor.Visibility = Visibility.Visible;
                }
            };

            btnPanel.Children.Add(btnOk);
            btnPanel.Children.Add(btnCancel);
            sp.Children.Add(btnPanel);
            border.Child = sp;
            dialog.Content = border;

            tb.SelectAll();
            dialog.Loaded += (s, e) => tb.Focus();
            dialog.ShowDialog();
        }

        private void DeleteWorkspaceItem(WorkspaceItemModel item)
        {
            var res = MessageBox.Show($"Are you sure you want to delete '{item.Name}'?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (res == MessageBoxResult.Yes)
            {
                try
                {
                    if (item.IsDirectory && Directory.Exists(item.FullPath))
                    {
                        Directory.Delete(item.FullPath, true);
                    }
                    else if (item.IsFile && File.Exists(item.FullPath))
                    {
                        File.Delete(item.FullPath);
                    }
                    LoadWorkspaceTree(txtSearchDrawer?.Text ?? "");
                    ShowToast($"Deleted '{item.Name}'", ToastType.Clear);
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"Failed to delete item: {ex.Message}");
                }
            }
        }

        private void BtnToggleConsolePeek_Click(object sender, RoutedEventArgs e)
        {
            rbNavConsole.IsChecked = true;
        }

        private int _editorErrors = 0;
        private int _editorWarnings = 0;

        private void UpdateDiagnosticsCounters()
        {
            try
            {
                int warnCount = LogService.Instance.Logs.Count(l => l.Type == LogType.Warning);
                int errCount = LogService.Instance.Logs.Count(l => l.Type == LogType.Error);

                int totalWarnings = _editorWarnings + warnCount;
                int totalErrors = _editorErrors + errCount;

                if (txtWarningCount != null) txtWarningCount.Text = totalWarnings.ToString();
                if (txtErrorCount != null) txtErrorCount.Text = totalErrors.ToString();
            }
            catch { }
        }

        #endregion

        #region Luau Snippets Menu

        private void BtnSnippets_Click(object sender, RoutedEventArgs e)
        {
            var cm = new ContextMenu();

            var miAntiAfk = new MenuItem { Header = "Anti-AFK (20 min Timeout Bypass)" };
            miAntiAfk.Click += (s, ev) => InsertSnippetCode(
@"local vu = game:GetService('VirtualUser')
game:GetService('Players').LocalPlayer.Idled:Connect(function()
    vu:Button2Down(Vector2.new(0,0), workspace.CurrentCamera.CFrame)
    task.wait(1)
    vu:Button2Up(Vector2.new(0,0), workspace.CurrentCamera.CFrame)
    print('[NovaX] Anti-AFK triggered to prevent kick!')
end)
print('[NovaX] Anti-AFK Active!')", "Anti_AFK");

            var miServerHop = new MenuItem { Header = "Server Hop / Rejoin" };
            miServerHop.Click += (s, ev) => InsertSnippetCode(
@"local ts = game:GetService('TeleportService')
local p = game:GetService('Players').LocalPlayer
local HttpService = game:GetService('HttpService')
local servers = HttpService:JSONDecode(game:HttpGet('https://games.roblox.com/v1/games/' .. game.PlaceId .. '/servers/Public?sortOrder=Asc&limit=100'))
for _, s in ipairs(servers.data) do
    if s.playing < s.maxPlayers and s.id ~= game.JobId then
        ts:TeleportToPlaceInstance(game.PlaceId, s.id, p)
        break
    end
end", "Server_Hop");

            var miInfJump = new MenuItem { Header = "Infinite Jump & WalkSpeed" };
            miInfJump.Click += (s, ev) => InsertSnippetCode(
@"local uis = game:GetService('UserInputService')
local lp = game:GetService('Players').LocalPlayer

uis.JumpRequest:Connect(function()
    if lp.Character and lp.Character:FindFirstChildOfClass('Humanoid') then
        lp.Character:FindFirstChildOfClass('Humanoid'):ChangeState('Jumping')
    end
end)

pcall(function()
    lp.Character:FindFirstChildOfClass('Humanoid').WalkSpeed = 50
end)
print('[NovaX] Infinite Jump & 50 WalkSpeed Active!')", "Infinite_Jump");

            var miEsp = new MenuItem { Header = "Highlight Player ESP" };
            miEsp.Click += (s, ev) => InsertSnippetCode(
@"local players = game:GetService('Players')
local lp = players.LocalPlayer

local function applyEsp(player)
    if player == lp then return end
    player.CharacterAdded:Connect(function(char)
        local h = Instance.new('Highlight')
        h.FillColor = Color3.fromRGB(56, 189, 248)
        h.OutlineColor = Color3.fromRGB(255, 255, 255)
        h.FillTransparency = 0.5
        h.Parent = char
    end)
    if player.Character then
        local h = Instance.new('Highlight')
        h.FillColor = Color3.fromRGB(56, 189, 248)
        h.OutlineColor = Color3.fromRGB(255, 255, 255)
        h.FillTransparency = 0.5
        h.Parent = player.Character
    end
end

for _, p in ipairs(players:GetPlayers()) do applyEsp(p) end
players.PlayerAdded:Connect(applyEsp)
print('[NovaX] Player Highlight ESP Active!')", "Highlight_ESP");

            var miLoadstring = new MenuItem { Header = "Template Loadstring (HttpGet)" };
            miLoadstring.Click += (s, ev) => InsertSnippetCode(
@"loadstring(game:HttpGet('https://raw.githubusercontent.com/USER/REPO/main/script.lua'))()", "Loadstring_Template");

            cm.Items.Add(miAntiAfk);
            cm.Items.Add(miServerHop);
            cm.Items.Add(miInfJump);
            cm.Items.Add(miEsp);
            cm.Items.Add(new Separator());
            cm.Items.Add(miLoadstring);

            cm.PlacementTarget = btnSnippets;
            cm.Placement = System.Windows.Controls.Primitives.PlacementMode.Top;
            cm.VerticalOffset = -4;
            cm.IsOpen = true;
        }

        private void InsertSnippetCode(string code, string snippetName)
        {
            AddNewTab(code, $"{snippetName}.lua");
            ShowToast($"Inserted snippet: {snippetName}", ToastType.Execute);
            LogService.Instance.Success($"Inserted snippet: {snippetName}");
        }

        #endregion

        #region UNC Benchmark

        private void BtnRunUncBenchmark_Click(object sender, RoutedEventArgs e)
        {
            rbNavEditor.IsChecked = true;
            string uncScript = @"-- NovaX UNC Environment Benchmark
local passes, fails, total = 0, 0, 0
local function test(name, fn)
    total = total + 1
    local ok, err = pcall(fn)
    if ok then
        passes = passes + 1
        print('[✓] ' .. name)
    else
        fails = fails + 1
        warn('[✓—] ' .. name .. ' -> ' .. tostring(err))
    end
end

print('========================================')
print('   NovaX V2 Environment UNC Benchmark   ')
print('========================================')

test('getgenv', function() assert(typeof(getgenv) == 'function') end)
test('getrenv', function() assert(typeof(getrenv) == 'function') end)
test('getreg', function() assert(typeof(getreg) == 'function') end)
test('getgc', function() assert(typeof(getgc) == 'function') end)
test('getrawmetatable', function() assert(typeof(getrawmetatable) == 'function') end)
test('hookmetamethod', function() assert(typeof(hookmetamethod) == 'function') end)
test('hookfunction', function() assert(typeof(hookfunction) == 'function') end)
test('newcclosure', function() assert(typeof(newcclosure) == 'function') end)
test('iscclosure', function() assert(typeof(iscclosure) == 'function') end)
test('checkcaller', function() assert(typeof(checkcaller) == 'function') end)
test('setclipboard', function() assert(typeof(setclipboard) == 'function') end)
test('identifyexecutor', function() assert(typeof(identifyexecutor) == 'function') end)
test('request / http_request', function() assert(typeof(request or http_request) == 'function') end)
test('Drawing.new', function() assert(typeof(Drawing) == 'table' and typeof(Drawing.new) == 'function') end)

local rate = math.floor((passes / total) * 100)
print('----------------------------------------')
print(string.format('[NovaX] UNC Summary: %d/%d Passed (%d%% UNC Compatibility)', passes, total, rate))
print('========================================')
";
            AddNewTab(uncScript, "UNC_Benchmark.lua");
            ShowToast("UNC Benchmark loaded! Click Run to test.", ToastType.Info);
            LogService.Instance.Info("UNC Benchmark suite loaded into Editor.");
        }

        #endregion

        #region Console / Output View Events

        private void ConsoleFilter_Changed(object sender, RoutedEventArgs e)
        {
            _consoleCollectionView?.Refresh();
            if (chkAutoScroll?.IsChecked == true)
            {
                scrollConsole?.ScrollToEnd();
            }
        }

        private void TxtConsoleSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            _consoleCollectionView?.Refresh();
            if (chkAutoScroll?.IsChecked == true)
            {
                scrollConsole?.ScrollToEnd();
            }
        }

        private void ChkAutoScroll_Changed(object sender, RoutedEventArgs e)
        {
            if (_isInitializingSettings) return;
            bool isAutoScroll = chkAutoScroll?.IsChecked == true;
            ConfigService.Instance.Settings.ConsoleAutoScroll = isAutoScroll;
            ConfigService.Instance.Save();
            if (isAutoScroll)
            {
                scrollConsole?.ScrollToEnd();
            }
        }

        private bool FilterConsoleItem(object obj)
        {
            if (obj is not LogItemModel item) return false;

            // 1. Level Filter
            if (rbConsoleFilterInfo?.IsChecked == true)
            {
                if (item.Type != LogType.Info && item.Type != LogType.Success && item.Type != LogType.System)
                    return false;
            }
            else if (rbConsoleFilterWarning?.IsChecked == true)
            {
                if (item.Type != LogType.Warning)
                    return false;
            }
            else if (rbConsoleFilterError?.IsChecked == true)
            {
                if (item.Type != LogType.Error)
                    return false;
            }

            // 2. Search Text Filter (case-insensitive)
            string query = txtConsoleSearch?.Text?.Trim() ?? "";
            if (!string.IsNullOrEmpty(query))
            {
                if (item.Message.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0 &&
                    item.TypeTag.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    return false;
                }
            }

            return true;
        }

        private void BtnClearLogs_Click(object sender, RoutedEventArgs e)
        {
            LogService.Instance.Clear();
            UpdateDiagnosticsCounters();
        }

        private void BtnCopyLogs_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var entries = _consoleCollectionView?.Cast<LogItemModel>().ToList() ?? LogService.Instance.Logs.ToList();
                if (entries.Count == 0)
                {
                    ShowToast("No console entries to copy", ToastType.Info);
                    return;
                }

                string allLogs = string.Join(Environment.NewLine,
                    entries.Select(l => $"{l.TimeFormatted} {l.TypeTag} {l.Message}"));

                if (!string.IsNullOrEmpty(allLogs))
                {
                    Clipboard.SetText(allLogs);
                    ShowToast("Console logs copied to clipboard!", ToastType.Success);
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"Failed to copy logs: {ex.Message}");
            }
        }

        #endregion

        #region Settings & Themes

        private bool _isInitializingSettings = false;

        private void LoadSettingsToUI()
        {
            _isInitializingSettings = true;
            try
            {
                var s = ConfigService.Instance.Settings;
                chkTopMost.IsChecked = s.TopMost;
                if (chkAutoUpdate != null) chkAutoUpdate.IsChecked = s.AutoUpdateEnabled;
                if (chkAutoScroll != null) chkAutoScroll.IsChecked = s.ConsoleAutoScroll;
                chkAutoInject.IsChecked = s.AutoInject;
                chkClearOnExecute.IsChecked = s.ClearOnExecute;
                chkFpsUnlocker.IsChecked = s.FpsUnlocker;
                if (chkWordWrap != null) chkWordWrap.IsChecked = s.WordWrapEnabled;
                if (chkMinimap != null) chkMinimap.IsChecked = s.MinimapEnabled;
                sliderFontSize.Value = s.EditorFontSize;
                txtFontSizeLabel.Text = $"{s.EditorFontSize}px";
                Topmost = s.TopMost;

                // Sync FastFlags and Multi-Instance toggles
                if (chkMultiInstanceRoblox != null) chkMultiInstanceRoblox.IsChecked = MultiInstanceService.Instance.IsEnabled;
                if (chkPotatoMode != null) chkPotatoMode.IsChecked = FastFlagService.Instance.IsPotatoMode;
                if (chkTelemetryBlock != null) chkTelemetryBlock.IsChecked = FastFlagService.Instance.IsTelemetryBlocked;
                if (chkFutureLighting != null) chkFutureLighting.IsChecked = FastFlagService.Instance.IsFutureLighting;

                int targetFps = FastFlagService.Instance.CurrentFpsTarget;
                if (rbFps60 != null && targetFps == 60) rbFps60.IsChecked = true;
                else if (rbFps144 != null && targetFps == 144) rbFps144.IsChecked = true;
                else if (rbFps240 != null && targetFps == 240) rbFps240.IsChecked = true;
                else if (rbFps360 != null && targetFps == 360) rbFps360.IsChecked = true;
                else if (rbFpsUnlimited != null && (targetFps >= 9999 || targetFps <= 0)) rbFpsUnlimited.IsChecked = true;

                // Sync Window Opacity
                if (s.WindowOpacity > 0.4 && s.WindowOpacity <= 1.0)
                {
                    if (sliderWindowOpacity != null) sliderWindowOpacity.Value = s.WindowOpacity * 100;
                    if (txtWindowOpacityLabel != null) txtWindowOpacityLabel.Text = $"{s.WindowOpacity * 100:0}%";
                    Opacity = s.WindowOpacity;
                }

                // Sync Custom Accent Hex
                if (!string.IsNullOrEmpty(s.CustomAccentHex))
                {
                    if (txtCustomHex != null) txtCustomHex.Text = s.CustomAccentHex;
                }

                // Sync Discord RPC Settings
                if (chkDiscordRpc != null) chkDiscordRpc.IsChecked = s.DiscordRpcEnabled;
                if (chkDiscordRpcShowGame != null) chkDiscordRpcShowGame.IsChecked = s.DiscordRpcShowGame;
                if (txtDiscordDetails != null) txtDiscordDetails.Text = s.DiscordRpcDetails ?? "Editing Main.luau";
                if (txtDiscordState != null) txtDiscordState.Text = s.DiscordRpcState ?? "NovaX V2";
                if (txtDiscordClientId != null) txtDiscordClientId.Text = string.IsNullOrEmpty(s.DiscordRpcClientId) ? DiscordRpcService.DefaultClientId : s.DiscordRpcClientId;
                if (txtDiscordLargeImage != null) txtDiscordLargeImage.Text = string.IsNullOrEmpty(s.DiscordRpcLargeImageUrl) ? DiscordRpcService.DefaultTransparentLogoUrl : s.DiscordRpcLargeImageUrl;

                // Sync Notification Settings
                if (txtAttachNotifyTitle != null) txtAttachNotifyTitle.Text = !string.IsNullOrEmpty(s.AttachNotifyTitle) ? s.AttachNotifyTitle : "NovaX V2";
                if (txtAttachNotifyBody != null) txtAttachNotifyBody.Text = !string.IsNullOrEmpty(s.AttachNotifyBody) ? s.AttachNotifyBody : "Successfully Attached!";

                string lang = s.Language ?? "en";
                LocalizationService.Instance.ApplyLanguage(lang);
                switch (lang.ToLowerInvariant())
                {
                    case "es":
                        if (rbLangEs != null) rbLangEs.IsChecked = true;
                        break;
                    case "pt":
                    case "pt-br":
                        if (rbLangPt != null) rbLangPt.IsChecked = true;
                        break;
                    case "en":
                    default:
                        if (rbLangEn != null) rbLangEn.IsChecked = true;
                        break;
                }

                if (cmbEditorFontFamily != null)
                {
                    string font = s.EditorFontFamily ?? "JetBrains Mono";
                    foreach (ComboBoxItem item in cmbEditorFontFamily.Items)
                    {
                        if (item.Content?.ToString()?.Equals(font, StringComparison.OrdinalIgnoreCase) == true)
                        {
                            item.IsSelected = true;
                            break;
                        }
                    }
                }

                double glow = s.GlowIntensity;
                if (glow <= 0.4) { if (rbGlowLow != null) rbGlowLow.IsChecked = true; }
                else if (glow <= 0.8) { if (rbGlowMed != null) rbGlowMed.IsChecked = true; }
                else { if (rbGlowHigh != null) rbGlowHigh.IsChecked = true; }
                ApplyGlowIntensity(glow);

                string theme = s.Theme ?? "NovaX";
                if (!string.IsNullOrEmpty(s.CustomAccentHex) && s.CustomAccentHex != "#2684ff")
                {
                    ThemeService.Instance.ApplyCustomHex(s.CustomAccentHex);
                }
                else
                {
                    ThemeService.Instance.ApplyTheme(theme);
                }

                switch (theme.ToLowerInvariant())
                {
                    case "black":
                        if (rbThemeBlack != null) rbThemeBlack.IsChecked = true;
                        break;
                    case "purple":
                    case "roxo":
                        if (rbThemePurple != null) rbThemePurple.IsChecked = true;
                        break;
                    case "midnight":
                        if (rbThemeMidnight != null) rbThemeMidnight.IsChecked = true;
                        break;
                    case "emerald":
                    case "green":
                    case "matrix":
                        if (rbThemeEmerald != null) rbThemeEmerald.IsChecked = true;
                        break;
                    case "crimson":
                    case "red":
                    case "blood":
                        if (rbThemeCrimson != null) rbThemeCrimson.IsChecked = true;
                        break;
                    case "amber":
                    case "orange":
                    case "sunset":
                        if (rbThemeAmber != null) rbThemeAmber.IsChecked = true;
                        break;
                    case "sakura":
                    case "rose":
                    case "pink":
                        if (rbThemeSakura != null) rbThemeSakura.IsChecked = true;
                        break;
                    case "novax":
                    default:
                        if (rbThemeNovaX != null) rbThemeNovaX.IsChecked = true;
                        break;
                }
            }
            finally
            {
                _isInitializingSettings = false;
            }
        }

        private void LangRadioButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton rb && rb.Tag is string langCode)
            {
                ConfigService.Instance.Settings.Language = langCode;
                LocalizationService.Instance.ApplyLanguage(langCode);
                ConfigService.Instance.Save();
                ShowToast($"Language changed to {langCode.ToUpperInvariant()}!", ToastType.Language);
                LogService.Instance.Success($"Language changed to: {langCode}");
            }
        }

        private void SettingChanged(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded || _isInitializingSettings) return;

            var s = ConfigService.Instance.Settings;
            s.TopMost = chkTopMost.IsChecked == true;
            if (chkAutoUpdate != null) s.AutoUpdateEnabled = chkAutoUpdate.IsChecked == true;
            s.AutoInject = chkAutoInject.IsChecked == true;
            s.ClearOnExecute = chkClearOnExecute.IsChecked == true;
            s.FpsUnlocker = chkFpsUnlocker.IsChecked == true;

            Topmost = s.TopMost;
            InjectionService.Instance.SetAutoAttach(s.AutoInject);
            ConfigService.Instance.Save();
        }

        private void SyncMonacoTheme()
        {
            if (_isEditorReady && webViewEditor?.CoreWebView2 != null)
            {
                try
                {
                    string currentTheme = ConfigService.Instance.Settings.Theme?.ToLowerInvariant() ?? "novax";
                    string currentAccent = (currentTheme == "emerald" || currentTheme == "green" || currentTheme == "matrix") ? "#10b981" :
                                           (currentTheme == "crimson" || currentTheme == "red" || currentTheme == "blood") ? "#ef4444" :
                                           (currentTheme == "amber" || currentTheme == "orange" || currentTheme == "sunset") ? "#f59e0b" :
                                           (currentTheme == "sakura" || currentTheme == "rose" || currentTheme == "pink") ? "#f43f5e" :
                                           (currentTheme == "black" || currentTheme == "oled") ? "#ffffff" :
                                           (currentTheme == "midnight") ? "#0ea5e9" :
                                           ((currentTheme == "purple" || currentTheme == "roxo") ? "#a855f7" :
                                           (!string.IsNullOrEmpty(ConfigService.Instance.Settings.CustomAccentHex) ? ConfigService.Instance.Settings.CustomAccentHex : "#2684ff"));
                    webViewEditor.CoreWebView2.ExecuteScriptAsync($"if(window.setMonacoTheme) window.setMonacoTheme('{currentTheme}', '{currentAccent}');");
                }
                catch { }
            }
        }

        private void ThemeRadioButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton rb && rb.Tag is string themeName)
            {
                ConfigService.Instance.Settings.Theme = themeName;
                ConfigService.Instance.Settings.CustomAccentHex = string.Empty;
                if (txtCustomHex != null) txtCustomHex.Text = string.Empty;
                ThemeService.Instance.ApplyTheme(themeName);
                ConfigService.Instance.Save();
                RenderTabs();
                SyncMonacoTheme();

                ShowToast($"Theme applied: {themeName}!", ToastType.Theme);
                LogService.Instance.Success($"Theme applied: {themeName}");
            }
        }

        private async void SliderFontSize_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (txtFontSizeLabel != null)
            {
                int val = (int)e.NewValue;
                txtFontSizeLabel.Text = $"{val}px";
                ConfigService.Instance.Settings.EditorFontSize = val;

                if (_isEditorReady && webViewEditor.CoreWebView2 != null)
                {
                    try
                    {
                        await webViewEditor.CoreWebView2.ExecuteScriptAsync($"(function(){{ if(typeof window.setFontSize === 'function') window.setFontSize({val}); else if(window.editor) window.editor.updateOptions({{ fontSize: {val} }}); }})()");
                    }
                    catch { }
                }
            }
        }

        private async void ChkWordWrap_Changed(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded || _isInitializingSettings) return;
            bool enabled = chkWordWrap?.IsChecked == true;
            ConfigService.Instance.Settings.WordWrapEnabled = enabled;
            ConfigService.Instance.Save();

            if (_isEditorReady && webViewEditor?.CoreWebView2 != null)
            {
                try
                {
                    string wrapVal = enabled ? "on" : "off";
                    await webViewEditor.CoreWebView2.ExecuteScriptAsync($"(function(){{ if(window.editor) window.editor.updateOptions({{ wordWrap: '{wrapVal}' }}); }})()");
                }
                catch { }
            }
            ShowToast($"Word Wrap: {(enabled ? "Enabled" : "Disabled")}", ToastType.Info);
        }

        private async void ChkMinimap_Changed(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded || _isInitializingSettings) return;
            bool enabled = chkMinimap?.IsChecked == true;
            ConfigService.Instance.Settings.MinimapEnabled = enabled;
            ConfigService.Instance.Save();

            if (_isEditorReady && webViewEditor?.CoreWebView2 != null)
            {
                try
                {
                    string minimapVal = enabled ? "true" : "false";
                    await webViewEditor.CoreWebView2.ExecuteScriptAsync($"(function(){{ if(window.editor) window.editor.updateOptions({{ minimap: {{ enabled: {minimapVal} }} }}); }})()");
                }
                catch { }
            }
            ShowToast($"Minimap: {(enabled ? "Enabled" : "Disabled")}", ToastType.Info);
        }

        private void ChkMultiInstance_Changed(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded || _isInitializingSettings) return;
            bool enabled = chkMultiInstanceRoblox.IsChecked == true;
            MultiInstanceService.Instance.SetEnabled(enabled);
            ShowToast($"Multi-Roblox Support: {(enabled ? "Enabled (Bypass active)" : "Disabled")}", ToastType.Success);
        }

        private void ChkAutoInject_Changed(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded || _isInitializingSettings) return;
            bool enabled = chkAutoInject?.IsChecked == true;
            ConfigService.Instance.Settings.AutoInject = enabled;
            ConfigService.Instance.Save();
            InjectionService.Instance.SetAutoAttach(enabled);
            ShowToast($"Auto-Attach: {(enabled ? "Enabled" : "Disabled")}", ToastType.Info);
        }

        private void ChkPotatoMode_Changed(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded || _isInitializingSettings) return;
            bool enabled = chkPotatoMode.IsChecked == true;
            FastFlagService.Instance.SetPotatoMode(enabled);
            ConfigService.Instance.Settings.PotatoModeEnabled = enabled;
            ConfigService.Instance.Save();
            ShowToast($"Potato / Max Performance Mode: {(enabled ? "Enabled" : "Disabled")}", ToastType.Success);
        }

        private void ChkTelemetryBlock_Changed(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded || _isInitializingSettings) return;
            bool enabled = chkTelemetryBlock.IsChecked == true;
            FastFlagService.Instance.SetTelemetryBlock(enabled);
            ConfigService.Instance.Settings.TelemetryBlockEnabled = enabled;
            ConfigService.Instance.Save();
            ShowToast($"Telemetry & Diagnostics Blocker: {(enabled ? "Enabled" : "Disabled")}", ToastType.Success);
        }

        private void ChkFutureLighting_Changed(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded || _isInitializingSettings) return;
            bool enabled = chkFutureLighting.IsChecked == true;
            FastFlagService.Instance.SetFutureLighting(enabled);
            ShowToast($"Future Is Bright (Phase 3): {(enabled ? "Enabled" : "Disabled")}", ToastType.Success);
        }

        #region Modal Overlay Airspace Management

        private void ShowModal(FrameworkElement? modal)
        {
            if (modal == null) return;
            if (webViewEditor != null)
            {
                webViewEditor.Visibility = Visibility.Hidden;
            }
            modal.Visibility = Visibility.Visible;
            AnimateView(modal);
        }

        private void HideModal(FrameworkElement? modal)
        {
            if (modal != null)
            {
                modal.Visibility = Visibility.Collapsed;
            }

            bool anyModalOpen = (modalAutoExec != null && modalAutoExec.Visibility == Visibility.Visible) ||
                                (modalCustomBuild != null && modalCustomBuild.Visibility == Visibility.Visible) ||
                                (modalFastFlagsJson != null && modalFastFlagsJson.Visibility == Visibility.Visible);

            if (!anyModalOpen && webViewEditor != null && viewEditor != null && viewEditor.Visibility == Visibility.Visible)
            {
                webViewEditor.Visibility = Visibility.Visible;
            }
        }

        #endregion

        private void BtnFastFlagJson_Click(object sender, RoutedEventArgs e)
        {
            if (modalFastFlagsJson != null)
            {
                txtRawFastFlagsJson.Text = FastFlagService.Instance.GetRawJson();
                ShowModal(modalFastFlagsJson);
            }
        }

        private void BtnCloseFastFlagJson_Click(object sender, RoutedEventArgs e)
        {
            HideModal(modalFastFlagsJson);
        }

        private void BtnSaveFastFlagJson_Click(object sender, RoutedEventArgs e)
        {
            if (FastFlagService.Instance.ApplyRawJson(txtRawFastFlagsJson.Text))
            {
                chkPotatoMode.IsChecked = FastFlagService.Instance.IsPotatoMode;
                chkTelemetryBlock.IsChecked = FastFlagService.Instance.IsTelemetryBlocked;
                chkFutureLighting.IsChecked = FastFlagService.Instance.IsFutureLighting;
                ShowToast("FastFlags ClientAppSettings.json updated and saved!", ToastType.Success);
                HideModal(modalFastFlagsJson);
            }
            else
            {
                ShowToast("Invalid JSON syntax. Please check your formatting.", ToastType.Error);
            }
        }

        #endregion

        #region Auto-Execute Visual Manager Handlers

        private void BtnOpenAutoExecModal_Click(object sender, RoutedEventArgs e)
        {
            AutoExecService.Instance.RefreshScripts();
            icAutoExecModalList.ItemsSource = AutoExecService.Instance.AutoExecScripts;
            txtAutoExecEmptyState.Visibility = AutoExecService.Instance.AutoExecScripts.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            ShowModal(modalAutoExec);
        }

        private void BtnCloseAutoExecModal_Click(object sender, RoutedEventArgs e)
        {
            HideModal(modalAutoExec);
        }

        private void BtnRefreshAutoExec_Click(object sender, RoutedEventArgs e)
        {
            AutoExecService.Instance.RefreshScripts();
            icAutoExecModalList.ItemsSource = AutoExecService.Instance.AutoExecScripts;
            txtAutoExecEmptyState.Visibility = AutoExecService.Instance.AutoExecScripts.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            ShowToast("Auto-Execute list refreshed.", ToastType.Info);
        }

        private void BtnOpenAutoExecFolder_Click(object sender, RoutedEventArgs e)
        {
            AutoExecService.Instance.OpenFolder();
        }

        private void BtnNewAutoExecScript_Click(object sender, RoutedEventArgs e)
        {
            int nextIdx = AutoExecService.Instance.AutoExecScripts.Count + 1;
            string scriptName = $"autoexec_{nextIdx}.lua";
            string defaultCode = $"-- NovaX Auto-Execute Script: {scriptName}\nprint(\"NovaX: Running {scriptName} on injection!\")\n";
            if (AutoExecService.Instance.CreateScript(scriptName, defaultCode))
            {
                AddNewTab(defaultCode, scriptName);
                rbNavEditor.IsChecked = true;
                LoadWorkspaceTree(txtSearchDrawer?.Text ?? "");
                HideModal(modalAutoExec);
                ShowToast($"Created '{scriptName}' and opened in Editor!", ToastType.Success);
            }
        }

        private void BtnAutoExecToggle_Click(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox chk && chk.Tag is AutoExecItemModel item)
            {
                AutoExecService.Instance.ToggleScript(item);
                LoadWorkspaceTree(txtSearchDrawer?.Text ?? "");
                ShowToast($"'{item.Name}' is now {(item.IsEnabled ? "ACTIVE" : "DISABLED")}", ToastType.Info);
            }
        }

        private async void BtnAutoExecRun_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is AutoExecItemModel item)
            {
                if (File.Exists(item.FilePath))
                {
                    string code = File.ReadAllText(item.FilePath);
                    await InjectionService.Instance.ExecuteScriptAsync(code);
                    ShowToast($"Executed auto-exec script: {item.Name}", ToastType.Execute);
                }
            }
        }

        private void BtnAutoExecOpenEditor_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is AutoExecItemModel item)
            {
                if (File.Exists(item.FilePath))
                {
                    string code = File.ReadAllText(item.FilePath);
                    AddNewTab(code, item.Name.EndsWith(".lua") ? item.Name : item.Name + ".lua");
                    rbNavEditor.IsChecked = true;
                    HideModal(modalAutoExec);
                    ShowToast($"Opened '{item.Name}' in Editor!", ToastType.Success);
                }
            }
        }

        private void BtnAutoExecDelete_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is AutoExecItemModel item)
            {
                var mbr = MessageBox.Show($"Are you sure you want to delete auto-execute script '{item.Name}'?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (mbr == MessageBoxResult.Yes)
                {
                    AutoExecService.Instance.DeleteScript(item);
                    txtAutoExecEmptyState.Visibility = AutoExecService.Instance.AutoExecScripts.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                    LoadWorkspaceTree(txtSearchDrawer?.Text ?? "");
                    ShowToast($"Deleted '{item.Name}' from autoexec.", ToastType.Clear);
                }
            }
        }

        #endregion

        #region Neon Accent Color & Window Glass Customizer Handlers

        private void BtnAccentColor_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string hex)
            {
                txtCustomHex.Text = hex;
                ThemeService.Instance.ApplyCustomHex(hex);
                ConfigService.Instance.Settings.CustomAccentHex = hex;
                ConfigService.Instance.Save();
                RenderTabs();
                SyncMonacoTheme();
                ShowToast($"Accent color updated to {hex}!", ToastType.Theme);
            }
        }

        private void BtnApplyCustomHex_Click(object sender, RoutedEventArgs e)
        {
            string hex = txtCustomHex.Text.Trim();
            if (!hex.StartsWith("#")) hex = "#" + hex;

            if (!System.Text.RegularExpressions.Regex.IsMatch(hex, @"^#([0-9A-Fa-f]{6})$"))
            {
                txtCustomHex.BorderBrush = new SolidColorBrush(Color.FromRgb(244, 63, 94));
                ShowToast("Hexadecimal inválido! Use o formato #RRGGBB (ex: #3b82f6).", ToastType.Warning);
                return;
            }

            txtCustomHex.ClearValue(Border.BorderBrushProperty);
            ThemeService.Instance.ApplyCustomHex(hex);
            ConfigService.Instance.Settings.CustomAccentHex = hex;
            ConfigService.Instance.Save();
            RenderTabs();
            SyncMonacoTheme();
            ShowToast($"Custom accent {hex} applied!", ToastType.Theme);
        }

        private void SliderWindowOpacity_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (txtWindowOpacityLabel != null)
            {
                double pct = e.NewValue;
                txtWindowOpacityLabel.Text = $"{pct:0}%";
                Opacity = pct / 100.0;
                if (IsLoaded)
                {
                    ConfigService.Instance.Settings.WindowOpacity = pct / 100.0;
                    ConfigService.Instance.Save();
                }
            }
        }

        #endregion

        #region Navigation & Animated Transitions

        public void NavigateTo(string viewName)
        {
            if (_isNavigating) return;
            if (viewHome == null || viewEditor == null || viewScriptHub == null || viewConsole == null || viewSettings == null || viewCredits == null) return;

            _isNavigating = true;
            try
            {
                // 1. Hide all views
                viewHome.Visibility = Visibility.Collapsed;
                viewEditor.Visibility = Visibility.Collapsed;
                viewScriptHub.Visibility = Visibility.Collapsed;
                viewConsole.Visibility = Visibility.Collapsed;
                if (viewRoblox != null) viewRoblox.Visibility = Visibility.Collapsed;
                viewSettings.Visibility = Visibility.Collapsed;
                viewCredits.Visibility = Visibility.Collapsed;

                // 2. Select target view
                FrameworkElement targetView;
                string lower = viewName.ToLowerInvariant();

                switch (lower)
                {
                    case "editor":
                        targetView = viewEditor;
                        if (rbNavEditor != null && rbNavEditor.IsChecked != true) rbNavEditor.IsChecked = true;
                        break;
                    case "hub":
                    case "scripthub":
                        targetView = viewScriptHub;
                        if (rbNavHub != null && rbNavHub.IsChecked != true) rbNavHub.IsChecked = true;
                        ApplyScriptFilter();
                        break;
                    case "console":
                        targetView = viewConsole;
                        if (rbNavConsole != null && rbNavConsole.IsChecked != true) rbNavConsole.IsChecked = true;
                        ClearConsoleBadge();
                        break;
                    case "roblox":
                        targetView = viewRoblox ?? viewHome;
                        if (rbNavRoblox != null && rbNavRoblox.IsChecked != true) rbNavRoblox.IsChecked = true;
                        Task.Run(async () =>
                        {
                            await RobloxManagerService.Instance.RefreshAllAsync();
                            Dispatcher.Invoke(UpdateRobloxManagerUi);
                        });
                        break;
                    case "settings":
                        targetView = viewSettings;
                        if (rbNavSettings != null && rbNavSettings.IsChecked != true) rbNavSettings.IsChecked = true;
                        break;
                    case "credits":
                        targetView = viewCredits;
                        if (rbNavCredits != null && rbNavCredits.IsChecked != true) rbNavCredits.IsChecked = true;
                        break;
                    case "home":
                    default:
                        targetView = viewHome;
                        if (rbNavHome != null && rbNavHome.IsChecked != true) rbNavHome.IsChecked = true;
                        break;
                }

                // 3. Reveal and animate view
                targetView.Visibility = Visibility.Visible;
                targetView.Opacity = 1.0;
                AnimateView(targetView);

                // 4. Handle WebView2 visibility/airspace
                if (targetView == viewEditor)
                {
                    bool anyModalOpen = (modalAutoExec != null && modalAutoExec.Visibility == Visibility.Visible) ||
                                        (modalCustomBuild != null && modalCustomBuild.Visibility == Visibility.Visible) ||
                                        (modalFastFlagsJson != null && modalFastFlagsJson.Visibility == Visibility.Visible);
                    if (!anyModalOpen && webViewEditor != null)
                    {
                        webViewEditor.Visibility = Visibility.Visible;
                        SyncMonacoTheme();
                    }
                }
                else
                {
                    if (webViewEditor != null)
                    {
                        webViewEditor.Visibility = Visibility.Hidden;
                    }
                }

                // 5. Update Discord Rich Presence with current view and active tab
                DiscordRpcService.Instance.SetCurrentView(viewName, ActiveTab?.Title);
            }
            finally
            {
                _isNavigating = false;
            }
        }

        private void NavButton_Checked(object sender, RoutedEventArgs e)
        {
            if (sender == rbNavHome) NavigateTo("Home");
            else if (sender == rbNavEditor) NavigateTo("Editor");
            else if (sender == rbNavHub) NavigateTo("ScriptHub");
            else if (sender == rbNavConsole) NavigateTo("Console");
            else if (sender == rbNavRoblox) NavigateTo("Roblox");
            else if (sender == rbNavSettings) NavigateTo("Settings");
            else if (sender == rbNavCredits) NavigateTo("Credits");
            else
            {
                if (rbNavHome?.IsChecked == true) NavigateTo("Home");
                else if (rbNavEditor?.IsChecked == true) NavigateTo("Editor");
                else if (rbNavHub?.IsChecked == true) NavigateTo("ScriptHub");
                else if (rbNavConsole?.IsChecked == true) NavigateTo("Console");
                else if (rbNavRoblox?.IsChecked == true) NavigateTo("Roblox");
                else if (rbNavSettings?.IsChecked == true) NavigateTo("Settings");
                else if (rbNavCredits?.IsChecked == true) NavigateTo("Credits");
            }
        }

        private bool _isAppFullyLoaded = false;
        private int _consoleNotificationCount = 0;

        public void IncrementConsoleBadge(int amount = 1)
        {
            _consoleNotificationCount += amount;
            UpdateConsoleBadgeUI();
        }

        public void ClearConsoleBadge()
        {
            _consoleNotificationCount = 0;
            UpdateConsoleBadgeUI();
        }

        private void UpdateConsoleBadgeUI()
        {
            if (badgeConsoleCount == null || txtConsoleBadgeCount == null) return;

            if (_consoleNotificationCount <= 0)
            {
                badgeConsoleCount.Visibility = Visibility.Collapsed;
            }
            else
            {
                badgeConsoleCount.Visibility = Visibility.Visible;
                txtConsoleBadgeCount.Text = _consoleNotificationCount > 99 ? "99+" : _consoleNotificationCount.ToString();
            }
        }

        private void AnimateView(FrameworkElement? view)
        {
            if (view == null) return;

            view.Opacity = 1.0;
            var fadeAnim = new DoubleAnimation
            {
                From = 0.0,
                To = 1.0,
                Duration = TimeSpan.FromMilliseconds(220),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            view.BeginAnimation(UIElement.OpacityProperty, fadeAnim);

            if (view.RenderTransform is not TranslateTransform)
            {
                view.RenderTransform = new TranslateTransform(0, 0);
            }

            if (view.RenderTransform is TranslateTransform tt)
            {
                var slideAnim = new DoubleAnimation
                {
                    From = 4.0,
                    To = 0.0,
                    Duration = TimeSpan.FromMilliseconds(220),
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
                };
                tt.BeginAnimation(TranslateTransform.YProperty, slideAnim);
            }
        }

        private void BtnGoToEditor_Click(object sender, RoutedEventArgs e)
        {
            NavigateTo("Editor");
        }

        private void BtnGoToHub_Click(object sender, RoutedEventArgs e)
        {
            NavigateTo("ScriptHub");
        }

        private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void BtnMinimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void BtnMaximize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        private async void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            await SaveTabsSessionAsync();
            SaveWindowBounds();
            Application.Current.Shutdown();
        }

        private void ApplySavedWindowBounds()
        {
            try
            {
                var s = ConfigService.Instance.Settings;
                if (s.WindowWidth >= MinWidth) Width = s.WindowWidth;
                if (s.WindowHeight >= MinHeight) Height = s.WindowHeight;
                if (s.SidebarWidth >= 140 && s.SidebarWidth <= 280 && colSidebar != null)
                {
                    colSidebar.Width = new GridLength(s.SidebarWidth);
                }
                if (s.IsMaximized)
                {
                    WindowState = WindowState.Maximized;
                }
            }
            catch { }
        }

        private DispatcherTimer? _saveBoundsTimer;

        private void DebounceSaveWindowBounds()
        {
            if (!IsLoaded) return;
            if (_saveBoundsTimer == null)
            {
                _saveBoundsTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
                _saveBoundsTimer.Tick += (s, e) =>
                {
                    _saveBoundsTimer.Stop();
                    SaveWindowBounds();
                };
            }
            _saveBoundsTimer.Stop();
            _saveBoundsTimer.Start();
        }

        private void SaveWindowBounds()
        {
            try
            {
                var s = ConfigService.Instance.Settings;
                if (WindowState == WindowState.Normal)
                {
                    s.WindowWidth = Width;
                    s.WindowHeight = Height;
                }
                s.IsMaximized = (WindowState == WindowState.Maximized);
                if (colSidebar != null && colSidebar.ActualWidth >= 140)
                {
                    s.SidebarWidth = colSidebar.ActualWidth;
                }
                ConfigService.Instance.Save();
            }
            catch { }
        }

        private void BtnDiscord_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo("https://discord.com/users/1401784659452493844") { UseShellExecute = true });
            }
            catch { }
        }

        private void BtnWebsite_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo("https://getnovaxv2.vercel.app") { UseShellExecute = true });
            }
            catch { }
        }

        #endregion

        #region Floating Toast Notification System

        public enum ToastType
        {
            Success,
            Info,
            Warning,
            Error,
            Language,
            Theme,
            Execute,
            Copy,
            Clear
        }

        private DispatcherTimer? _toastTimer;

        public void ShowToast(string message, ToastType type = ToastType.Info)
        {
            Dispatcher.Invoke(() =>
            {
                if (toastBorder == null || toastMessage == null) return;
                toastMessage.Text = message;

                if (toastPathIcon != null)
                {
                    switch (type)
                    {
                        case ToastType.Success:
                            toastPathIcon.Data = Application.Current.Resources["GeoCheckCircle"] as Geometry;
                            toastPathIcon.Fill = new SolidColorBrush(Color.FromRgb(52, 211, 153));
                            break;
                        case ToastType.Warning:
                            toastPathIcon.Data = Application.Current.Resources["GeoAlertCircle"] as Geometry;
                            toastPathIcon.Fill = new SolidColorBrush(Color.FromRgb(245, 158, 11));
                            break;
                        case ToastType.Error:
                            toastPathIcon.Data = Application.Current.Resources["GeoAlertCircle"] as Geometry;
                            toastPathIcon.Fill = new SolidColorBrush(Color.FromRgb(239, 68, 68));
                            break;
                        case ToastType.Language:
                            toastPathIcon.Data = Application.Current.Resources["GeoGlobe"] as Geometry;
                            toastPathIcon.Fill = new SolidColorBrush(Color.FromRgb(56, 189, 248));
                            break;
                        case ToastType.Theme:
                            toastPathIcon.Data = Application.Current.Resources["GeoPalette"] as Geometry;
                            toastPathIcon.Fill = new SolidColorBrush(Color.FromRgb(192, 132, 252));
                            break;
                        case ToastType.Execute:
                            toastPathIcon.Data = Application.Current.Resources["GeoRocket"] as Geometry;
                            toastPathIcon.Fill = new SolidColorBrush(Color.FromRgb(56, 189, 248));
                            break;
                        case ToastType.Copy:
                            toastPathIcon.Data = Application.Current.Resources["GeoContentCopy"] as Geometry;
                            toastPathIcon.Fill = new SolidColorBrush(Color.FromRgb(52, 211, 153));
                            break;
                        case ToastType.Clear:
                            toastPathIcon.Data = Application.Current.Resources["GeoTerminal"] as Geometry;
                            toastPathIcon.Fill = new SolidColorBrush(Color.FromRgb(148, 163, 184));
                            break;
                        default:
                            toastPathIcon.Data = Application.Current.Resources["GeoInfoCircle"] as Geometry;
                            toastPathIcon.Fill = new SolidColorBrush(Color.FromRgb(56, 189, 248));
                            break;
                    }
                }

                _toastTimer?.Stop();

                var fadeIn = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(180))
                {
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
                };
                var slideIn = new DoubleAnimation(12.0, 0.0, TimeSpan.FromMilliseconds(180))
                {
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
                };

                toastBorder.BeginAnimation(UIElement.OpacityProperty, fadeIn);
                toastTranslate?.BeginAnimation(TranslateTransform.YProperty, slideIn);

                _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2800) };
                _toastTimer.Tick += (s, e) =>
                {
                    _toastTimer.Stop();
                    var fadeOut = new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(220))
                    {
                        EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
                    };
                    var slideOut = new DoubleAnimation(0.0, 8.0, TimeSpan.FromMilliseconds(220))
                    {
                        EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
                    };
                    toastBorder.BeginAnimation(UIElement.OpacityProperty, fadeOut);
                    toastTranslate?.BeginAnimation(TranslateTransform.YProperty, slideOut);
                };
                _toastTimer.Start();
            });
        }

        #region Roblox Manager & Bootstrappers Hub

        private void UpdateRobloxManagerUi()
        {
            if (txtRobloxInstalledVer != null)
                txtRobloxInstalledVer.Text = RobloxManagerService.Instance.InstalledRobloxVersion;

            if (txtRobloxLatestVer != null)
                txtRobloxLatestVer.Text = RobloxManagerService.Instance.LatestRobloxVersion;

            if (txtRobloxCompStatus != null)
                txtRobloxCompStatus.Text = RobloxManagerService.Instance.RobloxCompatibilityStatus;

            if (txtRobloxProcessStatus != null)
            {
                txtRobloxProcessStatus.Text = RobloxManagerService.Instance.ActiveRobloxInfo;
                txtRobloxProcessStatus.Foreground = RobloxManagerService.Instance.IsRobloxRunning ? new SolidColorBrush(Color.FromRgb(52, 211, 153)) : new SolidColorBrush(Color.FromRgb(148, 163, 184));
            }
        }

        private async void BtnRobloxRefresh_Click(object sender, RoutedEventArgs e)
        {
            ShowToast("Checking Roblox versions & launchers...", ToastType.Info);
            await RobloxManagerService.Instance.RefreshAllAsync();
            UpdateRobloxManagerUi();
            ShowToast("Roblox status updated!", ToastType.Success);
        }

        private void BtnRobloxLaunchOfficial_Click(object sender, RoutedEventArgs e)
        {
            var official = RobloxManagerService.Instance.Launchers.FirstOrDefault(l => l.Id == "roblox_official");
            if (official != null)
            {
                bool launched = RobloxManagerService.Instance.Launch(official);
                if (launched)
                {
                    ShowToast("Launching official Roblox...", ToastType.Success);
                }
                else
                {
                    ShowToast("Roblox not found! Opening download...", ToastType.Warning);
                    RobloxManagerService.Instance.OpenDownload(official);
                }
            }
        }

        private void BtnRobloxKill_Click(object sender, RoutedEventArgs e)
        {
            RobloxManagerService.Instance.KillRobloxProcesses();
            ShowToast("Roblox & Bootstrapper processes closed.", ToastType.Clear);
        }

        private void BtnRobloxClearCache_Click(object sender, RoutedEventArgs e)
        {
            int deleted = RobloxManagerService.Instance.ClearRobloxCache();
            ShowToast($"Roblox Cache Cleaned ({deleted} files removed)!", ToastType.Success);
        }

        private void BtnRobloxOpenFolder_Click(object sender, RoutedEventArgs e)
        {
            RobloxManagerService.Instance.OpenRobloxDirectory();
        }

        private void BtnLauncherLaunch_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is LauncherItemModel launcher)
            {
                if (launcher.IsInstalled)
                {
                    bool launched = RobloxManagerService.Instance.Launch(launcher);
                    if (launched)
                    {
                        ShowToast($"Launching {launcher.Name}...", ToastType.Success);
                    }
                    else
                    {
                        ShowToast($"Could not launch {launcher.Name}.", ToastType.Warning);
                    }
                }
                else
                {
                    ShowToast($"{launcher.Name} is not installed. Opening download page...", ToastType.Info);
                    RobloxManagerService.Instance.OpenDownload(launcher);
                }
            }
        }

        private void BtnLauncherDownload_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is LauncherItemModel launcher)
            {
                RobloxManagerService.Instance.OpenDownload(launcher);
                ShowToast($"Opening {launcher.Name} download page...", ToastType.Info);
            }
        }

        private void BtnLauncherReleases_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is LauncherItemModel launcher)
            {
                RobloxManagerService.Instance.OpenAllReleases(launcher);
                ShowToast($"Opening all releases for {launcher.Name}...", ToastType.Info);
            }
        }

        private void BtnCopyInstalledVer_Click(object sender, RoutedEventArgs e)
        {
            string ver = RobloxManagerService.Instance.InstalledRobloxVersion;
            if (!string.IsNullOrEmpty(ver) && ver != "Checking..." && ver != "Not Found")
            {
                Clipboard.SetText(ver);
                ShowToast($"Copied Roblox version: {ver}", ToastType.Copy);
            }
            else
            {
                ShowToast("No installed Roblox version detected to copy.", ToastType.Warning);
            }
        }

        private void BtnCopyLatestVer_Click(object sender, RoutedEventArgs e)
        {
            string ver = RobloxManagerService.Instance.LatestRobloxVersion;
            if (!string.IsNullOrEmpty(ver) && ver != "Checking..." && ver != "Unknown")
            {
                Clipboard.SetText(ver);
                ShowToast($"Copied latest Roblox CDN version: {ver}", ToastType.Copy);
            }
            else
            {
                ShowToast("No latest version detected to copy.", ToastType.Warning);
            }
        }

        private void BtnCopyLauncherVersion_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string versionStr && !string.IsNullOrEmpty(versionStr) && versionStr != "Not Detected" && versionStr != "Checking...")
            {
                Clipboard.SetText(versionStr);
                ShowToast($"Copied version: {versionStr}", ToastType.Copy);
            }
        }

        private void BtnRobloxCustomDownload_Click(object sender, RoutedEventArgs e)
        {
            if (modalCustomBuild != null)
            {
                if (txtCustomVersionHash != null)
                {
                    txtCustomVersionHash.Text = !string.IsNullOrEmpty(RobloxManagerService.Instance.LatestRobloxVersion) && RobloxManagerService.Instance.LatestRobloxVersion.StartsWith("version-") 
                        ? RobloxManagerService.Instance.LatestRobloxVersion 
                        : "version-";
                    txtCustomVersionHash.Focus();
                    txtCustomVersionHash.SelectAll();
                }

                if (pnlBuildValidationInfo != null)
                    pnlBuildValidationInfo.Visibility = Visibility.Collapsed;

                if (spCustomDownloadProgress != null)
                    spCustomDownloadProgress.Visibility = Visibility.Collapsed;

                if (btnConfirmCustomDownload != null)
                    btnConfirmCustomDownload.IsEnabled = true;

                ShowModal(modalCustomBuild);
            }
        }

        private void BtnPresetLatest_Click(object sender, RoutedEventArgs e)
        {
            if (txtCustomVersionHash != null)
            {
                string latest = RobloxManagerService.Instance.LatestRobloxVersion;
                if (!string.IsNullOrEmpty(latest) && latest != "Checking..." && latest != "Offline")
                {
                    txtCustomVersionHash.Text = latest;
                    txtCustomVersionHash.Focus();
                    txtCustomVersionHash.SelectAll();
                    BtnVerifyBuild_Click(sender, e);
                }
            }
        }

        private void BtnPresetInstalled_Click(object sender, RoutedEventArgs e)
        {
            if (txtCustomVersionHash != null)
            {
                string installed = RobloxManagerService.Instance.InstalledRobloxVersion;
                if (!string.IsNullOrEmpty(installed) && installed != "Checking..." && installed != "Not Detected")
                {
                    txtCustomVersionHash.Text = installed;
                    txtCustomVersionHash.Focus();
                    txtCustomVersionHash.SelectAll();
                    BtnVerifyBuild_Click(sender, e);
                }
                else
                {
                    ShowToast("No installed Roblox build detected.", ToastType.Warning);
                }
            }
        }

        private void BtnPresetPaste_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (Clipboard.ContainsText())
                {
                    string text = Clipboard.GetText().Trim();
                    if (!string.IsNullOrEmpty(text))
                    {
                        if (!text.StartsWith("version-", StringComparison.OrdinalIgnoreCase))
                        {
                            text = "version-" + text;
                        }
                        if (txtCustomVersionHash != null)
                        {
                            txtCustomVersionHash.Text = text;
                            txtCustomVersionHash.Focus();
                            txtCustomVersionHash.SelectAll();
                            BtnVerifyBuild_Click(sender, e);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowToast($"Clipboard error: {ex.Message}", ToastType.Warning);
            }
        }

        private void TxtCustomVersionHash_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (pnlBuildValidationInfo != null && pnlBuildValidationInfo.Visibility == Visibility.Visible)
            {
                pnlBuildValidationInfo.Visibility = Visibility.Collapsed;
            }
        }

        private async void BtnVerifyBuild_Click(object sender, RoutedEventArgs e)
        {
            if (txtCustomVersionHash != null)
            {
                string hash = txtCustomVersionHash.Text.Trim();
                if (string.IsNullOrEmpty(hash) || hash == "version-")
                {
                    ShowToast("Please enter a version hash first.", ToastType.Warning);
                    return;
                }

                if (pnlBuildValidationInfo != null)
                {
                    pnlBuildValidationInfo.Visibility = Visibility.Visible;
                    pnlBuildValidationInfo.Background = new SolidColorBrush(Color.FromRgb(15, 33, 66));
                    pnlBuildValidationInfo.BorderBrush = new SolidColorBrush(Color.FromRgb(30, 58, 138));
                }

                if (txtValidationStatus != null)
                {
                    txtValidationStatus.Text = "Checking manifest on Roblox CDN...";
                    txtValidationStatus.Foreground = new SolidColorBrush(Color.FromRgb(56, 189, 248));
                }

                var manifest = await RobloxManagerService.Instance.FetchBuildManifestAsync(hash);
                if (manifest != null && manifest.IsValid)
                {
                    if (pnlBuildValidationInfo != null)
                    {
                        pnlBuildValidationInfo.Visibility = Visibility.Visible;
                        pnlBuildValidationInfo.Background = new SolidColorBrush(Color.FromRgb(15, 41, 34));
                        pnlBuildValidationInfo.BorderBrush = new SolidColorBrush(Color.FromRgb(6, 95, 70));
                    }
                    if (iconValidationStatus != null)
                        iconValidationStatus.Fill = new SolidColorBrush(Color.FromRgb(52, 211, 153));
                    if (txtValidationStatus != null)
                    {
                        txtValidationStatus.Text = $"Valid CDN Build: {manifest.Packages.Count} packages (~{manifest.TotalCompressedSize / 1024 / 1024} MB)";
                        txtValidationStatus.Foreground = new SolidColorBrush(Color.FromRgb(52, 211, 153));
                    }
                }
                else
                {
                    if (pnlBuildValidationInfo != null)
                    {
                        pnlBuildValidationInfo.Visibility = Visibility.Visible;
                        pnlBuildValidationInfo.Background = new SolidColorBrush(Color.FromRgb(45, 15, 20));
                        pnlBuildValidationInfo.BorderBrush = new SolidColorBrush(Color.FromRgb(159, 18, 57));
                    }
                    if (iconValidationStatus != null)
                        iconValidationStatus.Fill = new SolidColorBrush(Color.FromRgb(248, 113, 113));
                    if (txtValidationStatus != null)
                    {
                        txtValidationStatus.Text = "Build hash not found on Roblox CDN.";
                        txtValidationStatus.Foreground = new SolidColorBrush(Color.FromRgb(248, 113, 113));
                    }
                }
            }
        }

        private void BtnCloseCustomBuildModal_Click(object sender, RoutedEventArgs e)
        {
            RobloxManagerService.Instance.CancelActiveInstallation();
            HideModal(modalCustomBuild);
        }

        private async void BtnConfirmCustomDownload_Click(object sender, RoutedEventArgs e)
        {
            if (txtCustomVersionHash != null)
            {
                string hash = txtCustomVersionHash.Text.Trim();
                if (!string.IsNullOrEmpty(hash) && hash != "version-")
                {
                    if (spCustomDownloadProgress != null)
                        spCustomDownloadProgress.Visibility = Visibility.Visible;

                    if (btnConfirmCustomDownload != null)
                        btnConfirmCustomDownload.IsEnabled = false;

                    if (txtCustomDownloadStatus != null)
                        txtCustomDownloadStatus.Text = "Connecting to Roblox CDN...";

                    if (pbCustomDownload != null)
                        pbCustomDownload.Value = 5;

                    bool launch = chkLaunchAfterInstall?.IsChecked ?? true;

                    var result = await RobloxManagerService.Instance.InstallCustomRobloxVersionAsync(
                        hash,
                        launch,
                        status => Dispatcher.Invoke(() =>
                        {
                            if (txtCustomDownloadStatus != null) txtCustomDownloadStatus.Text = status;
                        }),
                        pct => Dispatcher.Invoke(() =>
                        {
                            if (pbCustomDownload != null) pbCustomDownload.Value = pct;
                            if (txtCustomDownloadPct != null) txtCustomDownloadPct.Text = $"{pct:F0}%";
                        })
                    );

                    if (btnConfirmCustomDownload != null)
                        btnConfirmCustomDownload.IsEnabled = true;

                    if (result.success)
                    {
                        ShowToast(result.message, ToastType.Success);
                        HideModal(modalCustomBuild);
                    }
                    else
                    {
                        ShowToast(result.message, ToastType.Error);
                    }
                }
                else
                {
                    ShowToast("Please enter a valid version hash!", ToastType.Warning);
                }
            }
        }

        #endregion

        #endregion
        // DISCORD RPC, HOTKEYS & BACKUP
        // ============================================


        private void BtnSaveSettings_Click(object sender, RoutedEventArgs e)
        {
            ConfigService.Instance.Save();
            ShowToast("Settings successfully saved!", ToastType.Success);
            LogService.Instance.Success("Settings successfully saved!");
        }

        private void BtnResetSettings_Click(object sender, RoutedEventArgs e)
        {
            var def = new SettingsModel();
            var s = ConfigService.Instance.Settings;

            s.TopMost = def.TopMost;
            s.AutoUpdateEnabled = def.AutoUpdateEnabled;
            s.AutoInject = def.AutoInject;
            s.ClearOnExecute = def.ClearOnExecute;
            s.FpsUnlocker = def.FpsUnlocker;
            s.EditorFontSize = def.EditorFontSize;
            s.WordWrapEnabled = def.WordWrapEnabled;
            s.MinimapEnabled = def.MinimapEnabled;
            s.WindowOpacity = def.WindowOpacity;
            s.Theme = def.Theme;
            s.CustomAccentHex = def.CustomAccentHex;
            s.Language = def.Language;
            s.EditorFontFamily = def.EditorFontFamily;
            s.GlowIntensity = def.GlowIntensity;
            s.AttachNotifyTitle = def.AttachNotifyTitle;
            s.AttachNotifyBody = def.AttachNotifyBody;
            s.DiscordRpcEnabled = def.DiscordRpcEnabled;
            s.DiscordRpcShowGame = def.DiscordRpcShowGame;
            s.DiscordRpcDetails = def.DiscordRpcDetails;
            s.DiscordRpcState = def.DiscordRpcState;
            s.DiscordRpcClientId = def.DiscordRpcClientId;

            ConfigService.Instance.Save();
            DiscordRpcService.Instance.ApplySettings();
            LoadSettingsToUI();

            ShowToast(LocalizationService.Instance.Get("Settings_Reset_Success", "Settings reset to defaults!"), ToastType.Success);
            LogService.Instance.Success("Settings reset to defaults.");
        }

        #region FastFlags & Multi-Instance Engine Handlers

        private void RbFps_Click(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton rb && rb.Tag is string tagStr && int.TryParse(tagStr, out int fps))
            {
                FastFlagService.Instance.SetTargetFps(fps);
                ConfigService.Instance.Settings.TargetFps = fps;
                ConfigService.Instance.Save();
                ShowToast($"FastFlags: FPS target set to {(fps >= 9999 ? "Unlimited" : fps + " FPS")}!", ToastType.Success);
            }
        }


        private void ChkDiscordRpc_Changed(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded || _isInitializingSettings) return;
            var s = ConfigService.Instance.Settings;
            if (chkDiscordRpc != null) s.DiscordRpcEnabled = chkDiscordRpc.IsChecked == true;
            if (chkDiscordRpcShowGame != null) s.DiscordRpcShowGame = chkDiscordRpcShowGame.IsChecked == true;
            ConfigService.Instance.Save();
            DiscordRpcService.Instance.ApplySettings();

            if (sender == chkDiscordRpc)
            {
                bool enabled = s.DiscordRpcEnabled;
                ShowToast($"Discord RPC: {(enabled ? "Enabled" : "Disabled")}", ToastType.Info);
            }
        }

        private void TxtDiscordRpc_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!IsLoaded || _isInitializingSettings) return;
            var s = ConfigService.Instance.Settings;
            if (txtDiscordDetails != null) s.DiscordRpcDetails = txtDiscordDetails.Text;
            if (txtDiscordState != null) s.DiscordRpcState = txtDiscordState.Text;
            if (txtDiscordClientId != null) s.DiscordRpcClientId = txtDiscordClientId.Text;
            if (txtDiscordLargeImage != null) s.DiscordRpcLargeImageUrl = txtDiscordLargeImage.Text;
            ConfigService.Instance.Save();
            DiscordRpcService.Instance.ApplySettings();
        }

        private void ChkGlobalHotkeys_Checked(object sender, RoutedEventArgs e)
        {
            HotKeyService.Instance.IsEnabled = true;
            ShowToast("Global hotkeys enabled ([Insert] to toggle)!", ToastType.Info);
        }

        private void ChkGlobalHotkeys_Unchecked(object sender, RoutedEventArgs e)
        {
            HotKeyService.Instance.IsEnabled = false;
            ShowToast("Global hotkeys disabled.", ToastType.Info);
        }

        private async void BtnExportBackup_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var sfd = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "NovaX Backup Profile (*.novax)|*.novax|JSON File (*.json)|*.json",
                    FileName = $"NovaX_Backup_{DateTime.Now:yyyyMMdd_HHmmss}.novax",
                    Title = "Export NovaX Profile Backup"
                };

                if (sfd.ShowDialog() == true)
                {
                    await SaveTabsSessionAsync();
                    var tabItems = Tabs.Select(t => new TabBackupItem { Title = t.Title, Code = t.Content }).ToList();
                    bool success = await BackupService.Instance.ExportBackupAsync(sfd.FileName, tabItems);
                    if (success)
                    {
                        ShowToast("Profile backup exported successfully!", ToastType.Success);
                        LogService.Instance.Success($"[Backup] Profile saved to {sfd.FileName}");
                    }
                    else
                    {
                        ShowToast("Failed to export profile backup.", ToastType.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                ShowToast($"Export error: {ex.Message}", ToastType.Error);
            }
        }

        private async void BtnImportBackup_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var ofd = new Microsoft.Win32.OpenFileDialog
                {
                    Filter = "NovaX Backup Profile (*.novax)|*.novax|JSON File (*.json)|*.json|All Files (*.*)|*.*",
                    Title = "Restore NovaX Profile Backup"
                };

                if (ofd.ShowDialog() == true)
                {
                    var bundle = await BackupService.Instance.ImportBackupAsync(ofd.FileName);
                    if (bundle != null)
                    {
                        if (bundle.Tabs.Count > 0)
                        {
                            Tabs.Clear();
                            foreach (var tabItem in bundle.Tabs)
                            {
                                AddNewTab(tabItem.Title, tabItem.Code);
                            }
                        }
                        ShowToast("Profile restored successfully!", ToastType.Success);
                        LogService.Instance.Success($"[Backup] Restored {bundle.Tabs.Count} tabs and workspace scripts.");
                    }
                    else
                    {
                        ShowToast("Failed to restore profile: invalid backup file.", ToastType.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                ShowToast($"Restore error: {ex.Message}", ToastType.Error);
            }
        }

        private async void CmbEditorFontFamily_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded || _isInitializingSettings) return;
            if (cmbEditorFontFamily?.SelectedItem is ComboBoxItem item && item.Content is string font)
            {
                ConfigService.Instance.Settings.EditorFontFamily = font;
                ConfigService.Instance.Save();

                if (_isEditorReady && webViewEditor?.CoreWebView2 != null)
                {
                    try
                    {
                        await webViewEditor.CoreWebView2.ExecuteScriptAsync($"(function(){{ if(typeof window.setFontFamily === 'function') window.setFontFamily('{font}'); else if(window.editor) window.editor.updateOptions({{ fontFamily: '{font}, monospace' }}); }})()");
                    }
                    catch { }
                }
                ShowToast($"Editor Font: {font}", ToastType.Info);
            }
        }

        private void RbGlow_Click(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded || _isInitializingSettings) return;
            if (sender is RadioButton rb && rb.Tag is string tagStr && double.TryParse(tagStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double intensity))
            {
                ConfigService.Instance.Settings.GlowIntensity = intensity;
                ConfigService.Instance.Save();
                ApplyGlowIntensity(intensity);
                ShowToast($"Neon Glow set to {(intensity < 0.5 ? "Discreto" : (intensity < 0.8 ? "Normal" : "Intenso"))}", ToastType.Theme);
            }
        }

        private void ApplyGlowIntensity(double intensity)
        {
            try
            {
                double clamped = Math.Clamp(intensity, 0.1, 1.0);
                Application.Current.Resources["NeonGlowOpacity"] = clamped;

                // Adjust blur radius dynamically: Discreto = 10, Normal = 18, Intenso = 26
                double blur = clamped < 0.45 ? 10.0 : (clamped < 0.8 ? 18.0 : 26.0);
                double shadowOpacity = clamped < 0.45 ? 0.25 : (clamped < 0.8 ? 0.55 : 0.90);
                Application.Current.Resources["NeonGlowBlur"] = blur;

                if (mainBorderShadow != null)
                {
                    mainBorderShadow.BlurRadius = blur;
                    mainBorderShadow.Opacity = shadowOpacity;
                }

                if (statusDotGlow != null)
                {
                    statusDotGlow.BlurRadius = blur * 0.7;
                    statusDotGlow.Opacity = Math.Min(1.0, shadowOpacity + 0.15);
                }

                RenderTabs();
            }
            catch { }
        }

        private void TxtAttachNotify_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!IsLoaded || _isInitializingSettings) return;
            if (txtAttachNotifyTitle != null) ConfigService.Instance.Settings.AttachNotifyTitle = txtAttachNotifyTitle.Text;
            if (txtAttachNotifyBody != null) ConfigService.Instance.Settings.AttachNotifyBody = txtAttachNotifyBody.Text;
            ConfigService.Instance.Save();
        }

        private void BtnKillRoblox_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                InjectionService.Instance.KillRoblox();
                ShowToast("Roblox client terminated.", ToastType.Warning);
            }
            catch (Exception ex)
            {
                ShowToast($"Kill failed: {ex.Message}", ToastType.Error);
            }
        }

        #endregion

        #region Welcome / First-Run Overlay

        // Tracks which step (1-4) the welcome tutorial is currently on.
        private int _welcomeCurrentStep = 1;

        // Array of step panels, indexed 0-based (step 1 = index 0, etc.)
        private StackPanel[]? _welcomeStepPanels;
        // Dot indicator borders
        private System.Windows.Controls.Border[]? _welcomeDots;

        private void EnsureWelcomeStepReferences()
        {
            _welcomeStepPanels ??= new[]
            {
                welcomeStep1, welcomeStep2, welcomeStep3, welcomeStep4
            };
            _welcomeDots ??= new[]
            {
                wDot1, wDot2, wDot3, wDot4
            };
        }

        private void NavigateToStep(int step)
        {
            EnsureWelcomeStepReferences();
            if (_welcomeStepPanels == null || _welcomeDots == null) return;

            _welcomeCurrentStep = step;

            // Show/hide step panels
            for (int i = 0; i < _welcomeStepPanels.Length; i++)
            {
                if (_welcomeStepPanels[i] != null)
                    _welcomeStepPanels[i].Visibility = (i == step - 1)
                        ? Visibility.Visible
                        : Visibility.Collapsed;
            }

            AnimateView(_welcomeStepPanels[step - 1]);

            // Update dot indicators
            for (int i = 0; i < _welcomeDots.Length; i++)
            {
                if (_welcomeDots[i] != null)
                    _welcomeDots[i].SetResourceReference(Border.BackgroundProperty,
                        i == step - 1 ? "PrimaryGradient" : "BorderBrush");
            }

            // Update Back button visibility
            if (btnWelcomeBack != null)
                btnWelcomeBack.Visibility = (step > 1) ? Visibility.Visible : Visibility.Collapsed;

            // Update Next button label: steps 1-3 = "Next", step 4 = "Finish"
            if (tbWelcomeNextLabel != null)
            {
                if (step == 4)
                    tbWelcomeNextLabel.SetResourceReference(TextBlock.TextProperty, "Loc_Welcome_Finish");
                else if (step == 1)
                    tbWelcomeNextLabel.SetResourceReference(TextBlock.TextProperty, "Loc_Welcome_GetStarted");
                else
                    tbWelcomeNextLabel.SetResourceReference(TextBlock.TextProperty, "Loc_Welcome_Next");
            }

            // Hide Skip on final step (Finish is the only action)
            if (btnSkipWelcome != null)
                btnSkipWelcome.Visibility = (step == 4) ? Visibility.Collapsed : Visibility.Visible;
        }

        /// <summary>
        /// Shows the Welcome overlay and always starts at step 1.
        /// Safe to call for both first-run and manual replay — never alters config/user data.
        /// </summary>
        private void ShowWelcomeOverlay(bool persistCompletion = false)
        {
            if (welcomeOverlay == null) return;

            // Always reset to step 1 so replays feel fresh
            NavigateToStep(1);

            welcomeOverlay.Visibility = Visibility.Visible;
            welcomeOverlay.Opacity = 0;

            var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220));
            welcomeOverlay.BeginAnimation(UIElement.OpacityProperty, fadeIn);
        }

        private void CloseWelcomeOverlay(bool markCompleted)
        {
            if (welcomeOverlay == null) return;

            if (markCompleted)
            {
                ConfigService.Instance.MarkWelcomeCompleted();
            }

            var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(160));
            fadeOut.Completed += (s, e) =>
            {
                welcomeOverlay.Visibility = Visibility.Collapsed;
            };
            welcomeOverlay.BeginAnimation(UIElement.OpacityProperty, fadeOut);
        }

        private void BtnWelcomeNext_Click(object sender, RoutedEventArgs e)
        {
            if (_welcomeCurrentStep < 4)
            {
                NavigateToStep(_welcomeCurrentStep + 1);
            }
            else
            {
                // Step 4 Finish — mark completed and close.
                // For manual replays, HasCompletedWelcome is already true; saving again is harmless.
                CloseWelcomeOverlay(markCompleted: true);
            }
        }

        private void BtnWelcomeBack_Click(object sender, RoutedEventArgs e)
        {
            if (_welcomeCurrentStep > 1)
                NavigateToStep(_welcomeCurrentStep - 1);
        }

        private void BtnSkipWelcome_Click(object sender, RoutedEventArgs e)
        {
            // Skip on any step — marks completion so Welcome won't re-appear on next launch.
            CloseWelcomeOverlay(markCompleted: true);
        }

        private void BtnShowWelcomeAgain_Click(object sender, RoutedEventArgs e)
        {
            // Manual re-open from Settings → Show Welcome Screen.
            // Always opens at step 1 so the full 4-step flow can be replayed.
            // Does NOT reset tabs, scripts, workspace, settings, or any config state.
            // Does NOT set IsFreshInstall, FirstRunCompleted, or HasCompletedWelcome.
            ShowWelcomeOverlay(persistCompletion: false);
        }

        #endregion
    }
}



