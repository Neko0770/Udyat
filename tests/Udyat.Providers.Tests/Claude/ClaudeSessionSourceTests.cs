using Udyat.Core.Commands;
using Udyat.Core.Sessions;
using Udyat.Providers.Claude;

namespace Udyat.Providers.Tests.Claude;

public sealed class ClaudeSessionSourceTests : IDisposable
{
    private const string Id = "00000000-0000-0000-0000-000000000001";

    private readonly DirectoryInfo _projects = Directory.CreateTempSubdirectory("udyat-tests-");

    public void Dispose() => _projects.Delete(recursive: true);

    [Theory]
    [InlineData("\"kind\":\"interactive\",\"status\":\"busy\"", SessionState.Working)]
    [InlineData("\"kind\":\"interactive\",\"status\":\"waiting\",\"waitingFor\":\"permission prompt\"", SessionState.NeedsYou)]
    [InlineData("\"kind\":\"interactive\",\"status\":\"idle\"", SessionState.Idle)]
    [InlineData("\"kind\":\"background\",\"state\":\"blocked\"", SessionState.NeedsYou)]
    [InlineData("\"kind\":\"background\",\"state\":\"working\",\"status\":\"idle\"", SessionState.Working)]
    [InlineData("\"kind\":\"background\",\"state\":\"done\",\"status\":\"idle\"", SessionState.Finished)]
    [InlineData("\"kind\":\"background\",\"state\":\"failed\"", SessionState.Failed)]
    [InlineData("\"kind\":\"background\",\"state\":\"stopped\"", SessionState.Stopped)]
    [InlineData("\"kind\":\"interactive\"", SessionState.Open)] // Un estado que no se conoce no se inventa
    public async Task Translates_the_state(string fields, SessionState state)
    {
        var session = Assert.Single(await ReadAsync($$"""[{"sessionId":"{{Id}}",{{fields}}}]""") ?? []);

        Assert.Equal(state, session.State);
    }

    [Fact]
    public async Task Takes_the_model_of_the_last_answer_from_the_transcript()
    {
        Directory.CreateDirectory(Path.Combine(_projects.FullName, "example"));
        File.WriteAllLines(Path.Combine(_projects.FullName, "example", Id + ".jsonl"),
        [
            """cut line "assistant" }""",
            """{"type":"assistant","message":{"model":"example-old"}}""",
            """{"type":"assistant","message":{"model":"example-new"}}""",
            """{"type":"user","message":{"content":"\"type\":\"assistant\" \"model\":\"not this one\""}}""",
            """{"type":"assistant","message":{"model":"<synthetic>"}}""",
        ]);

        var session = Assert.Single(await ReadAsync(
            $$"""[{"sessionId":"{{Id}}","name":"Example","cwd":"C:\\Example\\Project","startedAt":1}]""") ?? []);

        Assert.Equal("example-new", session.Model);
        Assert.Equal("Project", session.Project);
        Assert.Equal("Example", session.Title);
    }

    [Fact]
    public async Task Without_a_transcript_the_model_is_unknown()
    {
        var session = Assert.Single(await ReadAsync($$"""[{"sessionId":"{{Id}}","startedAt":1000}]""") ?? []);

        Assert.Null(session.Model);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1), session.ActiveAt);
    }

    [Fact]
    public async Task Without_sessions_it_is_empty_and_with_an_error_it_is_null()
    {
        Assert.Empty(await ReadAsync("[]") ?? [null!]);
        Assert.Null(await ReadAsync("error: unknown option"));
    }

    [Fact]
    public async Task The_queries_of_udyat_are_not_sessions() =>
        Assert.Empty(await ReadAsync($$"""[{"sessionId":"{{Id}}","cwd":"/mnt/c/Example/udyat-queries"}]""") ?? [null!]);

    private Task<IReadOnlyList<AgentSession>?> ReadAsync(string output) =>
        new ClaudeSessionSource(new ClaudeTranscripts(_projects.FullName))
            .ReadAsync(new CommandHost(null, FakeRunner.Printing(output)));
}
