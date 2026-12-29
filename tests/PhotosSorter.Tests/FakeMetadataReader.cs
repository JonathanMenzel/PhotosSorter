namespace PhotosSorter.Tests;

/// <summary>
/// Returns the dates given by the test instead of reading the files.
/// </summary>
public sealed class FakeMetadataReader : IMetadataDateReader
{
    public Dictionary<string, DateTime> Dates { get; } = [with(StringComparer.OrdinalIgnoreCase)];

    public DateTime? ReadDate(string path)
    {
        return Dates.TryGetValue(path, out var date) ? date : null;
    }
}
