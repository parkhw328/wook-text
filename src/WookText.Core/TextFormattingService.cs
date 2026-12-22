using System.Buffers;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace WookText.Core;

public sealed class TextFormattingService
{
    public const int MaximumCharacters = 2_000_000;
    private const int MaximumJsonBytes = 16 * 1024 * 1024;
    private static readonly UTF8Encoding Utf8 = new(false, true);

    public static string? ResolveParser(string language, string? path, string text, bool validatePastedJson = true)
    {
        string profile = IndentationService.ProfileKey(language, path);
        if (profile == "text" && text.AsSpan().TrimStart() is ['{' or '[', ..])
        {
            if (validatePastedJson)
            {
                try { using JsonDocument document = JsonDocument.Parse(text, new() { MaxDepth = 256 }); }
                catch (JsonException) { return null; }
            }
            return "json";
        }
        return profile switch
        {
            "javascript" => "babel",
            "html" when string.Equals(Path.GetExtension(path), ".svelte", StringComparison.OrdinalIgnoreCase) => null,
            "json" or "jsonc" or "typescript" or "html" or "vue" or "css" or "scss" or "less" or "yaml" or "markdown" => profile,
            _ => null
        };
    }

    private static string FormatJson(string text, IndentationOptions indentation, string newline, string baseIndent, CancellationToken token)
    {
        // Copy validated token bytes verbatim, including duplicate keys, escapes and arbitrary-precision numbers.
        byte[] input = Utf8.GetBytes(text);
        Utf8JsonReader reader = new(input, new JsonReaderOptions { MaxDepth = 256 });
        ArrayBufferWriter<byte> output = new(input.Length);
        byte[] lineBreak = Utf8.GetBytes(newline + baseIndent);
        bool finalNewline = text[^1] is '\r' or '\n';
        int limit = MaximumJsonBytes - (finalNewline ? newline.Length : 0);
        JsonTokenType previous = JsonTokenType.None;
        while (reader.Read())
        {
            token.ThrowIfCancellationRequested();
            JsonTokenType current = reader.TokenType;
            bool opening = previous is JsonTokenType.StartArray or JsonTokenType.StartObject;
            bool closing = current is JsonTokenType.EndArray or JsonTokenType.EndObject;
            if (previous is not (JsonTokenType.None or JsonTokenType.PropertyName) && !(opening && closing))
            {
                if (!opening && !closing) output.Write(","u8);
                output.Write(lineBreak);
                int width = reader.CurrentDepth * (indentation.UseTabs ? 1 : indentation.Size);
                output.GetSpan(width)[..width].Fill(indentation.UseTabs ? (byte)'\t' : (byte)' ');
                output.Advance(width);
            }
            bool quoted = current is JsonTokenType.String or JsonTokenType.PropertyName;
            output.Write(input.AsSpan((int)reader.TokenStartIndex, reader.ValueSpan.Length + (quoted ? 2 : 0)));
            if (current == JsonTokenType.PropertyName) output.Write(": "u8);
            if (output.WrittenCount > limit)
                throw new InvalidOperationException("들여쓰기를 적용한 JSON이 16 MiB를 초과합니다. 원문을 유지했습니다.");
            previous = current;
        }
        if (finalNewline) output.Write(lineBreak.AsSpan(0, newline.Length));
        return Utf8.GetString(output.WrittenSpan);
    }

