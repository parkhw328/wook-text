using System.IO;
using WookText.Core;

namespace WookText.App;

public partial class MainWindow
{
    private readonly SemaphoreSlim _textReadGate = new(1, 1);

    private async Task<LoadedEditorFile> ReadEditorFileAsync(string path, TextFileEncoding? encoding = null)
    {
        await _textReadGate.WaitAsync();
        try
        {
            // Bound aggregate editor storage as well as the individual file. Reload temporarily retains the old buffer.
            long characters = Documents.Where(d => !d.IsPdf).Sum(d => (long)d.Editor.Document.TextLength);
            long lines = Documents.Where(d => !d.IsPdf).Sum(d => (long)d.Editor.Document.LineCount);
            int availableCharacters = (int)Math.Max(0, LargeFilePolicy.MaximumWindowCharacters - characters);
            int availableLines = (int)Math.Max(0, LargeFilePolicy.MaximumWindowLines - lines);
            if (availableCharacters == 0 || availableLines == 0)
                throw new IOException("열린 문서의 메모리 보호 한도에 도달했습니다. 다른 대용량 탭을 닫은 뒤 다시 열어 주세요.");
            return await EditorFileLoader.ReadAsync(path, encoding, new TextReadLimits(
                Characters: Math.Min(LargeFilePolicy.MaximumCharacters, availableCharacters),
                Lines: Math.Min(LargeFilePolicy.MaximumLines, availableLines)));
        }
        finally { _textReadGate.Release(); }
    }
}
