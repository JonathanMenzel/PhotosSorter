namespace PhotosSorter.Tests;

public class ConsoleReporterTests
{
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();

    [Fact]
    public void Shows_what_was_moved_and_why()
    {
        Report(Verbosity.Verbose, Moved());

        Assert.Contains("[100 %] Moving a.jpg to ", _output.ToString());
        Assert.Contains("(renamed, another file has the same name) (2021-01-12, from file name)", _output.ToString());
        Assert.Contains("1 (renamed: 1)", _output.ToString());
    }

    [Fact]
    public void Shows_nothing_in_quiet_mode_when_all_is_well()
    {
        Report(Verbosity.Quiet, Moved());

        Assert.Empty(_output.ToString());
        Assert.Empty(_error.ToString());
    }

    [Fact]
    public void Shows_the_errors_even_in_quiet_mode()
    {
        Report(Verbosity.Quiet, new Media(Path.Combine("photos", "a.jpg")) { Status = MediaStatus.Failed, Error = "locked" });

        Assert.Contains("cannot sort a.jpg: locked", _error.ToString());
        Assert.Contains("Errors:", _output.ToString());
    }

    private static Media Moved()
    {
        return new Media(Path.Combine("photos", "a.jpg"))
        {
            Status = MediaStatus.Moved,
            Destination = Path.Combine("photos", "2021", "01", "a (1).jpg"),
            HasBeenRenamed = true,
            Date = new DateTime(2021, 1, 12),
            DateSource = DateSource.FileName,
        };
    }

    private void Report(Verbosity verbosity, Media media)
    {
        var reporter = new ConsoleReporter(new SortOptions { SourceFolder = "photos" }, verbosity, _output, _error);
        reporter.FilesFound(1);
        reporter.FileProcessed(media, 1, 1);
        reporter.Summary([media], interrupted: false);
    }
}
