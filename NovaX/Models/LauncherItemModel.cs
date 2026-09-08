using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace NovaX.Models
{
    public class LauncherItemModel : INotifyPropertyChanged
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Tagline { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string DownloadUrl { get; set; } = string.Empty;
        public string ReleasesUrl { get; set; } = string.Empty;
        public string GitHubRepo { get; set; } = string.Empty;
        public string IconPathData { get; set; } = string.Empty;
        public string AccentColor { get; set; } = "#2563eb";

        private bool _isInstalled;
        public bool IsInstalled
        {
            get => _isInstalled;
            set
            {
                if (_isInstalled != value)
                {
                    _isInstalled = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(StatusBadgeText));
                    OnPropertyChanged(nameof(StatusBadgeBg));
                    OnPropertyChanged(nameof(StatusBadgeFg));
                    OnPropertyChanged(nameof(StatusBadgeBorder));
                    OnPropertyChanged(nameof(CanLaunch));
                    OnPropertyChanged(nameof(LaunchButtonOpacity));
                }
            }
        }

        private string _installedPath = string.Empty;
        public string InstalledPath
        {
            get => _installedPath;
            set { _installedPath = value; OnPropertyChanged(); }
        }

        private string _installedVersion = "Not Detected";
        public string InstalledVersion
        {
            get => _installedVersion;
            set
            {
                if (_installedVersion != value)
                {
                    _installedVersion = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasInstalledVersion));
                }
            }
        }

        private string _latestReleaseVersion = "Checking...";
        public string LatestReleaseVersion
        {
            get => _latestReleaseVersion;
            set
            {
                if (_latestReleaseVersion != value)
                {
                    _latestReleaseVersion = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasLatestReleaseVersion));
                }
            }
        }

        public bool HasInstalledVersion => IsInstalled && !string.IsNullOrEmpty(InstalledVersion) && InstalledVersion != "Not Detected";
        public bool HasLatestReleaseVersion => !string.IsNullOrEmpty(LatestReleaseVersion) && LatestReleaseVersion != "Checking...";

        public string StatusBadgeText => IsInstalled ? "Installed" : "Not Installed";
        public string StatusBadgeBg => IsInstalled ? "#152e25" : "#241824";
        public string StatusBadgeFg => IsInstalled ? "#34d399" : "#f472b6";
        public string StatusBadgeBorder => IsInstalled ? "#059669" : "#be185d";
        public bool CanLaunch => IsInstalled;
        public double LaunchButtonOpacity => IsInstalled ? 1.0 : 0.45;

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
