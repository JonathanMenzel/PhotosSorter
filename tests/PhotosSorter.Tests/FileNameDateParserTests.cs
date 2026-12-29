namespace PhotosSorter.Tests;

public class FileNameDateParserTests
{
    [Theory]
    [InlineData("IMG_20210112_143000.jpg", 2021, 1, 12)]
    [InlineData("VID_20210112_143000.mp4", 2021, 1, 12)]
    [InlineData("PXL_20210112_143000123.jpg", 2021, 1, 12)]
    [InlineData("20210112_143000.jpg", 2021, 1, 12)]
    [InlineData("IMG20210112143000.jpg", 2021, 1, 12)]
    [InlineData("IMG-20210112-WA0001.jpg", 2021, 1, 12)]
    [InlineData("Screenshot_2021-01-12-14-30-00.png", 2021, 1, 12)]
    [InlineData("Screenshot 2021-01-12 at 14.30.00.png", 2021, 1, 12)]
    [InlineData("signal-2021-01-12-143000.jpg", 2021, 1, 12)]
    [InlineData("photo_2021.01.12.jpg", 2021, 1, 12)]
    [InlineData("DSC_19991231.JPG", 1999, 12, 31)]
    [InlineData("20240229.jpg", 2024, 2, 29)]
    public void Finds_the_date(string fileName, int year, int month, int day)
    {
        Assert.True(FileNameDateParser.TryParse(fileName, out var date));
        Assert.Equal(new DateTime(year, month, day), date);
    }

    [Theory]
    [InlineData("IMG_0001.JPG")]
    [InlineData("holiday.jpg")]
    [InlineData("1610450000000.jpg")]      // Unix timestamp in milliseconds
    [InlineData("IMG_20211312_143000.jpg")] // month 13
    [InlineData("IMG_20210230_143000.jpg")] // 30 February
    [InlineData("IMG_20230229_143000.jpg")] // not a leap year
    [InlineData("IMG_19650101.jpg")]        // before 1970
    [InlineData("IMG_20990101.jpg")]        // in the future
    [InlineData("2021-0112.jpg")]           // different separators
    [InlineData("IMG_2021011234.jpg")]      // more digits, but not a time
    public void Ignores_names_without_a_valid_date(string fileName)
    {
        Assert.False(FileNameDateParser.TryParse(fileName, out _));
    }

    [Fact]
    public void Reads_only_the_file_name_not_the_folders()
    {
        var path = Path.Combine("2020", "20200101_photos", "IMG_0001.jpg");

        Assert.False(FileNameDateParser.TryParse(path, out _));
    }

    [Fact]
    public void Skips_an_invalid_date_and_takes_the_next_one()
    {
        Assert.True(FileNameDateParser.TryParse("IMG_20230229_x_20230301.jpg", out var date));
        Assert.Equal(new DateTime(2023, 3, 1), date);
    }
}
