using Udyat.Core.Usage;

namespace Udyat.Core.Tests.Usage;

public class LimitPoolTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan MaxAge = TimeSpan.FromMinutes(30);

    [Fact]
    public void Tightest_is_the_window_with_less_left()
    {
        var pool = Pool([FiveHours(used: 20), Week(used: 90)]);

        Assert.Equal(TimeSpan.FromDays(7), pool.TightestAt(Now)?.Length);
    }

    [Fact]
    public void Tightest_ignores_windows_that_already_reset()
    {
        // La de 5 horas estaba al 100 %, pero ya se ha reiniciado: no puede ser la que te pare
        var pool = Pool([FiveHours(used: 100, resetsIn: -1), Week(used: 40)]);

        Assert.Equal(TimeSpan.FromDays(7), pool.TightestAt(Now)?.Length);
    }

    [Fact]
    public void Without_windows_the_limit_is_unknown()
    {
        var pool = Pool([]);

        Assert.Null(pool.TightestAt(Now));
        Assert.Equal(DataQuality.Unknown, pool.QualityAt(Now, MaxAge));
    }

    [Theory]
    [InlineData(false, DataQuality.Official)]
    [InlineData(true, DataQuality.Estimated)]
    public void A_recent_reading_says_where_it_comes_from(bool estimated, DataQuality expected)
    {
        var pool = Pool([Week(used: 40)]) with { IsEstimated = estimated };

        Assert.Equal(expected, pool.QualityAt(Now, MaxAge));
    }

    [Fact]
    public void A_reading_older_than_the_maximum_is_old()
    {
        var pool = Pool([Week(used: 40)]) with { ReadAt = Now - MaxAge - TimeSpan.FromSeconds(1) };

        Assert.Equal(DataQuality.Old, pool.QualityAt(Now, MaxAge));
    }

    [Fact]
    public void A_recent_reading_is_old_if_a_window_has_reset_since()
    {
        var pool = Pool([FiveHours(used: 80, resetsIn: 0), Week(used: 40)]);

        Assert.Equal(DataQuality.Old, pool.QualityAt(Now, MaxAge));
    }

    private static UsageWindow FiveHours(double used, int resetsIn = 60) =>
        new(TimeSpan.FromHours(5), used, Now.AddMinutes(resetsIn));

    private static UsageWindow Week(double used) => new(TimeSpan.FromDays(7), used, Now.AddDays(3));

    private static LimitPool Pool(IReadOnlyList<UsageWindow> windows) =>
        new("example", "Example", [new AiTool("example", "Example")], windows, Now);
}
