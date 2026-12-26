using System.Collections.Generic;

namespace SpiceSharpGUI.Windows.Logic
{
    public class ExampleCircuit
    {
        public string Name { get; set; }
        public string Category { get; set; }
        public string Description { get; set; }
        public string Netlist { get; set; }
    }

    public static class ExampleCircuits
    {
        public static IReadOnlyList<ExampleCircuit> All { get; } = new List<ExampleCircuit>
        {
            new ExampleCircuit
            {
                Name = "RC Low-Pass Filter (Transient + Measurements)",
                Category = "Filters",
                Description = "Step response of a 1st-order RC low-pass filter with transient plot, print table, and .MEAS rise-time/max measurements.",
                Netlist =
@"* RC Low-Pass Filter - Step Response
V1 IN 0 PULSE(0 5 1m 10u 10u 5m 10m)
R1 IN OUT 1k
C1 OUT 0 1u

.tran 50u 12m
.plot tran v(IN) v(OUT)
.print tran v(IN) v(OUT)
.meas tran Vmax MAX v(OUT)
.meas tran Trise TRIG v(OUT) VAL=0.5 RISE=1 TARG v(OUT) VAL=4.5 RISE=1
.end
"
            },
            new ExampleCircuit
            {
                Name = "Band-Pass Filter (AC + Monte Carlo Step)",
                Category = "Filters",
                Description = "RLC band-pass filter swept across 10 Monte Carlo tolerance runs with merged AC plots.",
                Netlist =
@"* Band-Pass Filter - AC Simulation Stepping with mc()
V1 IN 0 AC 1
L1 IN MIDDLE {mc(0.6, tol)}
C1 MIDDLE OUT {mc(10e-6, tol)}
R1 OUT 0 {mc(1000, tol)}

.param tol=0.2
.ac oct 100 1 500
.step param X 0 9 1
.plot ac v(OUT) merge
.end
"
            },
            new ExampleCircuit
            {
                Name = "RLC Resonant Circuit (AC Bode & Phase)",
                Category = "Filters",
                Description = "Series RLC resonant circuit showing magnitude in dB and phase across 10 Hz to 100 kHz.",
                Netlist =
@"* Series RLC Resonant Circuit - AC Analysis
V1 IN 0 AC 1
R1 IN N1 100
L1 N1 OUT 10m
C1 OUT 0 100n

.ac dec 100 10 100k
.plot ac vdb(OUT)
.plot ac vp(OUT)
.meas ac PeakGain MAX vm(OUT)
.end
"
            },
            new ExampleCircuit
            {
                Name = "Diode I-V Characteristic (DC Sweep)",
                Category = "Semiconductors",
                Description = "Forward I-V characteristic of a 1N4148 silicon diode using DC sweep.",
                Netlist =
@"* Diode Forward I-V Characteristic Curve
V1 ANODE 0 0
R1 ANODE D_IN 100
D1 D_IN 0 D1N4148
.model D1N4148 D(IS=2.52n RS=0.568 N=1.752 BV=100 IBV=100u)

.dc V1 0 2 0.01
.plot dc i(V1)
.plot dc v(D_IN)
.print dc v(D_IN) i(V1)
.end
"
            },
            new ExampleCircuit
            {
                Name = "Full-Wave Bridge Rectifier (Transient + Ripple)",
                Category = "Power",
                Description = "60 Hz full-wave bridge rectifier with smoothing capacitor and ripple voltage measurement.",
                Netlist =
@"* Full-Wave Bridge Rectifier with Smoothing Capacitor
VAC AC1 AC2 SIN(0 12 60)
RREF AC2 0 1Meg
D1 AC1 OUT D1N4004
D2 AC2 OUT D1N4004
D3 0 AC1 D1N4004
D4 0 AC2 D1N4004
C1 OUT 0 470u
RLOAD OUT 0 220
.model D1N4004 D(IS=14.11n RS=0.03389 N=1.984 BV=400 IBV=10u)

.tran 100u 50m
.plot tran v(AC1,AC2) v(OUT)
.meas tran Vout_Max MAX v(OUT) FROM=20m TO=50m
.meas tran Vout_Min MIN v(OUT) FROM=20m TO=50m
.meas tran Vripple PP v(OUT) FROM=20m TO=50m
.end
"
            },
            new ExampleCircuit
            {
                Name = "BJT Common-Emitter Amplifier (OP + AC + TRAN + Fourier)",
                Category = "Amplifiers",
                Description = "Single-stage NPN common-emitter amplifier with operating point, AC frequency response, transient waveform, and Fourier THD analysis.",
                Netlist =
@"* BJT Common-Emitter Amplifier
VCC VCC 0 12
VIN IN 0 SIN(0 10m 1k) AC 10m
CIN IN BASE 10u
R1 VCC BASE 47k
R2 BASE 0 10k
RC VCC COLL 2.2k
RE EMIT 0 470
CE EMIT 0 100u
COUT COLL OUT 10u
RLOAD OUT 0 10k
Q1 COLL BASE EMIT Q2N2222
.model Q2N2222 NPN(BF=200 IS=1e-14 VAF=100)

.op
.ac dec 50 10 1Meg
.tran 10u 3m
.four 1k v(OUT)
.plot tran v(IN) v(OUT)
.plot ac vdb(OUT)
.end
"
            },
            new ExampleCircuit
            {
                Name = "CMOS Inverter (DC Transfer + Transient)",
                Category = "Digital",
                Description = "CMOS logic inverter showing voltage transfer curve (DC sweep) and switching transient.",
                Netlist =
@"* CMOS Inverter - DC Transfer Curve & Switching Transient
VDD VDD 0 5
VIN IN 0 PULSE(0 5 10n 2n 2n 40n 100n)
MP OUT IN VDD VDD PMOS_MOD W=20u L=1u
MN OUT IN 0 0 NMOS_MOD W=10u L=1u
CLOAD OUT 0 100f
.model NMOS_MOD NMOS(LEVEL=1 VTO=0.7 KP=110u)
.model PMOS_MOD PMOS(LEVEL=1 VTO=-0.7 KP=50u)

.dc VIN 0 5 0.05
.tran 0.5n 150n
.plot dc v(OUT)
.plot tran v(IN) v(OUT)
.end
"
            },
            new ExampleCircuit
            {
                Name = "Behavioral AM Modulator (SpiceSharpBehavioral)",
                Category = "Behavioral",
                Description = "Amplitude-modulated RF carrier using a SpiceSharpBehavioral B-source expression with envelope demodulation.",
                Netlist =
@"* Behavioral AM Modulator (B-Source)
VMSG MSG 0 SIN(0 1 1k)
VCAR CAR 0 SIN(0 1 20k)
BAM MOD 0 V={(1 + 0.7 * v(MSG)) * v(CAR)}
RLOAD MOD 0 1k

.tran 2u 2m
.plot tran v(MSG) v(MOD)
.meas tran Vmod_RMS RMS v(MOD)
.end
"
            },
            new ExampleCircuit
            {
                Name = "Thermal Noise Spectrum (.NOISE + .SAVE)",
                Category = "Noise",
                Description = "Output and input-referred noise spectral density of a 10 kOhm RC low-pass filter from 10 Hz to 1 MHz (viewable in Exports tab).",
                Netlist =
@"* RC Low-Pass Filter Thermal Noise Analysis
V1 IN 0 AC 1
R1 IN OUT 10k
C1 OUT 0 10n

.noise v(OUT) V1 dec 50 10 1Meg
.save v(onoise) v(inoise)
.end
"
            },
            new ExampleCircuit
            {
                Name = "Voltage Divider Monte Carlo Histogram (.MC)",
                Category = "Statistical",
                Description = "200-sample Monte Carlo analysis of a resistive voltage divider with 5% resistor tolerances.",
                Netlist =
@"* Voltage Divider - Monte Carlo Histogram
V1 IN 0 10
R1 IN OUT {gauss(10k, 0.05, 3)}
R2 OUT 0 {gauss(10k, 0.05, 3)}

.op
.mc 200 OP v(OUT) MAX
.end
"
            }
        };
    }
}
