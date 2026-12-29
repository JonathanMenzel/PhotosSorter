using System.CommandLine;
using PhotosSorter;

// Exit codes, see docs/cli.md
const int Success = 0;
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

var reportOption = new Option<FileInfo?>("--report")
{
    Description = "Write what happened to every file in a CSV file.",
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

layoutOption.AcceptOnlyFromAmong(FolderLayouts.Names);

folderArgument.Validators.Add(result =>
{
    var folder = result.GetValueOrDefault<DirectoryInfo>();
    if (folder != null && !folder.Exists)
    {
        result.AddError($"The folder to sort \"{folder.FullName}\" doesn't exist.");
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
    };

    var verbosity = parseResult.GetValue(quietOption) ? Verbosity.Quiet
        : parseResult.GetValue(verboseOption) ? Verbosity.Verbose
        : Verbosity.Normal;

    var reporter = new ConsoleReporter(options, verbosity, Console.Out, Console.Error);
    var sorter = new Sorter(options, new MetadataDateReader(), reporter);

    var medias = sorter.Run(cancellationToken);
    var interrupted = cancellationToken.IsCancellationRequested;

    reporter.Summary(medias, interrupted);

    var reportFile = parseResult.GetValue(reportOption);
    if (reportFile != null)
    {
        CsvReport.Write(reportFile.FullName, medias);
        Console.WriteLine($"Report written to {reportFile.FullName}");
    }

    if (interrupted) return Interrupted;
    if (medias.Any(x => x.Status == MediaStatus.Failed)) return SomeFilesFailed;
    return Success;
}
