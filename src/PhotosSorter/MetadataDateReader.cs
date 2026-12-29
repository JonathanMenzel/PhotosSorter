using MetadataExtractor;
using MetadataExtractor.Formats.Exif;
using MetadataExtractor.Formats.QuickTime;
using MetadataDirectory = MetadataExtractor.Directory;

namespace PhotosSorter;

/// <summary>
/// Reads the date from the EXIF of photos and the header of videos (MP4, MOV, 3GP...).
/// </summary>
public class MetadataDateReader : IMetadataDateReader
{
    public DateTime? ReadDate(string path)
    {
        IReadOnlyList<MetadataDirectory> directories;

        try
        {
            directories = ImageMetadataReader.ReadMetadata(path);
        }
        catch (Exception)
        {
            // Unknown format or broken file: it must not stop the sort, other sources will be used
            return null;
        }

        // Photos: the shooting date first, then the less reliable ones
        var subIfd = directories.OfType<ExifSubIfdDirectory>().FirstOrDefault();
        if (TryGetDate(subIfd, ExifDirectoryBase.TagDateTimeOriginal, out var date)) return date;
        if (TryGetDate(subIfd, ExifDirectoryBase.TagDateTimeDigitized, out date)) return date;

        var ifd0 = directories.OfType<ExifIfd0Directory>().FirstOrDefault();
        if (TryGetDate(ifd0, ExifDirectoryBase.TagDateTime, out date)) return date;

        // Videos: the creation date is stored in UTC
        var movieHeader = directories.OfType<QuickTimeMovieHeaderDirectory>().FirstOrDefault();
        if (TryGetDate(movieHeader, QuickTimeMovieHeaderDirectory.TagCreated, out date))
        {
            return DateTime.SpecifyKind(date, DateTimeKind.Utc).ToLocalTime();
        }

        return null;
    }

    private static bool TryGetDate(MetadataDirectory? directory, int tag, out DateTime date)
    {
        date = default;

        if (directory == null) return false;

        try
        {
            return directory.TryGetDateTime(tag, out date) && DateRules.IsPlausible(date);
        }
        catch (Exception)
        {
            // Some cameras write strange values
            return false;
        }
    }
}
