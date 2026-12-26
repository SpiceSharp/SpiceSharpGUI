using SpiceSharpGUI.Windows.Common;
using SpiceSharpGUI.Windows.Logic;
using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Threading;

namespace SpiceSharpGUI.Windows.ViewModels
{
    public class NetlistWindowViewModel : ViewModelBase, IContent
    {
        private readonly Action<string> _notifyStatus;
        private readonly Func<string> _getWorkingDirectory;

        public Dispatcher Dispatcher { get; }
        public ObservableCollection<IContent> Windows { get; }
        public ObservableCollection<DiagnosticItem> Diagnostics { get; } = new ObservableCollection<DiagnosticItem>();
        public ObservableCollection<OutlineGroup> OutlineGroups { get; } = new ObservableCollection<OutlineGroup>();

        public int MaxParallelismLimit { get; } = Math.Max(12, Environment.ProcessorCount);

        public NetlistWindowViewModel(
            string path,
            Dispatcher dispatcher,
            ObservableCollection<IContent> windows,
            Action<string> notifyStatus = null,
            Func<string> getWorkingDirectory = null)
        {
            Windows = windows;
            Dispatcher = dispatcher;
            _notifyStatus = notifyStatus;
            _getWorkingDirectory = getWorkingDirectory;

            _path = path;
            UpdateTitle();

            CloseCommand = new Command(CloseWindow);
            RunSimulation = new Command(Run, obj => !string.IsNullOrWhiteSpace(Netlist));
            ParseCommand = new Command(Parse, obj => !string.IsNullOrWhiteSpace(Netlist));
            ValidateCommand = new Command(Validate, obj => !string.IsNullOrWhiteSpace(Netlist));
            ClearDiagnosticsCommand = new Command(_ => ClearDiagnostics());
        }

        private int? _randomSeed;
        public int? RandomSeed
        {
            get => _randomSeed;
            set => SetProperty(ref _randomSeed, value);
        }

        private bool _dirty;
        public bool Dirty
        {
            get => _dirty;
            set
            {
                if (SetProperty(ref _dirty, value))
                {
                    UpdateTitle();
                }
            }
        }

        private int _maxDegreeOfParallelism = Math.Min(4, Math.Max(1, Environment.ProcessorCount));
        public int MaxDegreeOfParallelism
        {
            get => _maxDegreeOfParallelism;
            set => SetProperty(ref _maxDegreeOfParallelism, Math.Max(1, value));
        }

        private string _netlist;
        public string Netlist
        {
            get => _netlist;
            set
            {
                if (value != _netlist)
                {
                    bool wasInitialized = _netlist != null;
                    _netlist = value;
                    RaisePropertyChanged(nameof(Netlist));

                    if (wasInitialized)
                    {
                        Dirty = true;
                    }

                    RunSimulation.RaiseCanExecuteChanged();
                    ParseCommand.RaiseCanExecuteChanged();
                    ValidateCommand.RaiseCanExecuteChanged();
                }
            }
        }

        public void LoadInitialNetlist(string content, bool markDirty = false)
        {
            _netlist = content ?? string.Empty;
            RaisePropertyChanged(nameof(Netlist));
            Dirty = markDirty;
            RefreshOutline();
            RunSimulation.RaiseCanExecuteChanged();
            ParseCommand.RaiseCanExecuteChanged();
            ValidateCommand.RaiseCanExecuteChanged();
        }

        public void RefreshOutline()
        {
            var groups = NetlistOutlineParser.Parse(Netlist, HasTitle);
            OutlineGroups.Clear();
            foreach (var g in groups)
            {
                OutlineGroups.Add(g);
            }
        }

        private string _title;
        public string Title
        {
            get => _title;
            set => SetProperty(ref _title, value);
        }

        private bool _hasTitle = true;
        public bool HasTitle
        {
            get => _hasTitle;
            set
            {
                if (SetProperty(ref _hasTitle, value))
                {
                    RefreshOutline();
                }
            }
        }

        private bool _showOutline = true;
        public bool ShowOutline
        {
            get => _showOutline;
            set => SetProperty(ref _showOutline, value);
        }

        private int _selectedCompatibility;
        public int SelectedCompatibility
        {
            get => _selectedCompatibility;
            set => SetProperty(ref _selectedCompatibility, value);
        }

        private int _selectedEncoding = 1; // Default to UTF-8
        public int SelectedEncoding
        {
            get => _selectedEncoding;
            set => SetProperty(ref _selectedEncoding, value);
        }

        private string _path;
        public string Path
        {
            get => _path;
            set
            {
                if (SetProperty(ref _path, value))
                {
                    UpdateTitle();
                }
            }
        }

        private string _validationSummary;
        public string ValidationSummary
        {
            get => _validationSummary;
            set => SetProperty(ref _validationSummary, value);
        }

        private bool _isDiagnosticsVisible;
        public bool IsDiagnosticsVisible
        {
            get => _isDiagnosticsVisible;
            set => SetProperty(ref _isDiagnosticsVisible, value);
        }

        private bool _hasValidationErrors;
        public bool HasValidationErrors
        {
            get => _hasValidationErrors;
            set => SetProperty(ref _hasValidationErrors, value);
        }

        private string _caretPositionText = "Ln 1, Col 1";
        public string CaretPositionText
        {
            get => _caretPositionText;
            set => SetProperty(ref _caretPositionText, value);
        }

