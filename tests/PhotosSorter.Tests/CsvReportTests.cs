namespace PhotosSorter.Tests;

public class CsvReportTests
{
    [Theory]
    [InlineData("simple", "simple")]
    [InlineData("a,b", "\"a,b\"")]
    [InlineData("say \"hi\"", "\"say \"\"hi\"\"\"")]
    [InlineData("two\nlines", "\"two\nlines\"")]
    public void Escapes_the_special_characters(string value, string expected)
    {
        Assert.Equal(expected, CsvReport.Escape(value));
    }
}
