using ICSharpCode.AvalonEdit.CodeCompletion;
using ICSharpCode.AvalonEdit.Document;
using ICSharpCode.AvalonEdit.Editing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Media;

namespace SpiceSharpGUI.Windows.Logic
{
    public class SpiceCompletionData : ICompletionData
    {
        public SpiceCompletionData(string text, string insertionText, string description, double priority = 0)
        {
            Text = text;
            InsertionText = insertionText ?? text;
            Description = description;
            Priority = priority;
        }

        public ImageSource Image => null;
        public string Text { get; }
        public string InsertionText { get; }
        public object Content => Text;
        public object Description { get; }
        public double Priority { get; }

        public void Complete(TextArea textArea, ISegment completionSegment, EventArgs insertionRequestEventArgs)
        {
            textArea.Document.Replace(completionSegment, InsertionText);
        }
    }

    public static class SpiceCompletionProvider
    {
        private static readonly (string Name, string Insert, string Desc)[] Directives =
        {
            (".op", ".op", "Operating point (DC bias) analysis"),
            (".dc", ".dc V1 0 5 0.1", "DC sweep analysis: .dc SRC START STOP STEP"),
            (".ac", ".ac dec 100 10 100k", "AC small-signal frequency analysis: .ac DEC|OCT|LIN NPTS FSTART FSTOP"),
            (".tran", ".tran 10u 5m", "Transient time-domain analysis: .tran TSTEP TSTOP [TSTART [TMAX]]"),
            (".noise", ".noise v(OUT) V1 dec 100 10 100k", "Noise analysis: .noise V(OUT) SRC DEC|OCT|LIN NPTS FSTART FSTOP"),
            (".plot", ".plot tran v(OUT)", "Generate an XY plot in Results -> Plots"),
            (".print", ".print tran v(OUT)", "Generate a tabular print in Results -> Prints"),
            (".save", ".save v(OUT)", "Save export vector in Results -> Exports"),
            (".meas", ".meas tran Vmax MAX v(OUT)", "Evaluate measurement (MAX, MIN, AVG, RMS, PP, TRIG/TARG)"),
            (".four", ".four 1k v(OUT)", "Fourier harmonic and THD analysis: .four FREQ SIGNAL"),
            (".step", ".step param Rval 1k 10k 1k", "Step parameter across multiple simulation runs"),
            (".mc", ".mc 100 OP v(OUT) MAX", "Monte Carlo histogram analysis: .mc COUNT ANALYSIS OUTPUT FUNC"),
            (".param", ".param Rval=1k", "Define netlist parameter"),
            (".func", ".func f(x) = {x * 2}", "Define custom math function"),
            (".model", ".model D1N4148 D(IS=2.52n RS=0.568 N=1.752)", "Define semiconductor or switch device model"),
            (".subckt", ".subckt MYBLOCK IN OUT GND\r\n    R1 IN OUT 1k\r\n.ends MYBLOCK", "Define a reusable subcircuit block"),
            (".ends", ".ends", "End of .subckt definition"),
            (".include", ".include \"models.lib\"", "Include external SPICE netlist file"),
            (".lib", ".lib \"library.lib\"", "Include SPICE library file"),
            (".ic", ".ic v(OUT)=0", "Set initial transient node condition"),
            (".nodeset", ".nodeset v(OUT)=0", "Provide DC operating point convergence hint"),
            (".temp", ".temp 27", "Set simulation temperature in degrees Celsius"),
            (".options", ".options reltol=1e-4 abstol=1e-12", "Configure SPICE solver options"),
            (".end", ".end", "End of netlist")
        };

