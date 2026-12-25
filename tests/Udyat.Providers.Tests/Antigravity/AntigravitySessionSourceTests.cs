using Udyat.Core.Commands;
using Udyat.Core.Sessions;
using Udyat.Providers.Antigravity;

namespace Udyat.Providers.Tests.Antigravity;

public sealed class AntigravitySessionSourceTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("udyat-tests-");

    // La forma es la que documenta Antigravity; los datos son inventados
    private const string Answer = """
        Saved conversations: 3 (total 3.1 MB)

        ID                                    SIZE      MODIFIED          STATUS  TITLE
        00000000-0000-0000-0000-000000000001  1.4 MB    2026-01-01 10:00  idle    Closed, was active
        00000000-0000-0000-0000-000000000002  864.0 KB  2026-01-01 11:00  active  Example title
        00000000-0000-0000-0000-000000000003  864.0 KB  2026-01-01 11:30  active  (untitled)
        """;

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public async Task Only_the_open_ones_are_shown()
    {
        var sessions = await ReadAsync(FakeRunner.Printing(Answer)) ?? [];

        Assert.Equal(["Example title", null], sessions.Select(session => session.Title));
        Assert.All(sessions, session => Assert.Equal(SessionState.Open, session.State));
    }

    [Fact]
    public async Task If_it_fails_it_is_null_and_if_it_is_not_there_it_is_empty()
    {
        Assert.Null(await ReadAsync(new FakeRunner(new CommandResult(CommandStatus.TimedOut))));
        Assert.Empty(await ReadAsync(new FakeRunner(new CommandResult(CommandStatus.NotFound))) ?? [null!]);
    }

    [Fact]
    public async Task If_it_is_connected_it_also_has_state_project_and_model()
    {
        new AntigravityStatusFolder(_folder.FullName).Save(new MemoryStream("""
            {"conversation_id":"00000000-0000-0000-0000-000000000002","agent_state":"working",
             "model":{"display_name":"Example model"},"workspace":{"project_dir":"C:\\Example\\Project"}}
            """u8.ToArray()));

        var session = (await ReadAsync(FakeRunner.Printing(Answer)) ?? [])[0];

        Assert.Equal((SessionState.Working, "Project", "Example model"), (session.State, session.Project, session.Model));
        Assert.NotNull(session.ActiveAt);
    }

    private Task<IReadOnlyList<AgentSession>?> ReadAsync(ICommandRunner runner) =>
        new AntigravitySessionSource(new AntigravityStatusFolder(_folder.FullName), TimeProvider.System)
            .ReadAsync(new CommandHost(null, runner));
}
