using Udyat.Core.Alerts;
using Udyat.Core.Sessions;
using Udyat.Core.Usage;

namespace Udyat.Core.Tests.Alerts;

public class AlertWatcherTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly AiTool Tool = new("example", "Example");

    private readonly AlertWatcher _watcher = new();

    [Fact]
    public void Warns_once_when_a_limit_gets_low_and_once_when_it_is_back()
    {
        Assert.Empty(SeeLimit(used: 70));
        Assert.IsType<LimitIsLow>(Assert.Single(SeeLimit(used: 80)));
        Assert.Empty(SeeLimit(used: 79)); // Una corrección de la IA, no un reinicio
        Assert.Empty(SeeLimit(used: 90));
        Assert.IsType<LimitIsBack>(Assert.Single(SeeLimit(used: 1)));
        Assert.Empty(SeeLimit(used: 2));
    }

    [Fact]
    public void What_was_already_low_is_not_news() => Assert.Empty(SeeLimit(used: 95));

    [Fact]
    public void A_session_that_needs_you_is_warned_once()
    {
        Assert.Empty(SeeSession(SessionState.Working));
        Assert.IsType<SessionNeedsYou>(Assert.Single(SeeSession(SessionState.NeedsYou)));
        Assert.Empty(SeeSession(SessionState.NeedsYou, title: "New title"));
        Assert.Empty(SeeSession(SessionState.Working));
        Assert.Single(SeeSession(SessionState.NeedsYou));
    }

    [Fact]
    public void If_a_tool_does_not_answer_for_a_while_it_does_not_warn_again()
    {
        SeeSession(SessionState.Working);
        SeeSession(SessionState.NeedsYou);
        _watcher.See(new SessionSnapshot([], [(Tool, null)], IsComplete: true));

        Assert.Empty(SeeSession(SessionState.NeedsYou));
    }

    [Fact]
    public void Until_every_tool_has_answered_it_says_nothing()
    {
        SeeSession(SessionState.Working);

        Assert.Empty(SeeSession(SessionState.NeedsYou, isComplete: false));
    }

    private IReadOnlyList<Alert> SeeLimit(double used) => _watcher.See(
        [LimitPool.Unknown(Tool, Now) with { Windows = [new UsageWindow(TimeSpan.FromHours(5), used, Now.AddHours(1))] }], Now);

    private IReadOnlyList<Alert> SeeSession(SessionState state, string? title = null, bool isComplete = true) =>
        _watcher.See(new SessionSnapshot([new AgentSession(Tool, null, "id", state, title)], [], isComplete));
}