    public async Task<string> FormatAsync(string text, string language, string? path = null,
        string? formatterDirectory = null, CancellationToken cancellationToken = default, EditorPreferences? preferences = null,
        (string Newline, string Indent)? jsonSelection = null)
    {
        if (text.Length > MaximumCharacters)
            throw new InvalidOperationException("자동 정렬은 200만 자 이하의 문서에서 사용할 수 있습니다.");
        // The formatter validates pasted JSON in the same pass that writes the result.
        string parser = ResolveParser(language, path, text, validatePastedJson: false) ?? throw new InvalidOperationException(
            "이 언어는 자동 정렬을 지원하지 않습니다. JSON, JSONC, JavaScript, TypeScript, HTML, Vue, CSS, SCSS, Less, YAML, Markdown을 지원합니다. 붙여넣은 문서는 언어 메뉴에서 형식을 선택해 주세요.");
        if (string.IsNullOrWhiteSpace(text)) return text;
        int first = text.IndexOfAny(['\r', '\n']);
        string newline = first < 0 || text[first] == '\n' ? "\n" : text.AsSpan(first).StartsWith("\r\n") ? "\r\n" : "\r";
        string baseIndent = "";
        string sample = first < 0 && parser == "json" ? "" : text;
        if (parser == "json" && jsonSelection is { } context)
        {
            if (first < 0 && context.Newline is "\r" or "\r\n") newline = context.Newline;
            if (context.Indent.AsSpan().ContainsAnyExcept(' ', '\t')) throw new ArgumentException("들여쓰기에는 공백과 탭만 사용할 수 있습니다.");
            baseIndent = context.Indent;
            if (baseIndent.Length > 0) sample = sample.Replace(newline + baseIndent, newline);
        }
        IndentationOptions indentation = IndentationService.Resolve(preferences ?? new(), parser == "json" ? "json" : language, path, sample);
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        try
        {
            timeout.Token.ThrowIfCancellationRequested();
            if (parser == "json") return FormatJson(text, indentation, newline, baseIndent, timeout.Token);
            string formatted = await FormatWithPrettierAsync(text, parser, indentation, formatterDirectory, timeout.Token);
            if (text[^1] is not ('\r' or '\n')) formatted = formatted.TrimEnd('\n');
            return newline == "\n" ? formatted : formatted.Replace("\n", newline);
        }
        catch (JsonException ex) when (parser == "json")
        {
            throw new InvalidOperationException($"JSON 문법을 확인해 주세요. {ex.LineNumber + 1}줄, UTF-8 바이트 위치 {ex.BytePositionInLine + 1}입니다. 원문은 변경하지 않았습니다.\n\n{ex.Message}", ex);
        }
        catch (EncoderFallbackException ex)
        {
            throw new InvalidOperationException("올바르지 않은 유니코드 문자가 있어 원문을 유지했습니다.", ex);
        }
        catch (OperationCanceledException)
        {
            throw new InvalidOperationException("자동 정렬을 취소했거나 30초 제한을 초과했습니다. 원문은 변경하지 않았습니다.");
        }
    }

    private static async Task<string> FormatWithPrettierAsync(string text, string parser, IndentationOptions indentation,
        string? formatterDirectory, CancellationToken token)
    {
        string directory = formatterDirectory ?? Path.Combine(AppContext.BaseDirectory, "Formatting");
        ProcessStartInfo start = new(Path.Combine(directory, "node.exe"))
        {
            WorkingDirectory = directory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = Utf8,
            StandardOutputEncoding = Utf8,
            StandardErrorEncoding = Encoding.UTF8
        };
        start.ArgumentList.Add("--max-old-space-size=256");
        start.ArgumentList.Add(Path.Combine(directory, "format.cjs"));
        start.Environment.Remove("NODE_OPTIONS");
        start.Environment.Remove("NODE_PATH");
        using Process process = new() { StartInfo = start };
        try
        {
            process.Start();
            Task<string> output = process.StandardOutput.ReadToEndAsync(token);
            Task<string> error = process.StandardError.ReadToEndAsync(token);
            await process.StandardInput.WriteAsync(JsonSerializer.Serialize(new { text, parser, tabWidth = indentation.Size, useTabs = indentation.UseTabs }).AsMemory(), token);
            process.StandardInput.Close();
            await process.WaitForExitAsync(token);
            string result = await output;
            string detail = await error;
            if (process.ExitCode != 0)
                throw new InvalidOperationException("문법을 확인해 주세요. 원문은 변경하지 않았습니다.\n\n" + detail);
            using JsonDocument response = JsonDocument.Parse(result);
            return response.RootElement.GetProperty("text").GetString()!;
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            throw new InvalidOperationException("자동 정렬 구성요소를 실행할 수 없습니다. 배포본을 다시 설치하거나 전체 압축 해제해 주세요.", ex);
        }
        finally
        {
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
            catch (InvalidOperationException) { }
        }
    }
}
