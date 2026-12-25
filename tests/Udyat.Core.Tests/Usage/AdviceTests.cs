using Udyat.Core.Usage;

namespace Udyat.Core.Tests.Usage;

public class AdviceTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Prefers_what_would_be_lost_at_the_reset()
    {
        // A la primera le queda más, pero tiene casi toda la semana por delante
        var advice = Choose(Pool("much", Week(used: 20, daysLeft: 6)), Pool("soon", Week(used: 50, daysLeft: 1)));

        Assert.Equal((AdviceKind.Use, "soon", 50.0), (advice?.Kind, advice?.Pool.Id, advice?.RemainingPercent));
        Assert.Equal(Now.AddDays(1), advice?.ResetsAt);
    }

    [Fact]
    public void The_five_hour_window_also_counts()
    {
        var advice = Choose(
            Pool("stopped", Week(used: 10, daysLeft: 1), FiveHours(used: 95, hoursLeft: 1)),
            Pool("free", Week(used: 50, daysLeft: 3.5), FiveHours(used: 40, hoursLeft: 1)));

        Assert.Equal(("free", 50.0), (advice?.Pool.Id, advice?.RemainingPercent));
        Assert.Null(advice?.ResetsAt); // Va justo a su ritmo: no le sobra nada
    }

    [Fact]
    public void A_window_that_has_reset_is_full_again() =>
        Assert.Equal((AdviceKind.Use, 100.0), Kind(Choose(Pool("example", Week(used: 100, daysLeft: -1)))));

    [Fact]
    public void If_nothing_is_left_it_suggests_the_one_that_does_not_say() =>
        Assert.Equal(AdviceKind.Try, Choose(Pool("empty", Week(used: 95, daysLeft: 1)), Pool("unknown"))?.Kind);

    [Fact]
    public void Otherwise_it_waits_for_the_first_one_to_come_back()
    {
        var advice = Choose(
            Pool("late", Week(used: 100, daysLeft: 2), FiveHours(used: 100, hoursLeft: 1)),
            Pool("early", Week(used: 100, daysLeft: 1)));

        Assert.Equal((AdviceKind.Wait, "early", Now.AddDays(1)), (advice?.Kind, advice?.Pool.Id, advice?.ResetsAt));
    }

    [Fact]
    public void Without_tools_there_is_no_advice() => Assert.Null(Choose());

    private static Advice? Choose(params LimitPool[] pools) => Advice.Choose(pools, Now);

    private static (AdviceKind?, double?) Kind(Advice? advice) => (advice?.Kind, advice?.RemainingPercent);

    private static LimitPool Pool(string id, params UsageWindow[] windows) =>
        LimitPool.Unknown(new AiTool(id, id), Now) with { Windows = windows };

    private static UsageWindow Week(double used, double daysLeft) => new(TimeSpan.FromDays(7), used, Now.AddDays(daysLeft));

    private static UsageWindow FiveHours(double used, double hoursLeft) => new(TimeSpan.FromHours(5), used, Now.AddHours(hoursLeft));
}
