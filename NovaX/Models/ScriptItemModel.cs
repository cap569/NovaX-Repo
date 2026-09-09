using System.Windows;
using System.Windows.Media;

namespace NovaX.Models
{
    public class ScriptItemModel
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string Category { get; set; } = "General";
        public string ScriptCode { get; set; } = string.Empty;
        public string? ScriptUrl { get; set; }
        public string Icon { get; set; } = "⚡";
        public bool IsBuiltIn { get; set; }
        public string? LocalPath { get; set; }

        public string GameName { get; set; } = "Roblox";
        public string? ImageUrl { get; set; }
        public int Views { get; set; }
        public bool IsVerified { get; set; }
        public bool RequiresKey { get; set; }
        public bool IsLocal => !IsBuiltIn && !IsScriptBlox;
        public bool IsKeyless => !RequiresKey && !IsLocal;
        public bool IsScriptBlox { get; set; }
        public bool IsFavorite { get; set; }

        public string SourceBadge => IsScriptBlox ? "ScriptBlox" : (IsBuiltIn ? "Built-in" : "Local");
        public string ViewsFormatted => IsLocal ? "" : (Views > 1000 ? $"{Views / 1000.0:F1}k views" : $"{Views} views");

        public bool HasKeyBadge => !IsLocal;
        public Visibility KeyBadgeVisibility => HasKeyBadge ? Visibility.Visible : Visibility.Collapsed;
        public string KeyBadgeText => RequiresKey ? "Key" : "Keyless";

        private static readonly SolidColorBrush BrushKeyBg = CreateFrozenBrush(Color.FromRgb(45, 26, 4));
        private static readonly SolidColorBrush BrushKeylessBg = CreateFrozenBrush(Color.FromRgb(5, 46, 22));
        public Brush KeyBadgeBg => RequiresKey ? BrushKeyBg : BrushKeylessBg;

        private static readonly SolidColorBrush BrushKeyFg = CreateFrozenBrush(Color.FromRgb(251, 191, 36));
        private static readonly SolidColorBrush BrushKeylessFg = CreateFrozenBrush(Color.FromRgb(74, 222, 128));
        public Brush KeyBadgeFg => RequiresKey ? BrushKeyFg : BrushKeylessFg;

        private static readonly SolidColorBrush BrushKeyBorder = CreateFrozenBrush(Color.FromRgb(120, 53, 15));
        private static readonly SolidColorBrush BrushKeylessBorder = CreateFrozenBrush(Color.FromRgb(20, 83, 45));
        public Brush KeyBadgeBorder => RequiresKey ? BrushKeyBorder : BrushKeylessBorder;

        public string FavoriteIcon => IsFavorite ? "★" : "☆";

        private static readonly SolidColorBrush BrushFavActive = CreateFrozenBrush(Color.FromRgb(251, 191, 36));
        private static readonly SolidColorBrush BrushFavInactive = CreateFrozenBrush(Color.FromRgb(100, 116, 139));
        public Brush FavoriteColor => IsFavorite ? BrushFavActive : BrushFavInactive;

        private static SolidColorBrush CreateFrozenBrush(Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }
    }
}
