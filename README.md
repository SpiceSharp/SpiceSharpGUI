# <img src="https://spicesharp.github.io/SpiceSharp/api/images/logo_full.svg" width="45px" /> Spice#/SpiceSharpGUI

SpiceSharpGUI is a SPICE circuit simulation environment for Windows built with [SpiceSharp](https://github.com/SpiceSharp/SpiceSharp), [SpiceSharpParser](https://github.com/SpiceSharp/SpiceSharpParser), [SpiceSharpBehavioral](https://github.com/SpiceSharp/SpiceSharpBehavioral), and `SpiceSharpParser.CustomComponents`.

## Features

- **SPICE Netlist Editor** (powered by AvalonEdit)
  - Custom SPICE syntax highlighting with live **Light & Dark theme** support (`Tools → Toggle Dark / Light Theme`)
  - Context-aware **SPICE Auto-Completion (IntelliSense)** on `.`, `v(`, `i(`, and `Ctrl+Space` (suggesting directives, waveforms, and live circuit nodes/sources)
  - **Live Netlist Outline** sidebar (`Analyses`, `Outputs`, `Components`, `Models & Subcircuits`, `Parameters`) with click-to-jump navigation
  - **Insert Snippet** menu (`Insert ▾`) and **Netlist Formatter** (`Ctrl+Shift+F`)
  - Find/Search (`Ctrl+F`), Undo/Redo, Comment/Uncomment (`Ctrl+/`), Word Wrap, and Font Zoom (`Ctrl+MouseWheel`)
  - Inline clickable diagnostics panel — double-click any parse, reader, or circuit validation error to jump straight to that line
  - Compatibility mode selection (`Standard / Spice3f5`, `LTspice`, `PSpice`), external file encoding, deterministic random seed, and parallel thread control
- **Circuit & Simulation Analysis**
  - Full circuit topology validation (floating nodes, voltage loops, missing references)
  - Parallel simulation execution with live progress and instant cancellation
  - 10 built-in **Example Circuits** (`File → Examples`), **Duplicate Netlist** (`Ctrl+D`), and **SPICE Quick Reference** (`F1`)
  - Built-in **Engineering Calculators & Netlist Generator** (`Tools → Engineering Calculators`, `Ctrl+Shift+C`) for RC/RL/RLC filters, voltage dividers, dB/ratio, frequency/period, and SPICE unit parsing
  - Drag-and-drop file opening, command-line file arguments, and persistent Recent Files
- **Interactive Plots & Results** (powered by OxyPlot)
  - **Dual Measurement Cursors (A/B)** with live `ΔX`, `ΔY`, `1/|ΔX|` frequency, slope, and **Snap Min/Max**
  - **Live Waveform Statistics** strip (`Min`, `Max`, `Peak-to-Peak`, time-weighted `Avg`, and `RMS`) for the active trace
  - High-contrast scientific color palette, working legends, gridlines, markers, log X/Y scaling, trace search/filtering, and Reset Zoom
  - Export plots to **PNG**, **SVG**, **BMP**, **CSV**, or **Copy Image to Clipboard**
  - **Monte Carlo Histograms** (`.MC`) with adjustable bin count, summary statistics (Samples, Mean, StdDev, Min, Max), and PNG/SVG/CSV export
  - **Measurements** (`.MEAS`) table with engineering formatting and CSV export
  - **Fourier Analysis** (`.FOUR`) with THD summary, harmonics table, harmonic spectrum chart, and CSV export
  - **Prints** (`.PRINT`) and **Exports** (`.SAVE` for OP, DC, AC, TRAN, NOISE) with CSV / `.RES` export
  - **Circuit Inspector** to search and inspect expanded circuit components, models, and nodes
  - **Simulation & Summary Statistics** with timing breakdowns
- **Multi-Document Interface (MDI)**
  - Staggered window placement, Cascade, Tile Horizontally, Tile Vertically, Close Active (`Ctrl+W`), and unsaved-change protection

## Screenshots

### Netlist Editor, Live Outline & Waveform Cursors (Light Theme)
![Netlist Editor and XY Plot with Dual Cursors](/screenshots/screen01.png)

### Dark Theme & Fourier Harmonic Analysis (`.FOUR`)
![Dark Theme and Fourier Analysis](/screenshots/screen02.png)

### Monte Carlo Parametric Sweep & Histogram (`.STEP` / `.MC`)
![Monte Carlo Sweep and Histogram](/screenshots/screen03.png)

### Built-In SPICE Engineering Calculators & Netlist Generator
![Engineering Calculators](/screenshots/screen04.png)
