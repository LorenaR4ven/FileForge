namespace FileForge.Desktop.Models;

public enum FileIconKind { Generic, Folder, Image, Document, Spreadsheet, Archive, Video, Audio, Illustrator, Photoshop, InDesign, CorelDraw, Design, Presentation, Code }

public static class FileIconCatalog
{
    // Application-owned vector categories: pure metadata classification; no shell or filesystem calls.
    public static FileIconKind Classify(string extension, Core.Models.EntryType type)
    {
        if (type == Core.Models.EntryType.Directory) return FileIconKind.Folder;
        return extension.TrimStart('.').ToLowerInvariant() switch
        {
            "png" or "jpg" or "jpeg" or "webp" or "tif" or "tiff" or "bmp" or "gif" => FileIconKind.Image,
            "pdf" or "doc" or "docx" or "txt" or "md" or "rtf" => FileIconKind.Document,
            "xls" or "xlsx" or "csv" or "ods" => FileIconKind.Spreadsheet,
            "zip" or "rar" or "7z" or "tar" or "gz" => FileIconKind.Archive,
            "mp4" or "mov" or "avi" or "mkv" or "webm" => FileIconKind.Video,
            "mp3" or "wav" or "flac" or "ogg" or "m4a" => FileIconKind.Audio,
            "ai" => FileIconKind.Illustrator, "psd" => FileIconKind.Photoshop,
            "indd" or "idml" => FileIconKind.InDesign, "cdr" => FileIconKind.CorelDraw,
            "svg" or "eps" => FileIconKind.Design,
            "ppt" or "pptx" or "odp" => FileIconKind.Presentation,
            "js" or "ts" or "json" or "xml" or "html" or "css" or "cs" or "py" => FileIconKind.Code,
            _ => FileIconKind.Generic
        };
    }
}
