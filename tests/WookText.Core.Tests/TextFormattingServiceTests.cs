using System.Text.Json;

namespace WookText.Core.Tests;

public sealed class TextFormattingServiceTests
{
    [Theory]
    [InlineData("json", "test.json", "{}", "json")]
    [InlineData("javascript", "test.jsonc", "{}", "jsonc")]
    [InlineData("typescript", "test.tsx", "", "typescript")]
    [InlineData("html", "test.vue", "", "vue")]
    [InlineData("css", "test.scss", "", "scss")]
    [InlineData("css", "test.less", "", "less")]
    [InlineData("text", null, "{\"한글\": [1, 2]}", "json")]
    [InlineData("text", null, "[true, null]", "json")]
    [InlineData("text", null, "{broken}", null)]
    [InlineData("python", "test.py", "print('hi')", null)]
    [InlineData("html", "test.svelte", "", null)]
    public void ResolveParser_LanguageAndExtension_SelectsSupportedParser(string language, string? path, string text, string? expected) =>
        Assert.Equal(expected, TextFormattingService.ResolveParser(language, path, text));

    [Fact]
    public async Task FormatAsync_TooLarge_RejectsBeforeStartingProcess() =>
        await Assert.ThrowsAsync<InvalidOperationException>(() => new TextFormattingService().FormatAsync(new string(' ', TextFormattingService.MaximumCharacters + 1), "json"));

    [Fact]
    public async Task FormatAsync_UnsupportedLanguage_ExplainsSupportedFormats() =>
        Assert.Contains("JSON", (await Assert.ThrowsAsync<InvalidOperationException>(() => new TextFormattingService().FormatAsync("print(1)", "python"))).Message);

    [Theory]
    [InlineData("json")]
    [InlineData("text")]
    public async Task FormatAsync_RawJsonTokens_PreservesSpellingAndOrderWithoutNode(string language)
    {
        const string input = """ {"\u0061"  : 1234567890123456789012345,"a":-0.00E+09,"a":["한글😀\"\\\/\u003c",true,false,null,{},[]]} """;
        const string expected = """
            {
                "\u0061": 1234567890123456789012345,
                "a": -0.00E+09,
                "a": [
                    "한글😀\"\\\/\u003c",
                    true,
                    false,
                    null,
                    {},
                    []
                ]
            }
            """;
        TextFormattingService service = new();
        string formatted = await service.FormatAsync(input, language, formatterDirectory: "missing");
        Assert.Equal(expected.ReplaceLineEndings("\n"), formatted);
        Assert.Equal(formatted, await service.FormatAsync(formatted, language));
    }

    [Theory]
    [InlineData("\r\n", "  ", true)]
    [InlineData("\r", "\t", false)]
    [InlineData("\n", "        ", false)]
    public async Task FormatAsync_ExistingIndentAndLineBreaks_PreservesBoth(string nl, string indent, bool final)
    {
        string suffix = final ? nl : "";
        string json = $"{{{nl}{indent}\"a\":{{\"b\":2}}}}{suffix}";
        string expected = $"{{{nl}{indent}\"a\": {{{nl}{indent}{indent}\"b\": 2{nl}{indent}}}{nl}}}{suffix}";
        Assert.Equal(expected, await new TextFormattingService().FormatAsync(json, "text"));
    }

    [Fact]
    public async Task FormatAsync_NestedSelection_AlignsWithSurroundingLineWithoutIndentDrift()
    {
        TextFormattingService service = new();
        const string expected = "{\r\n      \"a\": 1\r\n  }";
        Assert.Equal(expected, await service.FormatAsync("{\"a\":1}", "json", jsonSelection: ("\r\n", "  ")));
        Assert.Equal(expected, await service.FormatAsync(expected, "json", jsonSelection: ("\r\n", "  ")));
        await Assert.ThrowsAsync<ArgumentException>(() => service.FormatAsync("{}", "json", jsonSelection: ("\n", "invalid")));
    }

    [Fact]
    public async Task FormatAsync_PastedJson_UsesConfiguredJsonProfile()
    {
        EditorPreferences preferences = new()
        {
            IndentationByLanguage = new() { ["json"] = new() { Size = 3, DetectFromDocument = false } }
        };
        Assert.Equal("[\n   0,\n   1\n]", await new TextFormattingService().FormatAsync("[\n  0,1]", "text", preferences: preferences));
    }

    [Theory]
    [InlineData("[1,]")]
    [InlineData("{\"a\":}")]
    [InlineData("{\"text\":\"unterminated")]
    [InlineData("[{}] {}")]
    [InlineData("/* comment */ { }")]
    public async Task FormatAsync_InvalidJson_RejectsWithoutRepairOrExternalFallback(string text)
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => new TextFormattingService().FormatAsync(text, "json"));
        Assert.IsAssignableFrom<JsonException>(error.InnerException);
        Assert.Contains("원문", error.Message);
    }

    [Fact]
    public async Task FormatAsync_InvalidUnicode_RejectsInsteadOfReplacing()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => new TextFormattingService().FormatAsync("[\"\uD800\"]", "json"));
    }

    [Fact]
    public async Task FormatAsync_DenseSingleLineJson_ValidatesEntireResultAndRespectsCancellation()
    {
        const string item = """{"name":"텍스트","id":123,"enabled":true,"value":null}""";
        string text = "[" + string.Join(',', Enumerable.Repeat(item, 10_000)) + "]";
        TextFormattingService service = new();
        string result = await service.FormatAsync(text, "text", formatterDirectory: "missing");
        using JsonDocument parsed = JsonDocument.Parse(result);
        Assert.Equal(10_000, parsed.RootElement.GetArrayLength());
        Assert.Equal("텍스트", parsed.RootElement[9999].GetProperty("name").GetString());
        Assert.Equal(result, await service.FormatAsync(result, "json"));
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.FormatAsync(text, "text", cancellationToken: new CancellationToken(true)));
        Assert.Contains("취소", error.Message);
    }

    [Fact]
    public async Task FormatAsync_DeepOrExpandingJson_StopsAtResourceLimits()
    {
        TextFormattingService service = new();
        string nested = new string('[', 257) + new string(']', 257);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.FormatAsync(nested, "text"));
        string wide = new string('[', 250) + string.Join(',', Enumerable.Repeat("0", 20_000)) + new string(']', 250);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => service.FormatAsync(wide, "json"));
        Assert.Contains("16 MiB", error.Message);
    }
}
