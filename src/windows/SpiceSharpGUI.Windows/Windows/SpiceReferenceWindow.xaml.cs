using System.Windows;

namespace SpiceSharpGUI.Windows.Windows
{
    public partial class SpiceReferenceWindow : Window
    {
        public SpiceReferenceWindow()
        {
            InitializeComponent();
            var mainWindow = Application.Current?.MainWindow;
            if (mainWindow != null && mainWindow.IsLoaded && mainWindow != this)
            {
                Owner = mainWindow;
            }
        }
    }
}
