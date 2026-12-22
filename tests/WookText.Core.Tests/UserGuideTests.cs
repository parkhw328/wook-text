namespace WookText.Core.Tests;

public sealed class UserGuideTests
{
    [Fact]
    public void Topics_EmbeddedManual_LoadsWithoutFilesystemOrNetwork()
    {
        Assert.True(UserGuide.Topics.Count >= 16);
        Assert.Equal(UserGuide.Topics.Count, UserGuide.Topics.Select(t => t.Title).Distinct().Count());
        Assert.All(UserGuide.Topics, topic =>
        {
            Assert.False(string.IsNullOrWhiteSpace(topic.Title));
            Assert.True(topic.Body.Length > 100, topic.Title);
            Assert.DoesNotContain(topic.Body.Split('\n'), line => line.StartsWith("## ", StringComparison.Ordinal));
        });
    }

    [Theory]
    [InlineData("PDF", "PDF")]
    [InlineData("Ctrl+Shift+M", "미리보기")]
    [InlineData("Ctrl+Shift+P", "인쇄")]
    [InlineData("PDF로 저장", "인쇄")]
    [InlineData("Ctrl+Alt+F", "자동 정렬")]
    [InlineData("HTML", "미리보기")]
    [InlineData("원본 글꼴 무시", "PDF")]
    [InlineData("F1", "도움말")]
    [InlineData("Ctrl+Shift+V", "블록")]
    [InlineData("Ctrl+Alt+B", "블록")]
    [InlineData("미니맵", "미니맵")]
    [InlineData("CP949", "인코딩")]
    [InlineData("Ctrl+Alt+D", "줄 편집")]
    [InlineData("500,000", "비교")]
    [InlineData("settings.json", "설정")]
    [InlineData("sessions", "복원")]
    [InlineData("다시 불러오기", "외부 변경")]
    [InlineData("100,000", "탐색기")]
    [InlineData("한도", "지원 범위")]
    [InlineData("대용량", "대용량 텍스트")]
    [InlineData("Ctrl+G", "줄로 이동")]
    [InlineData("파일 위치 열기", "문서 탭")]
    [InlineData("원문만 복사", "비교")]
    [InlineData("큰 한 줄 JSON", "찾기")]
    [InlineData("10,000개", "찾기")]
    [InlineData("들여쓰기 가이드", "들여쓰기 가이드")]
    public void Search_FeatureOrShortcut_FindsRelevantTopic(string query, string title)
    {
        Assert.Contains(UserGuide.Search(query), topic => topic.Title.Contains(title, StringComparison.Ordinal));
    }

    [Fact]
    public void Search_WhitespaceAndCase_MatchesAllTermsAcrossTitleAndBody()
    {
        Assert.Equal(UserGuide.Topics, UserGuide.Search(" \t\n"));
        Assert.Contains(UserGuide.Search("블록  ctrl+shift+v"), t => t.Title.Contains("블록"));
        Assert.Empty(UserGuide.Search("미니맵 nonexistent_57fd"));
    }
}
