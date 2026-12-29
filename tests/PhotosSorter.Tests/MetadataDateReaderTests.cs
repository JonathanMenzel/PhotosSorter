namespace PhotosSorter.Tests;

public sealed class MetadataDateReaderTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();
    private readonly MetadataDateReader _reader = new();

    public void Dispose()
    {
        _folder.Dispose();
    }

    [Theory]
    [InlineData("photo.nef")]
    [InlineData("photo.dng")]
    [InlineData("photo.tif")]
    public void Finds_the_shooting_date_after_an_embedded_image(string name)
    {
        var path = _folder.Create(name, TestFiles.Raw("2023:05:05 10:00:00", "2019:07:14 11:12:13"));

        Assert.Equal(new DateTime(2019, 7, 14, 11, 12, 13), _reader.ReadDate(path));
    }

    [Fact]
    public void Falls_back_to_the_modification_date_of_the_photo()
    {
        var path = _folder.Create("photo.tif", TestFiles.Raw("2023:05:05 10:00:00", taken: null));

        Assert.Equal(new DateTime(2023, 5, 5, 10, 0, 0), _reader.ReadDate(path));
    }

    [Fact]
    public void Accepts_the_date_of_an_old_scanned_photo()
    {
        var path = _folder.Create("scan.tif", TestFiles.Raw("2023:05:05 10:00:00", "1965:08:20 12:00:00"));

        Assert.Equal(new DateTime(1965, 8, 20, 12, 0, 0), _reader.ReadDate(path));
    }

    [Fact]
    public void Converts_the_date_of_a_video_to_local_time()
    {
        var created = new DateTime(2021, 1, 12, 14, 30, 0, DateTimeKind.Utc);
        var path = _folder.Create("video.mov", TestFiles.Mov(created));

        Assert.Equal(created.ToLocalTime(), _reader.ReadDate(path));
    }

    [Fact]
    public void Prefers_the_local_date_of_an_iphone_video()
    {
        // Filmed in Tokyo on 1 February, still 31 January in UTC
        var path = _folder.Create("video.mov", TestFiles.Mov(new DateTime(2021, 1, 31, 23, 30, 0), "2021-02-01T08:30:00+0900"));

        Assert.Equal(new DateTime(2021, 2, 1, 8, 30, 0), _reader.ReadDate(path));
    }

    [Fact]
    public void Ignores_a_video_without_a_real_date()
    {
        var path = _folder.Create("video.mov", TestFiles.Mov(new DateTime(1904, 1, 1)));

        Assert.Null(_reader.ReadDate(path));
    }

    [Theory]
    [InlineData("Tue Jan 12 14:30:00 2021")]
    [InlineData("TUE JAN 12 14:30:00 2021")]
    [InlineData("2021:01:12 14:30:00")]
    public void Reads_the_date_of_an_avi(string text)
    {
        var path = _folder.Create("video.avi", TestFiles.Avi(text));

        Assert.Equal(new DateTime(2021, 1, 12, 14, 30, 0), _reader.ReadDate(path));
    }

    [Fact]
    public void Ignores_a_broken_file()
    {
        Assert.Null(_reader.ReadDate(_folder.Create("photo.jpg", [1, 2, 3])));
    }
}
