namespace PhotosSorter.Tests;

public sealed class NullReporter : ISortReporter
{
    public void FilesFound(int count)
    {
    }

    public void FileProcessed(Media media, int index, int total)
    {
    }
}
