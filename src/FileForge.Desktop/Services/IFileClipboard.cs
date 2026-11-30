using System.Collections.Specialized;
using System.IO;
using System.Windows;

namespace FileForge.Desktop.Services;

public interface IFileClipboard
{
    Task<IReadOnlyList<string>> ValidateAsync(IEnumerable<string> paths);
    void SetFiles(IReadOnlyList<string> paths);
}
public sealed class WindowsFileClipboard : IFileClipboard
{
    public Task<IReadOnlyList<string>> ValidateAsync(IEnumerable<string> paths)
    {
        var snapshot = paths.ToArray();
        return Task.Run<IReadOnlyList<string>>(() =>
        {
            var unique = snapshot.Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            foreach (var path in unique) _ = File.GetAttributes(path); // metadata only, no document reads
            return Array.AsReadOnly(unique);
        });
    }
    public void SetFiles(IReadOnlyList<string> paths)
    {
        if (paths.Count == 0) throw new InvalidOperationException("Select at least one existing file or folder.");
        var files = new StringCollection(); files.AddRange(paths.ToArray());
        var data = new DataObject(); data.SetFileDropList(files);
        data.SetData("Preferred DropEffect", new MemoryStream(BitConverter.GetBytes(1))); // DROPEFFECT_COPY, never Cut
        Clipboard.SetDataObject(data, true);
    }
}