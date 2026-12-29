namespace PhotosSorter;

public static class FileComparer
{
    private const int BufferSize = 81920;

    /// <summary>
    /// Says if two files have exactly the same content.
    /// </summary>
    public static bool AreIdentical(string firstPath, string secondPath)
    {
        if (new FileInfo(firstPath).Length != new FileInfo(secondPath).Length) return false;

        using var first = File.OpenRead(firstPath);
        using var second = File.OpenRead(secondPath);

        var firstBuffer = new byte[BufferSize];
        var secondBuffer = new byte[BufferSize];

        while (true)
        {
            var firstRead = first.ReadAtLeast(firstBuffer, BufferSize, throwOnEndOfStream: false);
            var secondRead = second.ReadAtLeast(secondBuffer, BufferSize, throwOnEndOfStream: false);

            if (firstRead != secondRead) return false;
            if (firstRead == 0) return true;

            if (!firstBuffer.AsSpan(0, firstRead).SequenceEqual(secondBuffer.AsSpan(0, secondRead))) return false;
        }
    }
}
