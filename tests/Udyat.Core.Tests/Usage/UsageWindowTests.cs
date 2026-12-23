using Udyat.Core.Usage;

namespace Udyat.Core.Tests.Usage;

public class UsageWindowTests
{
    private static readonly DateTimeOffset Reset = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(0, 100)]
    [InlineData(23.5, 76.5)]
    [InlineData(100, 0)]
    [InlineData(120, 0)] // Pasarse del límite no deja un porcentaje negativo
    [InlineData(-30, 100)]
    public void RemainingPercent_stays_between_0_and_100(double used, double expected)
    {
        var window = new UsageWindow(TimeSpan.FromHours(5), used, Reset);

        Assert.Equal(expected, window.RemainingPercent);
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)] // Justo a la hora ya cuenta como reiniciado
    [InlineData(1, true)]
    public void HasReset_compares_with_the_given_time(int minutesAfterReset, bool expected)
    {
        var window = new UsageWindow(TimeSpan.FromHours(5), 50, Reset);

        Assert.Equal(expected, window.HasReset(Reset.AddMinutes(minutesAfterReset)));
    }

    [Fact]
    public void Without_a_reset_time_it_never_counts_as_reset()
    {
        var window = new UsageWindow(TimeSpan.FromHours(5), 0, ResetsAt: null);

        Assert.False(window.HasReset(Reset));
    }
}
