namespace PhotosSorter.Tests;

public sealed class TemporaryFolder : IDisposable
{
    public string Root { get; } = Path.Combine(Path.GetTempPath(), "PhotosSorterTests", Guid.NewGuid().ToString("N"));

    public TemporaryFolder()
    {
        Directory.CreateDirectory(Root);
    }

    public void Dispose()
    {
        Directory.Delete(Root, recursive: true);
    }

    public string PathOf(params string[] parts)
    {
        return Path.Combine([Root, .. parts]);
    }

    public string Create(string name, byte[] content)
    {
        var path = PathOf(name);
        File.WriteAllBytes(path, content);
        return path;
    }
}
