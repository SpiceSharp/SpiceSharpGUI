using OxyPlot;
using OxyPlot.Annotations;
using OxyPlot.Axes;
using OxyPlot.Legends;
using OxyPlot.Series;
using OxyPlot.Wpf;
using SpiceSharpGUI.Windows.Common;
using SpiceSharpGUI.Windows.Logic;
using SpiceSharpParser.ModelReaders.Netlist.Spice.Readers.Controls.Plots;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Media;

namespace SpiceSharpGUI.Windows.ViewModels
{
    public class XyPlotViewModel : ViewModelBase
    {
        private readonly XyPlot _sourcePlot;
        private readonly List<OxyPlot.Series.Series> _oxySeries = new List<OxyPlot.Series.Series>();
        private bool _suppressInvalidate;

        private LineAnnotation _cursorALine;
        private LineAnnotation _cursorBLine;
        private PointAnnotation _cursorAPoint;
        private PointAnnotation _cursorBPoint;

        public XyPlotViewModel(XyPlot plot)
        {
            _sourcePlot = plot ?? throw new ArgumentNullException(nameof(plot));

            Series = new Series[plot.Series.Count];
            for (var i = 0; i < Series.Length; i++)
            {
                Series[i] = new Series
                {
                    Name = plot.Series[i].Name,
                    Selected = true,
                    PointCount = plot.Series[i].Points?.Count ?? 0
                };
            }

            FilteredSeries = new ObservableCollection<Series>(Series);

            XScaleLogEnabled = SpiceHelper.IsPlotXPositive(plot);
            YScaleLogEnabled = SpiceHelper.IsPlotPositive(plot);
            ShowGridlines = true;
            ShowLegend = plot.Series.Count <= 12;

            OxyPlotModel = CreateOxyPlotModel(plot);

            if (Series.Length > 0)
            {
                _selectedCursorSeriesIndex = 0;
                ComputeWaveformStatistics();
                UpdateCursorVisuals();
            }
        }

        public PlotModel OxyPlotModel { get; private set; }

        public bool XScaleLogEnabled { get; }
        public bool YScaleLogEnabled { get; }

        private bool _yScaleLog;
        public bool YScaleLog
        {
            get => _yScaleLog;
            set
            {
                if (SetProperty(ref _yScaleLog, value))
                {
                    CreateAxes(_sourcePlot, OxyPlotModel);
                    OxyPlotModel.InvalidatePlot(true);
                }
            }
        }

        private bool _xScaleLog;
        public bool XScaleLog
        {
            get => _xScaleLog;
            set
            {
                if (SetProperty(ref _xScaleLog, value))
                {
                    CreateAxes(_sourcePlot, OxyPlotModel);
                    UpdateCursorVisuals();
                    OxyPlotModel.InvalidatePlot(true);
                }
            }
        }

        private bool _showLegend;
        public bool ShowLegend
        {
            get => _showLegend;
            set
            {
                if (SetProperty(ref _showLegend, value) && OxyPlotModel != null)
                {
                    OxyPlotModel.IsLegendVisible = value;
                    OxyPlotModel.InvalidatePlot(false);
                }
            }
        }

        private bool _showGridlines = true;
        public bool ShowGridlines
        {
            get => _showGridlines;
            set
            {
                if (SetProperty(ref _showGridlines, value) && OxyPlotModel != null)
                {
                    ApplyGridlineStyle(OxyPlotModel);
                    OxyPlotModel.InvalidatePlot(false);
                }
            }
        }

        private bool _showMarkers;
        public bool ShowMarkers
        {
            get => _showMarkers;
            set
            {
                if (SetProperty(ref _showMarkers, value) && OxyPlotModel != null)
                {
                    foreach (var s in _oxySeries.OfType<LineSeries>())
                    {
                        s.MarkerType = value ? MarkerType.Circle : MarkerType.None;
                        s.MarkerSize = value ? 2.5 : 0;
                    }
                    OxyPlotModel.InvalidatePlot(false);
                }
            }
        }

