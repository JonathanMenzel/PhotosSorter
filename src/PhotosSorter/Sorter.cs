using System.IO.Enumeration;

namespace PhotosSorter;

public class Sorter(SortOptions options, IMetadataDateReader metadataReader, ISortReporter reporter)
{
    // Windows and macOS file systems ignore the case by default
    private static readonly StringComparer PathComparer = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;

    // Destinations used during this run, and the file that goes there.
    // Needed for the dry-run: nothing is written, but two files must not "go" to the same place.
    private readonly Dictionary<string, string> _plannedDestinations = [with(PathComparer)];

    public List<Media> Run(CancellationToken cancellationToken = default)
    {
        var medias = GetFiles();
        reporter.FilesFound(medias.Count);

        for (var i = 0; i < medias.Count; i++)
        {
            // Stop between two files, never in the middle of a move
            if (cancellationToken.IsCancellationRequested) break;

            Sort(medias[i]);
            reporter.FileProcessed(medias[i], i + 1, medias.Count);
        }

        if (options.RemoveEmptyFolders && !options.DryRun)
        {
            RemoveEmptyFolders(medias);
        }

        return medias;
    }

    private List<Media> GetFiles()
    {
        var enumerationOptions = new EnumerationOptions
        {
            RecurseSubdirectories = options.Recursive,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.Hidden | FileAttributes.System,
        };

        // Links are ignored: following them would move files that are outside of the folder
        var files = new FileSystemEnumerable<string>(
            options.SourceFolder,
            (ref entry) => entry.ToSpecifiedFullPath(),
            enumerationOptions)
        {
            ShouldIncludePredicate = (ref entry) => !entry.IsDirectory && !IsLink(ref entry),
            ShouldRecursePredicate = (ref entry) => !IsLink(ref entry),
        };

        var reportFile = options.ReportFile == null ? null : Path.GetFullPath(options.ReportFile);

        // The list is built before moving anything, so the moved files are not found again
        return
        [
            .. files
                .Where(x => options.AllFiles || MediaExtensions.IsMedia(x))
                .Where(x => !PathComparer.Equals(Path.GetFullPath(x), reportFile))
                .Order(StringComparer.Ordinal)
                .Select(x => new Media(x)),
        ];
    }

    private static bool IsLink(ref FileSystemEntry entry)
    {
        // The attribute is not enough: the files of OneDrive have it too, but they are not links
        return entry.Attributes.HasFlag(FileAttributes.ReparsePoint) && entry.ToFileSystemInfo().LinkTarget != null;
    }

    /// <summary>
    /// Removes the sub folders emptied by the sort. The folders that were already empty are left alone.
    /// </summary>
    private void RemoveEmptyFolders(IEnumerable<Media> medias)
    {
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(options.SourceFolder));

        foreach (var media in medias.Where(x => x.Status == MediaStatus.Moved))
        {
            var folder = Path.GetDirectoryName(Path.GetFullPath(media.Path));

            try
            {
                while (folder != null && !PathComparer.Equals(folder, root)
                    && Directory.Exists(folder) && !Directory.EnumerateFileSystemEntries(folder).Any())
                {
                    Directory.Delete(folder);
                    folder = Path.GetDirectoryName(folder);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // The files are sorted, an empty folder left behind is not worth an error
            }
        }
    }

    private void Sort(Media media)
    {
        try
        {
            if (!FindDate(media))
            {
                media.Status = MediaStatus.Undated;
                return;
            }

            var destFolder = Path.Combine(options.TargetFolder, FolderLayouts.GetRelativeFolder(media.Date!.Value, options.Layout));
            var fileName = Path.GetFileName(media.Path);
            var destination = Path.Combine(destFolder, fileName);

            if (PathComparer.Equals(Path.GetFullPath(media.Path), Path.GetFullPath(destination)))
            {
                media.Status = MediaStatus.AlreadySorted;
                media.Destination = destination;
                return;
            }

            // Find a free name, unless the same file is already there
            var counter = 1;
            string? existingFile;
            while ((existingFile = FindExistingFile(destination)) != null)
            {
                if (FileComparer.AreIdentical(media.Path, existingFile))
                {
                    media.Status = MediaStatus.Duplicate;
                    media.Destination = destination;
                    media.HasBeenRenamed = false;
                    return;
                }

                destination = Path.Combine(destFolder, $"{Path.GetFileNameWithoutExtension(fileName)} ({counter}){Path.GetExtension(fileName)}");
                media.HasBeenRenamed = true;
                counter++;
            }

            if (!options.DryRun)
            {
                Directory.CreateDirectory(destFolder);

                if (options.Copy)
                {
                    File.Copy(media.Path, destination, overwrite: false);
                }
                else
                {
                    File.Move(media.Path, destination, overwrite: false);
                }
            }

            _plannedDestinations[destination] = media.Path;
            media.Destination = destination;
            media.Status = options.Copy ? MediaStatus.Copied : MediaStatus.Moved;
        }
        catch (Exception ex)
        {
            // One locked or strange file must not stop the whole sort
            media.Status = MediaStatus.Failed;
            media.Error = ex.Message;
        }
    }

    /// <summary>
    /// Tries the date sources from the most to the least reliable.
    /// </summary>
    private bool FindDate(Media media)
    {
        // First the metadata
        if (options.UseMetadata)
        {
            var metadataDate = metadataReader.ReadDate(media.Path);
            if (metadataDate.HasValue && DateRules.IsPlausibleForPhoto(metadataDate.Value))
            {
                media.Date = metadataDate;
                media.DateSource = DateSource.Metadata;
                return true;
            }
        }

        // Then by name
        if (FileNameDateParser.TryParse(media.Path, out var fileNameDate))
        {
            media.Date = fileNameDate;
            media.DateSource = DateSource.FileName;
            return true;
        }

        // The rest by file date
        if (options.UseFileDate)
        {
            var lastWriteTime = File.GetLastWriteTime(media.Path);
            if (DateRules.IsPlausible(lastWriteTime))
            {
                media.Date = lastWriteTime;
                media.DateSource = DateSource.FileDate;
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Returns the file to compare with if the destination is taken: the file on disk,
    /// or in dry-run the file planned to go there. Null if the destination is free.
    /// </summary>
    private string? FindExistingFile(string destination)
    {
        if (File.Exists(destination)) return destination;

        if (_plannedDestinations.TryGetValue(destination, out var plannedSource)) return plannedSource;

        return null;
    }
}