        public event EventHandler Closing;
        public event EventHandler<DiagnosticItem> NavigateToDiagnosticRequested;
        public event EventHandler<int> NavigateToLineRequested;

        public Command CloseCommand { get; }
        public Command ParseCommand { get; }
        public Command ValidateCommand { get; }
        public Command RunSimulation { get; }
        public Command ClearDiagnosticsCommand { get; }

        public bool IsResizable { get; set; } = true;

        public bool CanClose
        {
            get
            {
                if (!Dirty)
                {
                    return true;
                }

                var name = !string.IsNullOrEmpty(Path) ? System.IO.Path.GetFileName(Path) : "unsaved netlist";
                var result = MessageBox.Show(
                    $"'{name}' has unsaved changes. Do you want to close it without saving?",
                    "SpiceSharpGUI",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                return result == MessageBoxResult.Yes;
            }
        }

        public void RequestNavigateToDiagnostic(DiagnosticItem item)
        {
            if (item != null && item.Line > 0)
            {
                NavigateToDiagnosticRequested?.Invoke(this, item);
            }
        }

        public void RequestNavigateToLine(int lineNumber)
        {
            if (lineNumber > 0)
            {
                NavigateToLineRequested?.Invoke(this, lineNumber);
            }
        }

        public string GetEffectiveWorkingDirectory()
        {
            return SpiceHelper.ResolveWorkingDirectory(Path, _getWorkingDirectory?.Invoke());
        }

        private void UpdateTitle()
        {
            string displayName = !string.IsNullOrEmpty(Path) ? System.IO.Path.GetFileName(Path) : "Untitled.cir";
            Title = Dirty ? $"* {displayName}" : displayName;
        }

        private void CloseWindow(object p)
        {
            if (CanClose)
            {
                Closing?.Invoke(this, EventArgs.Empty);
            }
        }

        private void ClearDiagnostics()
        {
            Diagnostics.Clear();
            ValidationSummary = string.Empty;
            HasValidationErrors = false;
            IsDiagnosticsVisible = false;
        }

        public NetlistAnalysisResult RunParseInternal(bool validateCircuit)
        {
            Diagnostics.Clear();

            try
            {
                var result = SpiceHelper.ParseAndRead(
                    Netlist,
                    RandomSeed,
                    HasTitle,
                    MainWindowViewModel.GetEncoding(SelectedEncoding),
                    MainWindowViewModel.GetCompatibility(SelectedCompatibility),
                    GetEffectiveWorkingDirectory(),
                    validateCircuit);

                foreach (var diag in result.Diagnostics)
                {
                    Diagnostics.Add(diag);
                }

                HasValidationErrors = result.HasErrors;
                IsDiagnosticsVisible = Diagnostics.Count > 0;

                string action = validateCircuit ? "Validation" : "Parse";
                int entityCount = result.Model?.Circuit?.Count ?? 0;
                int simCount = result.Model?.Simulations?.Count ?? 0;

                if (result.HasErrors)
                {
                    ValidationSummary = $"{action} failed: {result.ErrorCount} error(s), {result.WarningCount} warning(s).";
                }
                else if (result.HasWarnings)
                {
                    ValidationSummary = $"{action} succeeded with {result.WarningCount} warning(s) — {entityCount} circuit entities, {simCount} simulation(s).";
                }
                else
                {
                    ValidationSummary = $"{action} succeeded — {entityCount} circuit entities, {simCount} simulation(s).";
                }

                _notifyStatus?.Invoke(ValidationSummary);
                return result;
            }
            catch (Exception ex)
            {
                var errorItem = new DiagnosticItem
                {
                    Severity = DiagnosticSeverity.Error,
                    Source = validateCircuit ? "Validate" : "Parse",
                    Message = ex.Message
                };
                Diagnostics.Add(errorItem);
                HasValidationErrors = true;
                IsDiagnosticsVisible = true;
                ValidationSummary = $"Error: {ex.Message}";
                _notifyStatus?.Invoke(ValidationSummary);
                return null;
            }
        }

        private void Parse(object obj)
        {
            RunParseInternal(validateCircuit: false);
        }

        private void Validate(object obj)
        {
            RunParseInternal(validateCircuit: true);
        }

        private void Run(object obj)
        {
            var resultWindow = new NetlistResultWindowViewModel(Dispatcher, _notifyStatus);
            string baseName = !string.IsNullOrEmpty(Path) ? System.IO.Path.GetFileName(Path) : "Untitled.cir";
            resultWindow.Title = "Results - " + baseName;
            resultWindow.Netlist = Netlist;
            resultWindow.RandomSeed = RandomSeed;
            resultWindow.HasTitle = HasTitle;
            resultWindow.NetlistPath = Path;
            resultWindow.WorkingDirectory = GetEffectiveWorkingDirectory();
            resultWindow.Encoding = MainWindowViewModel.GetEncoding(SelectedEncoding);
            resultWindow.CompatibilityOptions = MainWindowViewModel.GetCompatibility(SelectedCompatibility);
            resultWindow.MaxDegreeOfParallelism = Math.Max(1, MaxDegreeOfParallelism);
            resultWindow.Run();
            Windows?.Add(resultWindow);
        }
    }
}
