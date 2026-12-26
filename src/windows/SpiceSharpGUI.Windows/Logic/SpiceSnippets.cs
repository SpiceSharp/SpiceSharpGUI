using System.Collections.Generic;

namespace SpiceSharpGUI.Windows.Logic
{
    public class SpiceSnippet
    {
        public string Name { get; set; }
        public string Category { get; set; }
        public string Description { get; set; }
        public string Code { get; set; }
    }

    public static class SpiceSnippets
    {
        public static IReadOnlyList<SpiceSnippet> All { get; } = new List<SpiceSnippet>
        {
            // Analyses
            new SpiceSnippet { Category = "Analysis", Name = "Operating Point (.op)", Description = "Compute DC operating point", Code = ".op" },
            new SpiceSnippet { Category = "Analysis", Name = "DC Sweep (.dc)", Description = "Sweep a DC source", Code = ".dc V1 0 5 0.05" },
            new SpiceSnippet { Category = "Analysis", Name = "AC Frequency Sweep (.ac)", Description = "Decade AC sweep from 10 Hz to 100 kHz", Code = ".ac dec 100 10 100k" },
            new SpiceSnippet { Category = "Analysis", Name = "Transient (.tran)", Description = "Time-domain simulation", Code = ".tran 10u 5m" },
            new SpiceSnippet { Category = "Analysis", Name = "Noise (.noise)", Description = "Small-signal noise spectrum", Code = ".noise v(OUT) V1 dec 50 10 100k" },
            new SpiceSnippet { Category = "Analysis", Name = "Parameter Step (.step)", Description = "Parametric sweep", Code = ".step param Rval 1k 10k 1k" },
            new SpiceSnippet { Category = "Analysis", Name = "Monte Carlo (.mc)", Description = "100-run Monte Carlo histogram", Code = ".mc 100 OP v(OUT) MAX" },

            // Outputs & Measurements
            new SpiceSnippet { Category = "Output", Name = "Plot Transient (.plot tran)", Description = "Plot transient node voltage", Code = ".plot tran v(OUT)" },
            new SpiceSnippet { Category = "Output", Name = "Plot AC dB (.plot ac vdb)", Description = "Plot AC Bode magnitude in dB", Code = ".plot ac vdb(OUT)" },
            new SpiceSnippet { Category = "Output", Name = "Print Table (.print)", Description = "Tabular output", Code = ".print tran v(OUT)" },
            new SpiceSnippet { Category = "Output", Name = "Measurement Max (.meas)", Description = "Measure peak value", Code = ".meas tran Vmax MAX v(OUT)" },
            new SpiceSnippet { Category = "Output", Name = "Measurement Rise Time (.meas)", Description = "10%-90% rise time", Code = ".meas tran Trise TRIG v(OUT) VAL=0.5 RISE=1 TARG v(OUT) VAL=4.5 RISE=1" },
            new SpiceSnippet { Category = "Output", Name = "Fourier THD (.four)", Description = "Harmonic distortion at 1 kHz", Code = ".four 1k v(OUT)" },
            new SpiceSnippet { Category = "Output", Name = "Save Export (.save)", Description = "Record vector in Exports tab", Code = ".save v(OUT)" },

            // Components
            new SpiceSnippet { Category = "Component", Name = "Resistor (R)", Description = "1 kΩ resistor", Code = "R1 IN OUT 1k" },
            new SpiceSnippet { Category = "Component", Name = "Capacitor (C)", Description = "100 nF capacitor", Code = "C1 OUT 0 100n" },
            new SpiceSnippet { Category = "Component", Name = "Inductor (L)", Description = "10 mH inductor", Code = "L1 IN OUT 10m" },
            new SpiceSnippet { Category = "Component", Name = "Sine Voltage Source (V SIN)", Description = "1 V 1 kHz sine wave", Code = "V1 IN 0 SIN(0 1 1k) AC 1" },
            new SpiceSnippet { Category = "Component", Name = "Pulse Voltage Source (V PULSE)", Description = "0-5 V pulse wave", Code = "V1 IN 0 PULSE(0 5 1m 10u 10u 5m 10m)" },
            new SpiceSnippet { Category = "Component", Name = "Behavioral Voltage Source (B)", Description = "Expression-driven voltage source", Code = "B1 OUT 0 V={v(IN)*2}" },
            new SpiceSnippet { Category = "Component", Name = "Diode + 1N4148 Model (D)", Description = "Silicon signal diode", Code = "D1 IN OUT D1N4148\r\n.model D1N4148 D(IS=2.52n RS=0.568 N=1.752)" },
            new SpiceSnippet { Category = "Component", Name = "NPN BJT + 2N2222 Model (Q)", Description = "General-purpose NPN transistor", Code = "Q1 COLL BASE EMIT Q2N2222\r\n.model Q2N2222 NPN(BF=200 IS=1e-14 VAF=100)" },
            new SpiceSnippet { Category = "Component", Name = "Subcircuit Block (.subckt)", Description = "Reusable subcircuit template", Code = ".subckt MY_BLOCK IN OUT GND\r\n    R1 IN OUT 1k\r\n    C1 OUT GND 100n\r\n.ends MY_BLOCK" }
        };
    }
}
