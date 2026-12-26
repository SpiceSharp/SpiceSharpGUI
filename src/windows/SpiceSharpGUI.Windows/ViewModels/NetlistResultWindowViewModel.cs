using SpiceSharp.Components;
using SpiceSharp.Simulations;
using SpiceSharpGUI.Windows.Common;
using SpiceSharpGUI.Windows.Controls;
using SpiceSharpGUI.Windows.Logic;
using SpiceSharpParser;
using SpiceSharpParser.Common;
using SpiceSharpParser.ModelReaders.Netlist.Spice;
using SpiceSharpParser.ModelReaders.Netlist.Spice.Readers.Controls.Exporters;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace SpiceSharpGUI.Windows.ViewModels
{
    public class TabItem
    {
        public string Header { get; set; }
        public UIElement Content { get; set; }
    }

    public class TabsViewModel : ViewModelBase
    {
        public ObservableCollection<TabItem> Items { get; } = new ObservableCollection<TabItem>();

        private TabItem _selected;
        public TabItem Selected
        {
            get => _selected;
            set => SetProperty(ref _selected, value);
        }
    }

    public class NetlistResultWindowViewModel : ViewModelBase, IContent
    {
        private readonly Action<string> _notifyStatus;
        private CancellationTokenSource _cancellationTokenSource;
        private readonly List<CircuitEntityViewModel> _allCircuitEntities = new List<CircuitEntityViewModel>();

        private TabsViewModel _plots = new TabsViewModel();
        private ObservableCollection<UIElement> _prints = new ObservableCollection<UIElement>();
        private ObservableCollection<MeasurementItemViewModel> _measurements = new ObservableCollection<MeasurementItemViewModel>();
        private ObservableCollection<FourierAnalysisItemViewModel> _fourierAnalyses = new ObservableCollection<FourierAnalysisItemViewModel>();
        private ObservableCollection<ExportDataViewModel> _exports = new ObservableCollection<ExportDataViewModel>();
        private ObservableCollection<CircuitEntityViewModel> _circuitEntities = new ObservableCollection<CircuitEntityViewModel>();
        private ObservableCollection<DiagnosticItem> _diagnostics = new ObservableCollection<DiagnosticItem>();
        private ObservableCollection<SimulationStatistics> _stats = new ObservableCollection<SimulationStatistics>();
        private ObservableCollection<SummarySimulationStatistics> _summaryStats = new ObservableCollection<SummarySimulationStatistics>();

        private string _status = "Ready";
        private string _logs = string.Empty;
        private bool _isRunning;
        private bool _plotsEnabled;
        private int _selectedTabIndex;
        private string _circuitFilter = string.Empty;
        private ExportDataViewModel _selectedExport;
        private FourierAnalysisItemViewModel _selectedFourier;

        public NetlistResultWindowViewModel(Dispatcher dispatcher, Action<string> notifyStatus = null)
        {
            Dispatcher = dispatcher;
            _notifyStatus = notifyStatus;
            CancelCommand = new Command(_ => Cancel(), _ => IsRunning);
            RerunCommand = new Command(_ => Run(), _ => !IsRunning);
        }

        public Dispatcher Dispatcher { get; }

        private string _title;
        public string Title
        {
            get => _title;
            set => SetProperty(ref _title, value);
        }

        public bool CanClose
        {
            get
            {
                if (IsRunning)
                {
                    Cancel();
                }
                return true;
            }
        }

        public bool IsResizable => true;

        public string Netlist { get; set; }
        public int MaxDegreeOfParallelism { get; set; } = 1;
        public int? RandomSeed { get; set; }
        public bool HasTitle { get; set; } = true;
        public string NetlistPath { get; set; }
        public string WorkingDirectory { get; set; }
        public Encoding Encoding { get; set; }
        public CompatibilityOptions CompatibilityOptions { get; set; }

        public Command CancelCommand { get; }
        public Command RerunCommand { get; }

        public TabsViewModel Plots
        {
            get => _plots;
            set => SetProperty(ref _plots, value);
        }

        public ObservableCollection<UIElement> Prints
        {
            get => _prints;
            set => SetProperty(ref _prints, value);
        }

        public ObservableCollection<MeasurementItemViewModel> Measurements
        {
            get => _measurements;
            set => SetProperty(ref _measurements, value);
        }

        public ObservableCollection<FourierAnalysisItemViewModel> FourierAnalyses
        {
            get => _fourierAnalyses;
            set => SetProperty(ref _fourierAnalyses, value);
        }

        public FourierAnalysisItemViewModel SelectedFourier
        {
            get => _selectedFourier;
            set => SetProperty(ref _selectedFourier, value);
        }

        public ObservableCollection<ExportDataViewModel> Exports
        {
            get => _exports;
            set => SetProperty(ref _exports, value);
        }

        public ExportDataViewModel SelectedExport
        {
            get => _selectedExport;
            set => SetProperty(ref _selectedExport, value);
        }

        public ObservableCollection<CircuitEntityViewModel> CircuitEntities
        {
            get => _circuitEntities;
            set => SetProperty(ref _circuitEntities, value);
        }

        public string CircuitFilter
        {
            get => _circuitFilter;
            set
            {
                if (SetProperty(ref _circuitFilter, value ?? string.Empty))
                {
                    ApplyCircuitFilter();
                }
            }
        }

        public ObservableCollection<DiagnosticItem> Diagnostics
        {
            get => _diagnostics;
            set => SetProperty(ref _diagnostics, value);
        }

        public ObservableCollection<SimulationStatistics> Stats
        {
            get => _stats;
            set => SetProperty(ref _stats, value);
        }

        public ObservableCollection<SummarySimulationStatistics> SummaryStats
        {
            get => _summaryStats;
            set => SetProperty(ref _summaryStats, value);
        }

        public string Status
        {
            get => _status;
            set => SetProperty(ref _status, value);
        }

        public bool IsRunning
        {
            get => _isRunning;
            private set
            {
                if (SetProperty(ref _isRunning, value))
                {
                    CancelCommand.RaiseCanExecuteChanged();
                    RerunCommand.RaiseCanExecuteChanged();
                }
            }
        }

        public bool PlotsEnabled
        {
            get => _plotsEnabled;
            set => SetProperty(ref _plotsEnabled, value);
        }

        public int SelectedTabIndex
        {
            get => _selectedTabIndex;
            set => SetProperty(ref _selectedTabIndex, value);
        }

        public string Logs
        {
            get => _logs;
            set => SetProperty(ref _logs, value);
        }

        public string PlotsTabHeader => Plots?.Items.Count > 0 ? $"Plots ({Plots.Items.Count})" : "Plots";
        public string PrintsTabHeader => Prints?.Count > 0 ? $"Prints ({Prints.Count})" : "Prints";
        public string MeasurementsTabHeader => Measurements?.Count > 0 ? $"Measurements ({Measurements.Count})" : "Measurements";
        public string FourierTabHeader => FourierAnalyses?.Count > 0 ? $"Fourier ({FourierAnalyses.Count})" : "Fourier";
        public string ExportsTabHeader => Exports?.Count > 0 ? $"Exports ({Exports.Count})" : "Exports";
        public string CircuitTabHeader => _allCircuitEntities.Count > 0 ? $"Circuit ({_allCircuitEntities.Count})" : "Circuit";
        public string LogsTabHeader => Diagnostics?.Count > 0 ? $"Logs & Diagnostics ({Diagnostics.Count})" : "Logs & Diagnostics";

        public Task Run()
        {
            _cancellationTokenSource?.Cancel();
            _cancellationTokenSource = new CancellationTokenSource();
            var token = _cancellationTokenSource.Token;

            return Task.Run(() => RunSimulations(token), token);
        }

        public void Cancel()
        {
            if (_cancellationTokenSource != null && !_cancellationTokenSource.IsCancellationRequested)
            {
                _cancellationTokenSource.Cancel();
                InvokeOnDispatcher(() => Status = "Status: Cancelling...");
            }
        }

        private void InvokeOnDispatcher(Action action)
        {
            if (Dispatcher == null || Dispatcher.CheckAccess())
            {
                action();
            }
            else
            {
                Dispatcher.Invoke(action);
            }
        }

        private void NotifyTabHeaders()
        {
            RaisePropertyChanged(nameof(PlotsTabHeader));
            RaisePropertyChanged(nameof(PrintsTabHeader));
            RaisePropertyChanged(nameof(MeasurementsTabHeader));
            RaisePropertyChanged(nameof(FourierTabHeader));
            RaisePropertyChanged(nameof(ExportsTabHeader));
            RaisePropertyChanged(nameof(CircuitTabHeader));
            RaisePropertyChanged(nameof(LogsTabHeader));
        }

        private void ApplyCircuitFilter()
        {
            CircuitEntities.Clear();
            var q = _circuitFilter.Trim();
            foreach (var entity in _allCircuitEntities)
            {
                if (string.IsNullOrEmpty(q) ||
                    (entity.Name != null && entity.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (entity.EntityType != null && entity.EntityType.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (entity.Nodes != null && entity.Nodes.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (entity.Model != null && entity.Model.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    CircuitEntities.Add(entity);
                }
            }
        }

        public void RunSimulations(CancellationToken cancellationToken = default)
        {
            var logBuilder = new StringBuilder();
            var totalWatch = Stopwatch.StartNew();

            void Log(string message)
            {
                logBuilder.AppendLine($"[{DateTime.Now:HH:mm:ss.fff}] {message}");
            }

            try
            {
                InvokeOnDispatcher(() =>
                {
                    IsRunning = true;
                    Status = "Status: Parsing and preparing simulations...";
                    PlotsEnabled = false;
                    Plots = new TabsViewModel();
                    Prints = new ObservableCollection<UIElement>();
                    Measurements = new ObservableCollection<MeasurementItemViewModel>();
                    FourierAnalyses = new ObservableCollection<FourierAnalysisItemViewModel>();
                    Exports = new ObservableCollection<ExportDataViewModel>();
                    CircuitEntities = new ObservableCollection<CircuitEntityViewModel>();
                    Diagnostics = new ObservableCollection<DiagnosticItem>();
                    Stats = new ObservableCollection<SimulationStatistics>();
                    SummaryStats = new ObservableCollection<SummarySimulationStatistics>();
                    _allCircuitEntities.Clear();
                    Logs = string.Empty;
                    NotifyTabHeaders();
                });

                var resolvedWorkingDir = SpiceHelper.ResolveWorkingDirectory(NetlistPath, WorkingDirectory);
                Log($"Working directory: {resolvedWorkingDir}");

                var analysis = SpiceHelper.ParseAndRead(
                    Netlist,
                    RandomSeed,
                    HasTitle,
                    Encoding,
                    CompatibilityOptions,
                    resolvedWorkingDir,
                    validateCircuit: true);

                foreach (var diag in analysis.Diagnostics)
                {
                    Log(diag.ToString());
                }

                InvokeOnDispatcher(() =>
                {
                    foreach (var diag in analysis.Diagnostics)
                    {
                        Diagnostics.Add(diag);
                    }
                    Logs = logBuilder.ToString();
                    NotifyTabHeaders();
                });

                var model = analysis.Model;
                if (model == null)
                {
                    Log("Simulation aborted: failed to read netlist model.");
                    InvokeOnDispatcher(() =>
                    {
                        Logs = logBuilder.ToString();
                        Status = "Status: Parse/read failed";
                        SelectedTabIndex = 1; // Logs tab
                    });
                    return;
                }

                // Populate circuit inspector
                PopulateCircuitEntities(model);

                Log($"Circuit entities: {model.Circuit?.Count ?? 0}");
                Log($"Simulations found: {model.Simulations.Count}");

                // Hook up .SAVE exports in memory (instead of silently scattering .RES files)
                var exportCollectors = AttachExportCollectors(model);

                cancellationToken.ThrowIfCancellationRequested();

                InvokeOnDispatcher(() => Status = $"Status: Running {model.Simulations.Count} simulation(s)...");

                int simulationNo = 0;
                int parallelism = Math.Max(1, MaxDegreeOfParallelism);
                var collectedStats = new ConcurrentBag<SimulationStatistics>();
                var simulationErrors = new ConcurrentBag<DiagnosticItem>();

                var simulationsWatch = Stopwatch.StartNew();
                if (model.Simulations.Count > 0)
                {
                    System.Threading.Tasks.Parallel.ForEach<ISimulationWithEvents>(
                        model.Simulations,
                        new ParallelOptions
                        {
                            MaxDegreeOfParallelism = parallelism,
                            CancellationToken = cancellationToken
                        },
                        simulation =>
                        {
                            int index = Interlocked.Increment(ref simulationNo);
                            try
                            {
                                var stat = ExecuteSingleSimulation(model, (Simulation)simulation, index, cancellationToken);
                                collectedStats.Add(stat);
                            }
                            catch (OperationCanceledException)
                            {
                                throw;
                            }
                            catch (Exception ex)
                            {
                                simulationErrors.Add(new DiagnosticItem
                                {
                                    Severity = DiagnosticSeverity.Error,
                                    Source = simulation.Name ?? $"Simulation #{index}",
                                    Message = ex.Message
                                });
                            }
                        });
                }
                simulationsWatch.Stop();

                foreach (var err in simulationErrors)
                {
                    Log(err.ToString());
                }

                // Sort statistics by SimulationNo
                var orderedStats = collectedStats.OrderBy(s => s.SimulationNo).ToList();
                var summary = new SummarySimulationStatistics
                {
                    SimulationCount = orderedStats.Count,
                    TotalSimulationsTime = simulationsWatch.ElapsedMilliseconds
                };
                foreach (var stat in orderedStats)
                {
                    summary.BehaviorCreationTime += stat.BehaviorCreationTime;
                    summary.SetupTime += stat.SetupTime;
                    summary.ValidationTime += stat.ValidationTime;
                    summary.ExecutionTime += stat.ExecutionTime;
                    summary.FinishTime += stat.FinishTime;
                }

                // Collect measurements
                var measurementItems = new List<MeasurementItemViewModel>();
                if (model.Measurements != null && model.Measurements.Count > 0)
                {
                    foreach (var kvp in model.Measurements.OrderBy(k => k.Key))
                    {
                        if (kvp.Value == null) continue;
                        foreach (var m in kvp.Value)
                        {
                            measurementItems.Add(new MeasurementItemViewModel
                            {
                                Simulation = m.SimulationName ?? kvp.Key,
                                Name = m.Name,
                                Type = m.MeasurementType,
                                Value = m.Value,
                                Success = m.Success
                            });
                        }
                    }
                    Log($"Measurements evaluated: {measurementItems.Count}");
                }

                // Collect Fourier analyses
                var fourierItems = new List<FourierAnalysisItemViewModel>();
                if (model.FourierAnalyses != null && model.FourierAnalyses.Count > 0)
                {
                    foreach (var f in model.FourierAnalyses)
                    {
                        fourierItems.Add(FourierAnalysisItemViewModel.FromResult(f));
                    }
                    Log($"Fourier analyses found: {fourierItems.Count}");
                }

                Log($"XY plots found: {model.XyPlots.Count}");
                if (model.MonteCarloResult != null && model.MonteCarloResult.Enabled)
                {
                    Log("Monte Carlo histogram enabled.");
                }
                Log($"Prints found: {model.Prints.Count}");
                Log($"Exports (.SAVE) found: {exportCollectors.Count}");
                Log($"Completed in {totalWatch.ElapsedMilliseconds} ms.");

                InvokeOnDispatcher(() =>
                {
                    foreach (var err in simulationErrors)
                    {
                        Diagnostics.Add(err);
                    }

                    foreach (var stat in orderedStats)
                    {
                        Stats.Add(stat);
                    }
                    SummaryStats.Add(summary);

                    foreach (var m in measurementItems)
                    {
                        Measurements.Add(m);
                    }

                    foreach (var f in fourierItems)
                    {
                        FourierAnalyses.Add(f);
                    }
                    SelectedFourier = FourierAnalyses.FirstOrDefault();

                    foreach (var exp in exportCollectors)
                    {
                        Exports.Add(exp);
                    }
                    SelectedExport = Exports.FirstOrDefault();

                    // Plots
                    if (model.XyPlots.Count > 0)
                    {
                        PlotsEnabled = true;
                        foreach (var plot in model.XyPlots)
                        {
                            Plots.Items.Add(new TabItem
                            {
                                Header = plot.Name,
                                Content = new XyPlotControl { Plot = plot }
                            });
                        }
                    }

                    if (model.MonteCarloResult != null && model.MonteCarloResult.Enabled)
                    {
                        PlotsEnabled = true;
                        var histControl = new HistogramPlotControl { Data = model.MonteCarloResult };
                        histControl.DataBind();
                        Plots.Items.Add(new TabItem
                        {
                            Header = "Monte Carlo",
                            Content = histControl
                        });
                    }

                    if (Plots.Items.Count > 0)
                    {
                        Plots.Selected = Plots.Items[0];
                    }

                    // Prints
                    foreach (var print in model.Prints)
                    {
                        var control = new PrintControl(print);
                        control.DataBind();
                        Prints.Add(control);
                    }

                    Logs = logBuilder.ToString();
                    NotifyTabHeaders();

                    bool hadErrors = Diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error);
                    Status = hadErrors
                        ? $"Status: Finished with errors ({totalWatch.ElapsedMilliseconds} ms)"
                        : $"Status: Finished ({totalWatch.ElapsedMilliseconds} ms)";

                    // Auto-select most informative tab:
                    // 0=Netlist, 1=Logs, 2=Plots, 3=Prints, 4=Measurements, 5=Fourier, 6=Exports, 7=Circuit, 8=Statistics
                    if (hadErrors && Plots.Items.Count == 0 && Prints.Count == 0 && Measurements.Count == 0)
                    {
                        SelectedTabIndex = 1;
                    }
                    else if (Plots.Items.Count > 0)
                    {
                        SelectedTabIndex = 2;
                    }
                    else if (Prints.Count > 0)
                    {
                        SelectedTabIndex = 3;
                    }
                    else if (Measurements.Count > 0)
                    {
                        SelectedTabIndex = 4;
                    }
                    else if (FourierAnalyses.Count > 0)
                    {
                        SelectedTabIndex = 5;
                    }
                    else if (Exports.Count > 0)
                    {
                        SelectedTabIndex = 6;
                    }
                    else
                    {
                        SelectedTabIndex = 1;
                    }

                    _notifyStatus?.Invoke($"{Title}: {Status}");
                });
            }
            catch (OperationCanceledException)
            {
                Log("Simulation cancelled by user.");
                InvokeOnDispatcher(() =>
                {
                    Logs = logBuilder.ToString();
                    Status = "Status: Cancelled";
                    NotifyTabHeaders();
                    _notifyStatus?.Invoke($"{Title}: Cancelled");
                });
            }
            catch (Exception ex)
            {
                Log($"Unhandled exception: {ex}");
                InvokeOnDispatcher(() =>
                {
                    Diagnostics.Add(new DiagnosticItem
                    {
                        Severity = DiagnosticSeverity.Error,
                        Source = "Runner",
                        Message = ex.Message
                    });
                    Logs = logBuilder.ToString();
                    Status = $"Status: Error - {ex.Message}";
                    SelectedTabIndex = 1;
                    NotifyTabHeaders();
                    _notifyStatus?.Invoke($"{Title}: Error");
                });
            }
            finally
            {
                totalWatch.Stop();
                InvokeOnDispatcher(() => IsRunning = false);
            }
        }

        private void PopulateCircuitEntities(SpiceSharpModel model)
        {
            var list = new List<CircuitEntityViewModel>();
            if (model.Circuit != null)
            {
                foreach (var entity in model.Circuit)
                {
                    string modelName = string.Empty;
                    string nodesText = string.Empty;

                    if (entity is IComponent component)
                    {
                        modelName = component.Model ?? string.Empty;
                        if (component.Nodes != null && component.Nodes.Count > 0)
                        {
                            nodesText = string.Join(", ", component.Nodes);
                        }
                    }

                    list.Add(new CircuitEntityViewModel
                    {
                        Name = entity.Name,
                        EntityType = entity.GetType().Name,
                        Model = modelName,
                        Nodes = nodesText,
                        Summary = entity.ToString()
                    });
                }
            }

            InvokeOnDispatcher(() =>
            {
                _allCircuitEntities.Clear();
                _allCircuitEntities.AddRange(list.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase));
                ApplyCircuitFilter();
            });
        }

        private List<ExportDataViewModel> AttachExportCollectors(SpiceSharpModel model)
        {
            var list = new List<ExportDataViewModel>();
            if (model.Exports == null || model.Exports.Count == 0)
            {
                return list;
            }

            foreach (var export in model.Exports)
            {
                string axisName = string.Empty;
                if (export.Simulation is Transient) axisName = "Time (s)";
                else if (export.Simulation is AC) axisName = "Frequency (Hz)";
                else if (export.Simulation is Noise) axisName = "Frequency (Hz)";
                else if (export.Simulation is DC) axisName = "Sweep";
                else if (export.Simulation is OP) axisName = "Operating Point";

                var vm = new ExportDataViewModel
                {
                    SimulationName = export.Simulation?.Name ?? "Simulation",
                    ExportName = export.Name ?? "Export",
                    QuantityUnit = export.QuantityUnit ?? string.Empty,
                    AxisName = axisName
                };
                list.Add(vm);

                var capturedExport = export;
                var capturedVm = vm;
                var syncLock = new object();

                capturedExport.Simulation.EventExportData += (sender, e) =>
                {
                    try
                    {
                        double val = capturedExport.Extract();
                        string xText = string.Empty;

                        if (capturedExport.Simulation is DC dc)
                        {
                            var sweeps = dc.GetCurrentSweepValue();
                            xText = sweeps != null && sweeps.Length > 0
                                ? string.Join(" / ", sweeps.Select(s => s.ToString("G10", CultureInfo.InvariantCulture)))
                                : string.Empty;
                        }
                        else if (capturedExport.Simulation is Transient t)
                        {
                            xText = t.Time.ToString("G12", CultureInfo.InvariantCulture);
                        }
                        else if (capturedExport.Simulation is AC ac)
                        {
                            xText = ac.Frequency.ToString("G12", CultureInfo.InvariantCulture);
                        }
                        else if (capturedExport.Simulation is Noise noise)
                        {
                            xText = noise.Frequency.ToString("G12", CultureInfo.InvariantCulture);
                        }
                        else if (capturedExport.Simulation is OP)
                        {
                            xText = "OP";
                        }

                        lock (syncLock)
                        {
                            capturedVm.Rows.Add(new ExportRowViewModel { AxisValue = xText, Value = val });
                        }
                    }
                    catch
                    {
                        // Ignore individual extraction errors during non-export phases
                    }
                };
            }

            return list;
        }

        private SimulationStatistics ExecuteSingleSimulation(
            SpiceSharpModel model,
            Simulation simulation,
            int index,
            CancellationToken cancellationToken)
        {
            var simulationStats = new SimulationStatistics
            {
                SimulationNo = index,
                SimulationName = simulation.Name
            };

            var codes = simulation.Run(model.Circuit, -1);

            if (simulation is ISimulationWithEvents sim)
            {
                codes = sim.InvokeEvents(codes);
            }

            foreach (var _ in codes)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            simulationStats.BehaviorCreationTime = simulation.Statistics.BehaviorCreationTime.ElapsedMilliseconds;
            simulationStats.ExecutionTime = simulation.Statistics.ExecutionTime.ElapsedMilliseconds;
            simulationStats.FinishTime = simulation.Statistics.FinishTime.ElapsedMilliseconds;
            simulationStats.SetupTime = simulation.Statistics.SetupTime.ElapsedMilliseconds;
            simulationStats.ValidationTime = simulation.Statistics.ValidationTime.ElapsedMilliseconds;

            return simulationStats;
        }
    }
}
