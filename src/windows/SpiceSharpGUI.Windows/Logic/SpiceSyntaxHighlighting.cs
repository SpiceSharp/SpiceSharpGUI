using ICSharpCode.AvalonEdit.Highlighting;
using ICSharpCode.AvalonEdit.Highlighting.Xshd;
using System.IO;
using System.Xml;

namespace SpiceSharpGUI.Windows.Logic
{
    public static class SpiceSyntaxHighlighting
    {
        private static IHighlightingDefinition _lightDefinition;
        private static IHighlightingDefinition _darkDefinition;

        private const string SharedRules = @"
  <RuleSet ignoreCase=""true"">
    <!-- Full-line comments starting with * -->
    <Span color=""Comment"" begin=""^\s*\*"" />
    <!-- Inline comments starting with ; -->
    <Span color=""Comment"" begin="";"" />

    <!-- Quoted strings -->
    <Span color=""String"" begin=""&quot;"" end=""&quot;"" />
    <Span color=""String"" begin=""'"" end=""'"" />

    <!-- Curly-brace expressions -->
    <Span color=""Expression"" begin=""\{"" end=""\}"" />

    <!-- SPICE Dot Directives -->
    <Rule color=""Directive"">^\s*\.[a-zA-Z_][a-zA-Z0-9_]*</Rule>

    <!-- Component designators at start of line -->
    <Rule color=""Component"">^\s*[RCLVIEFGHBDQMJKSWTXAUrclviefghbdqmjkswtxau][a-zA-Z0-9_]*</Rule>

    <!-- Built-in analysis / waveform / measurement keywords -->
    <Keywords color=""AnalysisKeyword"">
      <Word>AC</Word>
      <Word>DC</Word>
      <Word>TRAN</Word>
      <Word>OP</Word>
      <Word>NOISE</Word>
      <Word>DEC</Word>
      <Word>OCT</Word>
      <Word>LIN</Word>
      <Word>LIST</Word>
      <Word>PARAM</Word>
      <Word>MERGE</Word>
      <Word>SIN</Word>
      <Word>PULSE</Word>
      <Word>EXP</Word>
      <Word>PWL</Word>
      <Word>SFFM</Word>
      <Word>AM</Word>
      <Word>TRIG</Word>
      <Word>TARG</Word>
      <Word>WHEN</Word>
      <Word>FIND</Word>
      <Word>FROM</Word>
      <Word>TO</Word>
      <Word>AT</Word>
      <Word>MIN</Word>
      <Word>MAX</Word>
      <Word>AVG</Word>
      <Word>RMS</Word>
      <Word>PP</Word>
      <Word>INTEG</Word>
      <Word>DERIV</Word>
      <Word>RISE</Word>
      <Word>FALL</Word>
      <Word>CROSS</Word>
      <Word>VAL</Word>
      <Word>TD</Word>
      <Word>NPN</Word>
      <Word>PNP</Word>
      <Word>NMOS</Word>
      <Word>PMOS</Word>
      <Word>NJF</Word>
      <Word>PJF</Word>
      <Word>SW</Word>
      <Word>CSW</Word>
    </Keywords>

    <!-- Probe / math functions -->
    <Rule color=""Function"">\b(v|vm|vp|vr|vi|vdb|i|im|ip|ir|ii|idb|p|mc|gauss|flat|aunif|unif|agauss|wc|limit|table|if|abs|sqrt|sin|cos|tan|exp|log|log10|ln|pow|min|max)\s*(?=\()</Rule>

    <!-- Numeric literals with optional scientific notation and SPICE engineering suffixes -->
    <Rule color=""Number"">\b[0-9]+(\.[0-9]+)?([eE][+-]?[0-9]+|meg|mil|[fpnumkgtFPNUMKGT])?\b</Rule>
  </RuleSet>
</SyntaxDefinition>";

        private static readonly string LightXshd = @"<?xml version=""1.0""?>
<SyntaxDefinition name=""SPICE"" xmlns=""http://icsharpcode.net/sharpdevelop/syntaxdefinition/2008"">
  <Color name=""Comment"" foreground=""#008000"" fontStyle=""italic"" />
  <Color name=""Directive"" foreground=""#0000CC"" fontWeight=""bold"" />
  <Color name=""AnalysisKeyword"" foreground=""#7B1FA2"" fontWeight=""bold"" />
  <Color name=""Component"" foreground=""#006666"" fontWeight=""bold"" />
  <Color name=""Function"" foreground=""#A31515"" />
  <Color name=""Expression"" foreground=""#8B4513"" />
  <Color name=""Number"" foreground=""#098658"" />
  <Color name=""String"" foreground=""#A31515"" />" + SharedRules;

        private static readonly string DarkXshd = @"<?xml version=""1.0""?>
<SyntaxDefinition name=""SPICE-Dark"" xmlns=""http://icsharpcode.net/sharpdevelop/syntaxdefinition/2008"">
  <Color name=""Comment"" foreground=""#6A9955"" fontStyle=""italic"" />
  <Color name=""Directive"" foreground=""#60A5FA"" fontWeight=""bold"" />
  <Color name=""AnalysisKeyword"" foreground=""#C084FC"" fontWeight=""bold"" />
  <Color name=""Component"" foreground=""#2DD4BF"" fontWeight=""bold"" />
  <Color name=""Function"" foreground=""#FBBF24"" />
  <Color name=""Expression"" foreground=""#FB923C"" />
  <Color name=""Number"" foreground=""#34D399"" />
  <Color name=""String"" foreground=""#F87171"" />" + SharedRules;

        public static IHighlightingDefinition Definition => GetDefinition(ThemeManager.CurrentTheme);

        public static IHighlightingDefinition GetDefinition(AppTheme theme)
        {
            if (theme == AppTheme.Dark)
            {
                if (_darkDefinition == null)
                {
                    _darkDefinition = LoadXshd(DarkXshd);
                }
                return _darkDefinition;
            }

            if (_lightDefinition == null)
            {
                _lightDefinition = LoadXshd(LightXshd);
            }
            return _lightDefinition;
        }

        private static IHighlightingDefinition LoadXshd(string xshd)
        {
            using (var stringReader = new StringReader(xshd))
            using (var xmlReader = XmlReader.Create(stringReader))
            {
                return HighlightingLoader.Load(xmlReader, HighlightingManager.Instance);
            }
        }
    }
}
