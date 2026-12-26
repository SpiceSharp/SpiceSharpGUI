namespace SpiceSharpGUI.Windows.Logic
{
    public enum DiagnosticSeverity
    {
        Info,
        Warning,
        Error
    }

    public class DiagnosticItem
    {
        public DiagnosticSeverity Severity { get; set; }
        public string Source { get; set; }
        public int Line { get; set; }
        public int Column { get; set; }
        public string Message { get; set; }

        public string Location => Line > 0
            ? (Column > 0 ? $"Ln {Line}, Col {Column}" : $"Ln {Line}")
            : "-";

        public override string ToString()
        {
            var prefix = Line > 0 ? $"[Line {Line}] " : string.Empty;
            return $"{Severity}: {prefix}{Message}";
        }
    }
}
