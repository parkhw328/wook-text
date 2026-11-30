using System.Diagnostics;
using System.IO;

namespace WookText.App;

public static class WindowsFileLocation
{
    public static ProcessStartInfo CreateStartInfo(string path)
    {
        string fullPath = Path.GetFullPath(path);
        string? directory = Path.GetDirectoryName(fullPath);
        if (directory is null || !Directory.Exists(directory))
            throw new DirectoryNotFoundException("파일이 있던 폴더를 찾을 수 없습니다. 이동하거나 삭제했는지 확인해 주세요.");
        ProcessStartInfo start = new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"))
        { UseShellExecute = true };
        if (File.Exists(fullPath)) start.Arguments = "/select,\"" + fullPath + "\"";
        else start.ArgumentList.Add(directory);
        return start;
    }
}
