using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace NovaX.Services
{
    public class HotKeyService
    {
        private static HotKeyService? _instance;
        public static HotKeyService Instance => _instance ??= new HotKeyService();

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        private const int WM_HOTKEY = 0x0312;

        private const uint MOD_NONE = 0x0000;
        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_SHIFT = 0x0004;

        private const uint VK_INSERT = 0x2D;
        private const uint VK_E = 0x45;
        private const uint VK_C = 0x43;
        private const uint VK_X = 0x58;

        public const int HOTKEY_ID_TOGGLE = 9001;
        public const int HOTKEY_ID_EXECUTE = 9002;
        public const int HOTKEY_ID_CLEAR = 9003;

        private IntPtr _hWnd;
        private HwndSource? _source;
        private Window? _window;
        private bool _isRegistered = false;
        private bool _isEnabled = true;

        public event Action? OnExecuteRequested;
        public event Action? OnClearRequested;
        public event Action? OnToggleRequested;

        public bool IsEnabled
        {
            get => _isEnabled;
            set
            {
                _isEnabled = value;
                if (_isEnabled)
                {
                    if (!_isRegistered && _window != null) RegisterInternal();
                }
                else
                {
                    if (_isRegistered) UnregisterInternal();
                }
            }
        }

        public void Initialize(Window window)
        {
            _window = window;
            var helper = new WindowInteropHelper(window);
            _hWnd = helper.EnsureHandle();

            _source = HwndSource.FromHwnd(_hWnd);
            _source?.AddHook(HwndHook);

            if (_isEnabled)
            {
                RegisterInternal();
            }
        }

        private void RegisterInternal()
        {
            if (_isRegistered || _hWnd == IntPtr.Zero) return;

            try
            {
                // 1. Insert key -> Toggle Window
                RegisterHotKey(_hWnd, HOTKEY_ID_TOGGLE, MOD_NONE, VK_INSERT);
                // 2. Ctrl + Alt + E -> Execute Active Tab
                RegisterHotKey(_hWnd, HOTKEY_ID_EXECUTE, MOD_CONTROL | MOD_ALT, VK_E);
                // 3. Ctrl + Alt + C -> Clear Editor
                RegisterHotKey(_hWnd, HOTKEY_ID_CLEAR, MOD_CONTROL | MOD_ALT, VK_C);

                _isRegistered = true;
            }
            catch { }
        }

        private void UnregisterInternal()
        {
            if (!_isRegistered || _hWnd == IntPtr.Zero) return;

            try
            {
                UnregisterHotKey(_hWnd, HOTKEY_ID_TOGGLE);
                UnregisterHotKey(_hWnd, HOTKEY_ID_EXECUTE);
                UnregisterHotKey(_hWnd, HOTKEY_ID_CLEAR);
                _isRegistered = false;
            }
            catch { }
        }

        public void Shutdown()
        {
            UnregisterInternal();
            _source?.RemoveHook(HwndHook);
            _source = null;
        }

        private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_HOTKEY && _isEnabled)
            {
                int id = wParam.ToInt32();
                if (id == HOTKEY_ID_TOGGLE)
                {
                    ToggleWindowVisibility();
                    OnToggleRequested?.Invoke();
                    handled = true;
                }
                else if (id == HOTKEY_ID_EXECUTE)
                {
                    OnExecuteRequested?.Invoke();
                    handled = true;
                }
                else if (id == HOTKEY_ID_CLEAR)
                {
                    OnClearRequested?.Invoke();
                    handled = true;
                }
            }

            return IntPtr.Zero;
        }

        public void ToggleWindowVisibility()
        {
            if (_window == null) return;

            _window.Dispatcher.Invoke(() =>
            {
                if (_window.IsVisible && _window.WindowState != WindowState.Minimized && _window.IsActive)
                {
                    _window.WindowState = WindowState.Minimized;
                }
                else
                {
                    _window.Show();
                    _window.WindowState = WindowState.Normal;
                    _window.Activate();
                    _window.Topmost = true;
                    _window.Topmost = false;
                    _window.Focus();
                    if (_hWnd != IntPtr.Zero) SetForegroundWindow(_hWnd);
                }
            });
        }
    }
}
