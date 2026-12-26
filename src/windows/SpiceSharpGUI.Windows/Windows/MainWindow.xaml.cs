using Hammer.MDIContainer.Control;
using SpiceSharpGUI.Windows.ViewModels;
using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Input;

namespace SpiceSharpGUI.Windows.Windows
{
    /// <summary>
    /// MainWindow.
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly MainWindowViewModel _viewModel;
        private int _cascadeOffsetIndex;

        public MainWindow() : this(null)
        {
        }

        public MainWindow(string[] startupArgs)
        {
            InitializeComponent();

            _viewModel = new MainWindowViewModel(Dispatcher);
            DataContext = _viewModel;

            MdiContainer.NewWindow += Container_NewWindow;
            KeyDown += MainWindow_KeyDown;

            Loaded += (s, e) =>
            {
                if (startupArgs != null && startupArgs.Length > 0)
                {
                    foreach (var arg in startupArgs)
                    {
                        if (!string.IsNullOrWhiteSpace(arg) && File.Exists(arg))
                        {
                            _viewModel.OpenFile(arg);
                        }
                    }
                }
            };
        }

        private void MainWindow_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == Key.F1)
            {
                QuickReference_Click(sender, e);
                e.Handled = true;
            }
            else if (e.Key == Key.C && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
            {
                Calculators_Click(sender, e);
                e.Handled = true;
            }
        }

        private void Container_NewWindow(object sender, EventArgs e)
        {
            var args = (MdiContainer.NewWindowEventArgs)e;
            double containerWidth = MdiContainer.ActualWidth > 100 ? MdiContainer.ActualWidth : 1120;
            double containerHeight = MdiContainer.ActualHeight > 100 ? MdiContainer.ActualHeight : 650;

            double width = Math.Min(860, Math.Max(520, containerWidth - 60));
            double height = Math.Min(580, Math.Max(380, containerHeight - 60));

            int step = (_cascadeOffsetIndex++ % 7) * 28;
            double left = Math.Min(step + 12, Math.Max(0, containerWidth - width));
            double top = Math.Min(step + 12, Math.Max(0, containerHeight - height));

            args.Window.Width = width;
            args.Window.Height = height;
            args.Window.Position(left, top);
        }

        private void MainWindow_DragOver(object sender, System.Windows.DragEventArgs e)
        {
            if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
            {
                e.Effects = System.Windows.DragDropEffects.Copy;
            }
            else
            {
                e.Effects = System.Windows.DragDropEffects.None;
            }
            e.Handled = true;
        }

        private void MainWindow_Drop(object sender, System.Windows.DragEventArgs e)
        {
            if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
            {
                var files = e.Data.GetData(System.Windows.DataFormats.FileDrop) as string[];
                if (files != null)
                {
                    foreach (var file in files.Where(File.Exists))
                    {
                        _viewModel.OpenFile(file);
                    }
                }
            }
        }

        private void MainWindow_Closing(object sender, CancelEventArgs e)
        {
            if (!_viewModel.CanCloseApplication())
            {
                e.Cancel = true;
                return;
            }

            foreach (var res in _viewModel.Windows.OfType<NetlistResultWindowViewModel>())
            {
                res.Cancel();
            }
        }

        private void About_Click(object sender, RoutedEventArgs e)
        {
            var about = new AboutWindow();
            about.ShowDialog();
        }

        private void QuickReference_Click(object sender, RoutedEventArgs e)
        {
            var reference = new SpiceReferenceWindow();
            reference.ShowDialog();
        }

        private void Calculators_Click(object sender, RoutedEventArgs e)
        {
            var calc = new CalculatorsWindow((title, netlist) => _viewModel.OpenGeneratedNetlist(title, netlist));
            calc.ShowDialog();
        }

        private void SetWorkingDirectory_Click(object sender, RoutedEventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.SelectedPath = _viewModel.WorkingDirectory;
                if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    _viewModel.SetWorkingDirectory(dialog.SelectedPath);
                }
            }
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Cascade_Click(object sender, RoutedEventArgs e)
        {
            var windows = MdiContainer.Windows.ToList();
            if (windows.Count == 0)
            {
                return;
            }

            double containerWidth = Math.Max(400, MdiContainer.ActualWidth);
            double containerHeight = Math.Max(300, MdiContainer.ActualHeight);
            double winWidth = Math.Max(460, containerWidth * 0.74);
            double winHeight = Math.Max(340, containerHeight * 0.76);

            for (int i = 0; i < windows.Count; i++)
            {
                var w = windows[i];
                w.WindowState = WindowState.Normal;
                w.Width = winWidth;
                w.Height = winHeight;
                double offset = (i % 8) * 28;
                w.Position(offset, offset);
            }
        }

        private void TileVertically_Click(object sender, RoutedEventArgs e)
        {
            var windows = MdiContainer.Windows.ToList();
            if (windows.Count == 0)
            {
                return;
            }

            double totalHeight = MdiContainer.ActualHeight;
            double totalWidth = MdiContainer.ActualWidth;
            if (totalHeight <= 0 || totalWidth <= 0)
            {
                return;
            }

            double h = 0;
            double eachHeight = totalHeight / windows.Count;

            foreach (var window in windows)
            {
                window.WindowState = WindowState.Normal;
                window.Height = eachHeight;
                window.Width = totalWidth;
                window.Position(0, h);
                h += eachHeight;
            }
        }

        private void TileHorizontally_Click(object sender, RoutedEventArgs e)
        {
            var windows = MdiContainer.Windows.ToList();
            if (windows.Count == 0)
            {
                return;
            }

            double totalHeight = MdiContainer.ActualHeight;
            double totalWidth = MdiContainer.ActualWidth;
            if (totalHeight <= 0 || totalWidth <= 0)
            {
                return;
            }

            double w = 0;
            double eachWidth = totalWidth / windows.Count;

            foreach (var window in windows)
            {
                window.WindowState = WindowState.Normal;
                window.Width = eachWidth;
                window.Height = totalHeight;
                window.Position(w, 0);
                w += eachWidth;
            }
        }
    }
}
