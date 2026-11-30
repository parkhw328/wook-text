using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using WookText.App;
using WookText.Core;

namespace WookText.App.SmokeTests;

internal static class DocumentTabChecks
{
    internal static async Task RunAsync(string output)
    {
        string directory = Path.Combine(output, "fixtures", "tabs " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        EditorPreferencesService preferences = new(new PreferencesStore(Path.Combine(directory, "settings.json")));
        List<EditorDocument> prompted = [];
        Func<EditorDocument, MessageBoxResult> choice = _ => MessageBoxResult.No;
        MainWindow window = new(preferences, document => { prompted.Add(document); return choice(document); });
        window.ExternalChangeDialog = _ => AppDialogResult.Primary;
        Program.ShowOffscreen(window);
        await Program.WaitForIdleAsync(window);
        try
        {
            TabControl tabs = (TabControl)window.FindName("DocumentTabs");
            ContextMenu unsaved = OpenMenu(window, window.ActiveTab!);
            foreach (string name in new[] { "파일 위치 열기", "전체 경로 복사", "파일 이름 복사", "파일 다시 불러오기", "다른 탭 닫기", "오른쪽 탭 닫기" })
                Check(!Item(unsaved, name).IsEnabled, "New documents must disable unavailable file and batch actions.");
            Check(Item(unsaved, "파일 열기…").IsEnabled && Item(unsaved, "다른 이름으로 저장…").IsEnabled,
                "Open and Save As must remain available for an unsaved tab.");
            await ClickAsync(window, unsaved, "새 문서");
            Check(window.Documents.Count == 2 && window.ActiveDocument!.Editor.IsKeyboardFocusWithin,
                "New from the tab menu must create and focus a document.");
            await ClickAsync(window, OpenMenu(window, window.ActiveTab!), "모든 탭 닫기");

            List<EditorDocument> documents = [];
            foreach (string name in new[] { "first.txt", "한글, second.txt", "third.txt", "fourth.txt", "fifth.txt" })
            {
                string path = Path.Combine(directory, name);
                await File.WriteAllTextAsync(path, name);
                await window.OpenFileAsync(path);
                documents.Add(window.ActiveTab!);
            }
            EditorDocument first = documents[0], second = documents[1], third = documents[2], fourth = documents[3], fifth = documents[4];
            tabs.SelectedItem = first;
            second.Editor.AppendText(" saved");
            ContextMenu menu = OpenMenu(window, second);
            Check(window.ActiveTab == second, "Right-clicking a background tab must target that document.");
            Check(!ReferenceEquals(menu, OpenMenu(window, first)), "Document menus must not share captured tab actions through the style.");
            tabs.SelectedItem = first;
            await ClickAsync(window, menu, "저장");
            Check(await File.ReadAllTextAsync(second.FilePath!) == second.Editor.Text && !second.IsModified &&
                await File.ReadAllTextAsync(first.FilePath!) == first.Name,
                "A menu action must retain its target even if the selected tab subsequently changes.");
            await VerifyClipboardAsync(window, first, second);

            ProcessStartInfo reveal = WindowsFileLocation.CreateStartInfo(second.FilePath!);
            Check(reveal.UseShellExecute && Path.GetFileName(reveal.FileName) == "explorer.exe" &&
                reveal.Arguments == "/select,\"" + second.FilePath + "\"",
                "Windows Explorer must select the exact file, including spaces, commas and Korean characters.");
            ProcessStartInfo missing = WindowsFileLocation.CreateStartInfo(Path.Combine(directory, "missing.txt"));
            Check(missing.ArgumentList.Single() == directory && missing.Arguments.Length == 0,
                "A missing file must open its existing parent folder.");
            bool missingFolderReported = false;
            try { WindowsFileLocation.CreateStartInfo(Path.Combine(directory, "missing", "file.txt")); }
            catch (DirectoryNotFoundException) { missingFolderReported = true; }
            Check(missingFolderReported, "A missing folder must be reported instead of launching an unrelated location.");

            second.Editor.AppendText(" discard");
            string retained = second.Editor.Text;
            menu = OpenMenu(window, second);
            tabs.SelectedItem = first;
            await ClickAsync(window, menu, "파일 다시 불러오기");
            Check(second.Editor.Text == retained, "Cancelling reload must retain unsaved changes.");
            window.ExternalChangeDialog = _ => AppDialogResult.Secondary;
            await ClickAsync(window, OpenMenu(window, second), "파일 다시 불러오기");
            Check(second.Editor.Text == await File.ReadAllTextAsync(second.FilePath!) && !second.IsModified,
                "Confirmed reload must use the context document's path.");
            window.ExternalChangeDialog = _ => AppDialogResult.Primary;

            foreach (EditorDocument document in new[] { third, fourth, fifth }) document.Editor.AppendText(" unsaved");
            choice = document => document == fourth ? MessageBoxResult.Cancel : MessageBoxResult.No;
            prompted.Clear();
            await ClickAsync(window, OpenMenu(window, second), "오른쪽 탭 닫기");
            Check(prompted.SequenceEqual(new[] { third, fourth }) && window.Documents.SequenceEqual(new[] { first, second, fourth, fifth }),
                "Closing right tabs must stop on Cancel, preserving that tab and all following tabs.");
            Check(await File.ReadAllTextAsync(third.FilePath!) == third.Name, "Discard must not save to disk.");

            // Exercise the real save-conflict dialog through a multi-tab close action.
            second.Editor.AppendText(" conflicting edit");
            await File.WriteAllTextAsync(second.FilePath!, "external change");
            choice = _ => MessageBoxResult.Yes;
            prompted.Clear();
            ContextMenu otherTabs = OpenMenu(window, first);
            await DialogChecks.WithDialogAsync(() => Item(otherTabs, "다른 탭 닫기").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)),
                dialog => ((Button)dialog.FindName("PrimaryButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)));
            await Program.WaitForIdleAsync(window);
            Check(window.Documents.Contains(second) && window.Documents.Contains(fourth) && window.Documents.Contains(fifth) &&
                second.IsModified && await File.ReadAllTextAsync(second.FilePath!) == "external change" && prompted.SequenceEqual(new[] { second }),
                "Save failure must stop the batch and preserve the conflicting buffer and subsequent tabs.");

            choice = _ => MessageBoxResult.No;
            await ClickAsync(window, OpenMenu(window, first), "다른 탭 닫기");
            Check(window.Documents.Count == 1 && window.ActiveTab == first, "Close others must preserve the context tab.");
            first.Editor.AppendText(" final saved");
            choice = _ => MessageBoxResult.Yes;
            await ClickAsync(window, OpenMenu(window, first), "모든 탭 닫기");
            Check(window.Documents.Count == 1 && window.ActiveTab is { FilePath: null, IsModified: false } &&
                await File.ReadAllTextAsync(first.FilePath!) == "first.txt final saved",
                "Close all must save confirmed edits and leave one fresh document.");

            await window.OpenFileAsync(first.FilePath!);
            ContextMenu screenshotMenu = OpenMenu(window, window.ActiveTab!);
            screenshotMenu.PlacementTarget = (TabItem)tabs.ItemContainerGenerator.ContainerFromItem(window.ActiveTab!);
            screenshotMenu.IsOpen = true;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Program.RenderElement(screenshotMenu, Path.Combine(output, "document-tab-menu.png"));
            screenshotMenu.IsOpen = false;
        }
        finally { choice = _ => MessageBoxResult.No; await Program.CloseWindowAsync(window); }
        Console.WriteLine("PASS: document tab context targeting, new/save/reload, path copy, Explorer arguments, batch close cancellation, save conflict and save/discard.");
    }

    private static async Task VerifyClipboardAsync(MainWindow window, EditorDocument first, EditorDocument second)
    {
        IDataObject? previous = Clipboard.GetDataObject();
        string? copied = null;
        try
        {
            foreach (string label in new[] { "전체 경로 복사", "파일 이름 복사" })
            {
                ContextMenu menu = OpenMenu(window, second);
                ((TabControl)window.FindName("DocumentTabs")).SelectedItem = first;
                await ClickAsync(window, menu, label);
                copied = Clipboard.GetText();
                Check(copied == (label == "전체 경로 복사" ? second.FilePath : second.Name), "Path copy must use the context tab.");
            }
        }
        finally
        {
            if (copied is not null && Clipboard.ContainsText() && Clipboard.GetText() == copied)
            {
                if (previous is null) Clipboard.Clear();
                else Clipboard.SetDataObject(previous, true);
            }
        }
    }

    internal static ContextMenu OpenMenu(MainWindow window, EditorDocument document)
    {
        window.UpdateLayout();
        TabControl tabs = (TabControl)window.FindName("DocumentTabs");
        TabItem tab = (TabItem)tabs.ItemContainerGenerator.ContainerFromItem(document);
        tab.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Right)
        { RoutedEvent = UIElement.PreviewMouseRightButtonDownEvent });
        ContextMenuEventArgs args = (ContextMenuEventArgs)Activator.CreateInstance(typeof(ContextMenuEventArgs),
            BindingFlags.Instance | BindingFlags.NonPublic, null, [tab, true], null)!;
        tab.RaiseEvent(args);
        return tab.ContextMenu;
    }

    private static MenuItem Item(ContextMenu menu, string header) => menu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, header));

    private static async Task ClickAsync(MainWindow window, ContextMenu menu, string header)
    {
        MenuItem item = Item(menu, header);
        Check(item.IsEnabled, "The requested menu action must be enabled.");
        item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await Program.WaitForIdleAsync(window);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
    }

    private static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
