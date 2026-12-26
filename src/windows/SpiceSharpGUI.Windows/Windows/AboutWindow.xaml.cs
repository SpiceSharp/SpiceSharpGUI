using System.Reflection;
using System.Windows;

namespace SpiceSharpGUI.Windows.Windows
{
    public partial class AboutWindow : Window
    {
        public AboutWindow()
        {
            InitializeComponent();
            var mainWindow = Application.Current?.MainWindow;
            if (mainWindow != null && mainWindow.IsLoaded && mainWindow != this)
            {
                Owner = mainWindow;
            }

            var appVersion = Assembly.GetExecutingAssembly().GetName().Version;
            var spiceVersion = typeof(SpiceSharp.Circuit).Assembly.GetName().Version;
            var parserVersion = typeof(SpiceSharpParser.SpiceNetlistParser).Assembly.GetName().Version;
            var oxyVersion = typeof(OxyPlot.PlotModel).Assembly.GetName().Version;

            txtVersion.Text = $"Version {appVersion}  •  Copyright © SpiceSharp";
            txtLibraries.Text =
                $"• SpiceSharp:           {spiceVersion}\n" +
                $"• SpiceSharpParser:     {parserVersion}\n" +
                $"• OxyPlot:              {oxyVersion}\n" +
                $"• AvalonEdit:           {typeof(ICSharpCode.AvalonEdit.TextEditor).Assembly.GetName().Version}\n" +
                $"• Hammer.MdiContainer";
        }
    }
}
