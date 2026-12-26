using Microsoft.Win32;
using SpiceSharpGUI.Windows.ViewModels;
using SpiceSharpParser.ModelReaders.Netlist.Spice.Readers.Controls.Simulations;
using System;
using System.Windows;
using System.Windows.Controls;

namespace SpiceSharpGUI.Windows.Controls
{
    public partial class HistogramPlotControl : UserControl
    {
        public MonteCarloResult Data { get; set; }

        public HistogramPlotControl()
        {
            InitializeComponent();
        }

        private HistogramPlotViewModel ViewModel => DataContext as HistogramPlotViewModel;

        public void DataBind()
        {
            if (Data != null)
            {
                DataContext = new HistogramPlotViewModel(Data);
            }
        }

        private void ExportPng_Click(object sender, RoutedEventArgs e)
        {
            if (ViewModel == null) return;
            var dialog = new SaveFileDialog
            {
                Filter = "PNG files (*.png)|*.png|All files (*.*)|*.*",
                FileName = "monte_carlo_histogram.png"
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
                FileName = "monte_carlo_histogram.svg"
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

        private void ExportCsv_Click(object sender, RoutedEventArgs e)
        {
            if (ViewModel == null) return;
            var dialog = new SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                FileName = "monte_carlo_histogram.csv"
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
    }
}
