using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using ICSharpCode.AvalonEdit;
using ICSharpCode.AvalonEdit.Document;
using ICSharpCode.AvalonEdit.Rendering;
using WookText.Core;

namespace WookText.App;

/// <summary>Draws in leading whitespace without changing glyph layout, text, selection or undo.</summary>
public sealed class IndentationGuideRenderer : IBackgroundRenderer, IDisposable
{
    private static readonly Pen _guide = CreatePen("#625D55", 1);
    private static readonly Pen _activeGuide = CreatePen("#F4A65A", 2);
    private readonly TextEditor _editor;
    private ITextSourceVersion? _version;
    private IndentationGuideLayout? _layout;
    private int _firstLine;
    private int _lastLine;
    private int _caretLine;
    private int _size;
    private (Typeface? Typeface, double Size, double Dpi, bool ShowSpaces) _metrics;
    private double _spaceWidth;
    private bool _disposed;
    public bool IsEnabled { get; private set; }
    public KnownLayer Layer => KnownLayer.Selection;

    public IndentationGuideRenderer(TextEditor editor)
    {
        _editor = editor;
        editor.TextArea.Caret.PositionChanged += OnViewChanged;
        editor.TextChanged += OnTextChanged;
        editor.OptionChanged += OnOptionChanged;
        editor.TextArea.TextView.ScrollOffsetChanged += OnViewChanged;
        editor.TextArea.TextView.VisualLinesChanged += OnViewChanged;
    }

    public void SetEnabled(bool enabled)
    {
        if (_disposed || enabled == IsEnabled) return;
        IsEnabled = enabled;
        var view = _editor.TextArea.TextView;
        if (enabled) view.BackgroundRenderers.Add(this);
        else view.BackgroundRenderers.Remove(this);
        _layout = null;
        _version = null;
        view.InvalidateLayer(Layer);
    }

    public void Draw(TextView textView, DrawingContext drawingContext)
    {
        if (!IsEnabled || !textView.VisualLinesValid || textView.VisualLines.Count == 0) return;
        TextDocument document = _editor.Document;
        int first = textView.VisualLines[0].FirstDocumentLine.LineNumber;
        int last = textView.VisualLines[^1].LastDocumentLine.LineNumber;
        int caret = _editor.TextArea.Caret.Line;
        int size = _editor.Options.IndentationSize;
        if (_layout is null || !ReferenceEquals(_version, document.Version) ||
            first != _firstLine || last != _lastLine || caret != _caretLine || size != _size)
        {
            _layout = IndentationGuideLayout.Create(document.LineCount, first, last, caret, size, number =>
            {
                DocumentLine line = document.GetLineByNumber(number);
                return IndentationGuideLayout.ReadLine(line.Length, offset => document.GetCharAt(line.Offset + offset), size);
            });
            _version = document.Version;
            (_firstLine, _lastLine, _caretLine, _size) = (first, last, caret, size);
        }

        drawingContext.PushClip(new RectangleGeometry(new Rect(0, 0, textView.ActualWidth, textView.ActualHeight)));
        double scale = VisualTreeHelper.GetDpi(textView).DpiScaleX;
        double virtualWidth = GetVirtualSpaceWidth(textView);
        int drawn = 0;
        foreach (VisualLine visual in textView.VisualLines)
        {
            // Continuation rows may begin with content; never paint guides through wrapped text.
            double top = visual.VisualTop - textView.VerticalOffset;
            double bottom = top + visual.TextLines[0].Height;
            if (bottom <= 0 || top >= textView.ActualHeight) continue;
            int columns = _layout.GetColumns(visual.FirstDocumentLine.LineNumber);
            int offset = 0, cells = 0;
            int count = Math.Min(columns / size, IndentationGuideLayout.MaximumGuidesPerLine);
            for (int level = 0; level < count && drawn < 2000; level++)
            {
                int column = level * size;
                double x = GetGuideX(visual, column, size, virtualWidth, ref offset, ref cells) - textView.HorizontalOffset;
                if (!double.IsFinite(x)) break;
                if (x < 0 || x >= textView.ActualWidth) continue;
                bool active = _layout.IsActive(visual.FirstDocumentLine.LineNumber, column);
                // Align the thin stroke to device pixels; the active stroke remains visibly wider.
                x = (Math.Floor(x * scale) + 0.5) / scale;
                drawingContext.DrawLine(active ? _activeGuide : _guide, new Point(x, Math.Max(0, top)), new Point(x, Math.Min(bottom, textView.ActualHeight)));
                drawn++;
            }
            if (drawn >= 2000) break;
        }
        drawingContext.Pop();
    }

    private double GetGuideX(VisualLine line, int target, int tabSize, double virtualWidth, ref int offset, ref int cells)
    {
        var textLine = line.TextLines[0];
        while (offset < line.FirstDocumentLine.Length && cells < target)
        {
            char character = _editor.Document.GetCharAt(line.StartOffset + offset);
            if (character is not (' ' or '\t')) break;
            int next = cells + (character == '\t' ? tabSize - cells % tabSize : 1);
            if (next > target)
            {
                double left = GetX(offset);
                double right = GetX(offset + 1);
                return left + (right - left) * (target - cells) / (next - cells);
            }
            cells = next;
            offset++;
        }
        return GetX(offset) + (target - cells) * virtualWidth;

        double GetX(int characterOffset)
        {
            int visualColumn = line.GetVisualColumn(characterOffset);
            return visualColumn <= textLine.Length ? line.GetTextLineVisualXPosition(textLine, visualColumn) : double.NaN;
        }
    }

    private double GetVirtualSpaceWidth(TextView view)
    {
        if (!_editor.Options.ConvertTabsToSpaces) return view.WideSpaceWidth;
        // AvalonEdit's WideSpaceWidth measures 'x', which is wider than an actual space in
        // proportional fonts. Empty rows must continue space-indented guides at the same x.
        var metrics = (new Typeface(_editor.FontFamily, _editor.FontStyle, _editor.FontWeight, _editor.FontStretch),
            _editor.FontSize, VisualTreeHelper.GetDpi(view).PixelsPerDip, _editor.Options.ShowSpaces);
        if (!_metrics.Equals(metrics))
        {
            _metrics = metrics;
            _spaceWidth = new FormattedText(_editor.Options.ShowSpaces ? "·" : " ", CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, metrics.Item1, _editor.FontSize, _guide.Brush, metrics.Item3).WidthIncludingTrailingWhitespace;
        }
        return _spaceWidth;
    }

    private void OnTextChanged(object? sender, EventArgs e) { _layout = null; OnViewChanged(sender, e); }
    private void OnOptionChanged(object? sender, PropertyChangedEventArgs e) { _layout = null; OnViewChanged(sender, EventArgs.Empty); }
    private void OnViewChanged(object? sender, EventArgs e)
    {
        if (IsEnabled && _editor.IsVisible) _editor.TextArea.TextView.InvalidateLayer(Layer);
    }

    public void Dispose()
    {
        SetEnabled(false);
        _disposed = true;
        _editor.TextArea.Caret.PositionChanged -= OnViewChanged;
        _editor.TextChanged -= OnTextChanged;
        _editor.OptionChanged -= OnOptionChanged;
        _editor.TextArea.TextView.ScrollOffsetChanged -= OnViewChanged;
        _editor.TextArea.TextView.VisualLinesChanged -= OnViewChanged;
    }

    private static Pen CreatePen(string color, double width)
    {
        Pen pen = new(EditorFactory.Brush(color), width);
        pen.Freeze();
        return pen;
    }
}
