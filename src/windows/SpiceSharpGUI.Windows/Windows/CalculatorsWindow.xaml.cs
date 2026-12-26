using SpiceSharpGUI.Windows.Logic;
using System;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace SpiceSharpGUI.Windows.Windows
{
    public partial class CalculatorsWindow : Window
    {
        private readonly Action<string, string> _openGeneratedNetlist;

        private static readonly Regex SpiceNumberRegex = new Regex(
            @"^\s*([+-]?(?:\d+\.?\d*|\.\d+)(?:[eE][+-]?\d+)?)\s*(meg|mil|t|g|k|m|u|µ|n|p|f)?\s*$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public CalculatorsWindow() : this(null)
        {
        }

        public CalculatorsWindow(Action<string, string> openGeneratedNetlist)
        {
            _openGeneratedNetlist = openGeneratedNetlist;
            InitializeComponent();

            var mainWindow = Application.Current?.MainWindow;
            if (mainWindow != null && mainWindow.IsLoaded && mainWindow != this)
            {
                Owner = mainWindow;
            }

            UpdateFilterResults();
            UpdateDividerResults();
            UpdateConverterResults();
        }

        public static bool TryParseSpiceValue(string input, out double value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(input)) return false;

            var match = SpiceNumberRegex.Match(input);
            if (!match.Success) return false;

            if (!double.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double number))
            {
                return false;
            }

            string suffix = match.Groups[2].Value.ToLowerInvariant();
            double multiplier = 1.0;
            switch (suffix)
            {
                case "f": multiplier = 1e-15; break;
                case "p": multiplier = 1e-12; break;
                case "n": multiplier = 1e-9; break;
                case "u":
                case "µ": multiplier = 1e-6; break;
                case "m": multiplier = 1e-3; break;
                case "k": multiplier = 1e3; break;
                case "meg": multiplier = 1e6; break;
                case "g": multiplier = 1e9; break;
                case "t": multiplier = 1e12; break;
                case "mil": multiplier = 25.4e-6; break;
            }

            value = number * multiplier;
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private void FilterInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (IsInitialized) UpdateFilterResults();
        }

        private void DividerInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (IsInitialized) UpdateDividerResults();
        }

        private void ConverterInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (IsInitialized) UpdateConverterResults();
        }

        private void UpdateFilterResults()
        {
            if (txtFilterResults == null) return;

            bool hasR = TryParseSpiceValue(txtR?.Text, out double r) && r > 0;
            bool hasC = TryParseSpiceValue(txtC?.Text, out double c) && c > 0;
            bool hasL = TryParseSpiceValue(txtL?.Text, out double l) && l > 0;

            var sb = new StringBuilder();
            if (hasR && hasC)
            {
                double tau = r * c;
                double fc = 1.0 / (2.0 * Math.PI * r * c);
                sb.AppendLine("── RC Filter ────────────────────────────────");
                sb.AppendLine($"Cutoff Frequency (fc):   {PlotPalette.FormatEngineering(fc, "Hz")}");
                sb.AppendLine($"Time Constant (τ = RC):  {PlotPalette.FormatEngineering(tau, "s")}");
                sb.AppendLine($"5τ Settling Time:        {PlotPalette.FormatEngineering(5 * tau, "s")}");
                sb.AppendLine();
            }

            if (hasR && hasL)
            {
                double tauRl = l / r;
                double fcRl = r / (2.0 * Math.PI * l);
                sb.AppendLine("── RL Filter ────────────────────────────────");
                sb.AppendLine($"Cutoff Frequency (fc):   {PlotPalette.FormatEngineering(fcRl, "Hz")}");
                sb.AppendLine($"Time Constant (τ = L/R): {PlotPalette.FormatEngineering(tauRl, "s")}");
                sb.AppendLine();
            }

            if (hasR && hasL && hasC)
            {
                double f0 = 1.0 / (2.0 * Math.PI * Math.Sqrt(l * c));
                double z0 = Math.Sqrt(l / c);
                double q = z0 / r;
                double bw = f0 / q;
                double zeta = r / (2.0 * z0);
                string regime = Math.Abs(zeta - 1.0) < 1e-3 ? "Critically Damped"
                    : (zeta < 1.0 ? "Underdamped (Resonant)" : "Overdamped");

                sb.AppendLine("── Series RLC Resonator ─────────────────────");
                sb.AppendLine($"Resonant Freq (f0):      {PlotPalette.FormatEngineering(f0, "Hz")}");
                sb.AppendLine($"Characteristic Z0:       {PlotPalette.FormatEngineering(z0, "Ω")}");
                sb.AppendLine($"Quality Factor (Q):      {q:F4}");
                sb.AppendLine($"-3 dB Bandwidth (BW):    {PlotPalette.FormatEngineering(bw, "Hz")}");
                sb.AppendLine($"Damping Ratio (ζ):       {zeta:F4}  ({regime})");
            }

            if (sb.Length == 0)
            {
                sb.AppendLine("Enter positive values for R, C, and/or L (e.g., 1k, 100n, 10m).");
            }

            txtFilterResults.Text = sb.ToString().TrimEnd();
        }

        private void UpdateDividerResults()
        {
            if (txtDividerResults == null) return;

            if (!TryParseSpiceValue(txtVin?.Text, out double vin) ||
                !TryParseSpiceValue(txtR1?.Text, out double r1) || r1 <= 0 ||
                !TryParseSpiceValue(txtR2?.Text, out double r2) || r2 <= 0)
            {
                txtDividerResults.Text = "Enter valid values for Vin, R1 (>0), and R2 (>0).";
                return;
            }

            double rSeries = r1 + r2;
            double rParallel = (r1 * r2) / (r1 + r2);
            double ratio = r2 / rSeries;
            double vout = vin * ratio;
            double current = vin / rSeries;
            double p1 = current * current * r1;
            double p2 = current * current * r2;
            double db = 20.0 * Math.Log10(ratio);

            var sb = new StringBuilder();
            sb.AppendLine($"Output Voltage (Vout):   {PlotPalette.FormatEngineering(vout, "V")}");
            sb.AppendLine($"Transfer Ratio (R2/Rtot):{ratio:F6}  ({db:F2} dB)");
            sb.AppendLine($"Divider Current (I):     {PlotPalette.FormatEngineering(current, "A")}");
            sb.AppendLine($"Power in R1 / R2:        {PlotPalette.FormatEngineering(p1, "W")}  /  {PlotPalette.FormatEngineering(p2, "W")}");
            sb.AppendLine($"Total Power:             {PlotPalette.FormatEngineering(p1 + p2, "W")}");
            sb.AppendLine($"Series (R1 + R2):        {PlotPalette.FormatEngineering(rSeries, "Ω")}");
            sb.AppendLine($"Thevenin (R1 || R2):     {PlotPalette.FormatEngineering(rParallel, "Ω")}");
            txtDividerResults.Text = sb.ToString().TrimEnd();
        }

        private void UpdateConverterResults()
        {
            if (lblDbToRatio == null) return;

            if (double.TryParse(txtDbInput?.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double db))
            {
                double vRatio = Math.Pow(10.0, db / 20.0);
                double pRatio = Math.Pow(10.0, db / 10.0);
                lblDbToRatio.Text = $"V: {vRatio:G5}x   |   P: {pRatio:G5}x";
            }
            else
            {
                lblDbToRatio.Text = "Invalid number";
            }

            if (double.TryParse(txtRatioInput?.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double ratio) && ratio > 0)
            {
                double vDb = 20.0 * Math.Log10(ratio);
                double pDb = 10.0 * Math.Log10(ratio);
                lblRatioToDb.Text = $"V: {vDb:F3} dB   |   P: {pDb:F3} dB";
            }
            else
            {
                lblRatioToDb.Text = "Enter value > 0";
            }

            if (TryParseSpiceValue(txtFreqInput?.Text, out double freq) && freq > 0)
            {
                double period = 1.0 / freq;
                double omega = 2.0 * Math.PI * freq;
                lblFreqResult.Text = $"T = {PlotPalette.FormatEngineering(period, "s")}   |   ω = {PlotPalette.FormatEngineering(omega, "rad/s")}";
            }
            else
            {
                lblFreqResult.Text = "Enter frequency > 0";
            }

            if (TryParseSpiceValue(txtSpiceValInput?.Text, out double parsed))
            {
                lblSpiceValResult.Text = $"{parsed.ToString("G10", CultureInfo.InvariantCulture)}   ({PlotPalette.FormatEngineering(parsed)})";
            }
            else
            {
                lblSpiceValResult.Text = "Invalid SPICE value";
            }
        }

        private void GenerateRcNetlist_Click(object sender, RoutedEventArgs e)
        {
            if (!TryParseSpiceValue(txtR.Text, out double r) || r <= 0 ||
                !TryParseSpiceValue(txtC.Text, out double c) || c <= 0)
            {
                MessageBox.Show("Please enter valid positive R and C values.", "Calculators", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            double fc = 1.0 / (2.0 * Math.PI * r * c);
            double tau = r * c;
            double fStart = Math.Max(1e-3, fc / 100.0);
            double fStop = fc * 100.0;
            double tStop = Math.Max(1e-12, 8.0 * tau);
            double tStep = tStop / 200.0;

            string netlist =
$@"* Generated RC Low-Pass Filter (fc = {PlotPalette.FormatEngineering(fc, "Hz")}, tau = {PlotPalette.FormatEngineering(tau, "s")})
V1 IN 0 PULSE(0 1 0 {tStep:G4} {tStep:G4} {tStop:G4} {2 * tStop:G4}) AC 1
R1 IN OUT {txtR.Text.Trim()}
C1 OUT 0 {txtC.Text.Trim()}

.ac dec 100 {fStart:G4} {fStop:G4}
.tran {tStep:G4} {tStop:G4}
.plot ac vdb(OUT)
.plot ac vp(OUT)
.plot tran v(IN) v(OUT)
.end
";
            _openGeneratedNetlist?.Invoke("Generated RC Low-Pass.cir", netlist);
            Close();
        }

        private void GenerateRlcNetlist_Click(object sender, RoutedEventArgs e)
        {
            if (!TryParseSpiceValue(txtR.Text, out double r) || r <= 0 ||
                !TryParseSpiceValue(txtC.Text, out double c) || c <= 0 ||
                !TryParseSpiceValue(txtL.Text, out double l) || l <= 0)
            {
                MessageBox.Show("Please enter valid positive R, L, and C values.", "Calculators", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            double f0 = 1.0 / (2.0 * Math.PI * Math.Sqrt(l * c));
            double fStart = Math.Max(1e-3, f0 / 20.0);
            double fStop = f0 * 20.0;

            string netlist =
$@"* Generated Series RLC Resonant Circuit (f0 = {PlotPalette.FormatEngineering(f0, "Hz")})
V1 IN 0 AC 1
R1 IN N1 {txtR.Text.Trim()}
L1 N1 OUT {txtL.Text.Trim()}
C1 OUT 0 {txtC.Text.Trim()}

.ac dec 150 {fStart:G4} {fStop:G4}
.plot ac vdb(OUT)
.plot ac vp(OUT)
.meas ac PeakGain MAX vm(OUT)
.end
";
            _openGeneratedNetlist?.Invoke("Generated RLC Filter.cir", netlist);
            Close();
        }

        private void GenerateDividerNetlist_Click(object sender, RoutedEventArgs e)
        {
            if (!TryParseSpiceValue(txtVin.Text, out double vin) ||
                !TryParseSpiceValue(txtR1.Text, out double r1) || r1 <= 0 ||
                !TryParseSpiceValue(txtR2.Text, out double r2) || r2 <= 0)
            {
                MessageBox.Show("Please enter valid Vin, R1, and R2 values.", "Calculators", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            double step = Math.Max(0.01, Math.Abs(vin) / 50.0);
            string netlist =
$@"* Generated Voltage Divider (R1={txtR1.Text.Trim()}, R2={txtR2.Text.Trim()})
V1 IN 0 {txtVin.Text.Trim()}
R1 IN OUT {txtR1.Text.Trim()}
R2 OUT 0 {txtR2.Text.Trim()}

.op
.dc V1 0 {vin.ToString("G6", CultureInfo.InvariantCulture)} {step.ToString("G4", CultureInfo.InvariantCulture)}
.plot dc v(OUT)
.print dc v(IN) v(OUT) i(V1)
.end
";
            _openGeneratedNetlist?.Invoke("Generated Voltage Divider.cir", netlist);
            Close();
        }
    }
}
