using Udyat.Core.Commands;
using Udyat.Core.Usage;
using Udyat.Providers.Antigravity;

namespace Udyat.Providers.Tests.Antigravity;

public class AntigravityUsageSourceTests
{
    // La forma es la de «agy usage --json» 1.6.3; los números son inventados
    private const string Answer = """
        {"status":"SUCCESS","command":{"name":"usage","data":{"groups":[
          {"name":"Gemini Models","buckets":[
            {"id":"gemini-weekly","window":"weekly","remaining_fraction":0.9922,"reset_time":"2026-01-06T09:00:00Z"},
            {"id":"gemini-5h","window":"5h","remaining_fraction":0.25,"reset_time":"2026-01-01T14:30:00Z"}]},
          {"name":"Claude and GPT models","buckets":[
            {"id":"3p-weekly","window":"weekly","remaining_fraction":1},
            {"id":"3p-5h","window":"5h","remaining_fraction":1,"reset_time":"2026-01-01T17:00:00Z"}]}]}}}
        """;

    [Fact]
    public async Task Each_group_of_models_is_a_pool()
    {
        var pools = await ReadAsync(FakeRunner.Printing(Answer));

        Assert.Equal(["Gemini Models", "Claude and GPT models"], pools.Select(pool => pool.Name));
        Assert.Equal(2, pools.Select(pool => pool.Id).Distinct().Count());
    }

    [Fact]
    public async Task The_remaining_fraction_becomes_used_percent()
    {
        var gemini = (await ReadAsync(FakeRunner.Printing(Answer)))[0];

        Assert.Equal(new UsageWindow(TimeSpan.FromDays(7), 0.78, new(2026, 1, 6, 9, 0, 0, TimeSpan.Zero)), gemini.Windows[0]);
        Assert.Equal(new UsageWindow(TimeSpan.FromHours(5), 75, new(2026, 1, 1, 14, 30, 0, TimeSpan.Zero)), gemini.Windows[1]);
    }

    [Fact]
    public async Task A_limit_without_use_has_no_reset_time()
    {
        var others = (await ReadAsync(FakeRunner.Printing(Answer)))[1];

        // Ni aunque venga una: es «ahora + 5 horas» y cambia en cada consulta
        Assert.Equal(2, others.Windows.Count);
        Assert.All(others.Windows, window => Assert.Null(window.ResetsAt));
    }

    [Fact]
    public async Task An_unknown_kind_of_window_is_left_out()
    {
        var output = Answer.Replace("\"5h\"", "\"monthly\"");

        var gemini = (await ReadAsync(FakeRunner.Printing(output)))[0];

        Assert.Equal(TimeSpan.FromDays(7), Assert.Single(gemini.Windows).Length);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Unknown command: usage")]
    [InlineData("{}")]
    [InlineData("""{"command":{"data":{"groups":"another format"}}}""")]
    public async Task An_answer_it_does_not_understand_is_unknown(string output)
    {
        var pool = Assert.Single(await ReadAsync(FakeRunner.Printing(output)));

        Assert.Equal(DataQuality.Unknown, pool.QualityAt(FixedTime.Now, TimeSpan.FromHours(1)));
    }

    [Fact]
    public async Task A_command_that_fails_is_unknown()
    {
        var pool = Assert.Single(await ReadAsync(new FakeRunner(new CommandResult(CommandStatus.TimedOut))));

        Assert.Empty(pool.Windows);
    }

    [Fact]
    public async Task If_it_is_not_installed_there_is_no_pool() =>
        Assert.Null(await new AntigravityUsageSource(new FixedTime()).ReadAsync(new FakeRunner(new CommandResult(CommandStatus.NotFound))));

    private static async Task<IReadOnlyList<LimitPool>> ReadAsync(ICommandRunner runner) =>
        await new AntigravityUsageSource(new FixedTime()).ReadAsync(runner) ?? [];
}
