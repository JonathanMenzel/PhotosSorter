namespace PhotosSorter;

/// <summary>
/// A file to sort, and what happened to it.
/// </summary>
public class Media(string path)
{
    public string Path { get; } = path;
    public DateTime? Date { get; set; }
    public DateSource? DateSource { get; set; }
    public MediaStatus Status { get; set; } = MediaStatus.Pending;
    public string? Destination { get; set; }
    public bool HasBeenRenamed { get; set; }
    public string? Error { get; set; }
}
