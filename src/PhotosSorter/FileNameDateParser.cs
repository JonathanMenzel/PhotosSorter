using System.Globalization;
using System.Text.RegularExpressions;

namespace PhotosSorter;

/// <summary>
/// Finds a date in a file name, like the ones given by phones and cameras:
/// IMG_20210112_143000.jpg, 20210112_143000.jpg, PXL_20210112_143000123.jpg,
/// IMG-20210112-WA0001.jpg, Screenshot_2021-01-12-14-30-00.png...
/// </summary>
public static partial class FileNameDateParser
{
    // A year (1970-2099), a month and a day, with the same optional separator between them.
    // No digit just before, and after: nothing, a non-digit, or exactly a time (HHmmss).
    [GeneratedRegex(@"(?<!\d)(?<year>19[7-9]\d|20\d{2})(?<sep>[-_.]?)(?<month>0[1-9]|1[0-2])\k<sep>(?<day>0[1-9]|[12]\d|3[01])(?=$|\D|\d{6}(?!\d))")]
    private static partial Regex DatePattern();

    public static bool TryParse(string fileName, out DateTime date)
    {
        // Only the name: folders and extension must not be read
        var name = Path.GetFileNameWithoutExtension(fileName);

        foreach (Match match in DatePattern().Matches(name))
        {
            var year = int.Parse(match.Groups["year"].Value, CultureInfo.InvariantCulture);
            var month = int.Parse(match.Groups["month"].Value, CultureInfo.InvariantCulture);
            var day = int.Parse(match.Groups["day"].Value, CultureInfo.InvariantCulture);

            // The regex lets 20210231 pass
            if (day > DateTime.DaysInMonth(year, month)) continue;

            var candidate = new DateTime(year, month, day);
            if (DateRules.IsPlausible(candidate))
            {
                date = candidate;
                return true;
            }
        }

        date = default;
        return false;
    }
}
