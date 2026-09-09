using System;
using System.Windows;
using System.Windows.Media;

namespace NovaX.Services
{
    public class ThemeService
    {
        private static ThemeService? _instance;
        public static ThemeService Instance => _instance ??= new ThemeService();

        public void ApplyTheme(string themeName)
        {
            var res = Application.Current.Resources;

            switch (themeName?.ToLowerInvariant())
            {
                case "black":
                    SetBlackTheme(res);
                    break;
                case "purple":
                case "roxo":
                    SetPurpleTheme(res);
                    break;
                case "midnight":
                    SetMidnightTheme(res);
                    break;
                case "emerald":
                case "green":
                case "matrix":
                    SetEmeraldTheme(res);
                    break;
                case "crimson":
                case "red":
                case "blood":
                    SetCrimsonTheme(res);
                    break;
                case "amber":
                case "orange":
                case "sunset":
                    SetAmberTheme(res);
                    break;
                case "sakura":
                case "rose":
                case "pink":
                    SetSakuraTheme(res);
                    break;
                case "cyan":
                    ApplyCustomAccent(Color.FromRgb(6, 182, 212));
                    break;
                case "novax":
                default:
                    SetNovaXDefaultTheme(res);
                    break;
            }
        }

        public void ApplyCustomHex(string hex)
        {
            try
            {
                hex = hex.Trim();
                if (!hex.StartsWith("#")) hex = "#" + hex;
                var color = (Color)ColorConverter.ConvertFromString(hex);
                ApplyCustomAccent(color);
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"Custom color parse note: {ex.Message}");
            }
        }

        public void ApplyCustomAccent(Color primary)
        {
            var res = Application.Current.Resources;

            // Generate lighter & cyan accent shades
            byte lightR = (byte)Math.Min(255, primary.R + 45);
            byte lightG = (byte)Math.Min(255, primary.G + 45);
            byte lightB = (byte)Math.Min(255, primary.B + 45);
            Color lightColor = Color.FromRgb(lightR, lightG, lightB);

            res["PrimaryColor"] = primary;
            res["PrimaryLightColor"] = lightColor;
            res["CyanAccentColor"] = lightColor;

            res["HeaderBgBrush"] = new SolidColorBrush(Color.FromRgb(7, 19, 41));
            res["SidebarBgBrush"] = new SolidColorBrush(Color.FromRgb(5, 14, 31));
            res["CardBgBrush"] = new SolidColorBrush(Color.FromRgb(8, 20, 43));
            res["CardInnerBadgeBrush"] = new SolidColorBrush(Color.FromArgb(40, primary.R, primary.G, primary.B));
            res["ToolbarBgBrush"] = new SolidColorBrush(Color.FromRgb(7, 19, 41));
            res["TabStripBgBrush"] = new SolidColorBrush(Color.FromRgb(5, 14, 31));
            res["BorderBrush"] = new SolidColorBrush(Color.FromArgb(80, primary.R, primary.G, primary.B));

            res["PrimaryBrush"] = new SolidColorBrush(primary);
            res["PrimaryLightBrush"] = new SolidColorBrush(lightColor);
            res["CyanAccentBrush"] = new SolidColorBrush(lightColor);
            res["BadgeBgBrush"] = new SolidColorBrush(primary);
            res["BadgeFgBrush"] = new SolidColorBrush(Color.FromRgb(255, 255, 255));

            if (primary.R > 215 && primary.G > 215 && primary.B > 215)
            {
                res["AutoExecIconBrush"] = new SolidColorBrush(Color.FromRgb(20, 20, 24));
            }
            else
            {
                res["AutoExecIconBrush"] = new SolidColorBrush(Color.FromRgb(148, 163, 184));
            }

            var primGrad = new LinearGradientBrush(primary, Color.FromRgb((byte)(primary.R * 0.7), (byte)(primary.G * 0.7), (byte)(primary.B * 0.7)), new Point(0, 0), new Point(1, 1));
            res["PrimaryGradient"] = primGrad;
        }

