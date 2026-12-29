namespace PhotosSorter.Tests;

public class DateRulesTests
{
    [Theory]
    [InlineData("2021-01-12", true, true)]
    [InlineData("1970-01-02", true, true)]
    [InlineData("1965-08-20", false, true)]
    [InlineData("1970-01-01", false, false)]
    [InlineData("1904-01-01", false, false)]
    [InlineData("0001-01-01", false, false)]
    [InlineData("2999-01-01", false, false)]
    public void Recognizes_the_real_dates(string text, bool plausible, bool plausibleForPhoto)
    {
        var date = DateTime.Parse(text, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Equal(plausible, DateRules.IsPlausible(date));
        Assert.Equal(plausibleForPhoto, DateRules.IsPlausibleForPhoto(date));
    }
}
