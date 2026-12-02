namespace WookText.Core.Tests;

public sealed class IndentationGuideLayoutTests
{
    [Theory]
    [InlineData("    value", 2, 4, false, false)]
    [InlineData(" \t value", 4, 5, false, false)]
    [InlineData("\t\t]", 4, 8, false, true)]
    [InlineData("  }", 2, 2, false, true)]
    [InlineData("", 2, 0, true, false)]
    [InlineData("   ", 2, 3, true, false)]
    [InlineData("\"a\": \"}\"", 2, 0, false, false)]
    public void ReadLine_WhitespaceAndBrackets_UsesTabStops(string text, int size, int columns, bool blank, bool closing)
    {
        Assert.Equal(new IndentationGuideLine(columns, blank, closing), Read(text, size));
    }

    [Fact]
    public void ReadLine_HugeUnindentedJson_ReadsOnlyFirstCharacter()
    {
        int reads = 0;
        IndentationGuideLine line = IndentationGuideLayout.ReadLine(5_200_014, i => { Assert.Equal(0, i); reads++; return '{'; }, 2);
        Assert.Equal(1, reads);
        Assert.Equal(0, line.Columns);
    }

    [Fact]
    public void ReadLine_HugeWhitespacePrefix_StopsAtColumnLimit()
    {
        int reads = 0;
        IndentationGuideLine line = IndentationGuideLayout.ReadLine(5_000_000, _ => { reads++; return ' '; }, 4);
        Assert.Equal(IndentationGuideLayout.MaximumColumns, reads);
        Assert.False(line.IsBlank);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void Create_NestedJsonCaretOnOpeningContentBlankOrClosing_TracksSameScope(int caret)
    {
        string[] lines = ["{", "  \"first\": {", "    \"value\": 1", "", "  },", "  \"second\": {", "    \"value\": 2", "  }", "}"];
        IndentationGuideLayout layout = Create(lines, caret);
        Assert.Equal(2, layout.ActiveColumn);
        Assert.Equal(2, layout.ActiveStart);
        Assert.Equal(5, layout.ActiveEnd);
        Assert.Equal(4, layout.GetColumns(4));
        Assert.True(layout.IsActive(3, 2));
        Assert.False(layout.IsActive(7, 2));
        Assert.False(layout.IsActive(3, 0));
    }

    [Fact]
    public void Create_AdjacentSiblingScope_DoesNotHighlightPreviousObject()
    {
        IndentationGuideLayout layout = Create(["{", "  \"a\": {", "    x", "  },", "", "  \"b\": {", "    y", "  }", "}"], 7);
        Assert.Equal(6, layout.ActiveStart);
        Assert.Equal(8, layout.ActiveEnd);
        Assert.Equal(2, layout.GetColumns(5));
        Assert.False(layout.IsActive(3, 2));
    }

    [Fact]
    public void Create_BlankLinesBetweenOpeningAndContent_ContinueChildGuides()
    {
        IndentationGuideLayout layout = Create(["{", "  \"a\": {", "", "", "    x", "  }", "}"], 3);
        Assert.Equal(4, layout.GetColumns(3));
        Assert.Equal(4, layout.GetColumns(4));
        Assert.Equal(2, layout.ActiveColumn);
        Assert.Equal(2, layout.ActiveStart);
        Assert.Equal(6, layout.ActiveEnd);
    }

    [Fact]
    public void Create_EmptyOrUnindentedDocument_HasNoGuides()
    {
        foreach (string[] lines in new[] { new[] { "" }, new[] { "one", "", "two" } })
        {
            IndentationGuideLayout layout = Create(lines, 1);
            Assert.All(layout.Columns, value => Assert.Equal(0, value));
            Assert.Equal(-1, layout.ActiveColumn);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(8)]
    public void Create_TabsAndIndentSizes_AlignGuidesWithDocument(int size)
    {
        string[] lines = ["{", "\t\"a\": {", "\t\tx", "\t}", "}"];
        IndentationGuideLayout layout = Create(lines, 3, size);
        Assert.Equal(size * 2, layout.GetColumns(3));
        Assert.Equal(size, layout.ActiveColumn);
    }

    [Fact]
    public void Create_MillionLineViewport_BoundsContextReadsAndOffscreenCaret()
    {
        HashSet<int> reads = [];
        IndentationGuideLayout layout = IndentationGuideLayout.Create(2_000_000, 1_000_000, 1_000_049, 1, 2, line =>
        {
            Assert.True(reads.Add(line));
            return new(4, false, false);
        });
        Assert.Equal(50 + 2 * IndentationGuideLayout.ContextLines, reads.Count);
        Assert.Equal(-1, layout.ActiveColumn);
        Assert.Equal(4, layout.GetColumns(1_000_025));
        Assert.Equal(0, layout.GetColumns(1));
    }

    [Fact]
    public void Create_ExtremeViewportAndIndentation_BoundsWork()
    {
        int reads = 0;
        IndentationGuideLayout layout = IndentationGuideLayout.Create(2_000_000, 1, 2_000_000, 1, 1, _ =>
        {
            reads++;
            return new(10_000, false, false);
        });
        Assert.Equal(IndentationGuideLayout.MaximumVisibleLines + IndentationGuideLayout.ContextLines, reads);
        Assert.All(layout.Columns, value => Assert.Equal(IndentationGuideLayout.MaximumColumns, value));
        Assert.Equal(-1, layout.ActiveColumn);
    }

    private static IndentationGuideLine Read(string text, int size) => IndentationGuideLayout.ReadLine(text.Length, i => text[i], size);
    private static IndentationGuideLayout Create(string[] lines, int caret, int size = 2) =>
        IndentationGuideLayout.Create(lines.Length, 1, lines.Length, caret, size, number => Read(lines[number - 1], size));
}