        private void SetNovaXDefaultTheme(ResourceDictionary res)
        {
            res["PrimaryColor"] = Color.FromRgb(38, 132, 255);
            res["PrimaryLightColor"] = Color.FromRgb(92, 167, 255);
            res["CyanAccentColor"] = Color.FromRgb(56, 189, 248);

            res["HeaderBgBrush"] = new SolidColorBrush(Color.FromRgb(7, 19, 41));
            res["SidebarBgBrush"] = new SolidColorBrush(Color.FromRgb(5, 14, 31));
            res["CardBgBrush"] = new SolidColorBrush(Color.FromRgb(8, 20, 43));
            res["CardInnerBadgeBrush"] = new SolidColorBrush(Color.FromRgb(18, 43, 89));
            res["ToolbarBgBrush"] = new SolidColorBrush(Color.FromRgb(7, 19, 41));
            res["TabStripBgBrush"] = new SolidColorBrush(Color.FromRgb(5, 14, 31));
            res["BorderBrush"] = new SolidColorBrush(Color.FromRgb(26, 47, 84));

            res["PrimaryBrush"] = new SolidColorBrush(Color.FromRgb(38, 132, 255));
            res["PrimaryLightBrush"] = new SolidColorBrush(Color.FromRgb(92, 167, 255));
            res["CyanAccentBrush"] = new SolidColorBrush(Color.FromRgb(56, 189, 248));
            res["BadgeBgBrush"] = new SolidColorBrush(Color.FromRgb(38, 132, 255));
            res["BadgeFgBrush"] = new SolidColorBrush(Color.FromRgb(255, 255, 255));
            res["AutoExecIconBrush"] = new SolidColorBrush(Color.FromRgb(148, 163, 184));

            var primGrad = new LinearGradientBrush(Color.FromRgb(38, 132, 255), Color.FromRgb(0, 102, 255), new Point(0, 0), new Point(1, 1));
            res["PrimaryGradient"] = primGrad;

            var winGrad = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(Color.FromRgb(9, 24, 54), 0),
                    new GradientStop(Color.FromRgb(3, 7, 18), 0.4),
                    new GradientStop(Color.FromRgb(5, 18, 40), 1)
                }
            };
            res["WindowBgGradient"] = winGrad;
        }

        private void SetBlackTheme(ResourceDictionary res)
        {
            res["PrimaryColor"] = Color.FromRgb(255, 255, 255);
            res["PrimaryLightColor"] = Color.FromRgb(240, 240, 245);
            res["CyanAccentColor"] = Color.FromRgb(240, 240, 245);

            res["HeaderBgBrush"] = new SolidColorBrush(Color.FromRgb(4, 4, 6));
            res["SidebarBgBrush"] = new SolidColorBrush(Color.FromRgb(2, 2, 3));
            res["CardBgBrush"] = new SolidColorBrush(Color.FromRgb(8, 8, 10));
            res["CardInnerBadgeBrush"] = new SolidColorBrush(Color.FromRgb(20, 20, 24));
            res["ToolbarBgBrush"] = new SolidColorBrush(Color.FromRgb(4, 4, 6));
            res["TabStripBgBrush"] = new SolidColorBrush(Color.FromRgb(2, 2, 3));
            res["BorderBrush"] = new SolidColorBrush(Color.FromRgb(36, 36, 42));

            res["PrimaryBrush"] = new SolidColorBrush(Color.FromRgb(255, 255, 255));
            res["PrimaryLightBrush"] = new SolidColorBrush(Color.FromRgb(240, 240, 245));
            res["CyanAccentBrush"] = new SolidColorBrush(Color.FromRgb(240, 240, 245));
            res["BadgeBgBrush"] = new SolidColorBrush(Color.FromRgb(255, 255, 255));
            res["BadgeFgBrush"] = new SolidColorBrush(Color.FromRgb(0, 0, 0));
            res["AutoExecIconBrush"] = new SolidColorBrush(Color.FromRgb(255, 255, 255));

            // Premium Stealth Carbon Titanium Gradient for action buttons (White text & icons stand out sharply)
            var primGrad = new LinearGradientBrush(Color.FromRgb(38, 38, 44), Color.FromRgb(18, 18, 22), new Point(0, 0), new Point(1, 1));
            res["PrimaryGradient"] = primGrad;

            var winGrad = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(Color.FromRgb(6, 6, 8), 0),
                    new GradientStop(Color.FromRgb(0, 0, 0), 0.4),
                    new GradientStop(Color.FromRgb(2, 2, 4), 1)
                }
            };
            res["WindowBgGradient"] = winGrad;
        }

        private void SetPurpleTheme(ResourceDictionary res)
        {
            res["PrimaryColor"] = Color.FromRgb(168, 85, 247);
            res["PrimaryLightColor"] = Color.FromRgb(192, 132, 252);
            res["CyanAccentColor"] = Color.FromRgb(216, 180, 254);

            res["HeaderBgBrush"] = new SolidColorBrush(Color.FromRgb(20, 10, 35));
            res["SidebarBgBrush"] = new SolidColorBrush(Color.FromRgb(13, 5, 25));
            res["CardBgBrush"] = new SolidColorBrush(Color.FromRgb(24, 12, 42));
            res["CardInnerBadgeBrush"] = new SolidColorBrush(Color.FromRgb(45, 20, 75));
            res["ToolbarBgBrush"] = new SolidColorBrush(Color.FromRgb(20, 10, 35));
            res["TabStripBgBrush"] = new SolidColorBrush(Color.FromRgb(13, 5, 25));
            res["BorderBrush"] = new SolidColorBrush(Color.FromRgb(70, 30, 110));

            res["PrimaryBrush"] = new SolidColorBrush(Color.FromRgb(168, 85, 247));
            res["PrimaryLightBrush"] = new SolidColorBrush(Color.FromRgb(192, 132, 252));
            res["CyanAccentBrush"] = new SolidColorBrush(Color.FromRgb(216, 180, 254));
            res["BadgeBgBrush"] = new SolidColorBrush(Color.FromRgb(168, 85, 247));
            res["BadgeFgBrush"] = new SolidColorBrush(Color.FromRgb(255, 255, 255));
            res["AutoExecIconBrush"] = new SolidColorBrush(Color.FromRgb(148, 163, 184));

            var primGrad = new LinearGradientBrush(Color.FromRgb(168, 85, 247), Color.FromRgb(126, 34, 206), new Point(0, 0), new Point(1, 1));
            res["PrimaryGradient"] = primGrad;

            var winGrad = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(Color.FromRgb(28, 14, 48), 0),
                    new GradientStop(Color.FromRgb(8, 3, 16), 0.4),
                    new GradientStop(Color.FromRgb(18, 8, 32), 1)
                }
            };
            res["WindowBgGradient"] = winGrad;
        }

        private void SetMidnightTheme(ResourceDictionary res)
        {
            res["PrimaryColor"] = Color.FromRgb(14, 165, 233);
            res["PrimaryLightColor"] = Color.FromRgb(56, 189, 248);
            res["CyanAccentColor"] = Color.FromRgb(125, 211, 252);

            res["HeaderBgBrush"] = new SolidColorBrush(Color.FromRgb(6, 18, 32));
            res["SidebarBgBrush"] = new SolidColorBrush(Color.FromRgb(3, 10, 20));
            res["CardBgBrush"] = new SolidColorBrush(Color.FromRgb(8, 22, 40));
            res["CardInnerBadgeBrush"] = new SolidColorBrush(Color.FromRgb(14, 38, 68));
            res["ToolbarBgBrush"] = new SolidColorBrush(Color.FromRgb(6, 18, 32));
            res["TabStripBgBrush"] = new SolidColorBrush(Color.FromRgb(3, 10, 20));
            res["BorderBrush"] = new SolidColorBrush(Color.FromRgb(20, 55, 95));

            res["PrimaryBrush"] = new SolidColorBrush(Color.FromRgb(14, 165, 233));
            res["PrimaryLightBrush"] = new SolidColorBrush(Color.FromRgb(56, 189, 248));
            res["CyanAccentBrush"] = new SolidColorBrush(Color.FromRgb(125, 211, 252));
            res["BadgeBgBrush"] = new SolidColorBrush(Color.FromRgb(14, 165, 233));
            res["BadgeFgBrush"] = new SolidColorBrush(Color.FromRgb(255, 255, 255));
            res["AutoExecIconBrush"] = new SolidColorBrush(Color.FromRgb(148, 163, 184));

            var primGrad = new LinearGradientBrush(Color.FromRgb(14, 165, 233), Color.FromRgb(2, 132, 199), new Point(0, 0), new Point(1, 1));
            res["PrimaryGradient"] = primGrad;

            var winGrad = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(Color.FromRgb(8, 26, 48), 0),
                    new GradientStop(Color.FromRgb(2, 6, 14), 0.4),
                    new GradientStop(Color.FromRgb(5, 16, 32), 1)
                }
            };
            res["WindowBgGradient"] = winGrad;
        }

        private void SetEmeraldTheme(ResourceDictionary res)
        {
            res["PrimaryColor"] = Color.FromRgb(16, 185, 129);
            res["PrimaryLightColor"] = Color.FromRgb(52, 211, 153);
            res["CyanAccentColor"] = Color.FromRgb(110, 231, 183);

            res["HeaderBgBrush"] = new SolidColorBrush(Color.FromRgb(5, 24, 18));
            res["SidebarBgBrush"] = new SolidColorBrush(Color.FromRgb(3, 16, 12));
            res["CardBgBrush"] = new SolidColorBrush(Color.FromRgb(6, 26, 20));
            res["CardInnerBadgeBrush"] = new SolidColorBrush(Color.FromRgb(12, 44, 32));
            res["ToolbarBgBrush"] = new SolidColorBrush(Color.FromRgb(5, 24, 18));
            res["TabStripBgBrush"] = new SolidColorBrush(Color.FromRgb(3, 16, 12));
            res["BorderBrush"] = new SolidColorBrush(Color.FromRgb(20, 68, 50));

            res["PrimaryBrush"] = new SolidColorBrush(Color.FromRgb(16, 185, 129));
            res["PrimaryLightBrush"] = new SolidColorBrush(Color.FromRgb(52, 211, 153));
            res["CyanAccentBrush"] = new SolidColorBrush(Color.FromRgb(110, 231, 183));
            res["BadgeBgBrush"] = new SolidColorBrush(Color.FromRgb(16, 185, 129));
            res["BadgeFgBrush"] = new SolidColorBrush(Color.FromRgb(255, 255, 255));
            res["AutoExecIconBrush"] = new SolidColorBrush(Color.FromRgb(148, 163, 184));

            var primGrad = new LinearGradientBrush(Color.FromRgb(16, 185, 129), Color.FromRgb(5, 150, 105), new Point(0, 0), new Point(1, 1));
            res["PrimaryGradient"] = primGrad;

            var winGrad = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(Color.FromRgb(6, 32, 22), 0),
                    new GradientStop(Color.FromRgb(2, 10, 8), 0.4),
                    new GradientStop(Color.FromRgb(4, 20, 14), 1)
                }
            };
            res["WindowBgGradient"] = winGrad;
        }

        private void SetCrimsonTheme(ResourceDictionary res)
        {
            res["PrimaryColor"] = Color.FromRgb(239, 68, 68);
            res["PrimaryLightColor"] = Color.FromRgb(248, 113, 113);
            res["CyanAccentColor"] = Color.FromRgb(252, 165, 165);

            res["HeaderBgBrush"] = new SolidColorBrush(Color.FromRgb(28, 8, 12));
            res["SidebarBgBrush"] = new SolidColorBrush(Color.FromRgb(18, 4, 8));
            res["CardBgBrush"] = new SolidColorBrush(Color.FromRgb(32, 10, 14));
            res["CardInnerBadgeBrush"] = new SolidColorBrush(Color.FromRgb(55, 16, 24));
            res["ToolbarBgBrush"] = new SolidColorBrush(Color.FromRgb(28, 8, 12));
            res["TabStripBgBrush"] = new SolidColorBrush(Color.FromRgb(18, 4, 8));
            res["BorderBrush"] = new SolidColorBrush(Color.FromRgb(85, 24, 36));

            res["PrimaryBrush"] = new SolidColorBrush(Color.FromRgb(239, 68, 68));
            res["PrimaryLightBrush"] = new SolidColorBrush(Color.FromRgb(248, 113, 113));
            res["CyanAccentBrush"] = new SolidColorBrush(Color.FromRgb(252, 165, 165));
            res["BadgeBgBrush"] = new SolidColorBrush(Color.FromRgb(239, 68, 68));
            res["BadgeFgBrush"] = new SolidColorBrush(Color.FromRgb(255, 255, 255));
            res["AutoExecIconBrush"] = new SolidColorBrush(Color.FromRgb(148, 163, 184));

            var primGrad = new LinearGradientBrush(Color.FromRgb(239, 68, 68), Color.FromRgb(185, 28, 28), new Point(0, 0), new Point(1, 1));
            res["PrimaryGradient"] = primGrad;

            var winGrad = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(Color.FromRgb(36, 10, 16), 0),
                    new GradientStop(Color.FromRgb(12, 2, 5), 0.4),
                    new GradientStop(Color.FromRgb(24, 6, 10), 1)
                }
            };
            res["WindowBgGradient"] = winGrad;
        }

        private void SetAmberTheme(ResourceDictionary res)
        {
            res["PrimaryColor"] = Color.FromRgb(245, 158, 11);
            res["PrimaryLightColor"] = Color.FromRgb(251, 191, 36);
            res["CyanAccentColor"] = Color.FromRgb(253, 230, 138);

            res["HeaderBgBrush"] = new SolidColorBrush(Color.FromRgb(26, 18, 5));
            res["SidebarBgBrush"] = new SolidColorBrush(Color.FromRgb(18, 12, 3));
            res["CardBgBrush"] = new SolidColorBrush(Color.FromRgb(30, 20, 6));
            res["CardInnerBadgeBrush"] = new SolidColorBrush(Color.FromRgb(55, 36, 10));
            res["ToolbarBgBrush"] = new SolidColorBrush(Color.FromRgb(26, 18, 5));
            res["TabStripBgBrush"] = new SolidColorBrush(Color.FromRgb(18, 12, 3));
            res["BorderBrush"] = new SolidColorBrush(Color.FromRgb(85, 55, 15));

            res["PrimaryBrush"] = new SolidColorBrush(Color.FromRgb(245, 158, 11));
            res["PrimaryLightBrush"] = new SolidColorBrush(Color.FromRgb(251, 191, 36));
            res["CyanAccentBrush"] = new SolidColorBrush(Color.FromRgb(253, 230, 138));
            res["BadgeBgBrush"] = new SolidColorBrush(Color.FromRgb(245, 158, 11));
            res["BadgeFgBrush"] = new SolidColorBrush(Color.FromRgb(255, 255, 255));
            res["AutoExecIconBrush"] = new SolidColorBrush(Color.FromRgb(148, 163, 184));

            var primGrad = new LinearGradientBrush(Color.FromRgb(245, 158, 11), Color.FromRgb(217, 119, 6), new Point(0, 0), new Point(1, 1));
            res["PrimaryGradient"] = primGrad;

            var winGrad = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(Color.FromRgb(36, 24, 8), 0),
                    new GradientStop(Color.FromRgb(12, 8, 2), 0.4),
                    new GradientStop(Color.FromRgb(24, 16, 4), 1)
                }
            };
            res["WindowBgGradient"] = winGrad;
        }

        private void SetSakuraTheme(ResourceDictionary res)
        {
            res["PrimaryColor"] = Color.FromRgb(244, 63, 94);
            res["PrimaryLightColor"] = Color.FromRgb(251, 113, 133);
            res["CyanAccentColor"] = Color.FromRgb(253, 164, 175);

            res["HeaderBgBrush"] = new SolidColorBrush(Color.FromRgb(28, 8, 18));
            res["SidebarBgBrush"] = new SolidColorBrush(Color.FromRgb(18, 4, 12));
            res["CardBgBrush"] = new SolidColorBrush(Color.FromRgb(32, 10, 22));
            res["CardInnerBadgeBrush"] = new SolidColorBrush(Color.FromRgb(55, 16, 38));
            res["ToolbarBgBrush"] = new SolidColorBrush(Color.FromRgb(28, 8, 18));
            res["TabStripBgBrush"] = new SolidColorBrush(Color.FromRgb(18, 4, 12));
            res["BorderBrush"] = new SolidColorBrush(Color.FromRgb(85, 24, 58));

            res["PrimaryBrush"] = new SolidColorBrush(Color.FromRgb(244, 63, 94));
            res["PrimaryLightBrush"] = new SolidColorBrush(Color.FromRgb(251, 113, 133));
            res["CyanAccentBrush"] = new SolidColorBrush(Color.FromRgb(253, 164, 175));
            res["BadgeBgBrush"] = new SolidColorBrush(Color.FromRgb(244, 63, 94));
            res["BadgeFgBrush"] = new SolidColorBrush(Color.FromRgb(255, 255, 255));
            res["AutoExecIconBrush"] = new SolidColorBrush(Color.FromRgb(148, 163, 184));

            var primGrad = new LinearGradientBrush(Color.FromRgb(244, 63, 94), Color.FromRgb(225, 29, 72), new Point(0, 0), new Point(1, 1));
            res["PrimaryGradient"] = primGrad;

            var winGrad = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(Color.FromRgb(36, 10, 24), 0),
                    new GradientStop(Color.FromRgb(12, 2, 8), 0.4),
                    new GradientStop(Color.FromRgb(24, 6, 16), 1)
                }
            };
            res["WindowBgGradient"] = winGrad;
        }
    }
}