        private bool _showCursors;
        public bool ShowCursors
        {
            get => _showCursors;
            set
            {
                if (SetProperty(ref _showCursors, value))
                {
                    UpdateCursorVisuals();
                }
            }
        }

        private int _selectedCursorSeriesIndex;
        public int SelectedCursorSeriesIndex
        {
            get => _selectedCursorSeriesIndex;
            set
            {
                if (SetProperty(ref _selectedCursorSeriesIndex, value))
                {
                    ComputeWaveformStatistics();
                    UpdateCursorVisuals();
                }
            }
        }

        private double _cursorAPosition = 250;
        public double CursorAPosition
        {
            get => _cursorAPosition;
            set
            {
                double clamped = Math.Max(0, Math.Min(1000, value));
                if (SetProperty(ref _cursorAPosition, clamped))
                {
                    UpdateCursorVisuals();
                }
            }
        }

        private double _cursorBPosition = 750;
        public double CursorBPosition
        {
            get => _cursorBPosition;
            set
            {
                double clamped = Math.Max(0, Math.Min(1000, value));
                if (SetProperty(ref _cursorBPosition, clamped))
                {
                    UpdateCursorVisuals();
                }
            }
        }

        // Cursor readouts
        private string _cursorAX = "-";
        public string CursorAX { get => _cursorAX; private set => SetProperty(ref _cursorAX, value); }

        private string _cursorAY = "-";
        public string CursorAY { get => _cursorAY; private set => SetProperty(ref _cursorAY, value); }

        private string _cursorBX = "-";
        public string CursorBX { get => _cursorBX; private set => SetProperty(ref _cursorBX, value); }

        private string _cursorBY = "-";
        public string CursorBY { get => _cursorBY; private set => SetProperty(ref _cursorBY, value); }

        private string _deltaX = "-";
        public string DeltaX { get => _deltaX; private set => SetProperty(ref _deltaX, value); }

        private string _deltaY = "-";
        public string DeltaY { get => _deltaY; private set => SetProperty(ref _deltaY, value); }

        private string _invDeltaX = "-";
        public string InvDeltaX { get => _invDeltaX; private set => SetProperty(ref _invDeltaX, value); }

        private string _slope = "-";
        public string Slope { get => _slope; private set => SetProperty(ref _slope, value); }

        // Waveform statistics for active cursor trace
        private string _statMin = "-";
        public string StatMin { get => _statMin; private set => SetProperty(ref _statMin, value); }

        private string _statMax = "-";
        public string StatMax { get => _statMax; private set => SetProperty(ref _statMax, value); }

        private string _statPeakToPeak = "-";
        public string StatPeakToPeak { get => _statPeakToPeak; private set => SetProperty(ref _statPeakToPeak, value); }

        private string _statMean = "-";
        public string StatMean { get => _statMean; private set => SetProperty(ref _statMean, value); }

        private string _statRms = "-";
        public string StatRms { get => _statRms; private set => SetProperty(ref _statRms, value); }

        private string _traceFilter = string.Empty;
        public string TraceFilter
        {
            get => _traceFilter;
            set
            {
                if (SetProperty(ref _traceFilter, value ?? string.Empty))
                {
                    ApplyTraceFilter();
                }
            }
        }

        public Series[] Series { get; }
        public ObservableCollection<Series> FilteredSeries { get; }

        public int Count => Series.Length;
        public string CountLabel => Count == 1 ? " Trace" : " Traces";

