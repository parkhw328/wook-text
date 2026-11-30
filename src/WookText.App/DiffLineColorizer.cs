using DiffPlex.DiffBuilder.Model;
using ICSharpCode.AvalonEdit.Document;
using ICSharpCode.AvalonEdit.Rendering;

namespace WookText.App;

public sealed class DiffLineColorizer(IReadOnlyList<DiffPiece> pieces) : DocumentColorizingTransformer
{
    protected override void ColorizeLine(DocumentLine line)
    {
        if (line.LineNumber > pieces.Count) return;
        DiffPiece piece = pieces[line.LineNumber - 1];
        string? background = piece.Type switch
        {
            ChangeType.Inserted => "#223E33",
            ChangeType.Deleted => "#492B33",
            ChangeType.Modified => "#64531E",
            ChangeType.Imaginary => "#20232A",
            _ => null
        };
        if (background is not null)
            ChangeLinePart(line.Offset, line.EndOffset, element => element.TextRunProperties.SetBackgroundBrush(EditorFactory.Brush(background)));
        if (piece.Type == ChangeType.Modified)
            ChangeLinePart(line.Offset, line.EndOffset, element => element.TextRunProperties.SetForegroundBrush(EditorFactory.Brush("#FFF4CF")));
        int offset = line.Offset;
        foreach (DiffPiece subpiece in piece.SubPieces)
        {
            // DiffPlex uses null text for imaginary word-alignment pieces.
            int end = Math.Min(offset + (subpiece.Text?.Length ?? 0), line.EndOffset);
            if (end > offset && subpiece.Type is ChangeType.Inserted or ChangeType.Deleted or ChangeType.Modified)
                ChangeLinePart(offset, end, element =>
                {
                    element.TextRunProperties.SetBackgroundBrush(EditorFactory.Brush("#8A6818"));
                    element.TextRunProperties.SetForegroundBrush(EditorFactory.Brush("#FFF9E8"));
                });
            offset = end;
        }
    }
}
