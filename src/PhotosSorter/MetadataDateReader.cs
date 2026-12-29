using System.Globalization;
using MetadataExtractor;
using MetadataExtractor.Formats.Avi;
using MetadataExtractor.Formats.Exif;
using MetadataExtractor.Formats.QuickTime;
using MetadataDirectory = MetadataExtractor.Directory;

namespace PhotosSorter;

/// <summary>
/// Reads the date from the EXIF of photos and the header of videos (MP4, MOV, 3GP, AVI...).
/// </summary>
public class MetadataDateReader : IMetadataDateReader
{
    // There is no standard: most cameras write "Tue Jan 12 14:30:00 2021"
    private static readonly string[] AviDateFormats = ["ddd MMM d HH:mm:ss yyyy", "yyyy:MM:dd HH:mm:ss", "yyyy/MM/dd HH:mm:ss", "yyyy-MM-dd HH:mm:ss"];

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
        return FindDate<ExifSubIfdDirectory>(directories, ExifDirectoryBase.TagDateTimeOriginal, DateRules.IsPlausibleForPhoto)
            ?? FindDate<ExifSubIfdDirectory>(directories, ExifDirectoryBase.TagDateTimeDigitized, DateRules.IsPlausibleForPhoto)
            ?? FindDate<ExifIfd0Directory>(directories, ExifDirectoryBase.TagDateTime, DateRules.IsPlausibleForPhoto)
            // Videos: iPhones store the local time of the place, which is better than the UTC date of the header
            ?? FindAppleDate(directories)
            ?? ToLocalTime(FindDate<QuickTimeMovieHeaderDirectory>(directories, QuickTimeMovieHeaderDirectory.TagCreated, DateRules.IsPlausible))
            ?? FindAviDate(directories);
    }

    /// <summary>
    /// Looks in all the directories of this type: a RAW file has one per embedded image, and only one has the date.
    /// </summary>
    private static DateTime? FindDate<T>(IEnumerable<MetadataDirectory> directories, int tag, Func<DateTime, bool> isPlausible)
        where T : MetadataDirectory
    {
        foreach (var directory in directories.OfType<T>())
        {
            try
            {
                if (directory.TryGetDateTime(tag, out var date) && isPlausible(date)) return date;
            }
            catch (Exception)
            {
                // Some cameras write strange values
            }
        }

        return null;
    }

    private static DateTime? FindAppleDate(IEnumerable<MetadataDirectory> directories)
    {
        foreach (var directory in directories.OfType<QuickTimeMetadataHeaderDirectory>())
        {
            if (directory.GetObject(QuickTimeMetadataHeaderDirectory.TagCreationDate) is not DateTimeOffset date) continue;

            // In UTC, the place is unknown: same as the header
            var localDate = date.Offset == TimeSpan.Zero ? date.LocalDateTime : date.DateTime;
            if (DateRules.IsPlausible(localDate)) return localDate;
        }

        return null;
    }

    private static DateTime? FindAviDate(IEnumerable<MetadataDirectory> directories)
    {
        foreach (var directory in directories.OfType<AviDirectory>())
        {
            var text = directory.GetString(AviDirectory.TagDateTimeOriginal)?.Trim('\0', '\n', '\r', ' ');
            if (DateTime.TryParseExact(text, AviDateFormats, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var date)
                && DateRules.IsPlausible(date))
            {
                return date;
            }
        }

        return null;
    }

    private static DateTime? ToLocalTime(DateTime? utcDate)
    {
        return utcDate == null ? null : DateTime.SpecifyKind(utcDate.Value, DateTimeKind.Utc).ToLocalTime();
    }
}
