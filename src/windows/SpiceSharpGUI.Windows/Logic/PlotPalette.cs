using OxyPlot;
using System;
using System.Globalization;
using System.Windows.Media;

namespace SpiceSharpGUI.Windows.Logic
{
    public static class PlotPalette
    {
        // High-contrast, colorblind-friendly scientific palette (inspired by Tableau 10 / Okabe-Ito)
        private static readonly OxyColor[] Colors = new[]
        {
            OxyColor.FromRgb(0x1F, 0x77, 0xB4), // Blue
            OxyColor.FromRgb(0xD6, 0x27, 0x28), // Red
            OxyColor.FromRgb(0x2C, 0xA0, 0x2C), // Green
            OxyColor.FromRgb(0xFF, 0x7F, 0x0E), // Orange
            OxyColor.FromRgb(0x94, 0x67, 0xBD), // Purple
            OxyColor.FromRgb(0x17, 0xBE, 0xCF), // Cyan/Teal
            OxyColor.FromRgb(0xE3, 0x77, 0xC2), // Pink
            OxyColor.FromRgb(0x8C, 0x56, 0x4B), // Brown
            OxyColor.FromRgb(0xBC, 0xBD, 0x22), // Olive
            OxyColor.FromRgb(0x00, 0x5A, 0x9C), // Deep Blue
            OxyColor.FromRgb(0xB8, 0x1D, 0x13), // Crimson
            OxyColor.FromRgb(0x00, 0x84, 0x50), // Forest Green
            OxyColor.FromRgb(0xE6, 0x9F, 0x00), // Amber
            OxyColor.FromRgb(0x6A, 0x3D, 0x9A), // Deep Violet
            OxyColor.FromRgb(0x33, 0xA0, 0x2C), // Vivid Green
            OxyColor.FromRgb(0x4D, 0x4D, 0x4D)  // Charcoal
        };

        public static OxyColor GetColor(int index)
        {
            if (index < 0) index = 0;
            return Colors[index % Colors.Length];
        }

        public static SolidColorBrush ToBrush(OxyColor color)
        {
            var brush = new SolidColorBrush(Color.FromArgb(color.A, color.R, color.G, color.B));
            brush.Freeze();
            return brush;
        }

        public static string FormatEngineering(double value, string unit = "")
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                return value.ToString(CultureInfo.InvariantCulture);
            }

            if (value == 0)
            {
                return string.IsNullOrEmpty(unit) ? "0" : $"0 {unit}";
            }

            double abs = Math.Abs(value);
            string[] prefixes = { "f", "p", "n", "µ", "m", "", "k", "M", "G", "T" };
            int exp = (int)Math.Floor(Math.Log10(abs) / 3.0);
            int idx = exp + 5;

            if (idx < 0 || idx >= prefixes.Length)
            {
                return string.IsNullOrEmpty(unit)
                    ? value.ToString("G4", CultureInfo.InvariantCulture)
                    : $"{value.ToString("G4", CultureInfo.InvariantCulture)} {unit}";
            }

            double scaled = value / Math.Pow(1000.0, exp);
            string formatted = scaled.ToString("G4", CultureInfo.InvariantCulture);
            string suffix = prefixes[idx] + (unit ?? string.Empty);
            return string.IsNullOrEmpty(suffix) ? formatted : $"{formatted} {suffix}";
        }
    }
}
