using System.Globalization;

namespace PhotosSorter;

public static class FolderLayouts
{
    /// <summary>The values accepted by the command line, in the order of the enum.</summary>
    public static readonly string[] Names = ["year", "year-month", "year-month-day"];

    public static FolderLayout Parse(string name)
    {
        var index = Array.IndexOf(Names, name.ToLowerInvariant());
        if (index < 0)
        {
            throw new ArgumentException($"Unknown layout \"{name}\". Expected one of: {string.Join(", ", Names)}.", nameof(name));
        }

        return (FolderLayout)index;
    }

    public static string GetRelativeFolder(DateTime date, FolderLayout layout)
    {
        var year = date.ToString("yyyy", CultureInfo.InvariantCulture);
        var month = date.ToString("MM", CultureInfo.InvariantCulture);
        var day = date.ToString("dd", CultureInfo.InvariantCulture);

        return layout switch
        {
            FolderLayout.Year => year,
            FolderLayout.YearMonth => Path.Combine(year, month),
            FolderLayout.YearMonthDay => Path.Combine(year, month, day),
            _ => throw new ArgumentOutOfRangeException(nameof(layout)),
        };
    }
}
