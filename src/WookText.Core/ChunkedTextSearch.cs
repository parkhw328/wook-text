using System.Buffers;

namespace WookText.Core;

public static class ChunkedTextSearch
{
    public const int MaximumQueryLength = 65536;
    public const int MaximumHighlightMatches = 10_000;
    private const int ChunkSize = 65536;

    public static TextSearchMatches FindAll(int textLength, Action<int, char[], int, int> copyText, string query,
        bool matchCase, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ValidateQuery(query);
        List<int> offsets = [];
        if (query.Length == 0 || query.Length > textLength) return new(offsets, true);
        StringComparison comparison = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        int end = textLength - query.Length + 1;
        int start = 0;
        char[] buffer = ArrayPool<char>.Shared.Rent(Math.Min(textLength, ChunkSize + query.Length - 1));
        try
        {
            while (start < end)
            {
                cancellationToken.ThrowIfCancellationRequested();
                int count = Math.Min(ChunkSize, end - start);
                int readLength = count + query.Length - 1;
                copyText(start, buffer, 0, readLength);
                ReadOnlySpan<char> chunk = buffer.AsSpan(0, readLength);
                int next = 0;
                while (next < count)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    int found = chunk[next..].IndexOf(query.AsSpan(), comparison);
                    if (found < 0) break;
                    found += next;
                    // Read one extra match to distinguish an exact count from a truncated result.
                    if (offsets.Count == MaximumHighlightMatches) return new(offsets, false);
                    offsets.Add(start + found);
                    next = found + query.Length;
                }
                // A match can end beyond the candidate chunk. Do not return overlapping matches.
                start += Math.Max(count, next);
            }
            return new(offsets, true);
        }
        finally { ArrayPool<char>.Shared.Return(buffer, clearArray: true); }
    }

    public static int FindNextIndex(IReadOnlyList<int> offsets, int start, bool previous)
    {
        if (offsets.Count == 0) return -1;
        int low = 0, high = offsets.Count;
        while (low < high)
        {
            int middle = low + (high - low) / 2;
            if (offsets[middle] < start) low = middle + 1;
            else high = middle;
        }
        return previous ? (low == 0 ? offsets.Count - 1 : low - 1) : (low == offsets.Count ? 0 : low);
    }

    private static void ValidateQuery(string query)
    {
        if (query.Length > MaximumQueryLength) throw new ArgumentException("검색어는 65,536자 이하로 입력해 주세요.");
    }

    // Candidate ranges overlap only by the query suffix, so cross-chunk matches are not lost.
    public static int Find(int textLength, Action<int, char[], int, int> copyText, string query, int start,
        bool previous, bool matchCase, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ValidateQuery(query);
        if (query.Length == 0 || query.Length > textLength) return -1;
        int end = textLength - query.Length + 1;
        start = Math.Clamp(start, 0, end);
        StringComparison comparison = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        char[] buffer = ArrayPool<char>.Shared.Rent(Math.Min(textLength, ChunkSize + query.Length - 1));
        int SearchRange(int from, int to)
        {
            while (from < to)
            {
                cancellationToken.ThrowIfCancellationRequested();
                int count = Math.Min(ChunkSize, to - from);
                int offset = previous ? to - count : from;
                int readLength = count + query.Length - 1;
                copyText(offset, buffer, 0, readLength);
                cancellationToken.ThrowIfCancellationRequested();
                ReadOnlySpan<char> chunk = buffer.AsSpan(0, readLength);
                int found = previous ? chunk.LastIndexOf(query.AsSpan(), comparison) : chunk.IndexOf(query.AsSpan(), comparison);
                if (found >= 0) return offset + found;
                if (previous) to -= count;
                else from += count;
            }
            return -1;
        }
        try
        {
            int result = previous ? SearchRange(0, start) : SearchRange(start, end);
            return result >= 0 ? result : previous ? SearchRange(start, end) : SearchRange(0, start);
        }
        finally { ArrayPool<char>.Shared.Return(buffer, clearArray: true); }
    }
}

public sealed record TextSearchMatches(List<int> Offsets, bool IsComplete);
