using System.Text;
using Udyat.Core.Sessions;
using Udyat.Providers.Antigravity;

namespace Udyat.Providers.Tests.Antigravity;

public sealed class AntigravityStatusFolderTests : IDisposable
{
    private const string Id = "00000000-0000-0000-0000-000000000001";

    private readonly DirectoryInfo _parent = Directory.CreateTempSubdirectory("udyat-tests-");
    private readonly string _path;
    private readonly AntigravityStatusFolder _folder;

    public AntigravityStatusFolderTests()
    {
        _path = Path.Combine(_parent.FullName, "antigravity");
        _folder = new AntigravityStatusFolder(_path);
        _folder.Create();
    }

    public void Dispose() => _parent.Delete(recursive: true);

    [Theory]
    [InlineData("\"agent_state\":\"idle\"", SessionState.Idle)]
    [InlineData("\"agent_state\":\"tool_use\"", SessionState.Working)]
    [InlineData("\"agent_state\":\"tool_use\",\"tool_confirmation_pending\":true", SessionState.NeedsYou)]
    [InlineData("\"agent_state\":\"error\"", SessionState.Failed)]
    [InlineData("\"agent_state\":\"something new\"", SessionState.Open)]
    [InlineData("\"model\":null", SessionState.Open)]
    public void Translates_the_state(string fields, SessionState state)
    {
        Save($$"""{"conversation_id":"{{Id}}",{{fields}}}""");

        Assert.Equal(state, _folder.Find(Id)?.Status.State);
    }

    [Fact]
    public void Only_keeps_what_udyat_shows()
    {
        Save($$"""
            {"conversation_id":"{{Id}}","email":"someone@example.com","conversation_title":"A secret title",
             "cwd":"/home/someone/Project","agent_state":"idle"}
            """);

        var saved = File.ReadAllText(Assert.Single(Directory.GetFiles(_path)));

        Assert.DoesNotContain("someone", saved);
        Assert.DoesNotContain("secret", saved);
        Assert.Equal("Project", _folder.Find(Id)?.Status.Project);
    }

    [Theory]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("""{"conversation_id":""}""")]
    [InlineData("""{"conversation_id":"..\\..\\example"}""")]
    public void What_it_does_not_understand_is_not_saved(string payload)
    {
        Save(payload);

        Assert.Empty(Directory.GetFiles(_path));
    }

    [Fact]
    public void After_disconnecting_nothing_is_saved()
    {
        _folder.Delete();
        Save($$"""{"conversation_id":"{{Id}}"}""");

        Assert.Null(_folder.Find(Id));
        Assert.False(Directory.Exists(_path));
    }

    [Fact]
    public void Old_conversations_are_removed()
    {
        Save($$"""{"conversation_id":"{{Id}}"}""");
        _folder.RemoveOld(DateTimeOffset.UtcNow.AddDays(6));
        Assert.Single(Directory.GetFiles(_path));

        _folder.RemoveOld(DateTimeOffset.UtcNow.AddDays(8));
        Assert.Empty(Directory.GetFiles(_path));
    }

    private void Save(string payload) => _folder.Save(new MemoryStream(Encoding.UTF8.GetBytes(payload)));
}
