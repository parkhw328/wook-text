using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using ICSharpCode.AvalonEdit;
using ICSharpCode.AvalonEdit.Document;
using WookText.Core;

namespace WookText.App;

public partial class MainWindow
{
    private readonly SearchMatchRenderer _searchHighlight = new();
    private TextEditor? _searchEditor;
    private SearchLinkedEditor? _linkedEditor;
    private CancellationTokenSource? _searchCancellation;
    private CancellationTokenSource? _searchNavigationCancellation;
    private SearchRequest? _searchResultRequest;
    private TextSearchMatches? _searchResult;
    private bool _searchPending;
    private bool _selectingSearchResult;
    private string? _searchError;
    public Task SearchCompletion { get; private set; } = Task.CompletedTask;
    public Task SearchNavigationCompletion { get; private set; } = Task.CompletedTask;

    private sealed record SearchRequest(EditorDocument Document, TextDocument Buffer,
        ITextSourceVersion Version, string Query, bool MatchCase);

    private SearchRequest CaptureSearchRequest(EditorDocument document) =>
        new(document, document.Editor.Document, document.Editor.Document.Version, FindBox.Text, MatchCase.IsChecked == true);

    private static Action<int, char[], int, int> CaptureSearchText(TextDocument buffer)
    {
        ITextSource snapshot = buffer.CreateSnapshot();
        // TextDocument snapshots use a shared immutable rope. Copy directly into the worker's
        // reusable buffer instead of allocating a string (and its intermediate array) per chunk.
        if (snapshot is RopeTextSource source) return source.GetRope().CopyTo;
        return (offset, target, targetOffset, count) =>
        {
            using var reader = snapshot.CreateReader(offset, count);
            if (reader.ReadBlock(target, targetOffset, count) != count)
                throw new System.IO.EndOfStreamException("검색할 문서의 길이가 일치하지 않습니다.");
        };
    }

    private bool IsCurrentSearch(SearchRequest request) => !_closed && ActiveDocument == request.Document
        && request.Document.Editor.Document == request.Buffer && request.Buffer.Version.CompareAge(request.Version) == 0
        && FindBox.Text == request.Query && (MatchCase.IsChecked == true) == request.MatchCase;

    private bool HasCompleteSearch => _searchResult is { IsComplete: true }
        && _searchResultRequest is { } request && IsCurrentSearch(request);

    private void CancelSearchNavigation() => _searchNavigationCancellation?.Cancel();

    private void CancelSearch()
    {
        _searchCancellation?.Cancel();
        CancelSearchNavigation();
    }

    private void ShowSearch(bool replace)
    {
        EndLinkedEditing();
        SearchPanel.Visibility = Visibility.Visible;
        ReplacePanel.Visibility = replace ? Visibility.Visible : Visibility.Collapsed;
        if (ActiveDocument?.Editor is { SelectionLength: > 0 and <= 4096 } selection && selection.SelectedText is { } selected && !selected.Contains('\n')) FindBox.Text = selected;
        RefreshSearch();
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
        if (ActiveDocument is not { IsLargeFile: false } document || !HasCompleteSearch || _searchResult!.Offsets.Count == 0)
        {
            EndLinkedEditing();
            return;
        }
        SearchEditSession session = SearchEditSession.FromMatches(_searchResult.Offsets, FindBox.Text.Length);
        _linkedEditor = new SearchLinkedEditor(document.Editor, session);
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
        CancelSearch();
        if (ActiveDocument?.IsLargeFile == true && _linkedEditor is not null) EndLinkedEditing();
        _searchResult = null;
        _searchResultRequest = null;
        _searchPending = false;
        _searchError = null;
        TextEditor? editor = SearchPanel.Visibility == Visibility.Visible ? ActiveDocument?.Editor : null;
        if (_searchEditor != editor)
        {
            _searchEditor?.TextArea.TextView.BackgroundRenderers.Remove(_searchHighlight);
            _searchEditor?.TextArea.TextView.InvalidateLayer(_searchHighlight.Layer);
            _searchEditor = editor;
            editor?.TextArea.TextView.BackgroundRenderers.Add(_searchHighlight);
        }
        _searchHighlight.MatchLength = _linkedEditor?.Session.MatchLength ?? FindBox.Text.Length;
        _searchHighlight.Offsets = _linkedEditor?.Session.Offsets.ToList() ?? [];
        editor?.TextArea.TextView.InvalidateLayer(_searchHighlight.Layer);
        SearchCompletion = Task.CompletedTask;
        if (_linkedEditor is null && editor is not null && ActiveDocument is { IsLargeFile: false } document && FindBox.Text.Length > 0)
        {
            CancellationTokenSource cancellation = new();
            _searchCancellation = cancellation;
            _searchPending = true;
            SearchCompletion = RefreshSearchAsync(CaptureSearchRequest(document), cancellation);
        }
        UpdateSearchSummary();
    }

    private async Task RefreshSearchAsync(SearchRequest request, CancellationTokenSource cancellation)
    {
        using (cancellation)
        {
            try
            {
                // Coalesce typing before taking a cheap immutable rope snapshot. Never flatten Editor.Text here.
                await Task.Delay(150, cancellation.Token);
                if (!IsCurrentSearch(request)) return;
                int length = request.Buffer.TextLength;
                var copyText = CaptureSearchText(request.Buffer);
                TextSearchMatches result = await Task.Run(() => ChunkedTextSearch.FindAll(length,
                    copyText, request.Query, request.MatchCase, cancellation.Token), cancellation.Token);
                if (cancellation.IsCancellationRequested || !IsCurrentSearch(request)) return;
                _searchResult = result;
                _searchResultRequest = request;
                // A partial list must never look like a complete set of editable targets.
                _searchHighlight.Offsets = result.IsComplete ? result.Offsets : [];
                _searchEditor?.TextArea.TextView.InvalidateLayer(_searchHighlight.Layer);
            }
            catch (OperationCanceledException) { }
            catch (ArgumentException ex)
            {
                if (!cancellation.IsCancellationRequested && IsCurrentSearch(request)) _searchError = ex.Message;
            }
            finally
            {
                if (_searchCancellation == cancellation)
                {
                    _searchCancellation = null;
                    _searchPending = false;
                    if (!_closed) UpdateSearchSummary();
                }
            }
        }
    }

