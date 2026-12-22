using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using WookText.App;
using WookText.Core;

namespace WookText.App.SmokeTests;

internal static class SearchPerformanceChecks
{
    internal static async Task RunAsync(string output)
    {
        string directory = Path.Combine(output, "fixtures", "search-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        EditorPreferencesService preferences = new(new PreferencesStore(Path.Combine(directory, "settings.json")));
        preferences.Update(preferences.Current with { RememberSession = false, ShowMinimap = false });
        MainWindow window = new(preferences, _ => MessageBoxResult.No);
        Program.ShowOffscreen(window);
        await Program.WaitForIdleAsync(window);
        EditorDocument document = window.ActiveDocument!;
        var editor = document.Editor;
        string json = "[" + string.Join(',', Enumerable.Repeat("{\"id\":1,\"message\":\"한글😀\"}", 40_000)) + ",\"UNIQUE-END\"]";
        Clipboard.SetText(json);
        ApplicationCommands.Paste.Execute(null, editor.TextArea);
        Check(editor.Document.LineCount == 1 && !document.IsLargeFile && editor.Text == json,
            "A pasted minified JSON below the large-file threshold must retain its content and normal session policy.");
        var version = editor.Document.Version;
        bool canUndo = editor.CanUndo;
        ApplicationCommands.Find.Execute(null, editor.TextArea);
        await Program.WaitForIdleAsync(window);
        TextBox find = (TextBox)window.FindName("FindBox");
        TextBlock summary = (TextBlock)window.FindName("SearchSummary");
        CheckBox matchCase = (CheckBox)window.FindName("MatchCase");
        Button replaceAll = (Button)window.FindName("ReplaceAllButton");
        CheckBox linked = (CheckBox)window.FindName("EditAllMatches");
        var view = editor.TextArea.TextView;
        view.EnsureVisualLines();
        var visualLine = view.VisualLines[0];
        Stopwatch watch = Stopwatch.StartNew();
        find.Text = "id";
        Task superseded = window.SearchCompletion;
        find.Text = "\"";
        Check(!window.SearchCompletion.IsCompleted && !replaceAll.IsEnabled && !linked.IsEnabled,
            "Typing must return before background search and disable stale bulk-edit targets.");
        bool inputServiced = false;
        await window.Dispatcher.InvokeAsync(() => inputServiced = true, DispatcherPriority.Input);
        Check(inputServiced, "Input must be serviced while a search is pending.");
        await window.SearchCompletion;
        await superseded;
        watch.Stop();
        Check(summary.Text.Contains("10,000개 초과") && !replaceAll.IsEnabled && !linked.IsEnabled,
            "Dense matches must report a limit and disable partial bulk edits.");
        replaceAll.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        linked.IsChecked = true;
        Check(linked.IsChecked == false && editor.Document.Version.CompareAge(version) == 0,
            "Direct bulk-edit events must also reject a truncated result.");
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(ReferenceEquals(visualLine, view.VisualLines[0]), "Query changes must not reconstruct a long visual line.");
        Check(!view.LineTransformers.Any(transformer => transformer.GetType().Name.StartsWith("SearchMatch")),
            "Search must not split the long line into one text run per match.");

        editor.Select(0, 0);
        FindNext();
        await window.SearchNavigationCompletion;
        Check(editor.SelectedText == "\"", "Truncated results must still support next-match navigation.");
        find.Text = "unique-end";
        await window.SearchCompletion;
        SearchMatchRenderer renderer = view.BackgroundRenderers.OfType<SearchMatchRenderer>().Single();
        Check(renderer.Offsets.Count == 1, "A less frequent query must restore complete results.");
        matchCase.IsChecked = true;
        matchCase.IsChecked = false;
        await window.SearchCompletion;
        Check(renderer.Offsets.Count == 1, "Only the latest case option may publish results.");
        List<int> cached = renderer.Offsets;
        FindNext();
        await window.SearchNavigationCompletion;
        // ScrollViewer applies the requested offset in the next layout pass.
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(editor.SelectedText == "UNIQUE-END" && editor.HorizontalOffset > 0 && ReferenceEquals(cached, renderer.Offsets),
            "Cached navigation must reveal a far-right match without rescanning or recreating results.");
        Check(editor.Document.Version.CompareAge(version) == 0 && editor.CanUndo == canUndo,
            "Searching must preserve text, undo and document version.");
        await Program.RenderAsync(window, Path.Combine(output, "search-large-json.png"), 1240, 800);

        find.Text = "UNIQUE-END";
        FindNext();
        Task pendingNavigation = window.SearchNavigationCompletion;
        editor.CaretOffset = 7;
        await pendingNavigation;
        Check(editor.CaretOffset == 7, "Direct caret movement must cancel a pending search even with an empty selection.");
        find.Text = "unique-end";
        FindNext();
        pendingNavigation = window.SearchNavigationCompletion;
        editor.Document.Insert(0, "changed ");
        editor.Select(0, 0);
        await pendingNavigation;
        Check(editor.SelectionStart == 0 && editor.SelectionLength == 0, "Editing must cancel pending navigation.");
        editor.Undo();
        find.Text = "UNIQUE-END";
        FindNext();
        pendingNavigation = window.SearchNavigationCompletion;
        EditorDocument second = window.NewDocument();
        second.Editor.Text = "another tab";
        await window.SearchCompletion;
        await pendingNavigation;
        Check(second.Editor.SelectionLength == 0 && renderer.Offsets.Count == 0
            && !view.BackgroundRenderers.Contains(renderer), "Switching tabs must remove old results and cancel movement.");
        ((TabControl)window.FindName("DocumentTabs")).SelectedItem = document;
        find.Text = "id";
        FindNext();
        pendingNavigation = window.SearchNavigationCompletion;
        int beforeClose = editor.SelectionStart;
        Button close = Descendants((Border)window.FindName("SearchPanel")).OfType<Button>().Single(b => Equals(b.Content, "닫기"));
        close.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await pendingNavigation;
        await window.SearchCompletion;
        Check(!view.BackgroundRenderers.Contains(renderer) && editor.SelectionStart == beforeClose,
            "Closing search must cancel movement and detach the renderer.");
        await Program.CloseWindowAsync(window);

        // A real file with two million lines exercises the same snapshot search as bulk logs.
        string logPath = Path.Combine(directory, "two-million-lines.log");
        await Task.Run(async () =>
        {
            await using StreamWriter writer = new(logPath);
            string block = string.Concat(Enumerable.Repeat("INFO event=ok user=한글\n", 1000));
            for (int i = 0; i < 1999; i++) await writer.WriteAsync(block);
            for (int i = 0; i < 999; i++) await writer.WriteLineAsync("INFO event=ok user=한글");
            await writer.WriteAsync("LOG-END-MARKER");
        });
        MainWindow logs = new(preferences, _ => MessageBoxResult.No);
        Program.ShowOffscreen(logs);
        await Program.WaitForIdleAsync(logs);
        await logs.OpenFileAsync(logPath);
        var log = logs.ActiveDocument!;
        Check(log.IsLargeFile && log.Editor.Document.LineCount == 2_000_000, "Two million lines must enter large-file mode.");
        ApplicationCommands.Find.Execute(null, logs);
        await Program.WaitForIdleAsync(logs);
        ((TextBox)logs.FindName("FindBox")).Text = "LOG-END-MARKER";
        int ticks = 0;
        DispatcherTimer heartbeat = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(1) };
        heartbeat.Tick += (_, _) => ticks++;
        heartbeat.Start();
        Stopwatch logSearchWatch = Stopwatch.StartNew();
        logs.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(logs), 0, Key.F3)
        { RoutedEvent = Keyboard.PreviewKeyDownEvent });
        await logs.SearchNavigationCompletion;
        logSearchWatch.Stop();
        heartbeat.Stop();
        // A fast scan can finish before Windows delivers the first timer tick.
        Check(log.Editor.SelectedText == "LOG-END-MARKER" && (ticks > 0 || logSearchWatch.ElapsedMilliseconds < 100),
            "Searching two million lines must find the last marker quickly or keep servicing UI input.");
        await Program.RenderAsync(logs, Path.Combine(output, "search-million-line-log.png"), 1240, 800);
        await Program.CloseWindowAsync(logs);
        Directory.Delete(directory, true);
        Console.WriteLine($"PASS: minified JSON clipboard/search {watch.Elapsed.TotalMilliseconds:0} ms, bounded results, cached navigation, cancellation and two-million-line log {logSearchWatch.Elapsed.TotalMilliseconds:0} ms, heartbeat {ticks}.");

        void FindNext() => window.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(window), 0, Key.F3)
        { RoutedEvent = Keyboard.PreviewKeyDownEvent });
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        foreach (object child in LogicalTreeHelper.GetChildren(root))
            if (child is DependencyObject dependency)
            {
                yield return dependency;
                foreach (DependencyObject descendant in Descendants(dependency)) yield return descendant;
            }
    }

    private static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
