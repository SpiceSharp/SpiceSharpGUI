using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using SpiceSharpGUI.Windows.Logic;
using SpiceSharpParser.ModelReaders.Netlist.Spice.Readers.Controls.Fourier;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace SpiceSharpGUI.Windows.ViewModels
{
    public class MeasurementItemViewModel
    {
        public string Simulation { get; set; }
        public string Name { get; set; }
        public string Type { get; set; }
        public double Value { get; set; }
        public bool Success { get; set; }

        public string Status => Success ? "OK" : "Failed";
        public string FormattedValue => Success ? PlotPalette.FormatEngineering(Value) : "N/A";
    }

    public class FourierHarmonicItemViewModel
    {
        public int HarmonicNumber { get; set; }
        public double Frequency { get; set; }
        public double Magnitude { get; set; }
        public double PhaseDegrees { get; set; }
        public double NormalizedMagnitude { get; set; }
        public double NormalizedMagnitudeDecibels { get; set; }

        public string FrequencyFormatted => PlotPalette.FormatEngineering(Frequency, "Hz");
    }

    public class FourierAnalysisItemViewModel
    {
        public string Simulation { get; set; }
        public string Signal { get; set; }
        public double FundamentalFrequency { get; set; }
        public double ThdPercent { get; set; }
        public bool Success { get; set; }
        public string ErrorMessage { get; set; }
        public List<FourierHarmonicItemViewModel> Harmonics { get; set; } = new List<FourierHarmonicItemViewModel>();
        public PlotModel SpectrumPlotModel { get; private set; }

        public string Header => $"{Signal} ({Simulation}) - THD: {ThdPercent:F3}%";
        public string FundamentalFormatted => PlotPalette.FormatEngineering(FundamentalFrequency, "Hz");
        public string ThdFormatted => $"{ThdPercent:F4}%";

        public static FourierAnalysisItemViewModel FromResult(FourierAnalysisResult result)
        {
            var vm = new FourierAnalysisItemViewModel
            {
                Simulation = result.SimulationName ?? string.Empty,
                Signal = result.SignalName ?? string.Empty,
                FundamentalFrequency = result.FundamentalFrequency,
                ThdPercent = result.TotalHarmonicDistortionPercent,
                Success = result.Success,
                ErrorMessage = result.ErrorMessage
            };

            if (result.Harmonics != null)
            {
                foreach (var h in result.Harmonics)
                {
                    vm.Harmonics.Add(new FourierHarmonicItemViewModel
                    {
                        HarmonicNumber = h.HarmonicNumber,
                        Frequency = h.Frequency,
                        Magnitude = h.Magnitude,
                        PhaseDegrees = h.PhaseDegrees,
                        NormalizedMagnitude = h.NormalizedMagnitude,
                        NormalizedMagnitudeDecibels = h.NormalizedMagnitudeDecibels
                    });
                }
            }

            vm.BuildSpectrumPlot();
            return vm;
        }

        private void BuildSpectrumPlot()
        {
            var model = new PlotModel
            {
                Title = $"Harmonic Spectrum: {Signal}",
                TitleFontSize = 13,
                Background = OxyColors.White,
                PlotAreaBackground = OxyColors.White,
                PlotAreaBorderColor = OxyColor.FromRgb(180, 188, 200)
            };

            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Bottom,
                Title = "Harmonic #",
                MajorGridlineStyle = LineStyle.Solid,
                MajorGridlineColor = OxyColor.FromRgb(235, 238, 242),
                MinorStep = 1,
                MajorStep = 1,
                MinimumPadding = 0.05,
                MaximumPadding = 0.05
            });

            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Left,
                Title = "Magnitude",
                Minimum = 0,
                MajorGridlineStyle = LineStyle.Solid,
                MajorGridlineColor = OxyColor.FromRgb(235, 238, 242)
            });

            var bars = new RectangleBarSeries
            {
                Title = "Magnitude",
                FillColor = PlotPalette.GetColor(0),
                StrokeColor = OxyColor.FromRgb(20, 80, 130),
                StrokeThickness = 1
            };

            foreach (var h in Harmonics)
            {
                bars.Items.Add(new RectangleBarItem(h.HarmonicNumber - 0.35, 0, h.HarmonicNumber + 0.35, h.Magnitude));
            }

            model.Series.Add(bars);
            SpectrumPlotModel = model;
        }
    }

    public class CircuitEntityViewModel
    {
        public string Name { get; set; }
        public string EntityType { get; set; }
        public string Model { get; set; }
        public string Nodes { get; set; }
        public string Summary { get; set; }
    }

    public class ExportRowViewModel
    {
        public string AxisValue { get; set; }
        public double Value { get; set; }
    }

    public class ExportDataViewModel
    {
        public string SimulationName { get; set; }
        public string ExportName { get; set; }
        public string QuantityUnit { get; set; }
        public string AxisName { get; set; }
        public List<ExportRowViewModel> Rows { get; } = new List<ExportRowViewModel>();

        public int RowCount => Rows.Count;
        public string DisplayTitle => $"{SimulationName}: {ExportName}";

        public string ToCsvString(string separator = ";")
        {
            var sb = new StringBuilder();
            if (!string.IsNullOrEmpty(AxisName))
            {
                sb.AppendLine($"{AxisName}{separator}{ExportName}");
                foreach (var row in Rows)
                {
                    sb.AppendLine($"{row.AxisValue}{separator}{row.Value.ToString("G17", CultureInfo.InvariantCulture)}");
                }
            }
            else
            {
                sb.AppendLine(ExportName);
                foreach (var row in Rows)
                {
                    sb.AppendLine(row.Value.ToString("G17", CultureInfo.InvariantCulture));
                }
            }
            return sb.ToString();
        }
    }
}
