using System.Buffers;
using System.Globalization;
using System.Text;

namespace PhotosSorter;

/// <summary>
/// Writes what happened to every file in a CSV file, to check the sort or undo it.
/// </summary>
public static class CsvReport
{
    private static readonly SearchValues<char> SpecialCharacters = SearchValues.Create(",\"\n\r");

    /// <summary>
    /// Creates the file. To call before the sort: it is too late to find out afterwards that the report cannot be written.
    /// Fails if the file exists, it may be the report of a previous sort.
    /// </summary>
    public static StreamWriter Create(string path)
    {
        var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        return new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    public static void Write(TextWriter writer, IEnumerable<Media> medias)
    {
        writer.WriteLine("status,date,date_source,source,destination,error,renamed");

        foreach (var media in medias)
        {
            // There is no time in a date read from a file name
            var dateFormat = media.DateSource == DateSource.FileName ? "yyyy-MM-dd" : "yyyy-MM-dd HH:mm:ss";

            string[] fields =
            [
                media.Status.ToString(),
                media.Date?.ToString(dateFormat, CultureInfo.InvariantCulture) ?? string.Empty,
                media.DateSource?.ToString() ?? string.Empty,
                Path.GetFullPath(media.Path),
                media.Destination == null ? string.Empty : Path.GetFullPath(media.Destination),
                media.Error ?? string.Empty,
                media.HasBeenRenamed ? "yes" : "no",
            ];

            writer.WriteLine(string.Join(",", fields.Select(Escape)));
        }
    }

    public static string Escape(string value)
    {
        if (!value.AsSpan().ContainsAny(SpecialCharacters)) return value;

        return $"\"{value.Replace("\"", "\"\"")}\"";
    }
}
