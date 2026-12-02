namespace WookText.Core;

public readonly record struct IndentationGuideLine(int Columns, bool IsBlank, bool IsClosing);

/// <summary>A bounded indentation view, independent of parsing or changes to the document.</summary>
public sealed record IndentationGuideLayout(int FirstLine, int[] Columns, int ActiveColumn, int ActiveStart, int ActiveEnd)
{
    public const int ContextLines = 256;
    public const int MaximumVisibleLines = 512;
    public const int MaximumColumns = 256;
    public const int MaximumGuidesPerLine = 64;

    public int GetColumns(int line) => line >= FirstLine && line - FirstLine < Columns.Length ? Columns[line - FirstLine] : 0;
    public bool IsActive(int line, int column) => column == ActiveColumn && line >= ActiveStart && line <= ActiveEnd;

    // Only leading whitespace and the first content character are read, even for a huge JSON line.
    public static IndentationGuideLine ReadLine(int length, Func<int, char> characterAt, int tabSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        ArgumentOutOfRangeException.ThrowIfLessThan(tabSize, 1);
        int columns = 0;
        for (int offset = 0; offset < length; offset++)
        {
            char character = characterAt(offset);
            if (character is not (' ' or '\t'))
                return new(columns, false, character is '}' or ']' or ')');
            columns += character == '\t' ? tabSize - columns % tabSize : 1;
            if (columns >= MaximumColumns) return new(MaximumColumns, offset + 1 == length, false);
        }
        return new(columns, true, false);
    }

    public static IndentationGuideLayout Create(int lineCount, int firstVisibleLine, int lastVisibleLine,
        int caretLine, int size, Func<int, IndentationGuideLine> readLine)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(lineCount, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 1);
        int firstVisible = Math.Clamp(firstVisibleLine, 1, lineCount);
        int lastVisible = Math.Clamp(lastVisibleLine, firstVisible, Math.Min(lineCount, firstVisible + MaximumVisibleLines - 1));
        int first = Math.Max(1, firstVisible - ContextLines);
        int last = Math.Min(lineCount, lastVisible + ContextLines);
        IndentationGuideLine[] lines = new IndentationGuideLine[last - first + 1];
        int[] columns = new int[lines.Length];
        int[] nextContent = new int[lines.Length];
        int next = -1;
        for (int i = lines.Length - 1; i >= 0; i--)
        {
            lines[i] = readLine(first + i);
            nextContent[i] = next;
            if (!lines[i].IsBlank) next = i;
        }
        int previous = -1;
        for (int i = 0; i < lines.Length; i++)
        {
            int indent = Math.Clamp(lines[i].Columns, 0, MaximumColumns);
            if (!lines[i].IsBlank) previous = i;
            else if (previous >= 0 && nextContent[i] is int following && following >= 0)
            {
                int before = lines[previous].Columns;
                int after = lines[following].Columns;
                int continued = before < after ? after : Math.Min(before, after + (lines[following].IsClosing ? size : 0));
                indent = Math.Max(indent, continued);
            }
            columns[i] = Math.Min(MaximumColumns, indent) / size * size;
        }

        int caret = caretLine - first;
        if (caret < 0 || caret >= lines.Length) return new(first, columns, -1, 0, 0);
        int active = columns[caret] - size;
        if (!lines[caret].IsBlank && (lines[caret].IsClosing ||
            nextContent[caret] >= 0 && lines[nextContent[caret]].Columns > lines[caret].Columns))
            active = columns[caret];
        if (active < 0 || active >= MaximumGuidesPerLine * size) return new(first, columns, -1, 0, 0);

        int start = caret;
        int end = caret;
        // The opening/closing row belongs to its own scope. Other rows stop at the nearest
        // shallower indentation, so adjacent JSON objects never share the orange guide.
        if (lines[caret].IsBlank || lines[caret].Columns > active || lines[caret].IsClosing)
        {
            while (start > 0)
            {
                int candidate = start - 1;
                if (!lines[candidate].IsBlank && lines[candidate].Columns <= active)
                {
                    if (!lines[candidate].IsClosing && lines[candidate].Columns == active) start = candidate;
                    break;
                }
                start = candidate;
            }
        }
        if (!lines[caret].IsClosing)
        {
            while (end + 1 < lines.Length)
            {
                int candidate = end + 1;
                if (!lines[candidate].IsBlank && lines[candidate].Columns <= active)
                {
                    if (lines[candidate].IsClosing && lines[candidate].Columns == active) end = candidate;
                    break;
                }
                end = candidate;
            }
        }
        return new(first, columns, active, first + start, first + end);
    }
}