        public void SnapCursorsToMinMax()
        {
            var pts = GetActiveTracePoints();
            if (pts == null || pts.Count < 2) return;

            double minY = double.PositiveInfinity;
            double maxY = double.NegativeInfinity;
            double minX = pts[0].X;
            double maxX = pts[0].X;

            foreach (var pt in pts)
            {
                if (double.IsNaN(pt.Y) || double.IsInfinity(pt.Y)) continue;
                if (pt.Y < minY) { minY = pt.Y; minX = pt.X; }
                if (pt.Y > maxY) { maxY = pt.Y; maxX = pt.X; }
            }

            SetCursorAAtX(minX);
            SetCursorBAtX(maxX);
        }

        public void SetCursorAAtX(double x)
        {
            CursorAPosition = XToSliderPosition(x);
        }

        public void SetCursorBAtX(double x)
        {
            CursorBPosition = XToSliderPosition(x);
        }

        private List<SpiceSharpParser.ModelReaders.Netlist.Spice.Readers.Controls.Plots.Point> GetActiveTracePoints()
        {
            if (_sourcePlot.Series == null || _sourcePlot.Series.Count == 0)
            {
                return null;
            }

            int idx = Math.Max(0, Math.Min(_selectedCursorSeriesIndex, _sourcePlot.Series.Count - 1));
            return _sourcePlot.Series[idx]?.Points;
        }

        private double SliderPositionToX(double sliderPos)
        {
            var pts = GetActiveTracePoints();
            if (pts == null || pts.Count == 0) return 0;

            double xMin = pts[0].X;
            double xMax = pts[pts.Count - 1].X;
            if (xMax < xMin)
            {
                double t = xMin; xMin = xMax; xMax = t;
            }

            double frac = sliderPos / 1000.0;
            if (XScaleLog && XScaleLogEnabled && xMin > 0 && xMax > 0)
            {
                double logMin = Math.Log10(xMin);
                double logMax = Math.Log10(xMax);
                return Math.Pow(10, logMin + frac * (logMax - logMin));
            }

            return xMin + frac * (xMax - xMin);
        }

        private double XToSliderPosition(double x)
        {
            var pts = GetActiveTracePoints();
            if (pts == null || pts.Count < 2) return 0;

            double xMin = pts[0].X;
            double xMax = pts[pts.Count - 1].X;
            if (xMax < xMin)
            {
                double t = xMin; xMin = xMax; xMax = t;
            }

            if (Math.Abs(xMax - xMin) < 1e-30) return 0;

            double frac;
            if (XScaleLog && XScaleLogEnabled && xMin > 0 && xMax > 0 && x > 0)
            {
                frac = (Math.Log10(x) - Math.Log10(xMin)) / (Math.Log10(xMax) - Math.Log10(xMin));
            }
            else
            {
                frac = (x - xMin) / (xMax - xMin);
            }

            return Math.Max(0, Math.Min(1000, frac * 1000.0));
        }

        private static double InterpolateY(List<SpiceSharpParser.ModelReaders.Netlist.Spice.Readers.Controls.Plots.Point> pts, double x)
        {
            if (pts == null || pts.Count == 0) return double.NaN;
            if (pts.Count == 1) return pts[0].Y;

            // Handle ascending or descending X
            bool ascending = pts[pts.Count - 1].X >= pts[0].X;
            if (ascending)
            {
                if (x <= pts[0].X) return pts[0].Y;
                if (x >= pts[pts.Count - 1].X) return pts[pts.Count - 1].Y;

                int lo = 0, hi = pts.Count - 1;
                while (hi - lo > 1)
                {
                    int mid = (lo + hi) / 2;
                    if (pts[mid].X <= x) lo = mid;
                    else hi = mid;
                }

                double dx = pts[hi].X - pts[lo].X;
                if (Math.Abs(dx) < 1e-30) return pts[lo].Y;
                double t = (x - pts[lo].X) / dx;
                return pts[lo].Y + t * (pts[hi].Y - pts[lo].Y);
            }

            // Fallback linear scan for non-monotonic sweeps
            double bestDist = double.PositiveInfinity;
            double bestY = pts[0].Y;
            for (int i = 0; i < pts.Count; i++)
            {
                double d = Math.Abs(pts[i].X - x);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestY = pts[i].Y;
                }
            }
            return bestY;
        }

