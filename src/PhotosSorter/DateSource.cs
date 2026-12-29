namespace PhotosSorter;

public enum DateSource
{
    /// <summary>EXIF or video metadata (shooting date).</summary>
    Metadata,

    /// <summary>A date found in the file name (IMG_20210112_143000.jpg).</summary>
    FileName,

    /// <summary>The last modification date of the file.</summary>
    FileDate,
}
