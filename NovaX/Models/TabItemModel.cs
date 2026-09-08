using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace NovaX.Models
{
    public class TabItemModel : INotifyPropertyChanged
    {
        private string _id = Guid.NewGuid().ToString();
        private string _title = "Script 1.lua";
        private string _content = "";
        private string? _filePath;
        private bool _isModified;
        private bool _isActive;

        public string Id
        {
            get => _id;
            set { _id = value; OnPropertyChanged(); }
        }

        public string Title
        {
            get => _title;
            set { _title = value; OnPropertyChanged(); }
        }

        public string Content
        {
            get => _content;
            set { _content = value; OnPropertyChanged(); }
        }

        public string? FilePath
        {
            get => _filePath;
            set { _filePath = value; OnPropertyChanged(); }
        }

        public bool IsModified
        {
            get => _isModified;
            set { _isModified = value; OnPropertyChanged(); }
        }

        public bool IsActive
        {
            get => _isActive;
            set { _isActive = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsSelected)); }
        }

        public bool IsSelected
        {
            get => _isActive;
            set { _isActive = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsActive)); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class TabSessionItem
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Title { get; set; } = "Script.lua";
        public string Content { get; set; } = "";
        public string? FilePath { get; set; }
        public bool IsActive { get; set; }
    }

    public class TabSessionData
    {
        public List<TabSessionItem> Tabs { get; set; } = new();
        public string? ActiveTabId { get; set; }
    }
}
