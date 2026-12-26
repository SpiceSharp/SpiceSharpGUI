using SpiceSharp.Validation;
using SpiceSharpParser;
using SpiceSharpParser.Common.Validation;
using SpiceSharpParser.CustomComponents;
using SpiceSharpParser.ModelReaders.Netlist.Spice;
using SpiceSharpParser.ModelReaders.Netlist.Spice.Readers.Controls.Plots;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace SpiceSharpGUI.Windows.Logic
{
    public class NetlistAnalysisResult
    {
        public SpiceNetlistParseResult ParseResult { get; set; }
        public SpiceSharpModel Model { get; set; }
        public List<DiagnosticItem> Diagnostics { get; } = new List<DiagnosticItem>();

        public bool HasErrors => Diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error);
        public bool HasWarnings => Diagnostics.Any(d => d.Severity == DiagnosticSeverity.Warning);
        public int ErrorCount => Diagnostics.Count(d => d.Severity == DiagnosticSeverity.Error);
        public int WarningCount => Diagnostics.Count(d => d.Severity == DiagnosticSeverity.Warning);
    }

    public class SpiceHelper
    {
        public static string ResolveWorkingDirectory(string netlistPath, string fallbackWorkingDirectory = null)
        {
            if (!string.IsNullOrWhiteSpace(netlistPath))
            {
                try
                {
                    var dir = Path.GetDirectoryName(netlistPath);
                    if (!string.IsNullOrWhiteSpace(dir) && Directory.Exists(dir))
                    {
                        return dir;
                    }
                }
                catch
                {
                    // Fall back below
                }
            }

            if (!string.IsNullOrWhiteSpace(fallbackWorkingDirectory) && Directory.Exists(fallbackWorkingDirectory))
            {
                return fallbackWorkingDirectory;
            }

            return Environment.CurrentDirectory;
        }

        public static SpiceNetlistParseResult GetSpiceSharpNetlist(
            string netlist,
            int? randomSeed,
            bool hasTitle,
            Encoding encoding,
            CompatibilityOptions compatibility,
            string workingDirectory = null)
        {
            var parser = new SpiceNetlistParser();
            parser.Settings.Lexing.HasTitle = hasTitle;
            parser.Settings.Parsing.IsNewlineRequired = false;
            parser.Settings.Parsing.IsEndRequired = false;
            parser.Settings.WorkingDirectory = ResolveWorkingDirectory(null, workingDirectory);
            parser.Settings.Compatibility = compatibility ?? CompatibilityOptions.None;
            if (encoding != null)
            {
                parser.Settings.ExternalFilesEncoding = encoding;
            }

            return parser.ParseNetlist(netlist ?? string.Empty);
        }

        public static SpiceSharpReader CreateReader(
            int? randomSeed,
            Encoding encoding,
            CompatibilityOptions compatibility,
            string workingDirectory = null)
        {
            var resolvedDir = ResolveWorkingDirectory(null, workingDirectory);
            var settings = new SpiceNetlistReaderSettings(
                new SpiceSharpParser.Common.SpiceNetlistCaseSensitivitySettings(),
                () => resolvedDir,
                encoding ?? Encoding.UTF8,
                ".",
                true);
            settings.Seed = randomSeed;
            settings.Compatibility = compatibility ?? CompatibilityOptions.None;

            var reader = new SpiceSharpReader(settings);
            reader.Settings.UseCustomComponents();
            return reader;
        }

        public static NetlistAnalysisResult ParseAndRead(
            string netlist,
            int? randomSeed,
            bool hasTitle,
            Encoding encoding,
            CompatibilityOptions compatibility,
            string workingDirectory = null,
            bool validateCircuit = false)
        {
            var result = new NetlistAnalysisResult();
            var resolvedDir = ResolveWorkingDirectory(null, workingDirectory);

            var parseResult = GetSpiceSharpNetlist(netlist, randomSeed, hasTitle, encoding, compatibility, resolvedDir);
            result.ParseResult = parseResult;

            if (parseResult?.ValidationResult != null)
            {
                AppendValidationEntries(result.Diagnostics, parseResult.ValidationResult, "Parser");
            }

            if (parseResult?.FinalModel == null)
            {
                if (!result.HasErrors)
                {
                    result.Diagnostics.Add(new DiagnosticItem
                    {
                        Severity = DiagnosticSeverity.Error,
                        Source = "Parser",
                        Message = "Failed to produce a parsed netlist model."
                    });
                }
                return result;
            }

            var reader = CreateReader(randomSeed, encoding, compatibility, resolvedDir);
            var model = reader.Read(parseResult.FinalModel);
            result.Model = model;

            if (model?.ValidationResult != null)
            {
                AppendValidationEntries(result.Diagnostics, model.ValidationResult, "Reader");
            }

            if (validateCircuit && model?.Circuit != null)
            {
                ValidateCircuit(model.Circuit, result.Diagnostics);
            }

            return result;
        }

        public static void ValidateCircuit(SpiceSharp.Circuit circuit, IList<DiagnosticItem> diagnostics)
        {
            if (circuit == null || diagnostics == null)
            {
                return;
            }

            try
            {
                var rules = Helpers.Validate(circuit);
                if (rules == null || rules.ViolationCount == 0)
                {
                    return;
                }

                foreach (var violation in rules.Violations)
                {
                    diagnostics.Add(new DiagnosticItem
                    {
                        Severity = DiagnosticSeverity.Error,
                        Source = "Circuit",
                        Message = FormatViolation(violation)
                    });
                }
            }
            catch (Exception ex)
            {
                diagnostics.Add(new DiagnosticItem
                {
                    Severity = DiagnosticSeverity.Error,
                    Source = "Circuit",
                    Message = $"Circuit validation error: {ex.Message}"
                });
            }
        }

        private static string FormatViolation(IRuleViolation violation)
        {
            if (violation is FloatingNodeRuleViolation floating)
            {
                var nodeName = floating.FloatingVariable?.Name ?? "unknown";
                return $"Floating node '{nodeName}' has no {floating.Type} path to ground.";
            }

            if (violation is VoltageLoopRuleViolation loop)
            {
                var a = loop.First?.Name ?? "?";
                var b = loop.Second?.Name ?? "?";
                var subject = loop.Subject != null ? $" involving {loop.Subject}" : string.Empty;
                return $"Voltage source / inductor loop detected between nodes '{a}' and '{b}'{subject}.";
            }

            if (violation is VariablePresenceRuleViolation presence)
            {
                var v = presence.Variable?.Name ?? "unknown";
                return $"Required node/variable '{v}' is missing from the circuit.";
            }

            return violation?.ToString() ?? "Unknown circuit validation violation.";
        }

        private static void AppendValidationEntries(
            IList<DiagnosticItem> target,
            ValidationEntryCollection entries,
            string defaultSource)
        {
            if (entries == null)
            {
                return;
            }

            foreach (var entry in entries)
            {
                if (entry == null) continue;

                var severity = entry.Level == ValidationEntryLevel.Error
                    ? DiagnosticSeverity.Error
                    : DiagnosticSeverity.Warning;

                target.Add(new DiagnosticItem
                {
                    Severity = severity,
                    Source = entry.Source.ToString() ?? defaultSource,
                    Line = entry.LineInfo?.LineNumber ?? 0,
                    Column = entry.LineInfo != null ? entry.LineInfo.StartColumnIndex + 1 : 0,
                    Message = entry.Exception != null && !string.IsNullOrEmpty(entry.Exception.Message)
                        && (entry.Message == null || !entry.Message.Contains(entry.Exception.Message))
                        ? $"{entry.Message} ({entry.Exception.Message})"
                        : entry.Message
                });
            }
        }

        public static bool IsPlotPositive(XyPlot plot)
        {
            if (plot == null || plot.Series == null || plot.Series.Count == 0)
            {
                return false;
            }

            bool hasPoints = false;
            for (var i = 0; i < plot.Series.Count; i++)
            {
                var points = plot.Series[i]?.Points;
                if (points == null) continue;

                for (var j = 0; j < points.Count; j++)
                {
                    hasPoints = true;
                    var y = points[j].Y;
                    if (double.IsNaN(y) || double.IsInfinity(y) || y <= 0)
                    {
                        return false;
                    }
                }
            }

            return hasPoints;
        }

        public static bool IsPlotXPositive(XyPlot plot)
        {
            if (plot == null || plot.Series == null || plot.Series.Count == 0)
            {
                return false;
            }

            bool hasPoints = false;
            for (var i = 0; i < plot.Series.Count; i++)
            {
                var points = plot.Series[i]?.Points;
                if (points == null) continue;

                for (var j = 0; j < points.Count; j++)
                {
                    hasPoints = true;
                    var x = points[j].X;
                    if (double.IsNaN(x) || double.IsInfinity(x) || x <= 0)
                    {
                        return false;
                    }
                }
            }

            return hasPoints;
        }
    }
}
