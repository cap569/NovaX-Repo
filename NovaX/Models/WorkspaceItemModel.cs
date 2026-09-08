using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace NovaX.Models
{
    public class WorkspaceItemModel : INotifyPropertyChanged
    {
        private string _name = string.Empty;
        private string _fullPath = string.Empty;
        private bool _isDirectory;
        private bool _isExpanded = true;
        private bool _isSelected;

        public string Name
        {
            get => _name;
            set { _name = value; OnPropertyChanged(); }
        }

        public string FullPath
        {
            get => _fullPath;
            set { _fullPath = value; OnPropertyChanged(); }
        }

        public bool IsDirectory
        {
            get => _isDirectory;
            set 
            { 
                _isDirectory = value; 
                OnPropertyChanged(); 
                OnPropertyChanged(nameof(IsFile)); 
                OnPropertyChanged(nameof(IsAutoExecute));
                OnPropertyChanged(nameof(IsNormalDirectory));
            }
        }

        public bool IsFile => !_isDirectory;

        public bool IsAutoExecute => _isDirectory && (string.Equals(_name, "AutoExecute", StringComparison.OrdinalIgnoreCase) || _fullPath.EndsWith("AutoExecute", StringComparison.OrdinalIgnoreCase));

        public bool IsNormalDirectory => _isDirectory && !IsAutoExecute;

        public bool IsExpanded
        {
            get => _isExpanded;
            set { _isExpanded = value; OnPropertyChanged(); }
        }

        public bool IsSelected
        {
            get => _isSelected;
            set { _isSelected = value; OnPropertyChanged(); }
        }

        public ObservableCollection<WorkspaceItemModel> Children { get; set; } = new();

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}