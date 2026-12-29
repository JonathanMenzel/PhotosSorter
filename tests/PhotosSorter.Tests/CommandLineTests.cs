using System.Diagnostics;

namespace PhotosSorter.Tests;

/// <summary>
/// Runs the real program.
/// </summary>
public sealed class CommandLineTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();
    private readonly string _photo;

    public CommandLineTests()
    {
        _photo = _folder.Create("IMG_20210112_143000.jpg", [1]);
    }

    public void Dispose()
    {
        _folder.Dispose();
    }

    [Fact]
    public void Sorts_and_writes_the_report()
    {
        var report = _folder.PathOf("report.csv");

        var (exitCode, output, _) = Run(_folder.Root, "--report", report);

        Assert.Equal(0, exitCode);
        Assert.Contains("Report written to", output);
        Assert.True(File.Exists(_folder.PathOf("2021", "01", "IMG_20210112_143000.jpg")));
        Assert.Equal(2, File.ReadAllLines(report).Length);
    }

    [Fact]
    public void Sorts_nothing_if_the_report_cannot_be_created()
    {
        var (exitCode, _, error) = Run(_folder.Root, "--report", _folder.PathOf("missing", "report.csv"));

        Assert.Equal(1, exitCode);
        Assert.StartsWith("Cannot create the report", error);
        Assert.True(File.Exists(_photo));
    }

    [Fact]
    public void Does_not_overwrite_an_existing_file_with_the_report()
    {
        var (exitCode, _, _) = Run(_folder.Root, "--dry-run", "--report", _photo);

        Assert.Equal(1, exitCode);
        Assert.Equal([1], File.ReadAllBytes(_photo));
    }

    [Fact]
    public void Does_not_sort_its_own_report()
    {
        var report = _folder.PathOf("report.csv");

        var (exitCode, _, _) = Run(_folder.Root, "--all-files", "--report", report);

        Assert.Equal(0, exitCode);
        Assert.Equal(2, File.ReadAllLines(report).Length);
    }

    [Fact]
    public void Accepts_the_layout_in_any_case()
    {
        Assert.Equal(0, Run(_folder.Root, "--layout", "YEAR").ExitCode);
        Assert.True(File.Exists(_folder.PathOf("2021", "IMG_20210112_143000.jpg")));
    }

    [Fact]
    public void Shows_nothing_in_quiet_mode()
    {
        var (exitCode, output, error) = Run(_folder.Root, "--quiet", "--report", _folder.PathOf("report.csv"));

        Assert.Equal((0, string.Empty, string.Empty), (exitCode, output, error));
    }

    [Fact]
    public void Rejects_an_invalid_command_line()
    {
        Assert.Equal(1, Run(_folder.PathOf("missing")).ExitCode);
        Assert.Equal(1, Run(_folder.Root, "--layout", "week").ExitCode);
        Assert.Equal(1, Run(_folder.Root, "--output", _photo).ExitCode);
        Assert.Equal(1, Run(_folder.Root, "--quiet", "--verbose").ExitCode);
        Assert.True(File.Exists(_photo));
    }

    private static (int ExitCode, string Output, string Error) Run(params string[] arguments)
    {
        var startInfo = new ProcessStartInfo("dotnet", [typeof(Sorter).Assembly.Location, .. arguments])
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        using var process = Process.Start(startInfo)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        process.WaitForExit();

        return (process.ExitCode, output.Result, error.Result);
    }
}
