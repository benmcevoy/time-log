using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.CodeCompletion;
using AvaloniaEdit.Document;
using AvaloniaEdit.Editing;
using AvaloniaEdit.Utils;
using TimeLog.Data;
using TimeLog.Lexer;
using TimeLog.Parser;

namespace TimeLog
{

    public class KeywordCompletionData : ICompletionData
    {
        public KeywordCompletionData(string text)
        {
            Content = text;
            Text = $"{text}. ";
        }
        public IImage Image => null;

        public string Text { get; }

        public object Content { get; }

        public object Description => null;

        public double Priority => 0;

        public void Complete(TextArea textArea, ISegment completionSegment,
            EventArgs insertionRequestEventArgs)
        {
            textArea.Document.Replace(completionSegment, Text);
        }
    }

    public partial class MainWindow : Window
    {
        CompletionWindow completionWindow;
        public MainWindow()
        {
            InitializeComponent();

            Closing += MainWindow_Closing;
            Loaded += MainWindow_Loaded;

            // TODO: inject - needs config too
            ViewModel = new MainViewModel(
                new Repository("timesheet.txt", "timesheet_todo.txt"),
                new LogParser(new LineLexer()),
                new KeywordExtractor(),
                new State(this, tb));

            DataContext = ViewModel;

            // styles
            tb.TextArea.TextView.LinkTextForegroundBrush = new SolidColorBrush(Color.Parse("#82b0fa"));
            tb.TextArea.TextEntering += textEditor_TextArea_TextEntering;

            tb.TextArea.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter && e.KeyModifiers.HasFlag(KeyModifiers.Alt))
                {
                    ShowCompletion();
                    //    e.Handled = true;
                }

                if (e.Key == Key.Delete && e.KeyModifiers == KeyModifiers.Shift)
                {
                    AvaloniaEditCommands.DeleteLine.Execute(null, tb.TextArea);
                    e.Handled = true;
                }
            };
        }

        void ShowCompletion()
        {
            var doc = tb.Document;
            var caretOffset = tb.CaretOffset;
            var line = doc.GetLineByOffset(caretOffset);

            var start = caretOffset;
            while (start > line.Offset && (char.IsLetterOrDigit(doc.GetCharAt(start - 1)) || doc.GetCharAt(start - 1) == '-' ))
                start--;

            completionWindow = new CompletionWindow(tb.TextArea);
            completionWindow.Closed += (_, _) => completionWindow = null;

            completionWindow.StartOffset = start;

            completionWindow.CompletionList.CompletionData
                .AddRange(ViewModel.Keywords.Select(x => new KeywordCompletionData(x)));

            completionWindow.Show();

            completionWindow.CompletionList.SelectItem(doc.GetText(start, caretOffset - start));
        }

        void textEditor_TextArea_TextEntering(object sender, TextInputEventArgs e)
        {
            if (e.Text.Length > 0 && completionWindow != null)
            {
                if (!char.IsLetterOrDigit(e.Text[0]))
                {
                    // Whenever a non-letter is typed while the completion window is open,
                    // insert the currently selected element.
                    completionWindow.CompletionList.RequestInsertion(e);
                }
            }
            // Do not set e.Handled=true.
            // We still want to insert the character that was typed.
        }

        private void ViewModel_Synchronize(object? sender, EventArgs e)
            => FindDay();

        private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName != "SelectedDate") return;


            var first = GetFirstVisibleLine();
            var last = GetLastVisibleLine();
            var scrollToLine = ViewModel.LineNumber;
            var offset = (last - first) / 2;
            var currentline = first + offset;
            var totalLines = tb.Document.LineCount;

            // scroll up/down - try to offset it to the middle of the view
            scrollToLine = (scrollToLine <= currentline)
                ? scrollToLine - offset
                : scrollToLine + offset;

            scrollToLine = (scrollToLine > totalLines) ? totalLines : scrollToLine;
            scrollToLine = (scrollToLine < 0) ? 0 : scrollToLine;

            tb.ScrollToLine(scrollToLine);
        }

        private void MainWindow_Loaded(object? sender, RoutedEventArgs e)
        {
            Loaded -= MainWindow_Loaded;
            ViewModel.PropertyChanged += ViewModel_PropertyChanged;

            tb.Text = ViewModel.Text;
            tb.TextChanged += (_, _) => ViewModel.Text = tb.Text;

            tb.CaretOffset = tb.Document.TextLength;
            Dispatcher.UIThread.Post(() => tb.ScrollToLine(tb.Document.LineCount));

            ViewModel.Synchronize += ViewModel_Synchronize;

            completionWindow = new CompletionWindow(tb.TextArea);
        }

        void MainWindow_Closing(object? sender, WindowClosingEventArgs e)
        {
            stats.Focus();
            ViewModel.SaveCommand.Execute(null);
        }

        protected void SyncButton_Click(object sender, RoutedEventArgs e)
            => FindDay();

        private int GetFirstVisibleLine()
        {
            var tv = tb.TextArea.TextView;
            tv.EnsureVisualLines();
            return tv.VisualLines.First().FirstDocumentLine.LineNumber;
        }

        private int GetLastVisibleLine()
        {
            var tv = tb.TextArea.TextView;
            tv.EnsureVisualLines();
            return tv.VisualLines.Last().LastDocumentLine.LineNumber;
        }

        private void FindDay()
        {
            ViewModel.FindDay(GetFirstVisibleLine(), GetLastVisibleLine());
        }

        public MainViewModel ViewModel { get; set; }
    }
}
