namespace PhotosSorter;

public interface IMetadataDateReader
{
    /// <summary>
    /// Returns the shooting date stored in the file, or null if there is none.
    /// </summary>
    DateTime? ReadDate(string path);
}
