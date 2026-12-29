namespace PhotosSorter;

public static class DateRules
{
    // Before that, it is almost always a default value (Unix epoch, QuickTime 1904, empty EXIF...)
    private static readonly DateTime MinimumDate = new(1970, 1, 2);

    /// <summary>
    /// Says if a date can be a real shooting date: after 1970 and not in the future.
    /// </summary>
    public static bool IsPlausible(DateTime date)
    {
        return date >= MinimumDate && date <= DateTime.Now.AddDays(1);
    }
}
