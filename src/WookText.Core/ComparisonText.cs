using System.Text;
using DiffPlex.DiffBuilder.Model;

namespace WookText.Core;

/// <summary>Aligned display text with a mapping back to the unmodified comparison input.</summary>
public sealed class ComparisonText
{
    private readonly string _source;
    private readonly int[] _displayOffsets;
    private readonly int[] _sourceOffsets;
    private readonly int[] _lengths;
    public string Text { get; }

    public ComparisonText(string source, IReadOnlyList<DiffPiece> pieces)
    {
        _source = source;
        _displayOffsets = new int[pieces.Count];
        _sourceOffsets = new int[pieces.Count];
        _lengths = new int[pieces.Count];
        StringBuilder display = new();
        int sourceOffset = 0;
        for (int i = 0; i < pieces.Count; i++)
        {
            if (i > 0) display.Append('\n');
            _displayOffsets[i] = display.Length;
            _sourceOffsets[i] = sourceOffset;
            if (pieces[i].Type == ChangeType.Imaginary) continue;
            // Read the original line, including whitespace ignored by comparison options.
            int end = sourceOffset;
            while (end < source.Length && source[end] is not ('\r' or '\n')) end++;
            _lengths[i] = end - sourceOffset;
            display.Append(source, sourceOffset, _lengths[i]);
            sourceOffset = end;
            if (sourceOffset < source.Length && source[sourceOffset] == '\r') sourceOffset++;
            if (sourceOffset < source.Length && source[sourceOffset] == '\n') sourceOffset++;
        }
        Text = display.ToString();
    }

    public string GetSelectedText(int offset, int length)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        if (offset > Text.Length || length > Text.Length - offset) throw new ArgumentOutOfRangeException(nameof(length));
        int start = SourceOffset(offset);
        int end = SourceOffset(offset + length);
        return _source[start..end];
    }

    private int SourceOffset(int offset)
    {
        if (offset == Text.Length) return _source.Length;
        int row = Array.BinarySearch(_displayOffsets, offset);
        if (row < 0) row = ~row - 1;
        return _sourceOffsets[row] + Math.Min(offset - _displayOffsets[row], _lengths[row]);
    }
}
