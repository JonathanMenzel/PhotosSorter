namespace PhotosSorter;

public static class DateRules
{
    // Before that, it is almost always a default value (Unix epoch, QuickTime 1904...)
    private static readonly DateTime MinimumDate = new(1970, 1, 2);

    // The first photo
    private static readonly DateTime MinimumPhotoDate = new(1826, 1, 1);

    // The values written by devices and software that do not know the date
    private static readonly DateTime[] DefaultDates = [new(1899, 12, 30), new(1900, 1, 1), new(1904, 1, 1), new(1969, 12, 31), new(1970, 1, 1)];

    /// <summary>
    /// Says if a date can be a real shooting date: after 1 January 1970 and not in the future.
    /// </summary>
    public static bool IsPlausible(DateTime date)
    {
        return date >= MinimumDate && IsNotInTheFuture(date);
    }

    /// <summary>
    /// The same for the EXIF date of a photo, which can be older than 1970: old photos are scanned, then dated by hand.
    /// </summary>
    public static bool IsPlausibleForPhoto(DateTime date)
    {
        return date >= MinimumPhotoDate && !DefaultDates.Contains(date.Date) && IsNotInTheFuture(date);
    }

    private static bool IsNotInTheFuture(DateTime date)
    {
        return date <= DateTime.Now.AddDays(1);
    }
}
