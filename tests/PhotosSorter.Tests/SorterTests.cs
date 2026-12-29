namespace PhotosSorter.Tests;

/// <summary>
/// Sorts real files in a temporary folder. The metadata are faked.
/// </summary>
public sealed class SorterTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "PhotosSorterTests", Guid.NewGuid().ToString("N"));
    private readonly FakeMetadataReader _metadataReader = new();

    public SorterTests()
    {
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void Moves_by_file_name()
    {
        CreateFile("IMG_20210112_143000.jpg");

        var media = Sort().Single();

        Assert.Equal(MediaStatus.Moved, media.Status);
        Assert.Equal(DateSource.FileName, media.DateSource);
        Assert.True(File.Exists(InRoot("2021", "01", "IMG_20210112_143000.jpg")));
        Assert.False(File.Exists(InRoot("IMG_20210112_143000.jpg")));
    }

    [Fact]
    public void Prefers_the_metadata_to_the_file_name()
    {
        var path = CreateFile("IMG_20210112_143000.jpg");
        _metadataReader.Dates[path] = new DateTime(2019, 7, 14);

        var media = Sort().Single();

        Assert.Equal(DateSource.Metadata, media.DateSource);
        Assert.True(File.Exists(InRoot("2019", "07", "IMG_20210112_143000.jpg")));
    }

    [Fact]
    public void Ignores_implausible_metadata()
    {
        var path = CreateFile("IMG_20210112_143000.jpg");
        _metadataReader.Dates[path] = new DateTime(1904, 1, 1);

        var media = Sort().Single();

        Assert.Equal(DateSource.FileName, media.DateSource);
    }

    [Fact]
    public void Falls_back_to_the_file_date()
    {
        var path = CreateFile("holiday.jpg");
        File.SetLastWriteTime(path, new DateTime(2017, 3, 4));

        var media = Sort().Single();

        Assert.Equal(DateSource.FileDate, media.DateSource);
        Assert.True(File.Exists(InRoot("2017", "03", "holiday.jpg")));
    }

    [Fact]
    public void Leaves_undated_files_in_place_without_the_file_date()
    {
        CreateFile("holiday.jpg");

        var media = Sort(new SortOptions { SourceFolder = _root, UseFileDate = false }).Single();

        Assert.Equal(MediaStatus.Undated, media.Status);
        Assert.True(File.Exists(InRoot("holiday.jpg")));
    }

    [Fact]
    public void Changes_nothing_in_dry_run()
    {
        CreateFile("IMG_20210112_143000.jpg");

        var media = Sort(new SortOptions { SourceFolder = _root, DryRun = true }).Single();

        Assert.Equal(MediaStatus.Moved, media.Status);
        Assert.True(File.Exists(InRoot("IMG_20210112_143000.jpg")));
        Assert.False(Directory.Exists(InRoot("2021")));
    }

    [Fact]
    public void Copies_into_another_folder()
    {
        CreateFile("IMG_20210112_143000.jpg");
        var output = InRoot("sorted");

        var media = Sort(new SortOptions { SourceFolder = _root, OutputFolder = output, Copy = true }).Single();

        Assert.Equal(MediaStatus.Copied, media.Status);
        Assert.True(File.Exists(InRoot("IMG_20210112_143000.jpg")));
        Assert.True(File.Exists(Path.Combine(output, "2021", "01", "IMG_20210112_143000.jpg")));
    }

    [Fact]
    public void Uses_the_chosen_layout()
    {
        CreateFile("IMG_20210112_143000.jpg");

        Sort(new SortOptions { SourceFolder = _root, Layout = FolderLayout.YearMonthDay });

        Assert.True(File.Exists(InRoot("2021", "01", "12", "IMG_20210112_143000.jpg")));
    }

    [Fact]
    public void Skips_an_identical_file_already_sorted()
    {
        CreateFile("IMG_20210112_143000.jpg", "same");
        CreateFile(Path.Combine("2021", "01", "IMG_20210112_143000.jpg"), "same");

        var media = Sort().Single();

        Assert.Equal(MediaStatus.Duplicate, media.Status);
        Assert.True(File.Exists(InRoot("IMG_20210112_143000.jpg")));
    }

    [Fact]
    public void Renames_a_different_file_with_the_same_name()
    {
        CreateFile("IMG_20210112_143000.jpg", "new");
        CreateFile(Path.Combine("2021", "01", "IMG_20210112_143000.jpg"), "old");
        CreateFile(Path.Combine("2021", "01", "IMG_20210112_143000 (1).jpg"), "older");

        var media = Sort().Single();

        Assert.Equal(MediaStatus.Moved, media.Status);
        Assert.True(media.HasBeenRenamed);
        Assert.Equal("new", File.ReadAllText(InRoot("2021", "01", "IMG_20210112_143000 (2).jpg")));
        Assert.Equal("old", File.ReadAllText(InRoot("2021", "01", "IMG_20210112_143000.jpg")));
    }

    [Fact]
    public void Plans_name_conflicts_in_dry_run_too()
    {
        CreateFile("IMG_20210112_143000.jpg", "first");
        CreateFile(Path.Combine("sub", "IMG_20210112_143000.jpg"), "second");
        CreateFile(Path.Combine("other", "IMG_20210112_143000.jpg"), "first");

        var medias = Sort(new SortOptions { SourceFolder = _root, Recursive = true, DryRun = true });

        var bySource = medias.ToDictionary(x => Path.GetRelativePath(_root, x.Path));
        Assert.Equal(MediaStatus.Moved, bySource["IMG_20210112_143000.jpg"].Status);
        Assert.Equal(MediaStatus.Duplicate, bySource[Path.Combine("other", "IMG_20210112_143000.jpg")].Status);
        Assert.True(bySource[Path.Combine("sub", "IMG_20210112_143000.jpg")].HasBeenRenamed);
    }

    [Fact]
    public void Recognizes_already_sorted_files()
    {
        CreateFile(Path.Combine("2021", "01", "IMG_20210112_143000.jpg"));

        var media = Sort(new SortOptions { SourceFolder = _root, Recursive = true }).Single();

        Assert.Equal(MediaStatus.AlreadySorted, media.Status);
    }

    [Fact]
    public void Ignores_the_sub_folders_unless_recursive()
    {
        CreateFile(Path.Combine("sub", "IMG_20210112_143000.jpg"));

        Assert.Empty(Sort());
        Assert.Single(Sort(new SortOptions { SourceFolder = _root, Recursive = true }));
    }

    [Fact]
    public void Only_sorts_photos_and_videos_by_default()
    {
        CreateFile("IMG_20210112_143000.jpg");
        CreateFile("notes_20210112.txt");

        Assert.Single(Sort(new SortOptions { SourceFolder = _root, DryRun = true }));
        Assert.Equal(2, Sort(new SortOptions { SourceFolder = _root, DryRun = true, AllFiles = true }).Count);
    }

    [Fact]
    public void Stops_when_cancelled()
    {
        CreateFile("IMG_20210112_143000.jpg");

        var media = new Sorter(new SortOptions { SourceFolder = _root }, _metadataReader, new NullReporter())
            .Run(new CancellationToken(canceled: true))
            .Single();

        Assert.Equal(MediaStatus.Pending, media.Status);
        Assert.True(File.Exists(InRoot("IMG_20210112_143000.jpg")));
    }

    [Fact]
    public void Does_not_follow_the_links()
    {
        CreateFile(Path.Combine("outside", "IMG_20210112_143000.jpg"));
        Directory.CreateDirectory(InRoot("photos"));
        CreateFolderLink(InRoot("photos", "link"), InRoot("outside"));

        Assert.Empty(Sort(new SortOptions { SourceFolder = InRoot("photos"), Recursive = true }));
        Assert.True(File.Exists(InRoot("outside", "IMG_20210112_143000.jpg")));
    }

    [Fact]
    public void Removes_only_the_folders_it_emptied()
    {
        CreateFile(Path.Combine("a", "b", "IMG_20210112_143000.jpg"));
        CreateFile(Path.Combine("c", "IMG_20210113_143000.jpg"));
        CreateFile(Path.Combine("c", "notes.txt"));
        Directory.CreateDirectory(InRoot("empty"));

        Sort(new SortOptions { SourceFolder = _root, Recursive = true, RemoveEmptyFolders = true });

        Assert.Equal(["2021", "c", "empty"], Directory.GetDirectories(_root).Select(Path.GetFileName).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Keeps_the_empty_folders_by_default()
    {
        CreateFile(Path.Combine("a", "IMG_20210112_143000.jpg"));

        Sort(new SortOptions { SourceFolder = _root, Recursive = true });

        Assert.True(Directory.Exists(InRoot("a")));
    }

    [Fact]
    public void Sorts_an_old_scanned_photo_by_its_metadata()
    {
        var path = CreateFile("scan.jpg");
        _metadataReader.Dates[path] = new DateTime(1965, 8, 20);

        Sort();

        Assert.True(File.Exists(InRoot("1965", "08", "scan.jpg")));
    }

    private static void CreateFolderLink(string link, string target)
    {
        if (!OperatingSystem.IsWindows())
        {
            Directory.CreateSymbolicLink(link, target);
            return;
        }

        // Unlike a symbolic link, a junction does not need any privilege
        using var process = System.Diagnostics.Process.Start("cmd", ["/c", "mklink", "/J", link, target]);
        process.WaitForExit();
        Assert.Equal(0, process.ExitCode);
    }

    private List<Media> Sort(SortOptions? options = null)
    {
        options ??= new SortOptions { SourceFolder = _root };
        return new Sorter(options, _metadataReader, new NullReporter()).Run();
    }

    private string CreateFile(string relativePath, string content = "content")
    {
        var path = InRoot(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        return path;
    }

    private string InRoot(params string[] parts)
    {
        return Path.Combine([_root, .. parts]);
    }
}
