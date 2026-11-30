using DiffPlex.DiffBuilder.Model;

namespace WookText.Core.Tests;

public sealed class ComparisonTextTests
{
    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    [InlineData("\r")]
    public void GetSelectedText_AlignedRows_PreservesEachOriginalInput(string newline)
    {
        string left = string.Join(newline, "  +123 원문\t", "", "− 삭제 기호도 본문", "last", "");
        string right = string.Join(newline, "before", "  +123 원문\t", "", "− 삭제 기호도 본문", "inserted", "last", "", "after");
        ComparisonResult result = new TextDiffService().Compare(left, right);
        foreach ((string source, List<DiffPiece> pieces) in new[] { (left, result.Model.OldText.Lines), (right, result.Model.NewText.Lines) })
        {
            ComparisonText content = new(source, pieces);
            Assert.Equal(source, content.GetSelectedText(0, content.Text.Length));
            Assert.DoesNotContain("    1  ", content.Text);
        }
    }

    [Fact]
    public void GetSelectedText_PartialSelectionAcrossImaginaryRows_PreservesBoundariesAndNewlines()
    {
        const string source = "alpha\r\n\r\n\t+beta\rgamma\n";
        ComparisonResult result = new TextDiffService().Compare(source, "before\nalpha\n\nadded\n\t+beta\ngamma\nend");
        ComparisonText content = new(source, result.Model.OldText.Lines);
        int start = content.Text.IndexOf("alpha", StringComparison.Ordinal) + 2;
        int end = content.Text.IndexOf("beta", StringComparison.Ordinal) + 2;
        Assert.Equal("pha\r\n\r\n\t+be", content.GetSelectedText(start, end - start));
        Assert.Equal("+beta", content.GetSelectedText(content.Text.IndexOf("+beta", StringComparison.Ordinal), 5));
        Assert.Equal("", content.GetSelectedText(0, 1));
    }

    [Theory]
    [InlineData("", "new")]
    [InlineData("only", "only\nextra")]
    [InlineData("\n", "\n\n")]
    [InlineData("\r\n\r\n", "one\r\n\r\n\r\ntwo")]
    [InlineData("\t 123 - + ~ \n", "123 - + ~\n")]
    public void GetSelectedText_EmptyTrailingAndWhitespaceInputs_ReturnsExactSource(string left, string right)
    {
        ComparisonResult result = new TextDiffService().Compare(left, right, ignoreWhitespace: true);
        ComparisonText oldText = new(left, result.Model.OldText.Lines);
        ComparisonText newText = new(right, result.Model.NewText.Lines);
        Assert.Equal(left, oldText.GetSelectedText(0, oldText.Text.Length));
        Assert.Equal(right, newText.GetSelectedText(0, newText.Text.Length));
        Assert.Equal("", oldText.GetSelectedText(oldText.Text.Length, 0));
    }

    [Fact]
    public void GetSelectedText_OutOfRange_RejectsInvalidSelection()
    {
        ComparisonResult result = new TextDiffService().Compare("text", "text");
        ComparisonText content = new("text", result.Model.OldText.Lines);
        Assert.Throws<ArgumentOutOfRangeException>(() => content.GetSelectedText(-1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => content.GetSelectedText(0, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => content.GetSelectedText(4, int.MaxValue));
    }
}
