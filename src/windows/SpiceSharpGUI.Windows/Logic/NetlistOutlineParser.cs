using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace SpiceSharpGUI.Windows.Logic
{
    public class OutlineItem
    {
        public string Category { get; set; }
        public string Name { get; set; }
        public string Detail { get; set; }
        public int LineNumber { get; set; }

        public string Display => string.IsNullOrWhiteSpace(Detail)
            ? $"{Name}  (Ln {LineNumber})"
            : $"{Name} — {Detail}  (Ln {LineNumber})";
    }

    public class OutlineGroup
    {
        public string Header { get; set; }
        public List<OutlineItem> Items { get; } = new List<OutlineItem>();
        public string DisplayHeader => $"{Header} ({Items.Count})";
    }

    public static class NetlistOutlineParser
    {
        private static readonly HashSet<string> AnalysisDirectives = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".op", ".dc", ".ac", ".tran", ".noise", ".step", ".mc", ".tf", ".sens"
        };

        private static readonly HashSet<string> OutputDirectives = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".plot", ".print", ".save", ".meas", ".measure", ".four"
        };

        private static readonly HashSet<string> DefinitionDirectives = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".model", ".subckt", ".include", ".lib"
        };

        private static readonly HashSet<string> ParamDirectives = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".param", ".func", ".temp", ".ic", ".nodeset", ".options"
        };

        private static readonly Regex ComponentRegex = new Regex(
            @"^\s*([RCLVIEFGHBDQMJKSWTXA][A-Za-z0-9_\.]*)\s+(.*)$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static List<OutlineGroup> Parse(string netlist, bool firstLineIsTitle = true)
        {
            var analyses = new OutlineGroup { Header = "Analyses" };
            var outputs = new OutlineGroup { Header = "Outputs & Measurements" };
            var components = new OutlineGroup { Header = "Components" };
            var definitions = new OutlineGroup { Header = "Models & Subcircuits" };
            var parameters = new OutlineGroup { Header = "Parameters & Options" };

            if (string.IsNullOrEmpty(netlist))
            {
                return new List<OutlineGroup>();
            }

            var lines = netlist.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
            for (int i = 0; i < lines.Length; i++)
            {
                int lineNumber = i + 1;
                if (firstLineIsTitle && i == 0)
                {
                    continue;
                }

                string raw = StripInlineComment(lines[i]).Trim();
                if (string.IsNullOrEmpty(raw) || raw.StartsWith("*") || raw.StartsWith("+"))
                {
                    continue;
                }

                if (raw.StartsWith("."))
                {
                    var tokens = raw.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    if (tokens.Length == 0) continue;
                    string directive = tokens[0];
                    string rest = raw.Length > directive.Length ? raw.Substring(directive.Length).Trim() : string.Empty;

                    if (AnalysisDirectives.Contains(directive))
                    {
                        analyses.Items.Add(new OutlineItem
                        {
                            Category = "Analysis",
                            Name = directive.ToUpperInvariant(),
                            Detail = Truncate(rest, 36),
                            LineNumber = lineNumber
                        });
                    }
                    else if (OutputDirectives.Contains(directive))
                    {
                        outputs.Items.Add(new OutlineItem
                        {
                            Category = "Output",
                            Name = directive.ToUpperInvariant(),
                            Detail = Truncate(rest, 36),
                            LineNumber = lineNumber
                        });
                    }
                    else if (DefinitionDirectives.Contains(directive))
                    {
                        definitions.Items.Add(new OutlineItem
                        {
                            Category = "Definition",
                            Name = tokens.Length > 1 ? $"{directive} {tokens[1]}" : directive,
                            Detail = tokens.Length > 2 ? Truncate(string.Join(" ", tokens.Skip(2)), 28) : string.Empty,
                            LineNumber = lineNumber
                        });
                    }
                    else if (ParamDirectives.Contains(directive))
                    {
                        parameters.Items.Add(new OutlineItem
                        {
                            Category = "Parameter",
                            Name = directive,
                            Detail = Truncate(rest, 36),
                            LineNumber = lineNumber
                        });
                    }
                }
                else
                {
                    var match = ComponentRegex.Match(raw);
                    if (match.Success)
                    {
                        string designator = match.Groups[1].Value;
                        string rest = match.Groups[2].Value.Trim();
                        components.Items.Add(new OutlineItem
                        {
                            Category = "Component",
                            Name = designator,
                            Detail = Truncate(rest, 32),
                            LineNumber = lineNumber
                        });
                    }
                }
            }

            var result = new List<OutlineGroup>();
            if (analyses.Items.Count > 0) result.Add(analyses);
            if (outputs.Items.Count > 0) result.Add(outputs);
            if (components.Items.Count > 0) result.Add(components);
            if (definitions.Items.Count > 0) result.Add(definitions);
            if (parameters.Items.Count > 0) result.Add(parameters);
            return result;
        }

        public static List<string> ExtractNodes(string netlist, bool firstLineIsTitle = true)
        {
            var nodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(netlist))
            {
                return new List<string>();
            }

            var lines = netlist.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
            for (int i = 0; i < lines.Length; i++)
            {
                if (firstLineIsTitle && i == 0) continue;
                string raw = StripInlineComment(lines[i]).Trim();
                if (string.IsNullOrEmpty(raw) || raw.StartsWith("*") || raw.StartsWith(".") || raw.StartsWith("+"))
                {
                    continue;
                }

                var tokens = raw.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (tokens.Length < 3) continue;

                char prefix = char.ToUpperInvariant(tokens[0][0]);
                int nodeCount = 0;
                switch (prefix)
                {
                    case 'R':
                    case 'C':
                    case 'L':
                    case 'V':
                    case 'I':
                    case 'D':
                    case 'B':
                        nodeCount = 2;
                        break;
                    case 'Q':
                    case 'J':
                        nodeCount = 3;
                        break;
                    case 'M':
                    case 'E':
                    case 'G':
                    case 'S':
                    case 'T':
                        nodeCount = 4;
                        break;
                }

                for (int n = 1; n <= nodeCount && n < tokens.Length; n++)
                {
                    string tok = tokens[n];
                    if (tok != "0" && !tok.Contains("=") && !tok.StartsWith("{"))
                    {
                        nodes.Add(tok);
                    }
                }
            }

            return nodes.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public static List<string> ExtractVoltageSources(string netlist, bool firstLineIsTitle = true)
        {
            var sources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(netlist))
            {
                return new List<string>();
            }

            var lines = netlist.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
            for (int i = 0; i < lines.Length; i++)
            {
                if (firstLineIsTitle && i == 0) continue;
                string raw = StripInlineComment(lines[i]).Trim();
                if (string.IsNullOrEmpty(raw) || raw.StartsWith("*") || raw.StartsWith(".")) continue;

                var tokens = raw.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (tokens.Length >= 3 && (tokens[0].StartsWith("V", StringComparison.OrdinalIgnoreCase) ||
                                           tokens[0].StartsWith("E", StringComparison.OrdinalIgnoreCase) ||
                                           tokens[0].StartsWith("H", StringComparison.OrdinalIgnoreCase)))
                {
                    sources.Add(tokens[0]);
                }
            }

            return sources.OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public static string FormatNetlist(string netlist, bool firstLineIsTitle = true)
        {
            if (string.IsNullOrEmpty(netlist))
            {
                return string.Empty;
            }

            var lines = netlist.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
            var sb = new StringBuilder();
            int subcktDepth = 0;
            bool previousWasBlank = false;

            for (int i = 0; i < lines.Length; i++)
            {
                if (firstLineIsTitle && i == 0)
                {
                    sb.AppendLine(lines[i].TrimEnd());
                    continue;
                }

                string trimmed = lines[i].Trim();
                if (string.IsNullOrEmpty(trimmed))
                {
                    if (!previousWasBlank)
                    {
                        sb.AppendLine();
                        previousWasBlank = true;
                    }
                    continue;
                }

                previousWasBlank = false;

                if (trimmed.StartsWith(".ends", StringComparison.OrdinalIgnoreCase))
                {
                    subcktDepth = Math.Max(0, subcktDepth - 1);
                }

                string indent = new string(' ', subcktDepth * 4);
                // Collapse repeated tabs/spaces outside comments & quotes
                string formattedLine = trimmed.StartsWith("*")
                    ? trimmed
                    : NormalizeSpacesOutsideBraces(trimmed);

                sb.AppendLine(indent + formattedLine);

                if (trimmed.StartsWith(".subckt", StringComparison.OrdinalIgnoreCase))
                {
                    subcktDepth++;
                }
            }

            return sb.ToString().TrimEnd('\r', '\n') + Environment.NewLine;
        }

        private static string NormalizeSpacesOutsideBraces(string line)
        {
            var sb = new StringBuilder(line.Length);
            int braceDepth = 0;
            bool inQuotes = false;
            bool lastWasSpace = false;

            foreach (char ch in line)
            {
                if (ch == '"' || ch == '\'')
                {
                    inQuotes = !inQuotes;
                    sb.Append(ch);
                    lastWasSpace = false;
                }
                else if (!inQuotes && ch == '{')
                {
                    braceDepth++;
                    sb.Append(ch);
                    lastWasSpace = false;
                }
                else if (!inQuotes && ch == '}')
                {
                    braceDepth = Math.Max(0, braceDepth - 1);
                    sb.Append(ch);
                    lastWasSpace = false;
                }
                else if (!inQuotes && braceDepth == 0 && (ch == ' ' || ch == '\t'))
                {
                    if (!lastWasSpace)
                    {
                        sb.Append(' ');
                        lastWasSpace = true;
                    }
                }
                else
                {
                    sb.Append(ch);
                    lastWasSpace = false;
                }
            }

            return sb.ToString();
        }

        private static string StripInlineComment(string line)
        {
            int semi = line.IndexOf(';');
            return semi >= 0 ? line.Substring(0, semi) : line;
        }

        private static string Truncate(string text, int maxLen)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= maxLen) return text;
            return text.Substring(0, maxLen - 1) + "…";
        }
    }
}
