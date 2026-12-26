using SpiceSharpGUI.Windows.Windows;
using SpiceSharpParser.ModelReaders.Netlist.Spice.Readers.Controls.Prints;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace SpiceSharpGUI.Windows.Controls
{
    public partial class PrintControl : UserControl
    {
        public Print Print { get; }

        public PrintControl(Print print)
        {
            Print = print;
            InitializeComponent();
        }

        public void DataBind()
        {
            if (Print == null) return;
            Title.Text = Print.Name ?? "Print";
            int rowCount = Print.Rows?.Count ?? 0;
            RowCountLabel.Text = $"({rowCount} {(rowCount == 1 ? "row" : "rows")})";
            Bind(Print.ColumnNames.ToArray(), Print.Rows);
        }

        private void Bind(string[] newColumnNames, List<Row> rows)
        {
            var data = new DataTable();

            for (int i = 0; i < newColumnNames.Length; i++)
            {
                string colName = string.IsNullOrWhiteSpace(newColumnNames[i]) ? $"Col{i + 1}" : newColumnNames[i];
                if (data.Columns.Contains(colName))
                {
                    colName = $"{colName}_{i + 1}";
                }
                data.Columns.Add(colName);
            }

            if (rows != null)
            {
                foreach (var row in rows)
                {
                    data.Rows.Add(row.Columns.Select(c => (object)c).ToArray());
                }
            }

            dataGrid.ItemsSource = data.DefaultView;
        }

        private void CopyTable_Click(object sender, RoutedEventArgs e)
        {
            if (Print == null) return;
            var sb = new StringBuilder();
            sb.AppendLine(string.Join("\t", Print.ColumnNames));
            foreach (var row in Print.Rows)
            {
                sb.AppendLine(string.Join("\t", row.Columns.Select(c => c.ToString("G12", CultureInfo.InvariantCulture))));
            }
            Clipboard.SetText(sb.ToString());
        }

        private void ExportCsv_Click(object sender, RoutedEventArgs e)
        {
            var window = new CsvExport(Print);
            window.ShowDialog();
        }
    }
}
