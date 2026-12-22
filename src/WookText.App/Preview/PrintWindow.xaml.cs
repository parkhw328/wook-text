using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;
using WookText.Core;
using WookText.Core.Pdf;

namespace WookText.App.Preview;

public partial class PrintWindow : Window
{
    private readonly MainWindow _owner;
    private readonly EditorDocument _document;
    private bool _ready;
    public DocumentPreviewView Page { get; }

    public PrintWindow(MainWindow owner, EditorDocument document, EditorPreferencesService preferences, bool preview)
    {
        InitializeComponent();
        NativeWindowTheme.Attach(this);
        Owner = _owner = owner;
        _document = document;
        DocumentName.Text = document.Name;
        DocumentName.ToolTip = document.Location;
        SelectionItem.IsEnabled = !document.Editor.TextArea.Selection.IsEmpty;
        PreviewItem.IsEnabled = document.CanPreview && (document.PreviewVisible ||
            DocumentPreview.Detect(document.FilePath, document.LanguageOverride) is not null);
        TargetBox.SelectedIndex = preview && PreviewItem.IsEnabled ? 2 : 0;
        Page = new(preferences, printing: true);
        PageHost.Child = Page;
        Page.ReadyChanged += ready => Actions.IsEnabled = _ready = ready;
        Loaded += (_, _) => ShowTarget();
        TargetBox.SelectionChanged += (_, _) => ShowTarget();
        Closing += (_, e) => e.Cancel = !Layout.IsEnabled;
        Closed += (_, _) => Page.Dispose();
    }

    private void ShowTarget()
    {
        var editor = _document.Editor;
        var source = editor.Document.CreateSnapshot();
        if (TargetBox.SelectedItem == PreviewItem)
        {
            string? path = _document.FilePath, language = _document.LanguageOverride;
            PreviewKind kind = _document.PreviewView?.Kind ?? PreviewKind.Auto;
            Page.ShowPrintPage(() => DocumentPreview.Build(source.Text, path, kind, language), path);
        }
        else
        {
            string? selected = TargetBox.SelectedItem == SelectionItem ? EditorEditing.SelectedText(editor) : null;
            int tabSize = editor.Options.IndentationSize;
            Page.ShowPrintPage(() => DocumentPreview.TextPage(selected ?? source.Text, tabSize), null);
        }
    }

    public async Task SavePdfAsync(string path)
    {
        path = Path.GetFullPath(path);
        string? fingerprint = await _owner.DestinationFingerprintAsync(path);
        if (!_ready || Page.Browser is not { } browser)
            throw new InvalidOperationException("출력할 내용이 준비되지 않았습니다.");
        var settings = browser.Environment.CreatePrintSettings();
        settings.PageWidth = 210 / 25.4;
        settings.PageHeight = 297 / 25.4;
        settings.ShouldPrintBackgrounds = true;
        using Stream pdf = await browser.PrintToPdfStreamAsync(settings).WaitAsync(TimeSpan.FromSeconds(60))
            ?? throw new IOException("PDF 데이터를 만들지 못했습니다.");
        await PdfFileService.ExportAsync(path, pdf, fingerprint, Pdf.PdfBackend.InspectAsync);
    }

    private async void OnOutput(object sender, RoutedEventArgs e)
    {
        if (!Actions.IsEnabled) return;
        try
        {
            if (sender == PrintButton)
            {
                Page.Browser!.ShowPrintUI(CoreWebView2PrintDialogKind.Browser);
                return;
            }
            SaveFileDialog picker = new()
            {
                Title = "wText · PDF로 저장",
                FileName = Path.GetFileNameWithoutExtension(_document.Name) + ".pdf",
                Filter = "PDF (*.pdf)|*.pdf",
                DefaultExt = ".pdf",
                OverwritePrompt = true
            };
            if (_document.FilePath is { } path) picker.InitialDirectory = Path.GetDirectoryName(path);
            if (picker.ShowDialog(this) != true) return;
            Layout.IsEnabled = false;
            SaveButton.Content = "저장 중…";
            await SavePdfAsync(picker.FileName);
            Layout.IsEnabled = true;
            Close();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException
            or NotSupportedException or COMException or TimeoutException or System.ComponentModel.Win32Exception)
        {
            AppDialogs.Alert(this, "출력할 수 없습니다", "출력 대상과 저장 위치를 확인한 뒤 다시 시도하세요.", ex.Message);
        }
        finally
        {
            Layout.IsEnabled = true;
            SaveButton.Content = "PDF로 저장…";
        }
    }
}
