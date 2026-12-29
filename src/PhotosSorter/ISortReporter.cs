namespace PhotosSorter;

public interface ISortReporter
{
    void FilesFound(int count);

    void FileProcessed(Media media, int index, int total);
}
