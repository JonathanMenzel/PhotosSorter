namespace PhotosSorter.Tests;

public sealed class FileComparerTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    public void Dispose()
    {
        _folder.Dispose();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    [InlineData(81920)]
    [InlineData(200_000)]
    public void Recognizes_the_same_content(int size)
    {
        var content = new byte[size];

        Assert.True(FileComparer.AreIdentical(_folder.Create("a", content), _folder.Create("b", content)));
    }

    [Fact]
    public void Sees_a_difference_in_the_last_byte()
    {
        var other = new byte[200_000];
        other[^1] = 1;

        Assert.False(FileComparer.AreIdentical(_folder.Create("a", new byte[200_000]), _folder.Create("b", other)));
    }

    [Fact]
    public void Sees_a_different_length()
    {
        Assert.False(FileComparer.AreIdentical(_folder.Create("a", [1]), _folder.Create("b", [1, 1])));
    }
}
