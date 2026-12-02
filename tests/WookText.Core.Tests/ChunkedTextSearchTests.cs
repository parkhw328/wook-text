namespace WookText.Core.Tests;

public sealed class ChunkedTextSearchTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Find_ChunkBoundaryAndWrap_FindsWholeMatch(bool previous)
    {
        string text = new string('x', 65534) + "한글😀needle" + new string('y', 70000);
        const string query = "한글😀needle";
        int start = previous ? text.Length : 0;
        Assert.Equal(65534, ChunkedTextSearch.Find(text.Length, text.CopyTo, query, start, previous, true));
        start = previous ? 0 : text.Length;
        Assert.Equal(65534, ChunkedTextSearch.Find(text.Length, text.CopyTo, query, start, previous, true));
    }

    [Fact]
    public void Find_DenseMatches_ReturnsOneMatchWithoutReadingWholeDocument()
    {
        const int length = 100 * 1024 * 1024;
        int calls = 0;
        void Read(int offset, char[] buffer, int bufferOffset, int count)
        {
            calls++;
            Assert.InRange(count, 1, 65536);
            buffer.AsSpan(bufferOffset, count).Fill('a');
        }
        Assert.Equal(0, ChunkedTextSearch.Find(length, Read, "a", 0, false, true));
        Assert.Equal(length - 1, ChunkedTextSearch.Find(length, Read, "a", length, true, true));
        Assert.Equal(2, calls);
    }

    [Theory]
    [InlineData("aAaA", "aa", 1, false, false, 1)]
    [InlineData("one two one", "one", 8, true, true, 0)]
    [InlineData("one two one", "one", 0, true, true, 8)]
    [InlineData("one two one", "one", 11, false, true, 0)]
    [InlineData("abc", "none", 0, false, false, -1)]
    [InlineData("abc", "", 0, false, false, -1)]
    public void Find_DirectionAndCase_RespectsSearchOptions(string text, string query, int start, bool previous, bool matchCase, int expected) =>
        Assert.Equal(expected, ChunkedTextSearch.Find(text.Length, text.CopyTo, query, start, previous, matchCase));

    [Fact]
    public void Find_Cancelled_DoesNotReadSnapshot() =>
        Assert.Throws<OperationCanceledException>(() => ChunkedTextSearch.Find(100, (_, _, _, _) => throw new Exception("Must not read"),
            "a", 0, false, false, new CancellationToken(true)));

    [Theory]
    [InlineData(65534, "한글😀needle")]
    [InlineData(65535, "aa")]
    [InlineData(65536, "\r\n")]
    [InlineData(65534, "aaa")]
    public void FindAll_ChunkBoundary_PreservesNonOverlappingMatches(int prefixLength, string query)
    {
        string text = new string('x', prefixLength) + string.Concat(Enumerable.Repeat(query, 20)) + " tail";
        TextSearchMatches result = ChunkedTextSearch.FindAll(text.Length, text.CopyTo, query, true);
        Assert.True(result.IsComplete);
        Assert.Equal(TextAnalysis.FindAll(text, query, true), result.Offsets);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FindAll_VariedTextAndQueries_MatchesLiteralSearch(bool matchCase)
    {
        Random random = new(7981);
        string text = new(Enumerable.Range(0, 200_000).Select(_ => "abAB\r\n한😀"[random.Next(9)]).ToArray());
        foreach (string query in new[] { "abA", "\r\n", "한", "😀", "b\r", "missing", "" })
        {
            List<int> expected = TextAnalysis.FindAll(text, query, matchCase);
            TextSearchMatches result = ChunkedTextSearch.FindAll(text.Length, text.CopyTo, query, matchCase);
            Assert.Equal(expected.Take(ChunkedTextSearch.MaximumHighlightMatches), result.Offsets);
            Assert.Equal(expected.Count <= ChunkedTextSearch.MaximumHighlightMatches, result.IsComplete);
        }
    }

    [Theory]
    [InlineData(10_000, true)]
    [InlineData(10_001, false)]
    public void FindAll_ResultLimit_DistinguishesExactAndTruncatedCounts(int count, bool complete)
    {
        string text = string.Concat(Enumerable.Repeat("key ", count));
        TextSearchMatches result = ChunkedTextSearch.FindAll(text.Length, text.CopyTo, "key", true);
        Assert.Equal(complete, result.IsComplete);
        Assert.Equal(Math.Min(count, ChunkedTextSearch.MaximumHighlightMatches), result.Offsets.Count);
    }

    [Fact]
    public void FindAll_DenseSingleLineJson_StopsBeforeReadingWholeBuffer()
    {
        string text = "[" + string.Join(',', Enumerable.Repeat("{\"id\":1,\"message\":\"한글😀\"}", 200_000)) + "]";
        int charactersRead = 0;
        void Read(int offset, char[] buffer, int bufferOffset, int count)
        {
            Assert.InRange(count, 1, 2 * 65536 - 1);
            charactersRead += count;
            text.CopyTo(offset, buffer, bufferOffset, count);
        }
        TextSearchMatches result = ChunkedTextSearch.FindAll(text.Length, Read, "\"", true);
        Assert.False(result.IsComplete);
        Assert.Equal(ChunkedTextSearch.MaximumHighlightMatches, result.Offsets.Count);
        Assert.True(charactersRead < text.Length / 10);
    }

    [Fact]
    public void FindAll_CancellationDuringScan_StopsBeforeAnotherChunk()
    {
        using CancellationTokenSource cancellation = new();
        int reads = 0;
        void Read(int offset, char[] buffer, int bufferOffset, int count)
        {
            reads++;
            cancellation.Cancel();
            buffer.AsSpan(bufferOffset, count).Fill('a');
        }
        Assert.Throws<OperationCanceledException>(() => ChunkedTextSearch.FindAll(1_000_000, Read, "a", true, cancellation.Token));
        Assert.Equal(1, reads);
    }

    [Fact]
    public void FindAll_MaximumLengthQuery_UsesBoundedChunks()
    {
        string query = new('a', ChunkedTextSearch.MaximumQueryLength);
        string text = "x" + query + query;
        TextSearchMatches result = ChunkedTextSearch.FindAll(text.Length, (offset, buffer, bufferOffset, count) =>
        {
            Assert.InRange(count, 1, 2 * 65536 - 1);
            text.CopyTo(offset, buffer, bufferOffset, count);
        }, query, true);
        Assert.True(result.IsComplete);
        Assert.Equal(new[] { 1, 1 + query.Length }, result.Offsets);
    }

    [Fact]
    public void Find_TwoMillionLogLines_FindsEndAndWrapsWithBoundedReads()
    {
        const int length = 2_000_000 * 64;
        const string marker = "END-한글😀";
        int target = length - marker.Length - 1;
        void Read(int offset, char[] buffer, int bufferOffset, int count)
        {
            Assert.InRange(count, 1, 65536 + marker.Length - 1);
            Span<char> chunk = buffer.AsSpan(bufferOffset, count);
            chunk.Fill('x');
            for (int i = (63 - offset % 64 + 64) % 64; i < count; i += 64) chunk[i] = '\n';
            for (int i = 0; i < marker.Length; i++)
                if (target + i >= offset && target + i < offset + count) chunk[target + i - offset] = marker[i];
        }
        Assert.Equal(target, ChunkedTextSearch.Find(length, Read, marker, 0, false, true));
        Assert.Equal(target, ChunkedTextSearch.Find(length, Read, marker, length, true, true));
        Assert.Equal(target, ChunkedTextSearch.Find(length, Read, marker, length, false, true));
    }

    [Fact]
    public void Find_MissingIn128MiB_ReusesOneBufferWithoutPerChunkStrings()
    {
        char[]? first = null;
        int reads = 0;
        bool reused = true;
        void Copy(int offset, char[] buffer, int bufferOffset, int count)
        {
            first ??= buffer;
            reused &= ReferenceEquals(first, buffer);
            reads++;
            buffer.AsSpan(bufferOffset, count).Fill('x');
        }
        long before = GC.GetAllocatedBytesForCurrentThread();
        Assert.Equal(-1, ChunkedTextSearch.Find(128 * 1024 * 1024, Copy, "missing", 0, false, true));
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.True(reused && reads > 1000);
        Assert.True(allocated < 1024 * 1024, $"Search allocated {allocated:N0} bytes for a virtual 128 MiB buffer.");
    }

    [Theory]
    [InlineData(0, false, 0)]
    [InlineData(0, true, 3)]
    [InlineData(4, false, 1)]
    [InlineData(4, true, 0)]
    [InlineData(5, true, 2)]
    [InlineData(9, false, 0)]
    public void FindNextIndex_CachedMatches_HandlesDuplicatesDirectionAndWrap(int start, bool previous, int expected) =>
        Assert.Equal(expected, ChunkedTextSearch.FindNextIndex(new[] { 0, 4, 4, 8 }, start, previous));

    [Fact]
    public void FindNextIndex_Empty_ReturnsNoMatch() =>
        Assert.Equal(-1, ChunkedTextSearch.FindNextIndex(Array.Empty<int>(), 0, false));

    [Fact]
    public void Find_OversizedQuery_RejectsBeforeReading() =>
        Assert.Throws<ArgumentException>(() => ChunkedTextSearch.Find(1, (_, _, _, _) => throw new Exception("Must not read"),
            new string('a', ChunkedTextSearch.MaximumQueryLength + 1), 0, false, true));
}
