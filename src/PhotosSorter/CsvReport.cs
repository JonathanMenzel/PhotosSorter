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

    public static void Write(string path, IEnumerable<Media> medias)
    {
        using var writer = new StreamWriter(path, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

        writer.WriteLine("status,date,date_source,source,destination,error");

        foreach (var media in medias)
        {
            string[] fields =
            [
                media.Status.ToString(),
                media.Date?.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) ?? string.Empty,
                media.DateSource?.ToString() ?? string.Empty,
                Path.GetFullPath(media.Path),
                media.Destination == null ? string.Empty : Path.GetFullPath(media.Destination),
                media.Error ?? string.Empty,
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
