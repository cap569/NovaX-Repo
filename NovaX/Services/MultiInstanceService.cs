using System;
using System.Threading;
using System.Threading.Tasks;

namespace NovaX.Services
{
    public class MultiInstanceService
    {
        private static MultiInstanceService? _instance;
        public static MultiInstanceService Instance => _instance ??= new MultiInstanceService();

        private Mutex? _singletonMutex;
        private bool _isEnabled = false;

        public bool IsEnabled => _isEnabled;

        public event Action<bool>? StateChanged;

        public MultiInstanceService()
        {
            // Initialize from config
            bool savedState = ConfigService.Instance.Settings?.MultiInstanceEnabled ?? false;
            if (savedState)
            {
                SetEnabled(true);
            }
        }

        public void SetEnabled(bool enable)
        {
            try
            {
                if (enable)
                {
                    if (_singletonMutex == null)
                    {
                        _singletonMutex = new Mutex(true, "ROBLOX_singletonMutex", out bool createdNew);
                        _isEnabled = true;
                        LogService.Instance.Success("[Multi-Instance] Multi-Roblox instance bypass activated");
                    }
                }
                else
                {
                    if (_singletonMutex != null)
                    {
                        try
                        {
                            _singletonMutex.ReleaseMutex();
                        }
                        catch { }
                        _singletonMutex.Dispose();
                        _singletonMutex = null;
                        _isEnabled = false;
                        LogService.Instance.Info("[Multi-Instance] Multi-Roblox instance bypass deactivated");
                    }
                }

                if (ConfigService.Instance.Settings != null)
                {
                    ConfigService.Instance.Settings.MultiInstanceEnabled = _isEnabled;
                    ConfigService.Instance.Save();
                }

                StateChanged?.Invoke(_isEnabled);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[Multi-Instance] Mutex toggle error: {ex.Message}");
            }
        }

        public void Toggle()
        {
            SetEnabled(!_isEnabled);
        }
    }
}
