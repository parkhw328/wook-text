using System.Globalization;
using System.Windows;
using System.Windows.Media;
using DiffPlex.DiffBuilder.Model;
using ICSharpCode.AvalonEdit;
using ICSharpCode.AvalonEdit.Editing;
using ICSharpCode.AvalonEdit.Rendering;

namespace WookText.App;

/// <summary>Original line numbers and change markers, outside the selectable document.</summary>
public sealed class DiffMargin : AbstractMargin
{
    private readonly TextEditor _editor;
    private IReadOnlyList<DiffPiece> _pieces = [];

    public DiffMargin(TextEditor editor)
    {
        _editor = editor;
        IsHitTestVisible = false;
        ClipToBounds = true;
        Margin = new Thickness(0, 0, 10, 0);
    }

    public void Update(IReadOnlyList<DiffPiece> pieces)
    {
        _pieces = pieces;
        InvalidateMeasure();
        InvalidateVisual();
    }

    protected override Size MeasureOverride(Size availableSize) => new(Format("99999  ~", "#9BA6B8").WidthIncludingTrailingWhitespace, 0);

    protected override void OnTextViewChanged(TextView oldTextView, TextView newTextView)
    {
        if (oldTextView is not null) oldTextView.VisualLinesChanged -= OnVisualLinesChanged;
        base.OnTextViewChanged(oldTextView, newTextView);
        if (newTextView is not null) newTextView.VisualLinesChanged += OnVisualLinesChanged;
        InvalidateVisual();
    }

    private void OnVisualLinesChanged(object? sender, EventArgs e)
    {
        InvalidateMeasure();
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (TextView is not { VisualLinesValid: true } view) return;
        foreach (VisualLine line in view.VisualLines)
        {
            int index = line.FirstDocumentLine.LineNumber - 1;
            if (index >= _pieces.Count) continue;
            DiffPiece piece = _pieces[index];
            if (piece.Position is not { } position) continue;
            (string marker, string color) = piece.Type switch
            {
                ChangeType.Inserted => ("+", "#9DE0BF"),
                ChangeType.Deleted => ("−", "#F2B1B4"),
                ChangeType.Modified => ("~", "#F4D66A"),
                _ => (" ", "#9BA6B8")
            };
            FormattedText label = Format($"{position,5}  {marker}", color);
            double top = line.GetTextLineVisualYPosition(line.TextLines[0], VisualYPosition.TextTop) - view.VerticalOffset;
            drawingContext.DrawText(label, new Point(ActualWidth - label.WidthIncludingTrailingWhitespace, top));
        }
    }

    private FormattedText Format(string text, string color) => new(text, CultureInfo.InvariantCulture,
        FlowDirection.LeftToRight, new Typeface(_editor.FontFamily, _editor.FontStyle, _editor.FontWeight, _editor.FontStretch),
        _editor.FontSize, EditorFactory.Brush(color), VisualTreeHelper.GetDpi(this).PixelsPerDip);
}
