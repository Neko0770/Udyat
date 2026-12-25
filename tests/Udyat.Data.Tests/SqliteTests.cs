using Udyat.Core.Usage;

namespace Udyat.Data.Tests;

public sealed class SqliteTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("udyat-tests-");
    private readonly string _file;

    public SqliteTests() => _file = Path.Combine(_folder.FullName, "new", "udyat.db");

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public void The_last_reading_of_each_pool_comes_back_whole()
    {
        var history = OpenHistory();
        history.Add([Pool("first", used: 10), Pool("second", used: 20)]);
        history.Add([Pool("first", used: 15, minutes: 5)]);

        var latest = OpenHistory().LoadLatest(); // Como si se hubiera cerrado y abierto Udyat

        Assert.Equal(["first", "second"], latest.Select(pool => pool.Id));
        Assert.Equal(Pool("first", used: 15, minutes: 5).Windows, latest[0].Windows);
        Assert.Equal([new AiTool("first", "Name of first")], latest[0].Tools);
        Assert.Equal(Now.AddMinutes(5), latest[0].ReadAt);
    }

    [Fact]
    public void Readings_come_back_in_order_and_are_not_repeated()
    {
        var history = OpenHistory();
        history.Add([Pool("example", used: 15, minutes: 5)]);
        history.Add([Pool("example", used: 10)]);
        history.Add([Pool("example", used: 10)]); // La última buena, que se vuelve a enseñar si falla la consulta

        var week = history.Load(Now).Where(sample => sample.Length == TimeSpan.FromDays(7));

        Assert.Equal([10, 15], week.Select(sample => sample.UsedPercent));
        Assert.All(history.Load(Now.AddMinutes(1)), sample => Assert.Equal(Now.AddMinutes(5), sample.ReadAt));
    }

    [Fact]
    public void Very_old_readings_are_deleted()
    {
        var history = OpenHistory();
        history.Add([Pool("example", used: 10, minutes: -60 * 24 * 181)]);

        Assert.Empty(history.Load(DateTimeOffset.UnixEpoch));
    }

    [Fact]
    public void A_pool_without_limits_is_not_saved()
    {
        var history = OpenHistory();
        history.Add([LimitPool.Unknown(new AiTool("example", "Example"), Now)]);

        Assert.Empty(history.LoadLatest());
    }

    [Fact]
    public void A_broken_file_is_kept_aside_and_a_new_one_is_started()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
        File.WriteAllText(_file, new string('x', 5000));

        Assert.Empty(OpenHistory().LoadLatest());
        Assert.True(File.Exists(_file + ".bak"));
    }

    [Fact]
    public void Alerts_are_on_until_they_are_turned_off()
    {
        Assert.True(new SqliteSettings(new UdyatDatabase(_file)).AlertsEnabled);

        new SqliteSettings(new UdyatDatabase(_file)).AlertsEnabled = false;
        Assert.False(new SqliteSettings(new UdyatDatabase(_file)).AlertsEnabled);

        new SqliteSettings(new UdyatDatabase(_file)).AlertsEnabled = true;
        Assert.True(new SqliteSettings(new UdyatDatabase(_file)).AlertsEnabled);
    }

    private SqliteUsageHistory OpenHistory() => new(new UdyatDatabase(_file), new FixedTime());

    private static LimitPool Pool(string id, double used, int minutes = 0) => new(
        id,
        "Pool " + id,
        [new AiTool(id, "Name of " + id)],
        [
            new UsageWindow(TimeSpan.FromHours(5), used / 2, null),
            new UsageWindow(TimeSpan.FromDays(7), used, Now.AddDays(3)),
        ],
        Now.AddMinutes(minutes));

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
