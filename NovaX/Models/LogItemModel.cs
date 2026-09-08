using System;

namespace NovaX.Models
{
    public enum LogType
    {
        Info,
        Success,
        Warning,
        Error,
        System
    }

    public class LogItemModel
    {
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public string TimeFormatted => $"[{Timestamp:HH:mm:ss}]";
        public string Message { get; set; } = string.Empty;
        public LogType Type { get; set; } = LogType.Info;

        public string TypeTag => Type switch
        {
            LogType.Info => "[INFO]",
            LogType.Success => "[SUCCESS]",
            LogType.Warning => "[WARNING]",
            LogType.Error => "[ERROR]",
            LogType.System => "[NOVAX]",
            _ => "[LOG]"
        };

        public string ColorHex => Type switch
        {
            LogType.Info => "#94a3b8",
            LogType.Success => "#4ade80",
            LogType.Warning => "#fbbf24",
            LogType.Error => "#f87171",
            LogType.System => "#2684ff",
            _ => "#ffffff"
        };
    }
}
