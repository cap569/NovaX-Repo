using System.Collections.ObjectModel;
using System.Windows;
using NovaX.Models;

namespace NovaX.Services
{
    public class LogService
    {
        private static LogService? _instance;
        public static LogService Instance => _instance ??= new LogService();

        public const int MaxEntries = 3000;

        public ObservableCollection<LogItemModel> Logs { get; } = new ObservableCollection<LogItemModel>();

        public event Action<LogItemModel>? OnLogAdded;

        public void Log(string message, LogType type = LogType.Info)
        {
            var item = new LogItemModel
            {
                Message = message,
                Type = type,
                Timestamp = DateTime.Now
            };

            Application.Current?.Dispatcher?.Invoke(() =>
            {
                while (Logs.Count >= MaxEntries)
                {
                    Logs.RemoveAt(0);
                }
                Logs.Add(item);
                OnLogAdded?.Invoke(item);
            });
        }

        public void Info(string message) => Log(message, LogType.Info);
        public void Success(string message) => Log(message, LogType.Success);
        public void Warn(string message) => Log(message, LogType.Warning);
        public void Error(string message) => Log(message, LogType.Error);
        public void System(string message) => Log(message, LogType.System);

        public void Clear()
        {
            Application.Current?.Dispatcher?.Invoke(() =>
            {
                Logs.Clear();
            });
        }
    }
}