        private void ComputeWaveformStatistics()
        {
            var pts = GetActiveTracePoints();
            if (pts == null || pts.Count == 0)
            {
                StatMin = StatMax = StatPeakToPeak = StatMean = StatRms = "-";
                return;
            }

            double min = double.PositiveInfinity;
            double max = double.NegativeInfinity;
            int validCount = 0;
            double simpleSum = 0;
            double simpleSqSum = 0;

            for (int i = 0; i < pts.Count; i++)
            {
                double y = pts[i].Y;
                if (double.IsNaN(y) || double.IsInfinity(y)) continue;
                if (y < min) min = y;
                if (y > max) max = y;
                simpleSum += y;
                simpleSqSum += y * y;
                validCount++;
            }

            if (validCount == 0)
            {
                StatMin = StatMax = StatPeakToPeak = StatMean = StatRms = "-";
                return;
            }

            // Use trapezoidal integration over X when >= 2 points for accurate time-weighted mean & RMS
            double mean = simpleSum / validCount;
            double rms = Math.Sqrt(simpleSqSum / validCount);

            if (pts.Count >= 2)
            {
                double totalSpan = 0;
                double area = 0;
                double sqArea = 0;

                for (int i = 1; i < pts.Count; i++)
                {
                    double x0 = pts[i - 1].X, x1 = pts[i].X;
                    double y0 = pts[i - 1].Y, y1 = pts[i].Y;
                    if (double.IsNaN(y0) || double.IsNaN(y1) || double.IsInfinity(y0) || double.IsInfinity(y1))
                        continue;

                    double dx = Math.Abs(x1 - x0);
                    if (dx <= 0) continue;

                    totalSpan += dx;
                    area += 0.5 * (y0 + y1) * dx;
                    sqArea += 0.5 * (y0 * y0 + y1 * y1) * dx;
                }

                if (totalSpan > 0)
                {
                    mean = area / totalSpan;
                    rms = Math.Sqrt(Math.Max(0, sqArea / totalSpan));
                }
            }

            StatMin = PlotPalette.FormatEngineering(min);
            StatMax = PlotPalette.FormatEngineering(max);
            StatPeakToPeak = PlotPalette.FormatEngineering(max - min);
            StatMean = PlotPalette.FormatEngineering(mean);
            StatRms = PlotPalette.FormatEngineering(rms);
        }

