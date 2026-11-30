using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace WookText.App;

public partial class MainWindow
{
    private void OnDocumentTabRightClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is TabItem { DataContext: EditorDocument document } && !_busy && !_closing)
            DocumentTabs.SelectedItem = document;
    }

    private void OnDocumentTabContextMenu(object sender, ContextMenuEventArgs e)
    {
        if (sender is not TabItem { DataContext: EditorDocument document } tab || !Documents.Contains(document) ||
            _busy || _closing || _closed || Documents.Any(d => d.PdfView?.IsBusy == true))
        { e.Handled = true; return; }
        DocumentTabs.SelectedItem = document;
        // The style's placeholder is shared. Keep document closures on this tab only,
        // so closing a large document cannot retain its buffer through the style.
        ContextMenu menu = new();
        tab.ContextMenu = menu;
        bool hasPath = document.FilePath is not null;
        AddTabAction(menu, document, "새 문서", () => { NewDocument(); return Task.CompletedTask; }, "Ctrl+N");
        AddTabAction(menu, document, "파일 열기…", OpenDialogAsync, "Ctrl+O");
        menu.Items.Add(new Separator());
        AddTabAction(menu, document, "저장", () => SaveDocumentAsync(document), "Ctrl+S");
        AddTabAction(menu, document, "다른 이름으로 저장…", () => SaveDocumentAsync(document, true), "Ctrl+Shift+S");
        AddTabAction(menu, document, "파일 다시 불러오기", () => ReloadDocumentAsync(document), enabled: hasPath);
        menu.Items.Add(new Separator());
        AddTabAction(menu, document, "파일 위치 열기", () => { OpenDocumentLocation(document); return Task.CompletedTask; }, enabled: hasPath);
        AddTabAction(menu, document, "전체 경로 복사", () => { CopyDocumentPath(document, false); return Task.CompletedTask; }, enabled: hasPath);
        AddTabAction(menu, document, "파일 이름 복사", () => { CopyDocumentPath(document, true); return Task.CompletedTask; }, enabled: hasPath);
        menu.Items.Add(new Separator());
        AddTabAction(menu, document, "탭 닫기", () => CloseDocumentAsync(document), "Ctrl+W");
        AddTabAction(menu, document, "다른 탭 닫기", () => CloseDocumentsAsync(Documents.Where(d => d != document).ToArray()), enabled: Documents.Count > 1);
        AddTabAction(menu, document, "오른쪽 탭 닫기", () => CloseDocumentsAsync(Documents.Skip(Documents.IndexOf(document) + 1).ToArray()), enabled: Documents.IndexOf(document) < Documents.Count - 1);
        AddTabAction(menu, document, "모든 탭 닫기", () => CloseDocumentsAsync(Documents.ToArray()));
    }

    private void AddTabAction(ContextMenu menu, EditorDocument document, string header, Func<Task> action,
        string shortcut = "", bool enabled = true)
    {
        MenuItem item = new() { Header = header, InputGestureText = shortcut, IsEnabled = enabled };
        item.Click += async (_, e) =>
        {
            e.Handled = true;
            if (_closed || _closing || !Documents.Contains(document)) return;
            await RunAsync(action);
        };
        menu.Items.Add(item);
    }

    private async Task CloseDocumentsAsync(IReadOnlyList<EditorDocument> documents)
    {
        foreach (EditorDocument document in documents)
            if (!await CloseDocumentAsync(document)) break;
    }

    private void CopyDocumentPath(EditorDocument document, bool fileNameOnly)
    {
        if (document.FilePath is not { } path) return;
        try
        {
            Clipboard.SetText(fileNameOnly ? Path.GetFileName(path) : path);
            Status.Text = fileNameOnly ? "파일 이름을 복사했습니다." : "전체 경로를 복사했습니다.";
        }
        catch (ExternalException) { Status.Text = "클립보드에 복사하지 못했습니다. 다시 시도하세요."; }
    }

    private void OpenDocumentLocation(EditorDocument document)
    {
        if (document.FilePath is not { } path) return;
        try { Process.Start(WindowsFileLocation.CreateStartInfo(path)); }
        catch (Win32Exception ex) { AppDialogs.Alert(this, "파일 위치를 열 수 없습니다", "Windows 탐색기를 실행하지 못했습니다.", ex.Message); }
    }
}
