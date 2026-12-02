using System.Windows;
using System.Windows.Media;
using ICSharpCode.AvalonEdit.Document;
using ICSharpCode.AvalonEdit.Rendering;

namespace WookText.App;

/// <summary>Paints matches behind existing glyphs without splitting or reformatting long lines.</summary>
public sealed class SearchMatchRenderer : IBackgroundRenderer
{
    private static readonly SolidColorBrush _background = EditorFactory.Brush("#74501D");
    private static readonly SolidColorBrush _insertion = EditorFactory.Brush("#FFF4CF");
    public List<int> Offsets { get; set; } = [];
    public int MatchLength { get; set; }
    public KnownLayer Layer => KnownLayer.Selection;

    public void Draw(TextView textView, DrawingContext drawingContext)
    {
        if (!textView.VisualLinesValid || Offsets.Count == 0) return;
        int drawn = 0;
        foreach (VisualLine line in textView.VisualLines)
        {
            int start = line.FirstDocumentLine.Offset;
            int end = line.LastDocumentLine.EndOffset;
            // Short lines include bidirectional runs. Long JSON/log lines are clipped in both axes
            // before looking up matches, so horizontal scrolling does not walk every prior hit.
            if (end - start > 4096)
            {
                double top = Math.Max(line.VisualTop, textView.VerticalOffset);
                double bottom = Math.Min(line.VisualTop + line.Height, textView.VerticalOffset + textView.ActualHeight);
                if (bottom <= top) continue;
                int first = line.GetVisualColumnFloor(new Point(textView.HorizontalOffset, top + 0.01), false);
                int last = line.GetVisualColumnFloor(new Point(textView.HorizontalOffset + textView.ActualWidth, bottom - 0.01), false);
                int left = line.GetRelativeOffset(Math.Min(first, line.VisualLength));
                int right = line.GetRelativeOffset(Math.Min(last + 1, line.VisualLength));
                end = start + Math.Max(left, right);
                start += Math.Min(left, right);
            }
            int index = Offsets.BinarySearch(Math.Max(0, start - Math.Max(0, MatchLength - 1)));
            if (index < 0) index = ~index;
            // Coincident insertion points can occur after deleting linked matches.
            while (index > 0 && index < Offsets.Count && Offsets[index - 1] == Offsets[index]) index--;
            for (; index < Offsets.Count && Offsets[index] <= end; index++)
            {
                if (++drawn > 2000) return;
                TextSegment segment = new() { StartOffset = Offsets[index], Length = MatchLength };
                foreach (Rect rectangle in BackgroundGeometryBuilder.GetRectsForSegment(textView, segment))
                    drawingContext.DrawRectangle(MatchLength == 0 ? _insertion : _background, null,
                        MatchLength == 0 ? new Rect(rectangle.Left, rectangle.Top, 2, rectangle.Height) : rectangle);
            }
        }
    }
}
