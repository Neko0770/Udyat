using System.Text.Json;
using Udyat.Core.Commands;
using Udyat.Core.Usage;
using Udyat.Providers.Claude;

namespace Udyat.Providers.Tests.Claude;

public class ClaudeUsageSourceTests
{
    // La forma es la de «/usage» en Claude Code 2.1.353; los números son inventados. Now es el 1 de enero
    private const string Text = """
        You are currently using your subscription to power your Claude Code usage

        Current session: 24% used · 4h 55m of 5h · resets Jan 1, 4:30pm (Europe/Madrid)
        Current week (all models): 61.5% used · day 5 of 7 · resets Jan 3, 3pm (Europe/Madrid)

        What's contributing to your usage?
          99%  Turn off skills you don't use · 25k tokens per request
        """;

    [Fact]
    public async Task Session_and_week_are_two_windows_of_the_same_pool()
    {
        var pool = Assert.Single(await ReadAsync(Text));

        // En enero, Madrid va una hora por delante de UTC
        Assert.Equal(new UsageWindow(TimeSpan.FromHours(5), 24, new(2026, 1, 1, 15, 30, 0, TimeSpan.Zero)), pool.Windows[0]);
        Assert.Equal(new UsageWindow(TimeSpan.FromDays(7), 61.5, new(2026, 1, 3, 14, 0, 0, TimeSpan.Zero)), pool.Windows[1]);
        Assert.Equal(2, pool.Windows.Count);
    }

    [Theory]
    [InlineData("Dec 31, 11:59pm (UTC)", 2025)] // Acaba de reiniciarse
    [InlineData("Jan 5, 9am (UTC)", 2026)]
    [InlineData("Dec 20, 9am (UTC)", 2026)] // Este diciembre, no el que ya pasó
    public async Task The_year_is_the_closest_that_makes_sense(string reset, int year)
    {
        var pool = Assert.Single(await ReadAsync($"Current session: 10% used · resets {reset}"));

        Assert.Equal(year, Assert.Single(pool.Windows).ResetsAt?.Year);
    }

    [Theory]
    [InlineData("Current session: 10% used")]
    [InlineData("Current session: 10% used · resets soon (UTC)")]
    [InlineData("Current session: 10% used · resets Jan 5, 9am (Mars/Olympus)")]
    public async Task Without_a_clear_date_the_reset_is_left_empty(string text)
    {
        var window = Assert.Single(Assert.Single(await ReadAsync(text)).Windows);

        Assert.Equal(10, window.UsedPercent);
        Assert.Null(window.ResetsAt);
    }

    [Fact]
    public async Task A_limit_for_one_model_is_another_pool()
    {
        var pools = await ReadAsync(Text + "\nCurrent week (Example model): 5% used · resets Jan 3, 3pm (Europe/Madrid)");

        Assert.Equal(["Claude", "Example model"], pools.Select(pool => pool.Name));
    }

    [Fact]
    public async Task An_answer_without_limits_is_unknown()
    {
        Assert.Empty(Assert.Single(await ReadAsync("Total cost: $0.00")).Windows);
    }

    [Fact]
    public async Task An_answer_that_is_not_json_is_unknown()
    {
        var runner = FakeRunner.Printing("error: unknown option");

        Assert.Empty(Assert.Single(await new ClaudeUsageSource(new FixedTime()).ReadAsync(runner) ?? []).Windows);
    }

    [Fact]
    public async Task If_it_is_not_installed_there_is_no_pool() =>
        Assert.Null(await new ClaudeUsageSource(new FixedTime()).ReadAsync(new FakeRunner(new CommandResult(CommandStatus.NotFound))));

    private static async Task<IReadOnlyList<LimitPool>> ReadAsync(string text)
    {
        var output = JsonSerializer.Serialize(new { type = "result", is_error = false, result = text });
        return await new ClaudeUsageSource(new FixedTime()).ReadAsync(FakeRunner.Printing(output)) ?? [];
    }
}
