using System.Globalization;

namespace PhotosSorter;

public static class FolderLayouts
{
    private static readonly (string Name, FolderLayout Layout)[] All =
    [
        ("year", FolderLayout.Year),
        ("year-month", FolderLayout.YearMonth),
        ("year-month-day", FolderLayout.YearMonthDay),
    ];

    /// <summary>The values accepted by the command line (case does not matter).</summary>
    public static readonly string[] Names = [.. All.Select(x => x.Name)];

    public static FolderLayout Parse(string name)
    {
        foreach (var (knownName, layout) in All)
        {
            if (knownName.Equals(name, StringComparison.OrdinalIgnoreCase)) return layout;
        }

        throw new ArgumentException($"Unknown layout \"{name}\". Expected one of: {string.Join(", ", Names)}.", nameof(name));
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
