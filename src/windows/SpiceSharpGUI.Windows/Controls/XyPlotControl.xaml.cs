using Microsoft.Win32;
using OxyPlot.Wpf;
using SpiceSharpGUI.Windows.ViewModels;
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace SpiceSharpGUI.Windows.Controls
{
    public partial class XyPlotControl : UserControl
    {
        public XyPlotControl()
        {
            InitializeComponent();
        }

        public static readonly DependencyProperty PlotProperty = DependencyProperty.Register(
            "Plot",
            typeof(SpiceSharpParser.ModelReaders.Netlist.Spice.Readers.Controls.Plots.XyPlot),
            typeof(XyPlotControl),
            new PropertyMetadata(OnPlotPropertyChanged));

        public SpiceSharpParser.ModelReaders.Netlist.Spice.Readers.Controls.Plots.XyPlot Plot
        {
            get => GetValue(PlotProperty) as SpiceSharpParser.ModelReaders.Netlist.Spice.Readers.Controls.Plots.XyPlot;
            set => SetValue(PlotProperty, value);
        }

        private XyPlotViewModel ViewModel => DataContext as XyPlotViewModel;

        private static void OnPlotPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (XyPlotControl)d;
            control.DataBind();
        }

        private void DataBind()
        {
            if (Plot != null)
            {
                DataContext = new XyPlotViewModel(Plot);
            }
        }

        private void ResetZoom_Click(object sender, RoutedEventArgs e)
        {
            ViewModel?.ResetZoom();
        }

        private void SnapMinMax_Click(object sender, RoutedEventArgs e)
        {
            ViewModel?.SnapCursorsToMinMax();
        }

        private void SelectAll_Click(object sender, RoutedEventArgs e)
        {
            ViewModel?.SelectAll();
        }

        private void UnselectAll_Click(object sender, RoutedEventArgs e)
        {
            ViewModel?.UnselectAll();
        }

        private void CopyImage_Click(object sender, RoutedEventArgs e)
        {
            if (ViewModel == null) return;
            try
            {
                var exporter = new PngExporter { Width = 1200, Height = 800 };
                var bitmap = exporter.ExportToBitmap(ViewModel.OxyPlotModel);
                Clipboard.SetImage(bitmap);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not copy image:\n{ex.Message}", "SpiceSharpGUI", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExportPng_Click(object sender, RoutedEventArgs e)
        {
            if (ViewModel == null) return;
            var dialog = new SaveFileDialog
            {
                Filter = "PNG files (*.png)|*.png|All files (*.*)|*.*",
                FileName = Sanitize(Plot?.Name) + ".png"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    ViewModel.ExportToPng(dialog.FileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"PNG export failed:\n{ex.Message}", "SpiceSharpGUI", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ExportSvg_Click(object sender, RoutedEventArgs e)
        {
            if (ViewModel == null) return;
            var dialog = new SaveFileDialog
            {
                Filter = "SVG files (*.svg)|*.svg|All files (*.*)|*.*",
                FileName = Sanitize(Plot?.Name) + ".svg"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    ViewModel.ExportToSvg(dialog.FileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"SVG export failed:\n{ex.Message}", "SpiceSharpGUI", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ExportBmp_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "BMP files (*.bmp)|*.bmp|All files (*.*)|*.*",
                FileName = Sanitize(Plot?.Name) + ".bmp"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    plot.SaveBitmap(dialog.FileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"BMP export failed:\n{ex.Message}", "SpiceSharpGUI", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ExportCsv_Click(object sender, RoutedEventArgs e)
        {
            if (ViewModel == null) return;
            var dialog = new SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                FileName = Sanitize(Plot?.Name) + ".csv"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    ViewModel.ExportToCsv(dialog.FileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"CSV export failed:\n{ex.Message}", "SpiceSharpGUI", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private static string Sanitize(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "plot";
            foreach (var c in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(c, '_');
            }
            return name.Trim();
        }
    }
}
