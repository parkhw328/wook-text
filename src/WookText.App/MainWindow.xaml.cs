using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using ICSharpCode.AvalonEdit;
using Microsoft.Win32;
using WookText.Core;
using WookText.Core.Pdf;

namespace WookText.App;

public partial class MainWindow : Window
{
    private readonly TextFileService _files = new();
    private readonly SearchMatchColorizer _searchHighlight = new();
    private TextEditor? _searchEditor;
    private SearchLinkedEditor? _linkedEditor;
    private int _untitledCount;
    private bool _busy;
    private bool _allowClose;
    private readonly EditorPreferencesService _preferences;
    private readonly Func<EditorDocument, MessageBoxResult>? _confirmClose;
    private readonly SessionCoordinator _session;
    private bool _restoringSession = true;
    private bool _closing;
    private Task? _initialization;
    private readonly SemaphoreSlim _openGate = new(1, 1);
    public Task ClosingCompletion { get; private set; } = Task.CompletedTask;
    public string? SessionFilePath => _session.StoragePath;
    private bool _layoutReady;
    private bool _applyingPreferences;
    private bool _focusMode;
    public ObservableCollection<EditorDocument> Documents { get; } = [];
    public EditorDocument? ActiveTab => DocumentTabs.SelectedItem as EditorDocument;
    public EditorDocument? ActiveDocument => ActiveTab is { IsPdf: false } document ? document : null;
    public Explorer.ExplorerView Explorer => WorkspaceExplorer;

    public MainWindow(EditorPreferencesService? preferences = null, Func<EditorDocument, MessageBoxResult>? confirmClose = null)
    {
        HelpWindow.RegisterCommands();
        _preferences = preferences ?? new EditorPreferencesService();
        _confirmClose = confirmClose;
        string settingsName = Path.GetFileNameWithoutExtension(_preferences.StoragePath);
        string sessionDirectory = Path.Combine(Path.GetDirectoryName(_preferences.StoragePath)!, settingsName == "settings" ? "sessions" : settingsName + ".sessions");
        _session = new(sessionDirectory, CaptureSession, () => _preferences.Current.RememberSession);
        InitializeComponent();
        NativeWindowTheme.Attach(this);
        DataContext = this;
        WorkspaceExplorer.Initialize(new WorkspaceStateStore(Path.ChangeExtension(_preferences.StoragePath, ".workspace.json")),
            path => RunAsync(() => OpenFileAsync(path)), OpenFolderAsync, () => ActiveTab?.FilePath, OnExplorerPathRenamed);
        BindEditingCommands();
        Bind(ApplicationCommands.New, () => { NewDocument(); return Task.CompletedTask; });
        Bind(ApplicationCommands.Open, OpenDialogAsync);
        Bind(ApplicationCommands.Save, async () => { if (ActiveTab is { } doc) await SaveDocumentAsync(doc); });
        Bind(EditorCommands.Reload, ReloadActiveDocumentAsync);
        Bind(EditorCommands.SaveAs, async () => { if (ActiveTab is { } doc) await SaveDocumentAsync(doc, true); });
        Bind(EditorCommands.CloseTab, async () => { if (ActiveTab is { } doc) await CloseDocumentAsync(doc); });
        BindExplorer(EditorCommands.OpenFolder, OpenFolderAsync);
        BindExplorer(EditorCommands.FindFile, async () =>
        {
            EnsureExplorerVisible();
            if (!WorkspaceExplorer.Workspace.HasRoot) await OpenFolderAsync();
            WorkspaceExplorer.FocusSearch();
        });
        BindExplorer(EditorCommands.RevealFile, async () =>
        {
            EnsureExplorerVisible();
            if (!WorkspaceExplorer.Workspace.HasRoot && ActiveDocument?.FilePath is { } path) await OpenWorkspaceAsync(Path.GetDirectoryName(path)!);
            await WorkspaceExplorer.RevealCurrentAsync();
            WorkspaceExplorer.FocusTree();
        });
        Bind(EditorCommands.FormatDocument, FormatDocumentAsync);
        Bind(EditorCommands.DocumentPreview, () => { ActiveDocument?.TogglePreview(); return Task.CompletedTask; });
        Bind(EditorCommands.Compare, () => { new CompareWindow(_preferences) { Owner = this }.Show(); return Task.CompletedTask; });
        Bind(EditorCommands.ToggleSidebar, () => { ToggleSidebar(); return Task.CompletedTask; });
        Bind(EditorCommands.ToggleFocus, () => { ToggleFocus(); return Task.CompletedTask; });
        Bind(EditorCommands.Preferences, () => { ShowPreferences(); return Task.CompletedTask; });
        Bind(EditorCommands.ZoomIn, () => { ChangeFontSize(1); return Task.CompletedTask; });
        Bind(EditorCommands.ZoomOut, () => { ChangeFontSize(-1); return Task.CompletedTask; });
        Bind(EditorCommands.ResetZoom, async () => { if (ActiveTab?.PdfView is { } pdf) { await pdf.GuardAsync(() => pdf.SetZoomAsync(1)); return; } _preferences.Update(_preferences.Current with { FontSize = EditorPreferences.DefaultFontSize }); });
        Bind(ApplicationCommands.Find, () => { if (ActiveTab?.PdfView is { } pdf) Dispatcher.BeginInvoke(DispatcherPriority.Input, pdf.FocusSearch); else ShowSearch(false); return Task.CompletedTask; });
        Bind(ApplicationCommands.Replace, () => { if (ActiveDocument is not null) ShowSearch(true); return Task.CompletedTask; });
        Bind(EditorCommands.GoToLine, () => { ShowGoToLine(); return Task.CompletedTask; });
        PreviewKeyDown += OnWindowKeyDown;
        _preferences.Changed += OnPreferencesChanged;
        Closed += (_, _) => { _closed = true; CancelLargeSearch(); _fileCheckTimer.Stop(); _linkedEditor?.Dispose(); WorkspaceExplorer.Dispose(); _session.Dispose(); _preferences.Changed -= OnPreferencesChanged; foreach (EditorDocument document in Documents) document.Dispose(); };
        Loaded += async (_, _) => { await InitializeSessionAsync(); _fileCheckTimer.Start(); };
        _fileCheckTimer.Tick += async (_, _) =>
        {
            if (IsActive) await CheckExternalChangesAsync();
        };
        Activated += async (_, _) => await CheckExternalChangesAsync();
        _session.Warning += warning => Status.Text = warning;
        _layoutReady = true;
        ApplyLayoutPreferences();
        NewDocument();
        FillLanguageMenu(LanguageMenu.Items);
        if (_preferences.LastWarning is { } warning) Status.Text = warning;
    }

