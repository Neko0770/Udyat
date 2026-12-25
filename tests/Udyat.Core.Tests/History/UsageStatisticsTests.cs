using Udyat.Core.History;

namespace Udyat.Core.Tests.History;

public class UsageStatisticsTests
{
    private static readonly DateTimeOffset Monday = new(2026, 1, 5, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Reset = Monday.AddDays(2);

    [Fact]
    public void Adds_up_what_is_spent_each_day()
    {
        var statistics = From(
            Sample(Monday, used: 10), // Lo que ya llevaba no se sabe de qué día es
            Sample(Monday.AddHours(1), used: 15),
            Sample(Monday.AddHours(2), used: 18),
            Sample(Monday.AddDays(1), used: 30));

        Assert.Equal([null, 8, 12], statistics.Days.Select(day => day.Percent));
        Assert.Equal(new DateOnly(2026, 1, 6), statistics.Days[^1].Day);
    }

    [Fact]
    public void After_a_reset_it_counts_from_zero_and_knows_what_was_left()
    {
        var statistics = From(
            Sample(Reset.AddHours(-2), used: 60),
            Sample(Reset.AddHours(1), used: 5, Reset.AddDays(7)));

        Assert.Equal(5, statistics.Days.Sum(day => day.Percent));
        Assert.Equal((40, 1), (statistics.AverageLeftover, statistics.Resets));
    }

    [Fact]
    public void If_the_last_reading_was_long_before_the_reset_what_was_left_is_unknown() =>
        Assert.Null(From(Sample(Reset.AddDays(-2), used: 60), Sample(Reset.AddHours(1), used: 5)).AverageLeftover);

    [Fact]
    public void A_reset_made_by_the_user_is_not_a_leftover()
    {
        var statistics = From(Sample(Reset.AddHours(-3), used: 95), Sample(Reset.AddHours(-2), used: 2));

        Assert.Equal(2, statistics.Days.Sum(day => day.Percent));
        Assert.Null(statistics.AverageLeftover);
    }

    [Fact]
    public void A_small_correction_is_not_a_reset()
    {
        Assert.Equal(0, Spent(1.04, 0.69));
        Assert.Equal(2, Spent(10, 9.5, 12)); // Baja 0,5 y sube 2,5: en total, 2

        static double? Spent(params double[] used) =>
            From([.. used.Select((percent, hour) => Sample(Monday.AddHours(hour), percent))]).Days[^1].Percent;
    }

    [Fact]
    public void Knows_since_when_it_counts() => Assert.Equal(Monday, From(Sample(Monday, used: 10)).Since);

    [Fact]
    public void The_day_changes_at_midnight_on_this_pc()
    {
        var zone = TimeZoneInfo.CreateCustomTimeZone("example", TimeSpan.FromHours(2), null, null);
        var late = new DateTimeOffset(2026, 1, 5, 23, 0, 0, TimeSpan.Zero); // Allí ya es día 6

        var statistics = UsageStatistics.From(
            [Sample(late.AddHours(-2), used: 1), Sample(late, used: 4)], new DateOnly(2026, 1, 6), 2, zone);

        Assert.Equal([0, 3], statistics.Days.Select(day => day.Percent));
    }

    private static UsageStatistics From(params UsageSample[] samples) =>
        UsageStatistics.From(samples, DateOnly.FromDateTime(samples[^1].ReadAt.Date), 3, TimeZoneInfo.Utc);

    private static UsageSample Sample(DateTimeOffset at, double used, DateTimeOffset? reset = null) =>
        new("example", TimeSpan.FromDays(7), at, used, reset ?? Reset);
}
