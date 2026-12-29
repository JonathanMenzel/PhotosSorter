using System.CommandLine;
using PhotosSorter;

// Exit codes, see docs/cli.md
const int Success = 0;
const int InvalidCommandLine = 1;
const int SomeFilesFailed = 2;
const int Interrupted = 130;

var folderArgument = new Argument<DirectoryInfo>("folder")
{
    Description = "The folder containing the photos and videos to sort.",
};

var outputOption = new Option<DirectoryInfo?>("--output", "-o")
{
    Description = "Where to create the year/month folders. Default: the sorted folder itself.",
    HelpName = "folder",
};

var recursiveOption = new Option<bool>("--recursive", "-r")
{
    Description = "Also sort the files of the sub folders.",
};

var dryRunOption = new Option<bool>("--dry-run", "-n")
{
    Description = "Show what would be done, without moving or copying anything.",
};

var copyOption = new Option<bool>("--copy", "-c")
{
    Description = "Copy the files instead of moving them.",
};

var layoutOption = new Option<string>("--layout", "-l")
{
    Description = "How to name the folders: year (2021), year-month (2021/01) or year-month-day (2021/01/12).",
    DefaultValueFactory = _ => "year-month",
    HelpName = "layout",
};

var allFilesOption = new Option<bool>("--all-files", "-a")
{
    Description = "Sort every file, not only the photos and videos.",
};

var noMetadataOption = new Option<bool>("--no-metadata")
{
    Description = "Do not read the EXIF and video metadata (faster, less reliable).",
};

var noFileDateOption = new Option<bool>("--no-file-date")
{
    Description = "Do not use the modification date of a file: files without another date are left in place.",
};

var removeEmptyFoldersOption = new Option<bool>("--remove-empty-folders")
{
    Description = "After moving the files, remove the sub folders that became empty.",
};

var reportOption = new Option<FileInfo?>("--report")
{
    Description = "Write what happened to every file in a new CSV file.",
    HelpName = "file",
};

var verboseOption = new Option<bool>("--verbose", "-v")
{
    Description = "Show more details, like the date used for each file.",
};

var quietOption = new Option<bool>("--quiet", "-q")
{
    Description = "Only show the errors (and the summary if there are some).",
};

layoutOption.AcceptOnlyFromAmong(StringComparer.OrdinalIgnoreCase, FolderLayouts.Names);

folderArgument.Validators.Add(result =>
{
    var folder = result.GetValueOrDefault<DirectoryInfo>();
    if (folder != null && !folder.Exists)
    {
        result.AddError($"The folder to sort \"{folder.FullName}\" doesn't exist.");
    }
});

outputOption.Validators.Add(result =>
{
    var folder = result.GetValueOrDefault<DirectoryInfo?>();
    if (folder != null && File.Exists(folder.FullName))
    {
        result.AddError($"The output folder \"{folder.FullName}\" is a file.");
    }
});

var rootCommand = new RootCommand("Sorts photos and videos into year/month folders, using the shooting date.")
{
    folderArgument,
    outputOption,
    recursiveOption,
    dryRunOption,
    copyOption,
    layoutOption,
    allFilesOption,
    noMetadataOption,
    noFileDateOption,
    removeEmptyFoldersOption,
    reportOption,
    verboseOption,
    quietOption,
};

rootCommand.Validators.Add(result =>
{
    if (result.GetValue(verboseOption) && result.GetValue(quietOption))
    {
        result.AddError("--verbose and --quiet cannot be used together.");
    }
});

rootCommand.SetAction((parseResult, cancellationToken) => Task.FromResult(Run(parseResult, cancellationToken)));

return await rootCommand.Parse(args).InvokeAsync();

int Run(ParseResult parseResult, CancellationToken cancellationToken)
{
    var reportFile = parseResult.GetValue(reportOption);

    var options = new SortOptions
    {
        SourceFolder = parseResult.GetValue(folderArgument)!.FullName,
        OutputFolder = parseResult.GetValue(outputOption)?.FullName,
        Recursive = parseResult.GetValue(recursiveOption),
        DryRun = parseResult.GetValue(dryRunOption),
        Copy = parseResult.GetValue(copyOption),
        Layout = FolderLayouts.Parse(parseResult.GetValue(layoutOption)!),
        AllFiles = parseResult.GetValue(allFilesOption),
        UseMetadata = !parseResult.GetValue(noMetadataOption),
        UseFileDate = !parseResult.GetValue(noFileDateOption),
        RemoveEmptyFolders = parseResult.GetValue(removeEmptyFoldersOption),
        ReportFile = reportFile?.FullName,
    };

    var verbosity = parseResult.GetValue(quietOption) ? Verbosity.Quiet
        : parseResult.GetValue(verboseOption) ? Verbosity.Verbose
        : Verbosity.Normal;

    // Before the sort: without the report, it could not be undone
    StreamWriter? reportWriter = null;
    try
    {
        reportWriter = reportFile == null ? null : CsvReport.Create(reportFile.FullName);
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
    {
        Console.Error.WriteLine($"Cannot create the report, nothing has been sorted: {ex.Message}");
        return InvalidCommandLine;
    }

    using var report = reportWriter;

    var reporter = new ConsoleReporter(options, verbosity, Console.Out, Console.Error);
    var sorter = new Sorter(options, new MetadataDateReader(), reporter);

    var medias = sorter.Run(cancellationToken);
    var interrupted = medias.Any(x => x.Status == MediaStatus.Pending);

    reporter.Summary(medias, interrupted);

    if (report != null)
    {
        CsvReport.Write(report, medias);
        if (verbosity != Verbosity.Quiet) Console.WriteLine($"Report written to {reportFile!.FullName}");
    }

    if (interrupted) return Interrupted;
    if (medias.Any(x => x.Status == MediaStatus.Failed)) return SomeFilesFailed;
    return Success;
}
