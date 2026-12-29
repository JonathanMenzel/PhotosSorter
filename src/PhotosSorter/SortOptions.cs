namespace PhotosSorter;

public class SortOptions
{
    /// <summary>The folder containing the files to sort.</summary>
    public required string SourceFolder { get; init; }

    /// <summary>Where the year/month folders are created. The source folder if null.</summary>
    public string? OutputFolder { get; init; }

    /// <summary>Also sort the files of the sub folders.</summary>
    public bool Recursive { get; init; }

    /// <summary>Only show what would be done, without touching any file.</summary>
    public bool DryRun { get; init; }

    /// <summary>Copy the files instead of moving them.</summary>
    public bool Copy { get; init; }

    /// <summary>After moving files, remove the sub folders that became empty.</summary>
    public bool RemoveEmptyFolders { get; init; }

    /// <summary>The report being written, that must not be sorted. Null if there is none.</summary>
    public string? ReportFile { get; init; }

    /// <summary>Sort every file, not only the photos and videos.</summary>
    public bool AllFiles { get; init; }

    /// <summary>Read the EXIF and video metadata.</summary>
    public bool UseMetadata { get; init; } = true;

    /// <summary>Use the modification date of the file when no other date is found.</summary>
    public bool UseFileDate { get; init; } = true;

    public FolderLayout Layout { get; init; } = FolderLayout.YearMonth;

    public string TargetFolder => OutputFolder ?? SourceFolder;
}
