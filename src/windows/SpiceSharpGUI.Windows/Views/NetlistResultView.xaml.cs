using ICSharpCode.AvalonEdit.Search;
using Microsoft.Win32;
using SpiceSharpGUI.Windows.Logic;
using SpiceSharpGUI.Windows.ViewModels;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace SpiceSharpGUI.Windows.Views
{
    public partial class NetlistResultView : UserControl
    {
        public NetlistResultView()
        {
            InitializeComponent();
            SearchPanel.Install(txtNetlist);
            txtNetlist.SyntaxHighlighting = SpiceSyntaxHighlighting.Definition;
            DataContextChanged += NetlistResultView_DataContextChanged;
            ThemeManager.ThemeChanged += OnThemeChanged;
            Unloaded += (s, e) => ThemeManager.ThemeChanged -= OnThemeChanged;
        }

        private void OnThemeChanged(object sender, AppTheme theme)
        {
            Dispatcher.Invoke(() => txtNetlist.SyntaxHighlighting = SpiceSyntaxHighlighting.Definition);
        }

        private void NetlistResultView_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (DataContext is NetlistResultWindowViewModel vm)
            {
                txtNetlist.Text = vm.Netlist ?? string.Empty;
            }
        }

        private void CopyLogs_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is NetlistResultWindowViewModel vm && !string.IsNullOrEmpty(vm.Logs))
            {
                Clipboard.SetText(vm.Logs);
            }
        }

        private void CopyMeasurements_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is NetlistResultWindowViewModel vm && vm.Measurements.Count > 0)
            {
                var sb = new StringBuilder();
                sb.AppendLine("Simulation\tName\tType\tFormatted\tValue\tStatus");
                foreach (var m in vm.Measurements)
                {
                    sb.AppendLine($"{m.Simulation}\t{m.Name}\t{m.Type}\t{m.FormattedValue}\t{m.Value.ToString("G17", CultureInfo.InvariantCulture)}\t{m.Status}");
                }
                Clipboard.SetText(sb.ToString());
            }
        }

        private void ExportMeasurementsCsv_Click(object sender, RoutedEventArgs e)
        {
            if (!(DataContext is NetlistResultWindowViewModel vm) || vm.Measurements.Count == 0)
            {
                MessageBox.Show("No measurements available to export.", "SpiceSharpGUI", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                FileName = "measurements.csv"
            };

            if (dialog.ShowDialog() == true)
            {
                var sb = new StringBuilder();
                sb.AppendLine("Simulation,Name,Type,Value,Success");
                foreach (var m in vm.Measurements)
                {
                    sb.AppendLine($"\"{m.Simulation}\",\"{m.Name}\",\"{m.Type}\",{m.Value.ToString("G17", CultureInfo.InvariantCulture)},{m.Success}");
                }
                File.WriteAllText(dialog.FileName, sb.ToString(), Encoding.UTF8);
            }
        }

        private void ExportFourierCsv_Click(object sender, RoutedEventArgs e)
        {
            if (!(DataContext is NetlistResultWindowViewModel vm) || vm.SelectedFourier == null)
            {
                MessageBox.Show("No Fourier analysis selected to export.", "SpiceSharpGUI", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                FileName = $"fourier_{Sanitize(vm.SelectedFourier.Signal)}.csv"
            };

            if (dialog.ShowDialog() == true)
            {
                var sb = new StringBuilder();
                sb.AppendLine("Harmonic,Frequency_Hz,Magnitude,Phase_Deg,Normalized_Magnitude,Normalized_dB");
                foreach (var h in vm.SelectedFourier.Harmonics)
                {
                    sb.AppendLine(string.Format(
                        CultureInfo.InvariantCulture,
                        "{0},{1:G17},{2:G17},{3:G17},{4:G17},{5:G17}",
                        h.HarmonicNumber,
                        h.Frequency,
                        h.Magnitude,
                        h.PhaseDegrees,
                        h.NormalizedMagnitude,
                        h.NormalizedMagnitudeDecibels));
                }
                File.WriteAllText(dialog.FileName, sb.ToString(), Encoding.UTF8);
            }
        }

        private void ExportSelectedSaveCsv_Click(object sender, RoutedEventArgs e)
        {
            if (!(DataContext is NetlistResultWindowViewModel vm) || vm.SelectedExport == null)
            {
                MessageBox.Show("No export vector selected.", "SpiceSharpGUI", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                FileName = $"{Sanitize(vm.SelectedExport.SimulationName)}_{Sanitize(vm.SelectedExport.ExportName)}.csv"
            };

            if (dialog.ShowDialog() == true)
            {
                File.WriteAllText(dialog.FileName, vm.SelectedExport.ToCsvString(","), Encoding.UTF8);
            }
        }

        private void ExportAllSaveRes_Click(object sender, RoutedEventArgs e)
        {
            if (!(DataContext is NetlistResultWindowViewModel vm) || vm.Exports.Count == 0)
            {
                MessageBox.Show("No .SAVE export vectors available.", "SpiceSharpGUI", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            using (var folderDialog = new System.Windows.Forms.FolderBrowserDialog())
            {
                folderDialog.SelectedPath = SpiceHelper.ResolveWorkingDirectory(vm.NetlistPath, vm.WorkingDirectory);
                if (folderDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    string prefix = !string.IsNullOrEmpty(vm.NetlistPath)
                        ? Path.GetFileNameWithoutExtension(vm.NetlistPath)
                        : "netlist";

                    int written = 0;
                    foreach (var exp in vm.Exports.Where(x => x.RowCount > 0))
                    {
                        var fileName = $"{Sanitize(prefix)}.{Sanitize(exp.SimulationName)}_{Sanitize(exp.ExportName)}.RES";
                        var fullPath = Path.Combine(folderDialog.SelectedPath, fileName);
                        File.WriteAllText(fullPath, exp.ToCsvString(";"), Encoding.UTF8);
                        written++;
                    }

                    MessageBox.Show($"Exported {written} .RES file(s) to:\n{folderDialog.SelectedPath}", "SpiceSharpGUI", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
        }

        private static string Sanitize(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "data";
            foreach (var c in Path.GetInvalidFileNameChars())
            {
                value = value.Replace(c, '_');
            }
            return value.Trim();
        }
    }
}
