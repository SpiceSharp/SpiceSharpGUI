using System;
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace SpiceSharpGUI.Windows.Logic
{
    public enum AppTheme
    {
        Light,
        Dark
    }

    public static class ThemeManager
    {
        public static AppTheme CurrentTheme { get; private set; } = AppTheme.Light;

        public static event EventHandler<AppTheme> ThemeChanged;

        private static string GetSettingsPath()
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(appData, "SpiceSharpGUI", "theme.txt");
        }

        public static void LoadSavedTheme()
        {
            try
            {
                var path = GetSettingsPath();
                if (File.Exists(path))
                {
                    var text = File.ReadAllText(path).Trim();
                    if (Enum.TryParse(text, true, out AppTheme saved))
                    {
                        ApplyTheme(saved, persist: false);
                        return;
                    }
                }
            }
            catch
            {
                // Ignore persistence errors
            }

            ApplyTheme(AppTheme.Light, persist: false);
        }

        public static void ToggleTheme()
        {
            ApplyTheme(CurrentTheme == AppTheme.Light ? AppTheme.Dark : AppTheme.Light, persist: true);
        }

        public static void ApplyTheme(AppTheme theme, bool persist = true)
        {
            CurrentTheme = theme;

            var app = Application.Current;
            if (app != null)
            {
                var res = app.Resources;
                if (theme == AppTheme.Dark)
                {
                    SetBrush(res, "AppBackgroundBrush", "#0F172A");
                    SetBrush(res, "SurfaceBrush", "#1E293B");
                    SetBrush(res, "SubtleSurfaceBrush", "#162032");
                    SetBrush(res, "WorkspaceBrush", "#0B1120");
                    SetBrush(res, "BorderBrushLight", "#334155");
                    SetBrush(res, "PrimaryAccentBrush", "#3B82F6");
                    SetBrush(res, "PrimaryAccentHoverBrush", "#2563EB");
                    SetBrush(res, "DangerBrush", "#EF4444");
                    SetBrush(res, "DangerHoverBrush", "#DC2626");
                    SetBrush(res, "SuccessBrush", "#22C55E");
                    SetBrush(res, "TextPrimaryBrush", "#F1F5F9");
                    SetBrush(res, "TextMutedBrush", "#94A3B8");
                    SetBrush(res, "ButtonSecondaryBgBrush", "#273449");
                    SetBrush(res, "ButtonSecondaryHoverBrush", "#334155");
                    SetBrush(res, "GridHeaderBgBrush", "#1E293B");
                    SetBrush(res, "GridAltRowBrush", "#172033");
                    SetBrush(res, "GridLineBrush", "#2D3B50");
                    SetBrush(res, "EditorBgBrush", "#0F172A");
                    SetBrush(res, "EditorFgBrush", "#E2E8F0");
                    SetBrush(res, "DiagHeaderBgBrush", "#3B181E");
                    SetBrush(res, "DiagHeaderFgBrush", "#FCA5A5");
                }
                else
                {
                    SetBrush(res, "AppBackgroundBrush", "#F3F5F8");
                    SetBrush(res, "SurfaceBrush", "#FFFFFF");
                    SetBrush(res, "SubtleSurfaceBrush", "#F8FAFC");
                    SetBrush(res, "WorkspaceBrush", "#E2E8F0");
                    SetBrush(res, "BorderBrushLight", "#CBD5E1");
                    SetBrush(res, "PrimaryAccentBrush", "#2563EB");
                    SetBrush(res, "PrimaryAccentHoverBrush", "#1D4ED8");
                    SetBrush(res, "DangerBrush", "#DC2626");
                    SetBrush(res, "DangerHoverBrush", "#B91C1C");
                    SetBrush(res, "SuccessBrush", "#15803D");
                    SetBrush(res, "TextPrimaryBrush", "#1E293B");
                    SetBrush(res, "TextMutedBrush", "#64748B");
                    SetBrush(res, "ButtonSecondaryBgBrush", "#FFFFFF");
                    SetBrush(res, "ButtonSecondaryHoverBrush", "#EEF2F6");
                    SetBrush(res, "GridHeaderBgBrush", "#F1F5F9");
                    SetBrush(res, "GridAltRowBrush", "#F8FAFC");
                    SetBrush(res, "GridLineBrush", "#E2E8F0");
                    SetBrush(res, "EditorBgBrush", "#FFFFFF");
                    SetBrush(res, "EditorFgBrush", "#1E293B");
                    SetBrush(res, "DiagHeaderBgBrush", "#FEF2F2");
                    SetBrush(res, "DiagHeaderFgBrush", "#991B1B");
                }
            }

            if (persist)
            {
                try
                {
                    var path = GetSettingsPath();
                    var dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }
                    File.WriteAllText(path, theme.ToString());
                }
                catch
                {
                    // Ignore persistence errors
                }
            }

            ThemeChanged?.Invoke(null, theme);
        }

        private static void SetBrush(ResourceDictionary resources, string key, string hex)
        {
            var color = (Color)ColorConverter.ConvertFromString(hex);
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            resources[key] = brush;
        }
    }
}
