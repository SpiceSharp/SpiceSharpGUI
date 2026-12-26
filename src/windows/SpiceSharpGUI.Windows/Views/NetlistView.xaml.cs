using ICSharpCode.AvalonEdit.CodeCompletion;
using ICSharpCode.AvalonEdit.Search;
using SpiceSharpGUI.Windows.Logic;
using SpiceSharpGUI.Windows.ViewModels;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace SpiceSharpGUI.Windows.Views
{
    public partial class NetlistView : UserControl
    {
        private bool _isSyncingFromViewModel;
        private NetlistWindowViewModel _boundViewModel;
        private CompletionWindow _completionWindow;
        private readonly DispatcherTimer _outlineDebounceTimer;

        public NetlistView()
        {
            InitializeComponent();
            SearchPanel.Install(txtNetlist);
            ApplyHighlighting();
            txtNetlist.Options.ConvertTabsToSpaces = true;
            txtNetlist.Options.IndentationSize = 4;

            _outlineDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            _outlineDebounceTimer.Tick += (s, e) =>
            {
                _outlineDebounceTimer.Stop();
                _boundViewModel?.RefreshOutline();
            };

            txtNetlist.TextChanged += TxtNetlist_TextChanged;
            txtNetlist.TextArea.Caret.PositionChanged += Caret_PositionChanged;
            txtNetlist.TextArea.TextEntered += TextArea_TextEntered;
            txtNetlist.TextArea.TextEntering += TextArea_TextEntering;
            DataContextChanged += NetlistView_DataContextChanged;

            ThemeManager.ThemeChanged += OnThemeChanged;
            Unloaded += (s, e) =>
            {
                ThemeManager.ThemeChanged -= OnThemeChanged;
                _outlineDebounceTimer.Stop();
            };
        }

        private void OnThemeChanged(object sender, AppTheme theme)
        {
            Dispatcher.Invoke(ApplyHighlighting);
        }

        private void ApplyHighlighting()
        {
            txtNetlist.SyntaxHighlighting = SpiceSyntaxHighlighting.Definition;
        }

        private void NetlistView_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (_boundViewModel != null)
            {
                _boundViewModel.NavigateToDiagnosticRequested -= OnNavigateToDiagnosticRequested;
                _boundViewModel.NavigateToLineRequested -= OnNavigateToLineRequested;
            }

            _boundViewModel = DataContext as NetlistWindowViewModel;
            if (_boundViewModel != null)
            {
                _boundViewModel.NavigateToDiagnosticRequested += OnNavigateToDiagnosticRequested;
                _boundViewModel.NavigateToLineRequested += OnNavigateToLineRequested;
                SyncFromViewModel();
                _boundViewModel.RefreshOutline();
            }
        }

        private void SyncFromViewModel()
        {
            if (_boundViewModel == null)
            {
                return;
            }

            _isSyncingFromViewModel = true;
            try
            {
                txtNetlist.Text = _boundViewModel.Netlist ?? string.Empty;
            }
            finally
            {
                _isSyncingFromViewModel = false;
            }
        }

        private void TxtNetlist_TextChanged(object sender, EventArgs e)
        {
            if (_isSyncingFromViewModel)
            {
                return;
            }

            if (_boundViewModel != null)
            {
                _boundViewModel.Netlist = txtNetlist.Text;
                _outlineDebounceTimer.Stop();
                _outlineDebounceTimer.Start();
            }
        }

        private void Caret_PositionChanged(object sender, EventArgs e)
        {
            if (_boundViewModel != null)
            {
                var loc = txtNetlist.TextArea.Caret.Location;
                _boundViewModel.CaretPositionText = $"Ln {loc.Line}, Col {loc.Column}";
            }
        }

        private void TextArea_TextEntered(object sender, TextCompositionEventArgs e)
        {
            if (e.Text == ".")
            {
                var linePrefix = GetCurrentLinePrefix();
                if (linePrefix.TrimStart() == ".")
                {
                    ShowCompletions(triggeredByDot: true, triggeredByParen: false);
                }
            }
            else if (e.Text == "(")
            {
                ShowCompletions(triggeredByDot: false, triggeredByParen: true);
            }
        }

        private void TextArea_TextEntering(object sender, TextCompositionEventArgs e)
        {
            if (e.Text.Length > 0 && _completionWindow != null)
            {
                char ch = e.Text[0];
                if (!char.IsLetterOrDigit(ch) && ch != '_' && ch != '.')
                {
                    _completionWindow.CompletionList.RequestInsertion(e);
                }
            }
        }

        private string GetCurrentLinePrefix()
        {
            var caretOffset = txtNetlist.CaretOffset;
            var line = txtNetlist.Document.GetLineByOffset(caretOffset);
            int length = Math.Max(0, caretOffset - line.Offset);
            return txtNetlist.Document.GetText(line.Offset, length);
        }

        private void ShowCompletions(bool triggeredByDot, bool triggeredByParen)
        {
            var items = SpiceCompletionProvider.GetCompletions(
                txtNetlist.Text,
                GetCurrentLinePrefix(),
                _boundViewModel?.HasTitle ?? true,
                triggeredByDot,
                triggeredByParen);

            if (items == null || items.Count == 0)
            {
                return;
            }

            _completionWindow = new CompletionWindow(txtNetlist.TextArea);
            var data = _completionWindow.CompletionList.CompletionData;
            foreach (var item in items)
            {
                data.Add(item);
            }

            _completionWindow.Closed += (s, args) => _completionWindow = null;
            _completionWindow.Show();
        }

        private void OnNavigateToDiagnosticRequested(object sender, DiagnosticItem item)
        {
            if (item == null || item.Line <= 0)
            {
                return;
            }

            JumpToLine(item.Line, item.Column > 0 ? item.Column : 1);
        }

        private void OnNavigateToLineRequested(object sender, int lineNumber)
        {
            JumpToLine(lineNumber, 1);
        }

        private void JumpToLine(int lineNumber, int column)
        {
            if (txtNetlist.Document == null || txtNetlist.Document.LineCount == 0)
            {
                return;
            }

            int line = Math.Max(1, Math.Min(lineNumber, txtNetlist.Document.LineCount));
            var docLine = txtNetlist.Document.GetLineByNumber(line);
            int col = Math.Max(1, Math.Min(column, docLine.Length + 1));

            txtNetlist.TextArea.Caret.Line = line;
            txtNetlist.TextArea.Caret.Column = col;
            txtNetlist.Select(docLine.Offset, docLine.Length);
            txtNetlist.ScrollTo(line, col);
            txtNetlist.Focus();
        }

        private void Diagnostics_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (dgDiagnostics.SelectedItem is DiagnosticItem item && _boundViewModel != null)
            {
                _boundViewModel.RequestNavigateToDiagnostic(item);
            }
        }

        private void OutlineItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is OutlineItem item)
            {
                JumpToLine(item.LineNumber, 1);
            }
        }

        private void InsertSnippet_Click(object sender, RoutedEventArgs e)
        {
            var menu = new ContextMenu();
            foreach (var group in SpiceSnippets.All.GroupBy(s => s.Category))
            {
                var catMenu = new MenuItem { Header = group.Key };
                foreach (var snippet in group)
                {
                    var captured = snippet;
                    var item = new MenuItem
                    {
                        Header = captured.Name,
                        ToolTip = $"{captured.Description}\n\n{captured.Code}"
                    };
                    item.Click += (s, args) => InsertSnippetCode(captured.Code);
                    catMenu.Items.Add(item);
                }
                menu.Items.Add(catMenu);
            }

            menu.PlacementTarget = btnInsertSnippet;
            menu.IsOpen = true;
        }

        private void InsertSnippetCode(string code)
        {
            if (string.IsNullOrEmpty(code) || txtNetlist.Document == null)
            {
                return;
            }

            int offset = txtNetlist.CaretOffset;
            var line = txtNetlist.Document.GetLineByOffset(offset);
            string currentLineText = txtNetlist.Document.GetText(line.Offset, line.Length);
            string textToInsert = string.IsNullOrWhiteSpace(currentLineText)
                ? code + Environment.NewLine
                : Environment.NewLine + code + Environment.NewLine;

            txtNetlist.Document.Insert(offset, textToInsert);
            txtNetlist.CaretOffset = offset + textToInsert.Length;
            txtNetlist.Focus();
        }

        private void FormatNetlist_Click(object sender, RoutedEventArgs e)
        {
            FormatNetlist();
        }

        private void FormatNetlist()
        {
            if (txtNetlist.Document == null) return;
            string formatted = NetlistOutlineParser.FormatNetlist(txtNetlist.Text, _boundViewModel?.HasTitle ?? true);
            if (!string.Equals(formatted, txtNetlist.Text, StringComparison.Ordinal))
            {
                // Replace via Document so Ctrl+Z cleanly undoes formatting
                txtNetlist.Document.Replace(0, txtNetlist.Document.TextLength, formatted);
            }
        }

        private void ToggleComment_Click(object sender, RoutedEventArgs e)
        {
            ToggleLineComments();
        }

        private void TxtNetlist_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Space && Keyboard.Modifiers == ModifierKeys.Control)
            {
                ShowCompletions(triggeredByDot: false, triggeredByParen: false);
                e.Handled = true;
            }
            else if (e.Key == Key.OemQuestion && Keyboard.Modifiers == ModifierKeys.Control)
            {
                ToggleLineComments();
                e.Handled = true;
            }
            else if (e.Key == Key.F && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
            {
                FormatNetlist();
                e.Handled = true;
            }
        }

        private void ToggleLineComments()
        {
            var doc = txtNetlist.Document;
            if (doc == null)
            {
                return;
            }

            int startLine = doc.GetLineByOffset(txtNetlist.SelectionStart).LineNumber;
            int endLine = doc.GetLineByOffset(txtNetlist.SelectionStart + txtNetlist.SelectionLength).LineNumber;

            bool allCommented = true;
            for (int i = startLine; i <= endLine; i++)
            {
                var line = doc.GetLineByNumber(i);
                var text = doc.GetText(line.Offset, line.Length).TrimStart();
                if (!text.StartsWith("*"))
                {
                    allCommented = false;
                    break;
                }
            }

            using (doc.RunUpdate())
            {
                for (int i = startLine; i <= endLine; i++)
                {
                    var line = doc.GetLineByNumber(i);
                    var text = doc.GetText(line.Offset, line.Length);
                    if (allCommented)
                    {
                        int starIdx = text.IndexOf('*');
                        if (starIdx >= 0)
                        {
                            int removeLen = (starIdx + 1 < text.Length && text[starIdx + 1] == ' ') ? 2 : 1;
                            doc.Remove(line.Offset + starIdx, removeLen);
                        }
                    }
                    else
                    {
                        doc.Insert(line.Offset, "* ");
                    }
                }
            }
        }

        private void WordWrap_Changed(object sender, RoutedEventArgs e)
        {
            txtNetlist.WordWrap = chkWordWrap.IsChecked == true;
        }

        private void ZoomIn_Click(object sender, RoutedEventArgs e)
        {
            txtNetlist.FontSize = Math.Min(32, txtNetlist.FontSize + 1);
        }

        private void ZoomOut_Click(object sender, RoutedEventArgs e)
        {
            txtNetlist.FontSize = Math.Max(8, txtNetlist.FontSize - 1);
        }

        private void TxtNetlist_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (Keyboard.Modifiers == ModifierKeys.Control)
            {
                if (e.Delta > 0)
                {
                    ZoomIn_Click(sender, e);
                }
                else
                {
                    ZoomOut_Click(sender, e);
                }
                e.Handled = true;
            }
        }
    }
}
