using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace NovaX.Models
{
    public class AutoExecItemModel : INotifyPropertyChanged
    {
        private string _name = string.Empty;
        private string _filePath = string.Empty;
        private bool _isEnabled = true;
        private string _sizeFormatted = string.Empty;
        private string _lastModifiedFormatted = string.Empty;
        private string _contentSnippet = string.Empty;

        public string Name
        {
            get => _name;
            set { _name = value; OnPropertyChanged(); }
        }

        public string FilePath
        {
            get => _filePath;
            set { _filePath = value; OnPropertyChanged(); }
        }

        public bool IsEnabled
        {
            get => _isEnabled;
            set { _isEnabled = value; OnPropertyChanged(); OnPropertyChanged(nameof(StatusBadgeText)); OnPropertyChanged(nameof(StatusBadgeFg)); OnPropertyChanged(nameof(StatusBadgeBg)); }
        }

        public string SizeFormatted
        {
            get => _sizeFormatted;
            set { _sizeFormatted = value; OnPropertyChanged(); }
        }

        public string LastModifiedFormatted
        {
            get => _lastModifiedFormatted;
            set { _lastModifiedFormatted = value; OnPropertyChanged(); }
        }

        public string ContentSnippet
        {
            get => _contentSnippet;
            set { _contentSnippet = value; OnPropertyChanged(); }
        }

        public string StatusBadgeText => IsEnabled ? "ACTIVE" : "DISABLED";
        public string StatusBadgeFg => IsEnabled ? "#34d399" : "#94a3b8";
        public string StatusBadgeBg => IsEnabled ? "#152e25" : "#1e293b";

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
