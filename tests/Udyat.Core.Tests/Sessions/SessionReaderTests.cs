using Udyat.Core.Commands;
using Udyat.Core.Sessions;
using Udyat.Core.Usage;

namespace Udyat.Core.Tests.Sessions;

public class SessionReaderTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly AiTool Tool = new("example", "Example");
    private static readonly FakeRunner Runner = new(new CommandResult(CommandStatus.Finished));

    [Fact]
    public async Task The_ones_that_need_you_go_first_and_then_the_most_recent()
    {
        var snapshot = await ReadAsync(
            Session("old", SessionState.Working, hoursAgo: 2),
            Session("finished", SessionState.Finished, hoursAgo: 0),
            Session("new", SessionState.Working, hoursAgo: 1),
            Session("waiting", SessionState.NeedsYou, hoursAgo: 5));

        Assert.Equal(["waiting", "new", "old", "finished"], snapshot.Sessions.Select(session => session.Id));
    }

    [Fact]
    public async Task Closed_ones_disappear_after_a_day_but_open_ones_stay()
    {
        var snapshot = await ReadAsync(
            Session("open", SessionState.Idle, hoursAgo: 48),
            Session("closed", SessionState.Finished, hoursAgo: 25),
            Session("recent", SessionState.Finished, hoursAgo: 23));

        Assert.Equal(["open", "recent"], snapshot.Sessions.Select(session => session.Id));
    }

    [Fact]
    public async Task A_tool_that_fails_is_named_and_does_not_hide_the_others()
    {
        var reader = new SessionReader(
            new FakeHosts(Runner),
            [new FakeSource(null), new FakeSource([Session("ok", SessionState.Working, hoursAgo: 0)], "other")],
            new FixedTime());

        var snapshot = await reader.ReadAsync().LastAsync();

        Assert.Equal((Tool, null), Assert.Single(snapshot.Failed));
        Assert.Equal("ok", Assert.Single(snapshot.Sessions).Id);
    }

    [Fact]
    public async Task What_answers_first_is_shown_without_waiting_for_the_rest()
    {
        var reader = new SessionReader(
            new FakeHosts(Runner, new CommandHost("Ubuntu", Runner)),
            [new FakeSource([Session("windows", SessionState.Working, hoursAgo: 1)])],
            new FixedTime());

        var snapshots = await reader.ReadAsync().ToListAsync();

        Assert.Equal([(1, false), (2, true)], snapshots.Select(snapshot => (snapshot.Sessions.Count, snapshot.IsComplete)));
    }

    [Fact]
    public async Task When_wsl_stops_its_sessions_disappear()
    {
        var hosts = new FakeHosts(Runner, new CommandHost("Ubuntu", Runner));
        var reader = new SessionReader(hosts, [new FakeSource([])], new FixedTime());
        Assert.Single((await reader.ReadAsync().LastAsync()).Sessions);
        hosts.Distributions.Clear();

        Assert.Empty((await reader.ReadAsync().LastAsync()).Sessions);
    }

    [Theory]
    [InlineData(@"C:\Example\My project", "My project")]
    [InlineData("/home/example/project/", "project")]
    [InlineData(null, null)]
    public void The_project_is_the_last_folder(string? path, string? project) =>
        Assert.Equal(project, AgentSession.ProjectFrom(path));

    private static Task<SessionSnapshot> ReadAsync(params AgentSession[] sessions) =>
        new SessionReader(new FakeHosts(Runner), [new FakeSource(sessions)], new FixedTime()).ReadAsync().LastAsync().AsTask();

    private static AgentSession Session(string id, SessionState state, int hoursAgo) =>
        new(Tool, null, id, state, ActiveAt: Now.AddHours(-hoursAgo));

    private sealed class FakeSource(IReadOnlyList<AgentSession>? answer, string id = "example") : ISessionSource
    {
        public AiTool Tool { get; } = new(id, "Example");

        public Task<IReadOnlyList<AgentSession>?> ReadAsync(
            CommandHost host,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(host.Distribution is null ? answer : [Session(host.Distribution, SessionState.Working, hoursAgo: 0)]);
    }

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
