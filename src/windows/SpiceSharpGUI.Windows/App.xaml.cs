using SpiceSharpGUI.Windows.Logic;
using SpiceSharpGUI.Windows.Windows;
using System.Windows;

namespace SpiceSharpGUI.Windows
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            ThemeManager.LoadSavedTheme();

            var mainWindow = new MainWindow(e.Args);
            MainWindow = mainWindow;
            mainWindow.Show();
        }
    }
}