        private static readonly (string Name, string Insert, string Desc)[] FunctionsAndWaveforms =
        {
            ("SIN(...)", "SIN(0 1 1k)", "Sinusoidal source: SIN(VO VA FREQ [TD [THETA [PHASE]]])"),
            ("PULSE(...)", "PULSE(0 5 1m 10u 10u 5m 10m)", "Pulse source: PULSE(V1 V2 TD TR TF PW PER)"),
            ("EXP(...)", "EXP(0 5 0 100u 2m 500u)", "Exponential waveform source"),
            ("PWL(...)", "PWL(0 0 1m 5 2m 5 3m 0)", "Piecewise-linear waveform source"),
            ("v(...)", "v(", "Node voltage probe"),
            ("vdb(...)", "vdb(", "AC voltage magnitude in decibels (20*log10)"),
            ("vm(...)", "vm(", "AC voltage magnitude"),
            ("vp(...)", "vp(", "AC voltage phase"),
            ("i(...)", "i(", "Current through a voltage source"),
            ("mc(nom, tol)", "{mc(1k, 0.05)}", "Uniform Monte Carlo tolerance around nominal value"),
            ("gauss(nom, tol, sig)", "{gauss(1k, 0.05, 3)}", "Gaussian Monte Carlo distribution"),
            ("flat(val)", "{flat(0.1)}", "Uniform random value in [-val, +val]")
        };

        private static readonly Regex VoltageProbePrefix = new Regex(@"(?:v|vdb|vm|vp|vr|vi)\($", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex CurrentProbePrefix = new Regex(@"(?:i|idb|im|ip|ir|ii)\($", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static List<ICompletionData> GetCompletions(string fullNetlist, string linePrefix, bool hasTitle, bool triggeredByDot, bool triggeredByParen)
        {
            var results = new List<ICompletionData>();
            string trimmedPrefix = (linePrefix ?? string.Empty).TrimStart();

            if (triggeredByParen)
            {
                if (VoltageProbePrefix.IsMatch(linePrefix ?? string.Empty))
                {
                    foreach (var node in NetlistOutlineParser.ExtractNodes(fullNetlist, hasTitle))
                    {
                        results.Add(new SpiceCompletionData(node, node + ")", $"Node '{node}' in current netlist", 1.0));
                    }
                    return results;
                }

                if (CurrentProbePrefix.IsMatch(linePrefix ?? string.Empty))
                {
                    foreach (var src in NetlistOutlineParser.ExtractVoltageSources(fullNetlist, hasTitle))
                    {
                        results.Add(new SpiceCompletionData(src, src + ")", $"Voltage source '{src}' in current netlist", 1.0));
                    }
                    return results;
                }

                return results;
            }

            if (triggeredByDot || trimmedPrefix.StartsWith("."))
            {
                bool alreadyHasDot = trimmedPrefix.StartsWith(".");
                foreach (var d in Directives)
                {
                    string insert = alreadyHasDot ? d.Insert.Substring(1) : d.Insert;
                    string label = alreadyHasDot ? d.Name.Substring(1) : d.Name;
                    results.Add(new SpiceCompletionData(label, insert, d.Desc, 1.0));
                }
                return results;
            }

            // General Ctrl+Space completions: live node probes, directives, waveforms, functions
            foreach (var node in NetlistOutlineParser.ExtractNodes(fullNetlist, hasTitle))
            {
                results.Add(new SpiceCompletionData($"v({node})", $"v({node})", $"Voltage at node '{node}'", 2.0));
            }

            foreach (var src in NetlistOutlineParser.ExtractVoltageSources(fullNetlist, hasTitle))
            {
                results.Add(new SpiceCompletionData($"i({src})", $"i({src})", $"Current through '{src}'", 1.8));
            }

            foreach (var d in Directives)
            {
                results.Add(new SpiceCompletionData(d.Name, d.Insert, d.Desc, 1.5));
            }

            foreach (var fn in FunctionsAndWaveforms)
            {
                results.Add(new SpiceCompletionData(fn.Name, fn.Insert, fn.Desc, 1.0));
            }

            return results.OrderByDescending(r => r.Priority).ThenBy(r => r.Text, StringComparer.OrdinalIgnoreCase).ToList();
        }
    }
}
