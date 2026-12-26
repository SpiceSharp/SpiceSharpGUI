using Microsoft.Win32;
using SpiceSharpGUI.Windows.Common;
using SpiceSharpGUI.Windows.Logic;
using SpiceSharpParser;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Threading;

namespace SpiceSharpGUI.Windows.ViewModels
{
    public class MainWindowViewModel : ViewModelBase
    {
        public ObservableCollection<IContent> Windows { get; } = new ObservableCollection<IContent>();
        public ObservableCollection<string> RecentFiles { get; } = new ObservableCollection<string>();
        public IReadOnlyList<ExampleCircuit> Examples => ExampleCircuits.All;

        public Command NewNetlistCommand { get; }
        public Command OpenNetlistCommand { get; }
        public Command OpenRecentCommand { get; }
        public Command ClearRecentFilesCommand { get; }
        public Command OpenExampleCommand { get; }
        public Command DuplicateNetlistCommand { get; }
        public Command SaveNetlistCommand { get; }
        public Command SaveAsNetlistCommand { get; }
        public Command RunSimulationCommand { get; }
        public Command ParseNetlistCommand { get; }
        public Command ValidateNetlistCommand { get; }
        public Command ToggleThemeCommand { get; }
        public Command CloseActiveWindowCommand { get; }
        public Command CloseAllWindowsCommand { get; }

        private IContent _selectedWindow;
        public IContent SelectedWindow
        {
            get => _selectedWindow;
            set
            {
                if (SetProperty(ref _selectedWindow, value))
                {
                    RaiseCommandStates();
                }
            }
        }

        private string _workingDirectory;
        public string WorkingDirectory
        {
            get => _workingDirectory;
            set
            {
                if (SetProperty(ref _workingDirectory, value))
                {
                    RaisePropertyChanged(nameof(WorkingDirectoryDisplay));
                }
            }
        }

        public string WorkingDirectoryDisplay => $"Working directory: {WorkingDirectory}";

        private string _statusMessage = "Ready";
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public string ThemeToggleLabel => ThemeManager.CurrentTheme == AppTheme.Dark ? "☀ Light" : "🌙 Dark";

        public bool HasRecentFiles => RecentFiles.Count > 0;

        public Dispatcher Dispatcher { get; }

        public MainWindowViewModel(Dispatcher dispatcher)
        {
            Dispatcher = dispatcher;
            WorkingDirectory = Directory.GetCurrentDirectory();

            NewNetlistCommand = new Command(_ => NewNetlist());
            OpenNetlistCommand = new Command(_ => OpenNetlist());
            OpenRecentCommand = new Command(p => OpenFile(p as string), p => !string.IsNullOrWhiteSpace(p as string));
            ClearRecentFilesCommand = new Command(_ => ClearRecentFiles(), _ => RecentFiles.Count > 0);
            OpenExampleCommand = new Command(p => OpenExample(p as ExampleCircuit), p => p is ExampleCircuit);
            DuplicateNetlistCommand = new Command(_ => DuplicateActiveNetlist(), _ => SelectedWindow is NetlistWindowViewModel);
            SaveNetlistCommand = new Command(_ => SaveActiveNetlist(forceSaveAs: false), _ => SelectedWindow is NetlistWindowViewModel);
            SaveAsNetlistCommand = new Command(_ => SaveActiveNetlist(forceSaveAs: true), _ => SelectedWindow is NetlistWindowViewModel);
            RunSimulationCommand = new Command(_ => RunActiveSimulation(), _ => SelectedWindow is NetlistWindowViewModel n && !string.IsNullOrWhiteSpace(n.Netlist));
            ParseNetlistCommand = new Command(_ => ParseActiveNetlist(), _ => SelectedWindow is NetlistWindowViewModel n && !string.IsNullOrWhiteSpace(n.Netlist));
            ValidateNetlistCommand = new Command(_ => ValidateActiveNetlist(), _ => SelectedWindow is NetlistWindowViewModel n && !string.IsNullOrWhiteSpace(n.Netlist));
            ToggleThemeCommand = new Command(_ => ToggleTheme());
            CloseActiveWindowCommand = new Command(_ => CloseActiveWindow(), _ => SelectedWindow != null);
            CloseAllWindowsCommand = new Command(_ => CloseAllWindows(), _ => Windows.Count > 0);

            ThemeManager.ThemeChanged += (s, theme) => RaisePropertyChanged(nameof(ThemeToggleLabel));

            LoadRecentFiles();
        }

        public void ToggleTheme()
        {
            ThemeManager.ToggleTheme();
            NotifyStatus($"Switched to {ThemeManager.CurrentTheme} theme");
        }

        public void SetWorkingDirectory(string path)
        {
            if (!string.IsNullOrWhiteSpace(path) && Directory.Exists(path))
            {
                Directory.SetCurrentDirectory(path);
                WorkingDirectory = path;
                NotifyStatus($"Working directory changed to {path}");
            }
        }