    private void Bind(ICommand command, Func<Task> action) => CommandBindings.Add(new CommandBinding(command,
        async (_, e) => { e.Handled = true; await RunAsync(action); },
        (_, e) =>
        {
            e.CanExecute = !_busy && !Documents.Any(d => d.PdfView?.IsBusy == true)
                && (command != EditorCommands.DocumentPreview || ActiveDocument?.CanPreview == true)
                && (command != EditorCommands.GoToLine || ActiveDocument is not null)
                && (command != EditorCommands.FormatDocument || ActiveDocument is { IsLargeFile: false } doc && doc.Editor.Document.TextLength <= TextFormattingService.MaximumCharacters);
            e.Handled = true;
        }));

    private void BindExplorer(ICommand command, Func<Task> action) => CommandBindings.Add(new CommandBinding(command,
        async (_, e) => { e.Handled = true; await action(); },
        (_, e) => { e.CanExecute = !_busy && !Documents.Any(d => d.PdfView?.IsBusy == true); e.Handled = true; }));

    public EditorDocument NewDocument()
    {
        string name;
        do { name = $"새 문서 {++_untitledCount}"; } while (Documents.Any(d => d.UntitledName == name));
        EditorDocument document = AddDocument(name);
        // Command execution disables Root; focus after it is enabled and the tab is laid out.
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            if (_closing || !IsVisible || ActiveDocument != document || !document.Editor.IsEnabled) return;
            document.Editor.TextArea.Focus();
        });
        return document;
    }

    private EditorDocument AddDocument(string name)
    {
        EditorDocument document = new(name, _preferences);
        InstallEditingShortcuts(document.Editor);
        document.Editor.TextArea.Caret.PositionChanged += (_, _) => { UpdateStatus(); SessionChanged(); };
        document.Editor.TextChanged += (_, _) => { UpdateStatus(); SessionChanged(); if (ActiveDocument == document) RefreshSearch(); };
        document.Editor.TextArea.SelectionChanged += (_, _) => { if (ActiveDocument == document) UpdateSearchSummary(); };
        document.PropertyChanged += (_, _) => { UpdateStatus(); WorkspaceExplorer.Workspace.MarkActive(ActiveTab?.FilePath); SessionChanged(); };
        Documents.Add(document);
        DocumentTabs.SelectedItem = document;
        document.Editor.Focus();
        SessionChanged();
        return document;
    }

    private void SessionChanged() { if (!_restoringSession && !_closing) _session.Changed(); }

    private Func<SessionState> CaptureSession()
    {
        Guid? active = ActiveTab?.SessionId;
        Func<SessionDocumentState>[] documents = Documents.Where(d => !d.IsLargeFile || d.FilePath is not null).Select(d => d.CaptureSession()).ToArray();
        return () => new SessionState { ActiveDocumentId = active, Documents = documents.Select(capture => capture()).ToArray() };
    }

    public Task InitializeSessionAsync() => _initialization ??= RestoreSessionAsync();

    private async Task RestoreSessionAsync()
    {
        _busy = true; Root.IsEnabled = false;
        try
        {
            SessionState state = await _session.InitializeAsync();
            if (state.Documents.Length > 0)
            {
                foreach (EditorDocument previous in Documents) previous.Dispose();
                Documents.Clear();
                int recovered = 0;
                List<string> unavailable = [];
                foreach (SessionDocumentState saved in state.Documents)
                {
                    if (saved.Kind == "pdf")
                    {
                        // Restored PDF tabs retain their exact buffer; native work starts only when the tab is shown.
                        // A malformed PDF must never prevent the rest of the workspace from opening.
                        byte[] bytes = saved.PdfBytes!;
                        string fingerprint = saved.Fingerprint ?? PdfFileService.Fingerprint(bytes);
                        AddDocument(saved.Name).LoadPdf(new(saved.FilePath!, bytes, fingerprint), null, saved.IsModified, saved.PdfPage, saved.PdfZoom, saved.Id);
                        continue;
                    }
                    LoadedEditorFile? current = null;
                    if (!saved.IsModified && saved.FilePath is { } path)
                    {
                        try
                        {
                            try { current = await ReadEditorFileAsync(path); }
                            catch (DecoderFallbackException) { current = await ReadEditorFileAsync(path, saved.Encoding); }
                        }
                        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { recovered++; }
                    }
                    if (saved.ReopenFromDisk && current is null)
                    {
                        unavailable.Add(saved.FilePath!);
                        continue;
                    }
                    AddDocument(saved.Name).RestoreSession(saved, current);
                }
                if (Documents.Count == 0) NewDocument();
                DocumentTabs.SelectedItem = Documents.FirstOrDefault(d => d.SessionId == state.ActiveDocumentId) ?? Documents[0];
                if (unavailable.Count > 0)
                    AppDialogs.Alert(this, "일부 대용량 파일을 다시 열 수 없습니다", "자동 복구 본문이 없는 대용량 파일입니다. 원본 위치를 확인한 뒤 다시 열어 주세요.", string.Join("\n", unavailable));
                Status.Text = $"이전 작업 복원 · {Documents.Count}개 문서" + (recovered > unavailable.Count ? $" · 원본 {recovered - unavailable.Count}개는 보관 내용으로 복구" : "")
                    + (unavailable.Count > 0 ? $" · 대용량 원본 {unavailable.Count}개 다시 열기 실패" : "");
            }
            if (_session.LastWarning is { } warning) Status.Text = warning;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        { Status.Text = "작업 보관 폴더를 열지 못했습니다. " + ex.Message; }
        finally
        {
            _restoringSession = false; _busy = false; Root.IsEnabled = true;
            _session.Changed(); UpdateStatus(); CommandManager.InvalidateRequerySuggested();
        }
    }

    public async Task OpenFileAsync(string path)
    {
        await InitializeSessionAsync();
        await _openGate.WaitAsync();
        bool wasBusy = _busy;
        _busy = true;
        Root.IsEnabled = false;
        try { if (!_closed) await OpenFileCoreAsync(path); }
        finally
        {
            _busy = wasBusy;
            Root.IsEnabled = !wasBusy;
            _openGate.Release();
            CommandManager.InvalidateRequerySuggested();
        }
    }

    private async Task OpenFileCoreAsync(string path)
    {
        try
        {
            string fullPath = Path.GetFullPath(path);
            EditorDocument? existing = Documents.FirstOrDefault(d => string.Equals(d.FilePath, fullPath, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                DocumentTabs.SelectedItem = existing;
                if (existing.PdfView is { } pdf) pdf.Focus(); else existing.Editor.Focus();
                Status.Text = $"열림 · {existing.Name}";
                UpdateStatus();
                return;
            }
            if (string.Equals(Path.GetExtension(fullPath), ".pdf", StringComparison.OrdinalIgnoreCase))
            {
                LoadedPdfFile loaded = await PdfFileService.ReadAsync(fullPath);
                PdfInfo info = await Pdf.PdfBackend.InspectAsync(loaded.Bytes);
                EditorDocument pdfDocument = Documents.FirstOrDefault(d => !d.IsPdf && d.FilePath is null && !d.IsModified && d.Editor.Document.TextLength == 0) ?? AddDocument(Path.GetFileName(fullPath));
                pdfDocument.LoadPdf(loaded, info);
                DocumentTabs.SelectedItem = pdfDocument;
                SearchPanel.Visibility = Visibility.Collapsed; RefreshSearch(); UpdateStatus();
                Status.Text = $"PDF 열림 · {pdfDocument.Name}";
                return;
            }
            Status.Text = "파일을 읽는 중… 대용량 문서를 준비하고 있습니다.";
            LoadedEditorFile file;
            try { file = await ReadEditorFileAsync(fullPath); }
            catch (DecoderFallbackException)
            {
                if (!AppDialogs.ConfirmEncoding(this, fullPath)) return;
                file = await ReadEditorFileAsync(fullPath, TextFileEncoding.Korean949);
            }

            EditorDocument? empty = Documents.FirstOrDefault(d => d.FilePath is null && !d.Editor.IsModified && d.Editor.Document.TextLength == 0);
            EditorDocument document = empty ?? NewDocument();
            document.Load(file);
            DocumentTabs.SelectedItem = document;
            document.Editor.Focus();
            Status.Text = $"열림 · {document.Name}";
            UpdateStatus();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            ShowError("파일을 열 수 없습니다", ex);
        }
    }

    private async Task OpenDialogAsync()
    {
        OpenFileDialog dialog = new() { Title = "wText · 파일 열기", Multiselect = true, Filter = "모든 파일 (*.*)|*.*" };
        if (dialog.ShowDialog(this) == true)
            foreach (string path in dialog.FileNames) await OpenFileAsync(path);
    }

    private async Task<bool> SaveDocumentAsync(EditorDocument document, bool saveAs = false)
    {
        if (document.PdfView?.IsBusy == true) return false;
        string? path = document.FilePath;
        string? fingerprint = document.Fingerprint;
        if (saveAs || path is null)
        {
            SaveFileDialog dialog = new()
            {
                Title = "wText · 다른 이름으로 저장",
                FileName = document.Name,
                Filter = document.IsPdf ? "PDF (*.pdf)|*.pdf" : "텍스트 파일 (*.txt)|*.txt|Markdown (*.md)|*.md|모든 파일 (*.*)|*.*",
                DefaultExt = document.IsPdf ? ".pdf" : ".txt",
                OverwritePrompt = true
            };
            if (path is not null) dialog.InitialDirectory = Path.GetDirectoryName(path);
            if (dialog.ShowDialog(this) != true) return false;
            path = Path.GetFullPath(dialog.FileName);
            EditorDocument? other = Documents.FirstOrDefault(d => d != document && string.Equals(d.FilePath, path, StringComparison.OrdinalIgnoreCase));
            if (other is not null)
            {
                AppDialogs.Alert(this, "다른 탭에서 사용 중인 파일입니다", "해당 탭에서 저장하거나 다른 파일 이름을 선택해 주세요.");
                return false;
            }
            // Even Save As must retain conflict detection when selecting the original path.
            if (!string.Equals(path, document.FilePath, StringComparison.OrdinalIgnoreCase))
            {
                try { fingerprint = File.Exists(path) ? await TextFileService.GetFingerprintAsync(path) : null; }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                { ShowError("저장할 수 없습니다", ex); return false; }
            }
        }

        try
        {
            string newFingerprint = document.PdfView is { } pdf
                ? await PdfFileService.SaveAsync(path, pdf.Bytes, fingerprint, Pdf.PdfBackend.InspectAsync)
                : await _files.SaveAsync(path, document.Editor.Document.CreateSnapshot().CreateReader, document.Encoding, fingerprint);
            document.MarkSaved(path, newFingerprint);
            Status.Text = $"저장됨 · {document.Name}";
            UpdateStatus();
            return true;
        }
        catch (EncoderFallbackException)
        {
            AppDialogs.Alert(this, "인코딩을 변경해 주세요", "현재 인코딩으로 저장할 수 없는 문자가 있습니다.\n파일 메뉴에서 ‘UTF-8로 변환’한 뒤 다시 저장해 주세요. 원본은 그대로 유지됩니다.");
            return false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        { ShowError("저장할 수 없습니다", ex); return false; }
    }

    private async Task<bool> ConfirmCloseAsync(EditorDocument document)
    {
        if (document.PdfView?.IsBusy == true) return false;
        if (!document.IsModified) return true;
        MessageBoxResult choice = _confirmClose?.Invoke(document) ?? AppDialogs.ConfirmSave(this, document.Name, document.FilePath);
        return choice == MessageBoxResult.No || choice == MessageBoxResult.Yes && await SaveDocumentAsync(document);
    }

    private async Task<bool> CloseDocumentAsync(EditorDocument document)
    {
        if (!Documents.Contains(document) || !await ConfirmCloseAsync(document)) return false;
        int index = Documents.IndexOf(document);
        EditorDocument? previous = ActiveTab;
        Documents.Remove(document);
        document.Dispose();
        if (Documents.Count == 0) NewDocument();
        else
        {
            // The sidebar selection binding can clear TabControl selection on removal.
            DocumentTabs.SelectedItem = previous != document && previous is not null && Documents.Contains(previous)
                ? previous : Documents[Math.Clamp(index, 0, Documents.Count - 1)];
            ActiveDocument?.Editor.Focus();
        }
        SessionChanged();
        // Persist explicit tab removal now, so a discarded buffer cannot return after a restart.
        await _session.FlushAsync(_preferences.Current.RememberSession);
        return true;
    }

    private void OnWindowClosing(object? sender, CancelEventArgs e)
    {
        if (_allowClose) return;
        e.Cancel = true;
        if (_busy || _closing || Documents.Any(d => d.PdfView?.IsBusy == true)) return;
        _closing = true;
        ClosingCompletion = FinishClosingAsync();
    }

    private async Task FinishClosingAsync()
    {
        // WPF forbids Close() inside an in-progress Closing event. Even No/clean paths must yield.
        await Dispatcher.Yield(DispatcherPriority.Background);
        _busy = true; Root.IsEnabled = false;
        try
        {
            foreach (EditorDocument document in Documents.ToArray())
                if ((!_preferences.Current.RememberSession || document.IsLargeFile) && !await ConfirmCloseAsync(document)) return;
            Status.Text = "작업을 보관하고 종료하는 중…";
            await _session.FlushAsync(_preferences.Current.RememberSession);
            await WorkspaceExplorer.Restoration;
            await WorkspaceExplorer.Workspace.FlushStateAsync();
            _allowClose = true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Status.Text = "종료 취소 · 작업을 보관하지 못했습니다. 파일로 저장하거나 다시 시도하세요.";
            Status.ToolTip = ex.Message;
        }
        finally { _busy = false; _closing = false; Root.IsEnabled = true; CommandManager.InvalidateRequerySuggested(); }
        if (_allowClose) Close();
    }

    public async Task FormatDocumentAsync()
    {
        if (ActiveDocument is not { } document) return;
        if (document.IsLargeFile || document.Editor.Document.TextLength > TextFormattingService.MaximumCharacters)
        { Status.Text = "대용량 문서에서는 자동 정렬을 사용할 수 없습니다."; return; }
        string original = document.Editor.Text;
        if (string.IsNullOrWhiteSpace(original)) { Status.Text = "정렬할 내용이 없습니다."; return; }
        Status.Text = "문서를 자동 정렬하는 중…";
        try
        {
            string language = SyntaxCatalog.Resolve(document.FilePath, document.LanguageOverride).Id;
            string formatted = await new TextFormattingService().FormatAsync(original, language, document.FilePath, preferences: _preferences.Current);
            if (_closing || !Documents.Contains(document) || document.Editor.Text != original)
            { Status.Text = "문서가 변경되어 정렬 결과를 적용하지 않았습니다."; return; }
            if (formatted == original) { Status.Text = "이미 정렬된 문서입니다."; return; }
            int caret = document.Editor.CaretOffset;
            using (document.Editor.Document.RunUpdate())
                document.Editor.Document.Replace(0, document.Editor.Document.TextLength, formatted);
            document.Editor.CaretOffset = Math.Min(caret, formatted.Length);
            document.Editor.Focus();
            Status.Text = "문서 자동 정렬 완료 · Ctrl+Z로 되돌리기";
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or System.Text.Json.JsonException)
        {
            Status.Text = "자동 정렬을 완료하지 못했습니다.";
            AppDialogs.Alert(this, "문서 자동 정렬", "원문을 유지했습니다. 아래 내용을 확인해 주세요.", ex.Message);
        }
    }

    private async Task RunAsync(Func<Task> action)
    {
        if (_busy || Documents.Any(d => d.PdfView?.IsBusy == true)) return;
        _busy = true;
        Root.IsEnabled = false;
        try { await action(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        { ShowError("작업을 완료할 수 없습니다", ex); }
        finally { _busy = false; Root.IsEnabled = true; CommandManager.InvalidateRequerySuggested(); }
    }

    private void ShowError(string title, Exception exception)
    {
        Status.Text = title;
        if (exception is FileConflictException)
            AppDialogs.Alert(this, "원본 파일을 확인해 주세요", exception.Message);
        else AppDialogs.Alert(this, title, "파일 경로와 접근 권한을 확인한 뒤 다시 시도해 주세요.", exception.Message);
    }

    private async Task OpenFolderAsync()
    {
        OpenFolderDialog dialog = new() { Title = "wText · 작업 폴더 추가 (최대 10개)", Multiselect = true };
        if (WorkspaceExplorer.Workspace.RootPath is { } root) dialog.InitialDirectory = root;
        if (dialog.ShowDialog(this) == true)
            foreach (string path in dialog.FolderNames) await OpenWorkspaceAsync(path);
    }

    public async Task OpenWorkspaceAsync(string path)
    {
        EnsureExplorerVisible();
        await WorkspaceExplorer.Restoration;
        await WorkspaceExplorer.Workspace.OpenFolderAsync(path);
    }

    private void EnsureExplorerVisible()
    {
        _focusMode = false;
        _preferences.Update(_preferences.Current with { SidebarVisible = true, ExplorerExpanded = true });
    }

    private void OnExplorerPathRenamed(string before, string after, bool directory)
    {
        foreach (EditorDocument document in Documents)
        {
            if (document.FilePath is not { } path) continue;
            if (string.Equals(path, before, StringComparison.OrdinalIgnoreCase)) document.RetargetPath(after);
            else if (directory && WorkspaceFiles.IsWithin(before, path)) document.RetargetPath(Path.Combine(after, Path.GetRelativePath(before, path)));
        }
        WorkspaceExplorer.Workspace.MarkActive(ActiveTab?.FilePath);
    }

    private void ShowSearch(bool replace)
    {
        EndLinkedEditing();
        SearchPanel.Visibility = Visibility.Visible;
        ReplacePanel.Visibility = replace ? Visibility.Visible : Visibility.Collapsed;
        RefreshSearch();
        if (ActiveDocument?.Editor is { SelectionLength: > 0 and <= 4096 } selection && selection.SelectedText is { } selected && !selected.Contains('\n')) FindBox.Text = selected;
        // RunAsync disables Root while executing the command. Wait for it to
        // re-enable the controls and for menu dismissal/layout to finish.
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            if (!IsVisible || !SearchPanel.IsVisible || !FindBox.IsEnabled) return;
            FindBox.Focus();
            FindBox.SelectAll();
        });
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e) { EndLinkedEditing(); RefreshSearch(); }
    private void OnSearchOptionsChanged(object sender, RoutedEventArgs e) { EndLinkedEditing(); RefreshSearch(); }
    private void OnToggleReplace(object sender, RoutedEventArgs e) =>
        ReplacePanel.Visibility = ReplacePanel.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;

    private void OnEditAllMatchesChecked(object sender, RoutedEventArgs e)
    {
        if (ActiveDocument is not { IsLargeFile: false } document) { EndLinkedEditing(); return; }
        TextEditor editor = document.Editor;
        SearchEditSession session = SearchEditSession.Create(editor.Text, FindBox.Text, MatchCase.IsChecked == true);
        if (session.Offsets.Count == 0)
        {
            EndLinkedEditing();
            Status.Text = "먼저 찾을 내용을 입력해 검색 결과를 만드세요.";
            return;
        }
        _linkedEditor = new SearchLinkedEditor(editor, session);
        _linkedEditor.Updated += RefreshSearch;
        _linkedEditor.Ended += () => { EndLinkedEditing(); Status.Text = "검색 결과 동시 편집을 종료했습니다."; };
        _linkedEditor.Warning += message => Status.Text = message;
        RefreshSearch();
        Status.Text = $"{session.Offsets.Count:N0}개 항목 동시 편집 · 본문에 입력하세요. Esc로 해제합니다.";
    }

    private void OnEditAllMatchesUnchecked(object sender, RoutedEventArgs e) => EndLinkedEditing();

    private void EndLinkedEditing()
    {
        bool wasEditing = _linkedEditor is not null;
        _linkedEditor?.Dispose();
        _linkedEditor = null;
        if (EditAllMatches?.IsChecked == true) EditAllMatches.IsChecked = false;
        if (wasEditing) RefreshSearch();
    }

    private void RefreshSearch()
    {
        if (SearchSummary is null || DocumentTabs is null) return;
        CancelLargeSearch();
        bool large = ActiveDocument?.IsLargeFile == true;
        if (large && _linkedEditor is not null) EndLinkedEditing();
        EditAllMatches.IsEnabled = ReplaceAllButton.IsEnabled = !large;
        TextEditor? editor = SearchPanel.Visibility == Visibility.Visible ? ActiveDocument?.Editor : null;
        if (_searchEditor != editor)
        {
            if (_searchEditor is not null)
            {
                _searchEditor.TextArea.TextView.LineTransformers.Remove(_searchHighlight);
                _searchEditor.TextArea.TextView.BackgroundRenderers.Remove(_searchHighlight);
                _searchEditor.TextArea.TextView.Redraw();
            }
            _searchEditor = editor;
            editor?.TextArea.TextView.LineTransformers.Add(_searchHighlight);
            editor?.TextArea.TextView.BackgroundRenderers.Add(_searchHighlight);
        }
        _searchHighlight.MatchLength = _linkedEditor?.Session.MatchLength ?? FindBox.Text.Length;
        _searchHighlight.Offsets = _linkedEditor?.Session.Offsets.ToList()
            ?? (editor is null || large || FindBox.Text.Length == 0 ? [] : TextAnalysis.FindAll(editor.Text, FindBox.Text, MatchCase.IsChecked == true));
        editor?.TextArea.TextView.Redraw();
        UpdateSearchSummary();
    }

    private void UpdateSearchSummary()
    {
        if (SearchSummary is null) return;
        if (_linkedEditor is not null)
        {
            SearchSummary.Text = $"{_linkedEditor.Session.Offsets.Count:N0}개 동시 편집 · Esc로 해제";
            return;
        }
        if (ActiveDocument?.IsLargeFile == true)
        {
            SearchSummary.Text = "대용량 · Enter/F3로 다음 찾기 · Shift+F3로 이전 찾기";
            return;
        }
        int count = _searchHighlight.Offsets.Count;
        int current = ActiveDocument?.Editor is { } editor && editor.SelectionLength == FindBox.Text.Length
            ? _searchHighlight.Offsets.BinarySearch(editor.SelectionStart) : -1;
        SearchSummary.Text = FindBox.Text.Length == 0 ? "찾을 내용을 입력하세요."
            : count == 0 ? "일치하는 내용이 없습니다."
            : current >= 0 ? $"현재 문서 · {current + 1:N0} / {count:N0}개 일치" : $"현재 문서 · {count:N0}개 일치";
    }

    private void FindNext(bool previous = false)
    {
        if (ActiveDocument?.IsLargeFile == true) { _ = FindLargeAsync(previous); return; }
        if (ActiveDocument?.Editor is not { } editor || FindBox.Text.Length == 0) return;
        List<int> offsets = _linkedEditor?.Session.Offsets.ToList() ?? TextAnalysis.FindAll(editor.Text, FindBox.Text, MatchCase.IsChecked == true);
        int length = _linkedEditor?.Session.MatchLength ?? FindBox.Text.Length;
        if (offsets.Count == 0) { Status.Text = "일치하는 내용이 없습니다."; return; }
        int index = previous
            ? offsets.FindLastIndex(offset => offset < editor.SelectionStart)
            : offsets.FindIndex(offset => offset >= editor.SelectionStart + editor.SelectionLength);
        if (index < 0) index = previous ? offsets.Count - 1 : 0;
        editor.Select(offsets[index], length);
        editor.ScrollToLine(editor.Document.GetLineByOffset(offsets[index]).LineNumber);
        UpdateSearchSummary();
        Status.Text = $"{index + 1:N0} / {offsets.Count:N0}개 일치";
    }

    private void OnFindNext(object sender, RoutedEventArgs e) => FindNext();
    private void OnFindPrevious(object sender, RoutedEventArgs e) => FindNext(true);
    private void OnReplaceOne(object sender, RoutedEventArgs e)
    {
        EndLinkedEditing();
        if (ActiveDocument?.Editor is not { } editor || FindBox.Text.Length == 0) return;
        StringComparison comparison = MatchCase.IsChecked == true ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        if (editor.SelectionLength == FindBox.Text.Length && string.Equals(editor.SelectedText, FindBox.Text, comparison)) editor.SelectedText = ReplaceBox.Text;
        FindNext();
    }

    private void OnReplaceAll(object sender, RoutedEventArgs e)
    {
        if (ActiveDocument?.IsLargeFile == true) return;
        EndLinkedEditing();
        if (ActiveDocument?.Editor is not { } editor || FindBox.Text.Length == 0) return;
        List<int> offsets = TextAnalysis.FindAll(editor.Text, FindBox.Text, MatchCase.IsChecked == true);
        using (editor.Document.RunUpdate())
            foreach (int offset in offsets.AsEnumerable().Reverse()) editor.Document.Replace(offset, FindBox.Text.Length, ReplaceBox.Text);
        Status.Text = $"{offsets.Count:N0}개 항목을 바꿨습니다. Ctrl+Z로 취소할 수 있습니다.";
    }

    private void OnSearchKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) { FindNext(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)); e.Handled = true; }
    }

    private async void OnWindowKeyDown(object sender, KeyEventArgs e)
    {
        if (ActiveTab?.PdfView is { } pdf)
        {
            if (e.Key == Key.Escape && pdf.ExitTool()) { e.Handled = true; return; }
            bool textInput = Keyboard.FocusedElement is TextBox;
            if (!textInput && Keyboard.Modifiers == ModifierKeys.Control && e.Key is Key.C or Key.Z or Key.Y)
            {
                e.Handled = true;
                if (e.Key == Key.C) await pdf.GuardAsync(() => { pdf.Copy(); return Task.CompletedTask; });
                else await pdf.GuardAsync(e.Key == Key.Z ? pdf.UndoAsync : pdf.RedoAsync);
                return;
            }
            if (e.Key == Key.F3) { e.Handled = true; await pdf.GuardAsync(() => pdf.FindNextAsync(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))); return; }
            if (!textInput && e.Key is Key.PageDown or Key.PageUp) { e.Handled = true; await pdf.GuardAsync(() => pdf.NavigateAsync(pdf.PageIndex + (e.Key == Key.PageDown ? 1 : -1))); return; }
        }
        if (e.Key == Key.Escape)
        {
            if (_linkedEditor is not null) { EndLinkedEditing(); e.Handled = true; return; }
            if (WorkspaceExplorer.IsKeyboardFocusWithin && WorkspaceExplorer.Workspace.HasQuery) return;
            if (SearchPanel.Visibility == Visibility.Visible) { OnHideSearch(sender, e); e.Handled = true; }
            else if (_focusMode) { ToggleFocus(); e.Handled = true; }
        }
        if (e.Key == Key.F3) { FindNext(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)); e.Handled = true; }
        if (e.Key == Key.Tab && Keyboard.Modifiers.HasFlag(ModifierKeys.Control) && Documents.Count > 0)
        {
            int delta = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? -1 : 1;
            DocumentTabs.SelectedIndex = (DocumentTabs.SelectedIndex + delta + Documents.Count) % Documents.Count;
            e.Handled = true;
        }
    }

    private void OnHideSearch(object sender, RoutedEventArgs e) { EndLinkedEditing(); SearchPanel.Visibility = Visibility.Collapsed; RefreshSearch(); ActiveDocument?.Editor.Focus(); }
    private void OnTabChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.Source != DocumentTabs) return;
        EndLinkedEditing();
        RefreshSearch();
        if (ActiveDocument is { } document && WrapMenu is not null) WrapMenu.IsChecked = document.Editor.WordWrap;
        WorkspaceExplorer?.Workspace?.MarkActive(ActiveTab?.FilePath);
        if (ActiveTab?.IsPdf == true) SearchPanel.Visibility = Visibility.Collapsed;
        UpdateStatus();
        SessionChanged();
    }

    private void UpdateStatus()
    {
        if (FormatStatus is null || CaretStatus is null) return;
        if (ActiveTab is { PdfView: { } pdf } pdfTab)
        {
            Title = $"{pdfTab.Header} — wText";
            CaretStatus.Text = $"{pdf.PageIndex + 1} / {pdf.Info.PageCount} 페이지";
            FormatStatus.Text = pdf.Info.CanEdit ? "PDF" : "PDF · 읽기 전용";
            LanguageButton.Content = "PDF"; FontSizeButton.Content = $"{pdf.Zoom:P0}"; return;
        }
        if (ActiveDocument is not { } document) return;
        Title = $"{document.Header} — wText";
        CaretStatus.Text = $"Ln {document.Editor.TextArea.Caret.Line}, Col {document.Editor.TextArea.Caret.Column}";
        FormatStatus.Text = $"{document.Encoding.DisplayName()}  ·  {document.LineEndingDescription}" + (document.IsLargeFile ? "  ·  대용량 · 자동 복구 제외" : "");
        LanguageButton.Content = document.LanguageName;
        FontSizeButton.Content = $"{_preferences.Current.FontSize:0.#} px";
    }

    private async void OnCloseTabButton(object sender, RoutedEventArgs e)
    { if (sender is Button { DataContext: EditorDocument document }) await RunAsync(() => CloseDocumentAsync(document)); }
    private async void OnUndo(object sender, RoutedEventArgs e) { if (ActiveTab?.PdfView is { } pdf) await pdf.GuardAsync(pdf.UndoAsync); else ActiveDocument?.Editor.Undo(); }
    private async void OnRedo(object sender, RoutedEventArgs e) { if (ActiveTab?.PdfView is { } pdf) await pdf.GuardAsync(pdf.RedoAsync); else ActiveDocument?.Editor.Redo(); }
    private void OnWordWrap(object sender, RoutedEventArgs e) => _preferences.Update(_preferences.Current with { WordWrap = WrapMenu.IsChecked });
    private void OnLineNumbers(object sender, RoutedEventArgs e) => _preferences.Update(_preferences.Current with { ShowLineNumbers = LineNumbersMenu.IsChecked });
    private void OnMinimap(object sender, RoutedEventArgs e) => _preferences.Update(_preferences.Current with { ShowMinimap = MinimapMenu.IsChecked });
    private void OnWhitespace(object sender, RoutedEventArgs e) => _preferences.Update(_preferences.Current with { ShowWhitespace = WhitespaceMenu.IsChecked });
    private void OnConvertEncoding(object sender, RoutedEventArgs e) { ActiveDocument?.ConvertToUtf8(); UpdateStatus(); }
    private void OnExit(object sender, RoutedEventArgs e) => Close();
    private void OnAbout(object sender, RoutedEventArgs e) => new AboutWindow { Owner = this }.ShowDialog();
    private void OnLicenses(object sender, RoutedEventArgs e) => new LicenseWindow { Owner = this }.ShowDialog();
    private void OnOpenRepository(object sender, RoutedEventArgs e) => AppInfo.OpenRepository(this);

    private void ShowPreferences()
    {
        PreferencesWindow dialog = new(_preferences.Current) { Owner = this };
        if (dialog.ShowDialog() == true && dialog.Result is { } preferences) _preferences.Update(preferences);
    }

    private async void ChangeFontSize(int delta)
    {
        if (ActiveTab?.PdfView is { } pdf) await pdf.GuardAsync(() => pdf.SetZoomAsync(pdf.Zoom * (delta > 0 ? 1.25 : .8)));
        else _preferences.Update(_preferences.Current with { FontSize = _preferences.Current.FontSize + delta });
    }

    private void ToggleSidebar()
    {
        if (_focusMode) { _focusMode = false; _preferences.Update(_preferences.Current with { SidebarVisible = true }); }
        else _preferences.Update(_preferences.Current with { SidebarVisible = !_preferences.Current.SidebarVisible });
        ActiveDocument?.Editor.Focus();
    }

    private void ToggleFocus()
    {
        _focusMode = !_focusMode;
        ApplyLayoutPreferences();
        ActiveDocument?.Editor.Focus();
    }

    private void OnPreferencesChanged(object? sender, EventArgs e)
    {
        ApplyLayoutPreferences();
        UpdateStatus();
        if (_preferences.LastWarning is { } warning) Status.Text = warning;
        SessionChanged();
    }

    private void ApplyLayoutPreferences()
    {
        if (!_layoutReady) return;
        _applyingPreferences = true;
        try
        {
            EditorPreferences preferences = _preferences.Current;
            bool showSidebar = preferences.SidebarVisible && !_focusMode;
            Sidebar.Visibility = SidebarSplitter.Visibility = showSidebar ? Visibility.Visible : Visibility.Collapsed;
            SidebarColumn.MinWidth = showSidebar ? 170 : 0;
            SidebarColumn.Width = new GridLength(showSidebar ? preferences.SidebarWidth : 0);
            SplitterColumn.Width = new GridLength(showSidebar ? 4 : 0);
            SidebarMenu.IsChecked = preferences.SidebarVisible;
            FocusMenu.IsChecked = _focusMode;
            WrapMenu.IsChecked = preferences.WordWrap;
            LineNumbersMenu.IsChecked = preferences.ShowLineNumbers;
            WhitespaceMenu.IsChecked = preferences.ShowWhitespace;
            MinimapMenu.IsChecked = preferences.ShowMinimap;
            OpenDocumentsSection.IsExpanded = preferences.OpenDocumentsExpanded;
            ExplorerSection.IsExpanded = preferences.ExplorerExpanded;
            MainHeader.Visibility = MainMenu.Visibility = _focusMode ? Visibility.Collapsed : Visibility.Visible;
            FocusToolbar.Visibility = _focusMode ? Visibility.Visible : Visibility.Collapsed;
            HeaderRow.Height = new GridLength(_focusMode ? 34 : 40);
            StatusRow.Height = new GridLength(_focusMode ? 0 : 32);
            StatusBar.Visibility = _focusMode ? Visibility.Collapsed : Visibility.Visible;
            SidebarToggleButton.ToolTip = showSidebar ? "사이드바 접기 · Ctrl+B" : "사이드바 펼치기 · Ctrl+B";
        }
        finally { _applyingPreferences = false; }
    }

    private void OnSidebarResizeCompleted(object sender, DragCompletedEventArgs e)
    {
        if (!_focusMode && _preferences.Current.SidebarVisible)
            _preferences.Update(_preferences.Current with { SidebarWidth = SidebarColumn.ActualWidth });
    }

    private void OnSidebarSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (OpenDocumentsList is not null) OpenDocumentsList.MaxHeight = Math.Clamp((e.NewSize.Height - 350) * 0.5, 68, 160);
        WorkspaceExplorer?.KeepSelectionVisible();
    }

    private void OnSidebarSectionChanged(object sender, RoutedEventArgs e)
    {
        if (!_layoutReady || _applyingPreferences || (e.Source != OpenDocumentsSection && e.Source != ExplorerSection)) return;
        _preferences.Update(_preferences.Current with
        {
            OpenDocumentsExpanded = OpenDocumentsSection.IsExpanded,
            ExplorerExpanded = ExplorerSection.IsExpanded
        });
    }

    private void FillLanguageMenu(ItemCollection items)
    {
        items.Clear();
        MenuItem automatic = new() { Header = "자동 감지", IsCheckable = true, IsChecked = ActiveDocument?.LanguageOverride is null };
        automatic.Click += (_, _) => ActiveDocument?.SetLanguage(null);
        items.Add(automatic);
        items.Add(new Separator());
        foreach (SyntaxLanguage language in SyntaxCatalog.Languages)
        {
            MenuItem item = new() { Header = language.Label, IsCheckable = true, IsChecked = ActiveDocument?.LanguageOverride == language.Id };
            item.Click += (_, _) => ActiveDocument?.SetLanguage(language.Id);
            items.Add(item);
        }
    }

    private void OnLanguageMenuOpened(object sender, RoutedEventArgs e)
    { if (e.Source == LanguageMenu) FillLanguageMenu(LanguageMenu.Items); }

    private void OnChooseLanguage(object sender, RoutedEventArgs e)
    {
        ContextMenu menu = new() { PlacementTarget = LanguageButton, Placement = PlacementMode.Top };
        FillLanguageMenu(menu.Items);
        LanguageButton.ContextMenu = menu;
        menu.IsOpen = true;
    }

    private void OnFilesDragOver(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
        e.Effects = (e.AllowedEffects & DragDropEffects.Copy) != 0 ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }
    private async void OnFilesDropped(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] paths) return;
        e.Handled = true;
        if ((e.AllowedEffects & DragDropEffects.Copy) == 0) { e.Effects = DragDropEffects.None; return; }
        e.Effects = DragDropEffects.Copy;
        foreach (string directory in paths.Where(Directory.Exists)) await OpenWorkspaceAsync(directory);
        await RunAsync(async () => { foreach (string path in paths.Where(File.Exists)) await OpenFileAsync(path); });
    }
}
