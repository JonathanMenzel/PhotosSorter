using System.Collections.Frozen;

namespace PhotosSorter;

/// <summary>
/// The file extensions sorted by default. The other files are left alone (unless --all-files).
/// </summary>
public static class MediaExtensions
{
    public static readonly FrozenSet<string> All = new[]
    {
        // Photos
        ".jpg", ".jpeg", ".jfif", ".png", ".gif", ".bmp", ".tif", ".tiff", ".webp", ".heic", ".heif", ".avif",

        // RAW
        ".dng", ".cr2", ".cr3", ".crw", ".nef", ".nrw", ".arw", ".srf", ".sr2", ".orf", ".rw2", ".raf", ".pef", ".srw", ".x3f",

        // Videos
        ".mp4", ".m4v", ".mov", ".avi", ".mkv", ".webm", ".wmv", ".3gp", ".3g2", ".mts", ".m2ts", ".mpg", ".mpeg",
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    public static bool IsMedia(string path)
    {
        return All.Contains(Path.GetExtension(path));
    }
}