        public void NotifyStatus(string message)
        {
            if (Dispatcher == null || Dispatcher.CheckAccess())
            {
                StatusMessage = message;
            }
            else
            {
                Dispatcher.Invoke(() => StatusMessage = message);
            }
        }

        public void OpenFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                return;
            }

            if (!File.Exists(filePath))
            {
                MessageBox.Show($"File not found:\n{filePath}", "SpiceSharpGUI", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var existing = Windows.OfType<NetlistWindowViewModel>()
                .FirstOrDefault(w => string.Equals(w.Path, filePath, StringComparison.OrdinalIgnoreCase));
            if (existing != null)
            {
                SelectedWindow = existing;
                NotifyStatus($"Switched to {Path.GetFileName(filePath)}");
                return;
            }

            try
            {
                var content = File.ReadAllText(filePath);
                var directoryName = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrWhiteSpace(directoryName) && Directory.Exists(directoryName))
                {
                    Directory.SetCurrentDirectory(directoryName);
                    WorkingDirectory = directoryName;
                }

                var item = CreateNetlistWindow(filePath);
                item.LoadInitialNetlist(content, markDirty: false);
                Windows.Add(item);
                SelectedWindow = item;

                AddRecentFile(filePath);
                NotifyStatus($"Opened {Path.GetFileName(filePath)}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not open file:\n{ex.Message}", "SpiceSharpGUI", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void OpenExample(ExampleCircuit example)
        {
            if (example == null)
            {
                return;
            }

            OpenGeneratedNetlist($"Example: {example.Name}", example.Netlist);
        }

        public NetlistWindowViewModel OpenGeneratedNetlist(string title, string netlistContent)
        {
            var item = CreateNetlistWindow(null);
            item.LoadInitialNetlist(netlistContent ?? string.Empty, markDirty: false);
            item.Title = title;
            Windows.Add(item);
            SelectedWindow = item;
            NotifyStatus($"Opened {title}");
            return item;
        }

        private void DuplicateActiveNetlist()
        {
            if (SelectedWindow is NetlistWindowViewModel source)
            {
                var clone = CreateNetlistWindow(null);
                clone.SelectedCompatibility = source.SelectedCompatibility;
                clone.SelectedEncoding = source.SelectedEncoding;
                clone.HasTitle = source.HasTitle;
                clone.RandomSeed = source.RandomSeed;
                clone.MaxDegreeOfParallelism = source.MaxDegreeOfParallelism;
                clone.LoadInitialNetlist(source.Netlist, markDirty: true);
                clone.Title = "* Copy of " + source.Title.TrimStart('*', ' ');
                Windows.Add(clone);
                SelectedWindow = clone;
                NotifyStatus("Duplicated active netlist");
            }
        }

        public bool CanCloseApplication()
        {
            var dirtyWindows = Windows.OfType<NetlistWindowViewModel>().Where(w => w.Dirty).ToList();
            if (dirtyWindows.Count == 0)
            {
                return true;
            }

            var message = dirtyWindows.Count == 1
                ? $"'{dirtyWindows[0].Title.TrimStart('*', ' ')}' has unsaved changes. Exit without saving?"
                : $"{dirtyWindows.Count} netlists have unsaved changes. Exit without saving?";

            var result = MessageBox.Show(message, "SpiceSharpGUI", MessageBoxButton.YesNo, MessageBoxImage.Question);
            return result == MessageBoxResult.Yes;
        }

        public NetlistWindowViewModel NewNetlist()
        {
            var item = CreateNetlistWindow(null);
            item.LoadInitialNetlist("* New SPICE Netlist\r\n\r\n.end\r\n", markDirty: false);
            Windows.Add(item);
            SelectedWindow = item;
            NotifyStatus("Created new netlist");
            return item;
        }

        private NetlistWindowViewModel CreateNetlistWindow(string path)
        {
            var item = new NetlistWindowViewModel(path, Dispatcher, Windows, NotifyStatus, () => WorkingDirectory);
            item.Closing += (s, e) => Windows.Remove(item);
            return item;
        }

        private void OpenNetlist()
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "SPICE files (*.cir;*.net;*.sp;*.spice;*.lib)|*.cir;*.net;*.sp;*.spice;*.lib|Circuit files (*.cir)|*.cir|Netlist files (*.net)|*.net|Netlist library (*.lib)|*.lib|All files (*.*)|*.*",
                Multiselect = true
            };

            if (openFileDialog.ShowDialog() == true)
            {
                foreach (var fileName in openFileDialog.FileNames)
                {
                    OpenFile(fileName);
                }
            }
        }

        private void SaveActiveNetlist(bool forceSaveAs)
        {
            if (SelectedWindow is NetlistWindowViewModel n)
            {
                SaveNetlist(n, forceSaveAs);
            }
        }

        public bool SaveNetlist(NetlistWindowViewModel n, bool forceSaveAs)
        {
            if (n == null)
            {
                return false;
            }

            string targetPath = n.Path;
            if (forceSaveAs || string.IsNullOrEmpty(targetPath))
            {
                var saveFileDialog = new SaveFileDialog
                {
                    Filter = "Circuit files (*.cir)|*.cir|Netlist files (*.net)|*.net|SPICE files (*.sp)|*.sp|All files (*.*)|*.*",
                    FileName = !string.IsNullOrEmpty(targetPath) ? Path.GetFileName(targetPath) : "circuit.cir"
                };

                if (saveFileDialog.ShowDialog() != true)
                {
                    return false;
                }

                targetPath = saveFileDialog.FileName;
            }

            try
            {
                File.WriteAllText(targetPath, n.Netlist ?? string.Empty);
                n.Path = targetPath;
                n.Dirty = false;
                AddRecentFile(targetPath);
                NotifyStatus($"Saved {Path.GetFileName(targetPath)}");
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not save file:\n{ex.Message}", "SpiceSharpGUI", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        private void RunActiveSimulation()
        {
            if (SelectedWindow is NetlistWindowViewModel n && n.RunSimulation.CanExecute(null))
            {
                n.RunSimulation.Execute(null);
            }
        }

        private void ParseActiveNetlist()
        {
            if (SelectedWindow is NetlistWindowViewModel n && n.ParseCommand.CanExecute(null))
            {
                n.ParseCommand.Execute(null);
            }
        }

        private void ValidateActiveNetlist()
        {
            if (SelectedWindow is NetlistWindowViewModel n && n.ValidateCommand.CanExecute(null))
            {
                n.ValidateCommand.Execute(null);
            }
        }

        private void CloseActiveWindow()
        {
            if (SelectedWindow != null && SelectedWindow.CanClose)
            {
                Windows.Remove(SelectedWindow);
                SelectedWindow = Windows.LastOrDefault();
            }
        }

        private void CloseAllWindows()
        {
            if (!CanCloseApplication())
            {
                return;
            }

            foreach (var res in Windows.OfType<NetlistResultWindowViewModel>())
            {
                res.Cancel();
            }

            Windows.Clear();
            SelectedWindow = null;
            NotifyStatus("Closed all windows");
        }

        private void LoadRecentFiles()
        {
            RecentFiles.Clear();
            foreach (var file in RecentFilesService.Load())
            {
                RecentFiles.Add(file);
            }
            RaisePropertyChanged(nameof(HasRecentFiles));
            ClearRecentFilesCommand.RaiseCanExecuteChanged();
        }

        private void AddRecentFile(string filePath)
        {
            var updated = RecentFilesService.Add(filePath);
            RecentFiles.Clear();
            foreach (var file in updated)
            {
                RecentFiles.Add(file);
            }
            RaisePropertyChanged(nameof(HasRecentFiles));
            ClearRecentFilesCommand.RaiseCanExecuteChanged();
        }

        private void ClearRecentFiles()
        {
            RecentFilesService.Clear();
            RecentFiles.Clear();
            RaisePropertyChanged(nameof(HasRecentFiles));
            ClearRecentFilesCommand.RaiseCanExecuteChanged();
            NotifyStatus("Cleared recent files");
        }

        private void RaiseCommandStates()
        {
            DuplicateNetlistCommand?.RaiseCanExecuteChanged();
            SaveNetlistCommand?.RaiseCanExecuteChanged();
            SaveAsNetlistCommand?.RaiseCanExecuteChanged();
            RunSimulationCommand?.RaiseCanExecuteChanged();
            ParseNetlistCommand?.RaiseCanExecuteChanged();
            ValidateNetlistCommand?.RaiseCanExecuteChanged();
            CloseActiveWindowCommand?.RaiseCanExecuteChanged();
            CloseAllWindowsCommand?.RaiseCanExecuteChanged();
        }

        public static Encoding GetEncoding(int selectedEncoding)
        {
            switch (selectedEncoding)
            {
                case 0:
                    return Encoding.Default;
                case 1:
                    return Encoding.UTF8;
                case 2:
                    return Encoding.Unicode;
                case 3:
                    return Encoding.BigEndianUnicode;
                case 4:
                    return Encoding.ASCII;
                default:
                    return Encoding.UTF8;
            }
        }

        public static CompatibilityOptions GetCompatibility(int selected)
        {
            switch (selected)
            {
                case 0:
                    return CompatibilityOptions.None;
                case 1:
                    return CompatibilityOptions.LTspice;
                case 2:
                    return CompatibilityOptions.PSpice;
                default:
                    return CompatibilityOptions.None;
            }
        }
    }
}
