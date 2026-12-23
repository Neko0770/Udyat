using Udyat.Core.Local;
using Udyat.Providers.Local;

namespace Udyat.Providers.Tests.Local;

public sealed class JsonLocalAgentStoreTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("udyat-tests-");
    private readonly string _file;
    private readonly JsonLocalAgentStore _store;

    public JsonLocalAgentStoreTests()
    {
        _file = Path.Combine(_folder.FullName, "new", "agents.json");
        _store = new JsonLocalAgentStore(_file);
    }

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public void What_is_saved_can_be_loaded()
    {
        _store.Save([new LocalAgent("Example", "8080")]);

        Assert.Equal(new LocalAgent("Example", "8080"), Assert.Single(_store.Load()));
    }

    [Fact]
    public void The_first_time_there_is_nothing() => Assert.Empty(_store.Load());

    [Fact]
    public void A_broken_file_is_kept_aside()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
        File.WriteAllText(_file, "broken");

        Assert.Empty(_store.Load());
        Assert.Equal("broken", File.ReadAllText(_file + ".bak"));
    }
}
