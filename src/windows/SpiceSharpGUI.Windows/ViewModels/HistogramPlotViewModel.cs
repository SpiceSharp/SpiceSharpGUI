using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Legends;
using OxyPlot.Series;
using OxyPlot.Wpf;
using SpiceSharpGUI.Windows.Common;
using SpiceSharpGUI.Windows.Logic;
using SpiceSharpParser.ModelReaders.Netlist.Spice.Readers.Controls.Plots;
using SpiceSharpParser.ModelReaders.Netlist.Spice.Readers.Controls.Simulations;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace SpiceSharpGUI.Windows.ViewModels
{
    public class HistogramPlotViewModel : ViewModelBase
    {
        public HistogramPlotViewModel(MonteCarloResult data)
        {
            Data = data ?? throw new ArgumentNullException(nameof(data));
            RebuildPlot();
        }

        protected MonteCarloResult Data { get; }
        protected HistogramPlot PlotModel { get; private set; }

        private PlotModel _oxyPlotModel;
        public PlotModel OxyPlotModel
        {
            get => _oxyPlotModel;
            private set => SetProperty(ref _oxyPlotModel, value);
        }

        private int _bins = 15;
        public int Bins
        {
            get => _bins;
            set
            {
                int clamped = Math.Max(1, Math.Min(200, value));
                if (SetProperty(ref _bins, clamped))
                {
                    RebuildPlot();
                }
            }
        }

        private bool _showLabels = true;
        public bool ShowLabels
        {
            get => _showLabels;
            set
            {
                if (SetProperty(ref _showLabels, value))
                {
                    RebuildPlot();
                }
            }
        }

        public double XMin => PlotModel?.XMin ?? 0;
        public double XMax => PlotModel?.XMax ?? 0;
        public double BinWidth => PlotModel?.BinWidth ?? 0;

        private double _sampleCount;
        public double SampleCount
        {
            get => _sampleCount;
            private set => SetProperty(ref _sampleCount, value);
        }

        private double _mean;
        public double Mean
        {
            get => _mean;
            private set => SetProperty(ref _mean, value);
        }

        private double _stdDev;
        public double StdDev
        {
            get => _stdDev;
            private set => SetProperty(ref _stdDev, value);
        }

        public string XMinFormatted => PlotPalette.FormatEngineering(XMin);
        public string XMaxFormatted => PlotPalette.FormatEngineering(XMax);
        public string MeanFormatted => PlotPalette.FormatEngineering(Mean);
        public string StdDevFormatted => PlotPalette.FormatEngineering(StdDev);

        private void RebuildPlot()
        {
            PlotModel = Data.GetPlot(Bins);
            ComputeStatistics();
            OxyPlotModel = CreateOxyPlotModel();

            RaisePropertyChanged(nameof(XMin));
            RaisePropertyChanged(nameof(XMax));
            RaisePropertyChanged(nameof(BinWidth));
            RaisePropertyChanged(nameof(XMinFormatted));
            RaisePropertyChanged(nameof(XMaxFormatted));
            RaisePropertyChanged(nameof(MeanFormatted));
            RaisePropertyChanged(nameof(StdDevFormatted));
        }

        private void ComputeStatistics()
        {
            if (PlotModel?.Bins == null || PlotModel.Bins.Count == 0)
            {
                SampleCount = 0;
                Mean = 0;
                StdDev = 0;
                return;
            }

            double total = 0;
            double weightedSum = 0;
            foreach (var bin in PlotModel.Bins.Values)
            {
                total += bin.Count;
                weightedSum += bin.Value * bin.Count;
            }

            SampleCount = total;
            Mean = total > 0 ? weightedSum / total : 0;

            double varianceSum = 0;
            foreach (var bin in PlotModel.Bins.Values)
            {
                double diff = bin.Value - Mean;
                varianceSum += bin.Count * diff * diff;
            }

            StdDev = total > 1 ? Math.Sqrt(varianceSum / total) : 0;
        }

        private PlotModel CreateOxyPlotModel()
        {
            var model = new PlotModel
            {
                Title = PlotModel?.Name ?? "Monte Carlo Histogram",
                TitleFontSize = 14,
                Background = OxyColors.White,
                PlotAreaBackground = OxyColors.White,
                PlotAreaBorderColor = OxyColor.FromRgb(176, 184, 196),
                PlotAreaBorderThickness = new OxyThickness(1),
                IsLegendVisible = true
            };

            model.Legends.Add(new Legend
            {
                LegendPlacement = LegendPlacement.Inside,
                LegendPosition = LegendPosition.TopRight,
                LegendBackground = OxyColor.FromAColor(230, OxyColors.White),
                LegendBorder = OxyColor.FromRgb(190, 198, 210),
                LegendBorderThickness = 1
            });

            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Bottom,
                Title = string.IsNullOrEmpty(PlotModel?.XUnit) ? "Value" : PlotModel.XUnit,
                MajorGridlineStyle = LineStyle.Solid,
                MajorGridlineColor = OxyColor.FromRgb(230, 235, 242),
                MinimumPadding = 0.05,
                MaximumPadding = 0.05
            });

            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Left,
                Title = "Count",
                Minimum = 0,
                AbsoluteMinimum = 0,
                MinimumPadding = 0,
                MaximumPadding = 0.1,
                MajorGridlineStyle = LineStyle.Solid,
                MajorGridlineColor = OxyColor.FromRgb(230, 235, 242)
            });

            var barSeries = new RectangleBarSeries
            {
                Title = "Samples",
                FillColor = PlotPalette.GetColor(0),
                StrokeColor = OxyColor.FromRgb(15, 70, 120),
                StrokeThickness = 1,
                TextColor = OxyColors.White,
                FontWeight = FontWeights.Bold,
                LabelFormatString = ShowLabels ? "{3:0}" : null,
                TrackerFormatString = "{0}\n{1}: [{2:G5}, {3:G5}]\nCount: {6:0}"
            };

            if (PlotModel?.Bins != null && PlotModel.Bins.Count > 0)
            {
                double width = PlotModel.BinWidth > 0 ? PlotModel.BinWidth : 1.0;
                double halfWidth = width * 0.46;

                foreach (var kvp in PlotModel.Bins.OrderBy(k => k.Key))
                {
                    var bin = kvp.Value;
                    barSeries.Items.Add(new RectangleBarItem(
                        bin.Value - halfWidth,
                        0,
                        bin.Value + halfWidth,
                        bin.Count));
                }
            }

            model.Series.Add(barSeries);
            return model;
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

        public void ExportToCsv(string filePath)
        {
            var sb = new StringBuilder();
            sb.AppendLine("BinIndex,BinCenter,Count");
            if (PlotModel?.Bins != null)
            {
                foreach (var kvp in PlotModel.Bins.OrderBy(k => k.Key))
                {
                    sb.AppendLine(string.Format(
                        CultureInfo.InvariantCulture,
                        "{0},{1:G17},{2}",
                        kvp.Key,
                        kvp.Value.Value,
                        kvp.Value.Count));
                }
            }
            File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
        }
    }
}
