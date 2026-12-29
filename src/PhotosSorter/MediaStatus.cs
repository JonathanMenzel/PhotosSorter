namespace PhotosSorter;

public enum MediaStatus
{
    /// <summary>Not processed (the sort has been interrupted).</summary>
    Pending,

    Moved,
    Copied,

    /// <summary>The file was already in the right folder.</summary>
    AlreadySorted,

    /// <summary>The same file already exists in the destination folder, nothing done.</summary>
    Duplicate,

    /// <summary>No date found, the file was left in place.</summary>
    Undated,

    Failed,
}
