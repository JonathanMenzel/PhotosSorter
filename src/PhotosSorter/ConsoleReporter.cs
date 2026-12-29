using System.Globalization;

namespace PhotosSorter;

public class ConsoleReporter(SortOptions options, Verbosity verbosity, TextWriter output, TextWriter error) : ISortReporter
{
    public void FilesFound(int count)
    {
        if (verbosity == Verbosity.Quiet) return;

        if (options.DryRun)
        {
            output.WriteLine("Dry-run: no file will be moved or copied.");
        }

        output.WriteLine($"{count} files found.");
    }

    public void FileProcessed(Media media, int index, int total)
    {
        var percent = 100.0 * index / total;
        var prefix = $"[{percent.ToString("0", CultureInfo.InvariantCulture),3} %]";
        var source = Path.GetRelativePath(options.SourceFolder, media.Path);
        var destination = media.Destination == null ? string.Empty : Path.GetRelativePath(options.TargetFolder, media.Destination);

        switch (media.Status)
        {
            case MediaStatus.Failed:
                // Always shown, even in quiet mode
                error.WriteLine($"{prefix} Error: cannot sort {source}: {media.Error}");
                break;

            case MediaStatus.Moved:
            case MediaStatus.Copied:
                if (verbosity == Verbosity.Quiet) break;

                var verb = (media.Status, options.DryRun) switch
                {
                    (MediaStatus.Copied, true) => "Would copy",
                    (MediaStatus.Copied, false) => "Copying",
                    (_, true) => "Would move",
                    _ => "Moving",
                };
                var renamed = media.HasBeenRenamed ? " (renamed, another file has the same name)" : string.Empty;
                output.WriteLine($"{prefix} {verb} {source} to {destination}{renamed}{DateDetails(media)}");
                break;

            case MediaStatus.Duplicate:
                if (verbosity == Verbosity.Quiet) break;
                output.WriteLine($"{prefix} {destination} already exists with the same content, skipping {source}...");
                break;

            case MediaStatus.Undated:
                if (verbosity == Verbosity.Quiet) break;
                output.WriteLine($"{prefix} No date found for {source}, left in place.");
                break;

            case MediaStatus.AlreadySorted:
                if (verbosity != Verbosity.Verbose) break;
                output.WriteLine($"{prefix} {source} is already sorted.");
                break;
        }
    }

    public void Summary(IReadOnlyList<Media> medias, bool interrupted)
    {
        int Count(MediaStatus status) => medias.Count(x => x.Status == status);

        var failed = Count(MediaStatus.Failed);

        // In quiet mode, the summary is only useful if something went wrong
        if (verbosity == Verbosity.Quiet && failed == 0) return;

        output.WriteLine();

        if (interrupted)
        {
            output.WriteLine($"Interrupted: {Count(MediaStatus.Pending)} files were not processed.");
        }

        var sortedLabel = (options.Copy, options.DryRun) switch
        {
            (true, true) => "Would be copied",
            (true, false) => "Copied",
            (false, true) => "Would be moved",
            _ => "Moved",
        };
        var renamedCount = medias.Count(x => x.HasBeenRenamed && x.Status is MediaStatus.Moved or MediaStatus.Copied);

        output.WriteLine($"{sortedLabel + ":",-25} {Count(MediaStatus.Moved) + Count(MediaStatus.Copied)} (renamed: {renamedCount})");
        output.WriteLine($"{"Already sorted:",-25} {Count(MediaStatus.AlreadySorted)}");
        output.WriteLine($"{"Duplicates skipped:",-25} {Count(MediaStatus.Duplicate)}");
        output.WriteLine($"{"Left in place (no date):",-25} {Count(MediaStatus.Undated)}");
        output.WriteLine($"{"Errors:",-25} {failed}");
    }

    private string DateDetails(Media media)
    {
        if (verbosity != Verbosity.Verbose || media.Date == null) return string.Empty;

        var source = media.DateSource switch
        {
            DateSource.Metadata => "metadata",
            DateSource.FileName => "file name",
            _ => "file date",
        };

        return $" ({media.Date.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}, from {source})";
    }
}