        private void UpdateCursorVisuals()
        {
            if (OxyPlotModel == null) return;

            OxyPlotModel.Annotations.Clear();

            var pts = GetActiveTracePoints();
            if (!_showCursors || pts == null || pts.Count == 0)
            {
                OxyPlotModel.InvalidatePlot(false);
                return;
            }

            double xa = SliderPositionToX(_cursorAPosition);
            double xb = SliderPositionToX(_cursorBPosition);
            double ya = InterpolateY(pts, xa);
            double yb = InterpolateY(pts, xb);

            double dx = xb - xa;
            double dy = yb - ya;

            CursorAX = PlotPalette.FormatEngineering(xa);
            CursorAY = PlotPalette.FormatEngineering(ya);
            CursorBX = PlotPalette.FormatEngineering(xb);
            CursorBY = PlotPalette.FormatEngineering(yb);
            DeltaX = PlotPalette.FormatEngineering(dx);
            DeltaY = PlotPalette.FormatEngineering(dy);
            InvDeltaX = Math.Abs(dx) > 1e-30 ? PlotPalette.FormatEngineering(1.0 / Math.Abs(dx), "Hz") : "∞";
            Slope = Math.Abs(dx) > 1e-30 ? PlotPalette.FormatEngineering(dy / dx) : "∞";

            var colorA = OxyColor.FromRgb(0xDC, 0x26, 0x26);
            var colorB = OxyColor.FromRgb(0x25, 0x63, 0xEB);

            _cursorALine = new LineAnnotation
            {
                Type = LineAnnotationType.Vertical,
                X = xa,
                Color = colorA,
                LineStyle = LineStyle.Dash,
                StrokeThickness = 1.5,
                Text = "A",
                TextColor = colorA,
                TextVerticalAlignment = VerticalAlignment.Top,
                TextHorizontalAlignment = HorizontalAlignment.Left
            };

            _cursorBLine = new LineAnnotation
            {
                Type = LineAnnotationType.Vertical,
                X = xb,
                Color = colorB,
                LineStyle = LineStyle.Dash,
                StrokeThickness = 1.5,
                Text = "B",
                TextColor = colorB,
                TextVerticalAlignment = VerticalAlignment.Top,
                TextHorizontalAlignment = HorizontalAlignment.Left
            };

            OxyPlotModel.Annotations.Add(_cursorALine);
            OxyPlotModel.Annotations.Add(_cursorBLine);

            if (!double.IsNaN(ya) && !double.IsInfinity(ya))
            {
                _cursorAPoint = new PointAnnotation
                {
                    X = xa,
                    Y = ya,
                    Shape = MarkerType.Circle,
                    Size = 5,
                    Fill = colorA,
                    Stroke = OxyColors.White,
                    StrokeThickness = 1.5
                };
                OxyPlotModel.Annotations.Add(_cursorAPoint);
            }

            if (!double.IsNaN(yb) && !double.IsInfinity(yb))
            {
                _cursorBPoint = new PointAnnotation
                {
                    X = xb,
                    Y = yb,
                    Shape = MarkerType.Circle,
                    Size = 5,
                    Fill = colorB,
                    Stroke = OxyColors.White,
                    StrokeThickness = 1.5
                };
                OxyPlotModel.Annotations.Add(_cursorBPoint);
            }

            OxyPlotModel.InvalidatePlot(false);
        }

        public void SelectAll()
        {
            _suppressInvalidate = true;
            try
            {
                foreach (var item in FilteredSeries)
                {
                    item.Selected = true;
                }
            }
            finally
            {
                _suppressInvalidate = false;
                OxyPlotModel.InvalidatePlot(false);
            }
        }

        public void UnselectAll()
        {
            _suppressInvalidate = true;
            try
            {
                foreach (var item in FilteredSeries)
                {
                    item.Selected = false;
                }
            }
            finally
            {
                _suppressInvalidate = false;
                OxyPlotModel.InvalidatePlot(false);
            }
        }

        public void ResetZoom()
        {
            OxyPlotModel?.ResetAllAxes();
            OxyPlotModel?.InvalidatePlot(false);
        }

        public void ExportToPng(string filePath, int width = 1200, int height = 800)
        {
            var exporter = new PngExporter { Width = width, Height = height };
            exporter.ExportToFile(OxyPlotModel, filePath);
        }

        public void ExportToSvg(string filePath, double width = 1200, double height = 800)
        {
            var exporter = new OxyPlot.SvgExporter { Width = width, Height = height };
            using (var stream = File.Create(filePath))
            {
                exporter.Export(OxyPlotModel, stream);
            }
        }

