namespace PhotosSorter.Tests;

public sealed class CsvReportTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    public void Dispose()
    {
        _folder.Dispose();
    }

    [Theory]
    [InlineData("simple", "simple")]
    [InlineData("a,b", "\"a,b\"")]
    [InlineData("say \"hi\"", "\"say \"\"hi\"\"\"")]
    [InlineData("two\nlines", "\"two\nlines\"")]
    public void Escapes_the_special_characters(string value, string expected)
    {
        Assert.Equal(expected, CsvReport.Escape(value));
    }

    [Fact]
    public void Writes_one_line_per_file()
    {
        var source = _folder.PathOf("a.jpg");
        var destination = _folder.PathOf("b.jpg");
        var date = new DateTime(2021, 1, 12, 14, 30, 0);
        var writer = new StringWriter();

        CsvReport.Write(writer,
        [
            new Media(source) { Status = MediaStatus.Moved, Date = date, DateSource = DateSource.Metadata, Destination = destination, HasBeenRenamed = true },
            new Media(source) { Status = MediaStatus.Failed, Date = date.Date, DateSource = DateSource.FileName, Error = "a,b" },
        ]);

        Assert.Equal(
            [
                "status,date,date_source,source,destination,error,renamed",
                $"Moved,2021-01-12 14:30:00,Metadata,{source},{destination},,yes",
                $"Failed,2021-01-12,FileName,{source},,\"a,b\",no",
                string.Empty,
            ],
            writer.ToString().Split(Environment.NewLine));
    }

    [Fact]
    public void Never_overwrites_a_file()
    {
        var path = _folder.Create("report.csv", [1, 2, 3]);

        Assert.Throws<IOException>(() => CsvReport.Create(path));
        Assert.Equal([1, 2, 3], File.ReadAllBytes(path));
    }
}
