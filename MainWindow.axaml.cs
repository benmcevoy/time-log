using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.Threading;
using TimeLog.Data;
using TimeLog.Lexer;
using TimeLog.Parser;

namespace TimeLog
{
    public partial class MainWindow : Window
    {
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