    private void UpdateSearchSummary()
    {
        if (SearchSummary is null) return;
        bool ready = HasCompleteSearch && _searchResult!.Offsets.Count > 0;
        EditAllMatches.IsEnabled = _linkedEditor is not null || ready;
        ReplaceAllButton.IsEnabled = _linkedEditor is null && ready;
        if (_linkedEditor is not null)
            SearchSummary.Text = $"{_linkedEditor.Session.Offsets.Count:N0}개 동시 편집 · Esc로 해제";
        else if (FindBox.Text.Length == 0)
            SearchSummary.Text = "찾을 내용을 입력하세요.";
        else if (_searchError is not null)
            SearchSummary.Text = _searchError;
        else if (ActiveDocument?.IsLargeFile == true)
            SearchSummary.Text = "대용량 · Enter/F3로 다음 찾기 · Shift+F3로 이전 찾기";
        else if (_searchPending)
            SearchSummary.Text = "찾는 중… · Enter/F3로 바로 이동";
        else if (_searchResult is { IsComplete: false })
            SearchSummary.Text = "10,000개 초과 · 전체 강조/일괄 편집 중지 · Enter/F3로 찾기";
        else
        {
            int count = _searchHighlight.Offsets.Count;
            int current = ActiveDocument?.Editor is { } editor && editor.SelectionLength == FindBox.Text.Length
                ? _searchHighlight.Offsets.BinarySearch(editor.SelectionStart) : -1;
            SearchSummary.Text = count == 0 ? "일치하는 내용이 없습니다."
                : current >= 0 ? $"현재 문서 · {current + 1:N0} / {count:N0}개 일치" : $"현재 문서 · {count:N0}개 일치";
        }
    }

    private void FindNext(bool previous = false)
    {
        CancelSearchNavigation();
        if (ActiveDocument is not { } document || FindBox.Text.Length == 0) return;
        TextEditor editor = document.Editor;
        IReadOnlyList<int>? offsets = _linkedEditor?.Session.Offsets ?? (HasCompleteSearch ? _searchResult!.Offsets : null);
        int start = previous ? editor.SelectionStart : editor.SelectionStart + editor.SelectionLength;
        if (offsets is not null)
        {
            int index = ChunkedTextSearch.FindNextIndex(offsets, start, previous);
            if (index < 0) { Status.Text = "일치하는 내용이 없습니다."; return; }
            SelectSearchResult(editor, offsets[index], _linkedEditor?.Session.MatchLength ?? FindBox.Text.Length);
            Status.Text = $"{index + 1:N0} / {offsets.Count:N0}개 일치";
            SearchNavigationCompletion = Task.CompletedTask;
            return;
        }
        CancellationTokenSource cancellation = new();
        _searchNavigationCancellation = cancellation;
        SearchNavigationCompletion = FindInSnapshotAsync(CaptureSearchRequest(document), start, previous, cancellation);
    }

    private async Task FindInSnapshotAsync(SearchRequest request, int start, bool previous, CancellationTokenSource cancellation)
    {
        using (cancellation)
        {
            try
            {
                int length = request.Buffer.TextLength;
                var copyText = CaptureSearchText(request.Buffer);
                Status.Text = "문서에서 찾는 중…";
                int found = await Task.Run(() => ChunkedTextSearch.Find(length, copyText,
                    request.Query, start, previous, request.MatchCase, cancellation.Token), cancellation.Token);
                if (cancellation.IsCancellationRequested || !IsCurrentSearch(request)) return;
                if (found < 0) { Status.Text = "일치하는 내용이 없습니다."; return; }
                SelectSearchResult(request.Document.Editor, found, request.Query.Length);
                Status.Text = "일치하는 내용을 선택했습니다.";
            }
            catch (OperationCanceledException) { }
            catch (ArgumentException ex)
            {
                if (!cancellation.IsCancellationRequested && IsCurrentSearch(request)) Status.Text = ex.Message;
            }
            finally
            {
                if (_searchNavigationCancellation == cancellation) _searchNavigationCancellation = null;
            }
        }
    }

    private void SelectSearchResult(TextEditor editor, int offset, int length)
    {
        _selectingSearchResult = true;
        try
        {
            ActiveDocument?.CancelPendingScroll();
            editor.Select(offset, length);
            TextLocation location = editor.Document.GetLocation(offset);
            editor.ScrollTo(location.Line, location.Column);
            UpdateSearchSummary();
        }
        finally { _selectingSearchResult = false; }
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
        if (ActiveDocument is not { IsLargeFile: false } document || _linkedEditor is not null || !HasCompleteSearch) return;
        List<int> offsets = _searchResult!.Offsets;
        string query = FindBox.Text;
        string replacement = ReplaceBox.Text;
        using (document.Editor.Document.RunUpdate())
            for (int i = offsets.Count - 1; i >= 0; i--) document.Editor.Document.Replace(offsets[i], query.Length, replacement);
        Status.Text = $"{offsets.Count:N0}개 항목을 바꿨습니다. Ctrl+Z로 취소할 수 있습니다.";
    }
}
