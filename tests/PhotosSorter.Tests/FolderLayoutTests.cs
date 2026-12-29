namespace PhotosSorter.Tests;

public class FolderLayoutTests
{
    private static readonly DateTime Date = new(2021, 1, 2);

    [Theory]
    [InlineData("year", FolderLayout.Year)]
    [InlineData("year-month", FolderLayout.YearMonth)]
    [InlineData("YEAR-MONTH-DAY", FolderLayout.YearMonthDay)]
    public void Parses_the_command_line_names(string name, FolderLayout expected)
    {
        Assert.Equal(expected, FolderLayouts.Parse(name));
    }

    [Fact]
    public void Rejects_unknown_names()
    {
        Assert.Throws<ArgumentException>(() => FolderLayouts.Parse("week"));
    }

    [Fact]
    public void Builds_the_folders_with_leading_zeros()
    {
        Assert.Equal("2021", FolderLayouts.GetRelativeFolder(Date, FolderLayout.Year));
        Assert.Equal(Path.Combine("2021", "01"), FolderLayouts.GetRelativeFolder(Date, FolderLayout.YearMonth));
        Assert.Equal(Path.Combine("2021", "01", "02"), FolderLayouts.GetRelativeFolder(Date, FolderLayout.YearMonthDay));
    }
}
