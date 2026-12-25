using Udyat.Core.Usage;

namespace Udyat.Core.Tests.Usage;

public class PaceTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void At_a_slow_pace_something_is_left() =>
        Assert.Equal(new Pace(null, 50), At(hours: 2, used: 20)); // 10 % cada hora: 50 % en las 5 horas

    [Fact]
    public void At_a_fast_pace_it_runs_out_before_the_reset() =>
        Assert.Equal(new Pace(Start.AddHours(2.5), 0), At(hours: 2, used: 80)); // 40 % cada hora: el 20 % dura media

    [Theory]
    [InlineData(0.1, 5)] // Acaba de empezar
    [InlineData(2, 100)] // Ya se ha acabado
    [InlineData(6, 50)] // Ya se ha reiniciado
    public void Sometimes_it_cannot_be_known(double hours, double used) => Assert.Null(At(hours, used));

    [Fact]
    public void Without_a_reset_time_it_is_unknown() =>
        Assert.Null(Pace.Of(new UsageWindow(TimeSpan.FromHours(5), 20, null), Start, Start));

    private static Pace? At(double hours, double used)
    {
        var now = Start.AddHours(hours);
        return Pace.Of(new UsageWindow(TimeSpan.FromHours(5), used, Start.AddHours(5)), now, now);
    }
}
