using Microsoft.Win32;
using SpiceSharpParser.ModelReaders.Netlist.Spice.Readers.Controls.Prints;
using System;
using System.Windows;

namespace SpiceSharpGUI.Windows.Windows
{
    /// <summary>
    /// Interaction logic for CsvExport.xaml
    /// </summary>
    public partial class CsvExport : Window
    {
        public Print Print { get; }

        public CsvExport(Print print)
        {
            Print = print;
            InitializeComponent();
            var mainWindow = Application.Current?.MainWindow;
            if (mainWindow != null && mainWindow.IsLoaded && mainWindow != this)
            {
                Owner = mainWindow;
            }
        }

        private void Export_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(txtColumnSeparator.Text))
            {
                MessageBox.Show("Please specify a column separator.", "SpiceSharpGUI", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrEmpty(txtDecimalSeparator.Text))
            {
                MessageBox.Show("Please specify a decimal separator.", "SpiceSharpGUI", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dialog = new SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                FileName = $"{SanitizeFileName(Print?.Name ?? "print")}.csv"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    Print.ToCsv(dialog.FileName, txtColumnSeparator.Text, txtDecimalSeparator.Text, chkHeader.IsChecked);
                    MessageBox.Show($"Exported CSV to:\n{dialog.FileName}", "SpiceSharpGUI", MessageBoxButton.OK, MessageBoxImage.Information);
                    DialogResult = true;
                    Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"CSV export failed:\n{ex.Message}", "SpiceSharpGUI", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private static string SanitizeFileName(string name)
        {
            foreach (var c in System.IO.Path.GetInvalidFileNameChars())
            {
                name = name.Replace(c, '_');
            }
            return string.IsNullOrWhiteSpace(name) ? "print" : name.Trim();
        }
    }
}
