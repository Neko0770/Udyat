using Udyat.Core.Commands;
using Udyat.Core.Sessions;
using Udyat.Providers.OpenCode;

namespace Udyat.Providers.Tests.OpenCode;

public class OpenCodeSessionSourceTests
{
    private static readonly long Now = FixedTime.Now.ToUnixTimeMilliseconds();

    [Fact]
    public async Task Reads_title_project_and_model()
    {
        // La forma es la de «opencode api session.list» 2.6.7; los datos son inventados
        var sessions = await ReadAsync($$$"""
            {"data":[{"id":"ses_1","projectID":"p","cost":0,"title":"Example",
              "model":{"id":"example-model","providerID":"example"},"outcome":"succeeded",
              "time":{"created":1,"updated":{{{Now}}},"busy":1,"idle":2},
              "location":{"directory":"C:\\Example\\Project"}}],"cursor":{"next":"x"}}
            """);

        Assert.Equal(
            new AgentSession(KnownTools.OpenCode, null, "ses_1", SessionState.Finished, "Example", "Project", "example-model", FixedTime.Now),
            Assert.Single(sessions ?? []));
    }

    [Theory]
    [InlineData(0, "\"busy\":2,\"idle\":1", SessionState.Working)] // «idle» es de la respuesta anterior
    [InlineData(0, "\"busy\":2", SessionState.Working)]
    [InlineData(61, "\"busy\":2", SessionState.Stopped)] // Lleva más de una hora sin dar señales
    public async Task An_answer_that_has_not_ended_is_working(int minutesAgo, string times, SessionState state) =>
        Assert.Equal(state, await ReadStateAsync(minutesAgo, times, "succeeded"));

    [Theory]
    [InlineData("succeeded", SessionState.Finished)]
    [InlineData("failed", SessionState.Failed)]
    [InlineData("interrupted", SessionState.Stopped)]
    public async Task An_answer_that_has_ended_says_how(string outcome, SessionState state) =>
        Assert.Equal(state, await ReadStateAsync(0, "\"busy\":1,\"idle\":2", outcome));

    [Theory]
    [InlineData("")]
    [InlineData("""{"error":"example"}""")]
    public async Task An_answer_it_does_not_understand_is_null(string output) => Assert.Null(await ReadAsync(output));

    private static async Task<SessionState> ReadStateAsync(int minutesAgo, string times, string outcome) =>
        Assert.Single(await ReadAsync($$$"""
            {"data":[{"id":"ses_1","outcome":"{{{outcome}}}",
              "time":{"updated":{{{Now - (minutesAgo * 60_000)}}},{{{times}}}}}]}
            """) ?? []).State;

    private static Task<IReadOnlyList<AgentSession>?> ReadAsync(string output) =>
        new OpenCodeSessionSource(new FixedTime()).ReadAsync(new CommandHost(null, FakeRunner.Printing(output)));
}