        public void ExportToCsv(string filePath, string separator = ",")
        {
            var selectedIndices = new List<int>();
            for (int i = 0; i < Series.Length; i++)
            {
                if (Series[i].Selected)
                {
                    selectedIndices.Add(i);
                }
            }

            if (selectedIndices.Count == 0)
            {
                for (int i = 0; i < Series.Length; i++)
                {
                    selectedIndices.Add(i);
                }
            }

            var sb = new StringBuilder();
            var headers = new List<string>();
            int maxRows = 0;

            foreach (int idx in selectedIndices)
            {
                var s = _sourcePlot.Series[idx];
                string xHeader = string.IsNullOrEmpty(s.XUnit) ? $"{s.Name}_X" : $"{s.Name}_X [{s.XUnit}]";
                string yHeader = string.IsNullOrEmpty(s.YUnit) ? s.Name : $"{s.Name} [{s.YUnit}]";
                headers.Add(EscapeCsv(xHeader, separator));
                headers.Add(EscapeCsv(yHeader, separator));
                if (s.Points != null && s.Points.Count > maxRows)
                {
                    maxRows = s.Points.Count;
                }
            }

            sb.AppendLine(string.Join(separator, headers));

            for (int r = 0; r < maxRows; r++)
            {
                var rowValues = new List<string>(selectedIndices.Count * 2);
                foreach (int idx in selectedIndices)
                {
                    var pts = _sourcePlot.Series[idx].Points;
                    if (pts != null && r < pts.Count)
                    {
                        rowValues.Add(pts[r].X.ToString("G17", CultureInfo.InvariantCulture));
                        rowValues.Add(pts[r].Y.ToString("G17", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        rowValues.Add(string.Empty);
                        rowValues.Add(string.Empty);
                    }
                }
                sb.AppendLine(string.Join(separator, rowValues));
            }

            File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
        }

        private static string EscapeCsv(string value, string separator)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            if (value.Contains(separator) || value.Contains("\"") || value.Contains("\n"))
            {
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            }
            return value;
        }

        private void ApplyTraceFilter()
        {
            FilteredSeries.Clear();
            var query = _traceFilter.Trim();
            foreach (var item in Series)
            {
                if (string.IsNullOrEmpty(query) ||
                    (item.Name != null && item.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    FilteredSeries.Add(item);
                }
            }
        }

        private PlotModel CreateOxyPlotModel(XyPlot plot)
        {
            var tmp = new PlotModel
            {
                Title = plot.Name,
                TitleFontSize = 14,
                Background = OxyColors.White,
                PlotAreaBackground = OxyColors.White,
                PlotAreaBorderColor = OxyColor.FromRgb(176, 184, 196),
                PlotAreaBorderThickness = new OxyThickness(1),
                IsLegendVisible = ShowLegend
            };

            tmp.Legends.Add(new Legend
            {
                LegendPlacement = LegendPlacement.Inside,
                LegendPosition = LegendPosition.TopRight,
                LegendBackground = OxyColor.FromAColor(230, OxyColors.White),
                LegendBorder = OxyColor.FromRgb(190, 198, 210),
                LegendBorderThickness = 1,
                LegendFontSize = 11
            });

            for (var i = 0; i < plot.Series.Count; i++)
            {
                var sourceSeries = plot.Series[i];
                var color = PlotPalette.GetColor(i);
                Series[i].Brush = PlotPalette.ToBrush(color);

                var points = sourceSeries.Points;
                int pointCount = points?.Count ?? 0;

                if (pointCount > 1)
                {
                    var lineSeries = new LineSeries
                    {
                        Title = sourceSeries.Name,
                        MarkerType = ShowMarkers ? MarkerType.Circle : MarkerType.None,
                        MarkerSize = ShowMarkers ? 2.5 : 0,
                        MarkerFill = color,
                        Color = color,
                        StrokeThickness = 1.8,
                        TrackerFormatString = "{0}\n{1}: {2:G6}\n{3}: {4:G6}"
                    };

                    for (var j = 0; j < pointCount; j++)
                    {
                        var pt = points[j];
                        if (!double.IsNaN(pt.X) && !double.IsNaN(pt.Y) &&
                            !double.IsInfinity(pt.X) && !double.IsInfinity(pt.Y))
                        {
                            lineSeries.Points.Add(new DataPoint(pt.X, pt.Y));
                        }
                    }

                    lineSeries.IsVisible = Series[i].Selected;
                    tmp.Series.Add(lineSeries);
                    _oxySeries.Add(lineSeries);

                    var capturedSeries = lineSeries;
                    Series[i].SelectedChanged += (o, e) =>
                    {
                        capturedSeries.IsVisible = ((Series)o).Selected;
                        if (!_suppressInvalidate)
                        {
                            OxyPlotModel.InvalidatePlot(false);
                        }
                    };
                }
                else
                {
                    var scatterSeries = new ScatterSeries
                    {
                        Title = sourceSeries.Name,
                        MarkerSize = 4,
                        SelectionMode = SelectionMode.Single,
                        MarkerType = MarkerType.Circle,
                        MarkerFill = color,
                        TrackerFormatString = "{0}\n{1}: {2:G6}\n{3}: {4:G6}"
                    };

                    if (pointCount == 1)
                    {
                        var pt = points[0];
                        if (!double.IsNaN(pt.X) && !double.IsNaN(pt.Y))
                        {
                            scatterSeries.Points.Add(new ScatterPoint(pt.X, pt.Y));
                        }
                    }

                    scatterSeries.IsVisible = Series[i].Selected;
                    tmp.Series.Add(scatterSeries);
                    _oxySeries.Add(scatterSeries);

                    var capturedSeries = scatterSeries;
                    Series[i].SelectedChanged += (o, e) =>
                    {
                        capturedSeries.IsVisible = ((Series)o).Selected;
                        if (!_suppressInvalidate)
                        {
                            OxyPlotModel.InvalidatePlot(false);
                        }
                    };
                }
            }

            CreateAxes(plot, tmp);
            return tmp;
        }

        private void CreateAxes(XyPlot plot, PlotModel tmp)
        {
            if (plot.Series.Count == 0)
            {
                return;
            }

            string xUnit = plot.Series[0].XUnit;
            string yUnit = plot.Series[0].YUnit;

            tmp.Axes.Clear();

            Axis xAxis = XScaleLog && XScaleLogEnabled
                ? (Axis)new LogarithmicAxis { Position = AxisPosition.Bottom, Title = string.IsNullOrWhiteSpace(xUnit) ? "X" : xUnit }
                : new LinearAxis { Position = AxisPosition.Bottom, Title = string.IsNullOrWhiteSpace(xUnit) ? "X" : xUnit };

            Axis yAxis = YScaleLog && YScaleLogEnabled
                ? (Axis)new LogarithmicAxis { Position = AxisPosition.Left, Title = string.IsNullOrWhiteSpace(yUnit) ? "Y" : yUnit }
                : new LinearAxis { Position = AxisPosition.Left, Title = string.IsNullOrWhiteSpace(yUnit) ? "Y" : yUnit };

            xAxis.AxislineColor = OxyColor.FromRgb(120, 128, 140);
            yAxis.AxislineColor = OxyColor.FromRgb(120, 128, 140);

            tmp.Axes.Add(xAxis);
            tmp.Axes.Add(yAxis);

            ApplyGridlineStyle(tmp);
        }

        private void ApplyGridlineStyle(PlotModel model)
        {
            foreach (var axis in model.Axes)
            {
                if (ShowGridlines)
                {
                    axis.MajorGridlineStyle = LineStyle.Solid;
                    axis.MajorGridlineColor = OxyColor.FromRgb(230, 235, 242);
                    axis.MinorGridlineStyle = LineStyle.Dot;
                    axis.MinorGridlineColor = OxyColor.FromRgb(242, 245, 249);
                }
                else
                {
                    axis.MajorGridlineStyle = LineStyle.None;
                    axis.MinorGridlineStyle = LineStyle.None;
                }
            }
        }
    }

    public class Series : ViewModelBase
    {
        public string Name { get; set; }
        public int PointCount { get; set; }

        private bool _selected;
        public bool Selected
        {
            get => _selected;
            set
            {
                if (SetProperty(ref _selected, value))
                {
                    SelectedChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        public SolidColorBrush Brush { get; internal set; }

        public event EventHandler SelectedChanged;
    }
}
