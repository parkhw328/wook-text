using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ICSharpCode.AvalonEdit.Rendering;
using WookText.App;
using WookText.Core;

namespace WookText.App.SmokeTests;

internal static class IndentationGuideChecks
{
    internal static async Task RunAsync(MainWindow window, EditorPreferencesService preferences, string output)
    {
        EditorPreferences original = preferences.Current;
        EditorDocument document = window.NewDocument();
        var editor = document.Editor;
        document.SetLanguage("json");
        try
        {
            foreach (int size in new[] { 2, 4 })
                foreach (bool tabs in new[] { false, true })
                    foreach (string newline in new[] { "\n", "\r\n", "\r" })
                    {
                        preferences.Update(original with
                        {
                            ShowIndentationGuides = true,
                            WordWrap = false,
                            ShowWhitespace = false,
                            Indentation = new() { Size = size, UseTabs = tabs, DetectFromDocument = false },
                            IndentationByLanguage = new()
                        });
                        string unit = tabs ? "\t" : new string(' ', size);
                        string text = string.Join(newline, new[] { "{", unit + "\"editor\": {",
                    unit + unit + "\"font\": \"한글\",", "", unit + unit + "\"size\": 15", unit + "},",
                    unit + "\"other\": {", unit + unit + "\"enabled\": true", unit + "}", "}" });
                        editor.Text = text;
                        editor.Document.UndoStack.ClearAll();
                        editor.CaretOffset = editor.Document.GetLineByNumber(3).Offset + unit.Length * 2;
                        await SettleAsync(window);
                        var version = editor.Document.Version;
                        var view = editor.TextArea.TextView;
                        VisualLine visual = view.GetVisualLine(3)!;
                        var strokes = Strokes(document);
                        Check(strokes.Count > 3 && Active(strokes).Count == 3, "Nested content and the blank line must share the orange guide.");
                        double expectedX = visual.GetVisualPosition(visual.GetVisualColumn(unit.Length), VisualYPosition.LineTop).X - view.HorizontalOffset;
                        Check(Active(strokes).All(line => Math.Abs(line.StartPoint.X - expectedX) <= 1), "Space and tab guides must use actual glyph coordinates.");
                        editor.CaretOffset = editor.Document.GetLineByNumber(8).Offset + unit.Length * 2;
                        await SettleAsync(window);
                        Check(Active(Strokes(document)).Count == 1, "Moving to a sibling must remove the old active guide.");
                        Check(ReferenceEquals(version, editor.Document.Version) && editor.Text == text && !editor.CanUndo,
                            "Drawing and caret movement must preserve the document and undo stack.");

                        editor.Select(editor.Document.GetLineByNumber(3).Offset + unit.Length * 2, 6);
                        int selection = editor.SelectionStart;
                        preferences.Update(preferences.Current with { FontSize = 22, ShowWhitespace = true });
                        await SettleAsync(window);
                        Check(Active(Strokes(document)).Count == 3 && editor.SelectionStart == selection && editor.SelectionLength == 6,
                            "Font and whitespace changes must redraw guides without changing selection.");
                        visual = view.GetVisualLine(3)!;
                        expectedX = visual.GetVisualPosition(visual.GetVisualColumn(unit.Length), VisualYPosition.LineTop).X - view.HorizontalOffset;
                        Check(Active(Strokes(document)).All(line => Math.Abs(line.StartPoint.X - expectedX) <= 1), "Guides must stay aligned with visible tabs after zoom.");
                        Check(ReferenceEquals(version, editor.Document.Version) && !editor.CanUndo, "Display settings must not edit text.");
                    }

            preferences.Update(preferences.Current with
            {
                EnglishFont = "Segoe UI",
                ShowWhitespace = false,
                Indentation = new() { Size = 2, DetectFromDocument = false }
            });
            editor.Text = "{\n  \"editor\": {\n    \"font\": \"한글\",\n\n    \"size\": 15\n  }\n}";
            editor.Document.UndoStack.ClearAll();
            editor.CaretOffset = editor.Document.GetLineByNumber(3).Offset + 4;
            await SettleAsync(window);
            var proportional = Active(Strokes(document));
            Check(proportional.Count == 3 && proportional.Max(line => line.StartPoint.X) - proportional.Min(line => line.StartPoint.X) <= 1,
                "Blank rows must align with actual spaces in proportional fonts, not the wider tab metric.");

            var menu = (MenuItem)window.FindName("IndentationGuidesMenu");
            menu.IsChecked = false;
            menu.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Check(window.Documents.Where(d => !d.IsPdf).All(d => !d.IndentationGuides.IsEnabled), "The menu must update every document.");
            Check(Strokes(document).Count == 0 && !new PreferencesStore(preferences.StoragePath).Load(out _).ShowIndentationGuides,
                "Disabling guides must remove strokes and persist across restarts.");
            menu.IsChecked = true;
            menu.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Check(document.IndentationGuides.IsEnabled && Strokes(document).Count > 0, "Guides must return without editing the document.");

            PreferencesWindow settings = new(preferences.Current);
            ((CheckBox)settings.FindName("IndentationGuidesBox")).IsChecked = false;
            Check(settings.TryGetPreferences(out var pending) && !pending.ShowIndentationGuides && preferences.Current.ShowIndentationGuides,
                "The settings dialog must keep pending changes separate until Apply.");
            settings.Close();

            editor.Select(0, 0);
            editor.CaretOffset = editor.Document.GetLineByNumber(3).Offset + 2;
            preferences.Update(preferences.Current with { EnglishFont = original.EnglishFont, FontSize = 16, ShowWhitespace = false });
            await Program.RenderAsync(window, Path.Combine(output, "indentation-guides.png"), 1240, 800);
            await Program.RenderAsync(window, Path.Combine(output, "indentation-guides-small.png"), 960, 600);

            editor.Document.Insert(editor.Document.GetLineByNumber(3).EndOffset, new string('x', 500));
            preferences.Update(preferences.Current with { WordWrap = true });
            await SettleAsync(window);
            var wrapped = editor.TextArea.TextView.GetVisualLine(3)!;
            Check(wrapped.TextLines.Count > 1, "The fixture must exercise wrapped content.");
            double firstBottom = wrapped.VisualTop - editor.VerticalOffset + wrapped.TextLines[0].Height;
            double lastBottom = wrapped.VisualTop - editor.VerticalOffset + wrapped.Height;
            Check(Strokes(document).All(s => s.Line.StartPoint.Y >= lastBottom - 0.01 || s.Line.EndPoint.Y <= firstBottom + 0.01),
                "Guides must not run through continuation text.");
            editor.Undo();
            Check(!editor.CanUndo, "Wrapping and drawing must leave the original undo action intact.");

            preferences.Update(preferences.Current with { WordWrap = false });
            editor.Text = "{\n" + new string(' ', 120) + "\"x\": 1" + new string(' ', 500) + "\n}";
            await SettleAsync(window);
            editor.ScrollToHorizontalOffset(250);
            await SettleAsync(window);
            Check(editor.HorizontalOffset > 0 && Strokes(document).All(s => s.Line.StartPoint.X >= 0), "Horizontal scrolling must clip guides to the viewport.");

            EditorDocument temporary = new("guide disposal", preferences);
            temporary.Dispose();
            Check(!temporary.IndentationGuides.IsEnabled && !temporary.Editor.TextArea.TextView.BackgroundRenderers.Contains(temporary.IndentationGuides),
                "Closing a document must detach its guide renderer.");
        }
        finally { preferences.Update(original); }
    }

    private static List<(LineGeometry Line, Pen Pen)> Strokes(EditorDocument document)
    {
        var view = document.Editor.TextArea.TextView;
        view.EnsureVisualLines();
        DrawingGroup group = new();
        using (DrawingContext context = group.Open()) document.IndentationGuides.Draw(view, context);
        return Flatten(group).OfType<GeometryDrawing>().Where(d => d.Geometry is LineGeometry && d.Pen is not null)
            .Select(d => ((LineGeometry)d.Geometry, d.Pen!)).ToList();
    }

    private static async Task SettleAsync(MainWindow window)
    {
        await Program.WaitForIdleAsync(window);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        window.UpdateLayout();
    }

    private static IEnumerable<Drawing> Flatten(Drawing drawing) => drawing is DrawingGroup group ? group.Children.SelectMany(Flatten) : [drawing];
    private static List<LineGeometry> Active(List<(LineGeometry Line, Pen Pen)> strokes) => strokes
        .Where(s => s.Pen.Brush is SolidColorBrush brush && brush.Color == (Color)ColorConverter.ConvertFromString("#F4A65A"))
        .Select(s => s.Line).ToList();
    private static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
