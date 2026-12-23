using Udyat.Core.Commands;
using Udyat.Core.Detection;
using Udyat.Core.Updates;
using Udyat.Core.Usage;

namespace Udyat.Core.Tests.Updates;

public class UpdateReaderTests
{
    private static readonly AiTool Tool = new("example", "Example");

    private readonly FakeSource _source = new();
    private readonly MovingTime _time = new();
    private readonly UpdateReader _reader;

    public UpdateReaderTests() => _reader = new UpdateReader([_source], _time);

    [Theory]
    [InlineData("2.1.10", "2.1.9", true)] // Son números, no letras: 10 es más que 9
    [InlineData("2.1.9", "2.1.9", false)]
    [InlineData("2.1.8", "2.1.9", false)]
    [InlineData("2.0.0", "2.0.0-beta.3", true)]
    [InlineData("2.0.0-beta.3", "2.0.0", false)]
    public void Knows_which_version_is_newer(string latest, string installed, bool isNewer) =>
        Assert.Equal(isNewer, UpdateReader.IsNewer(latest, installed));

    [Fact]
    public async Task Tells_the_new_version()
    {
        _source.Answer = "2.0.0";

        Assert.Equal("2.0.0", Assert.Single(await _reader.ReadAsync([Installed("1.0.0")])).Latest);
    }

    [Fact]
    public async Task Does_not_ask_again_until_six_hours_later()
    {
        _source.Answer = "2.0.0";
        await _reader.ReadAsync([Installed("1.0.0")]);
        _time.Now += TimeSpan.FromHours(5);
        await _reader.ReadAsync([Installed("1.0.0")]);

        Assert.Equal(1, _source.Reads);

        _time.Now += TimeSpan.FromHours(1);
        await _reader.ReadAsync([Installed("1.0.0")]);

        Assert.Equal(2, _source.Reads);
    }

    [Fact]
    public async Task Without_internet_it_says_nothing_and_tries_again()
    {
        Assert.Empty(await _reader.ReadAsync([Installed("1.0.0")]));
        _source.Answer = "2.0.0";

        Assert.Single(await _reader.ReadAsync([Installed("1.0.0")]));
    }

    [Fact]
    public async Task A_tool_that_is_not_installed_is_not_asked_about()
    {
        await _reader.ReadAsync([Installed(null)]);

        Assert.Equal(0, _source.Reads);
    }

    private static DetectedTool Installed(string? version) => new(
        Tool,
        new CommandHost(null, new FakeRunner(new CommandResult(CommandStatus.Finished))),
        ToolState.Ready,
        version);

    private sealed class FakeSource : ILatestVersionSource
    {
        public AiTool Tool => UpdateReaderTests.Tool;

        public string? Answer { get; set; }

        public int Reads { get; private set; }

        public Task<string?> ReadAsync(CancellationToken cancellationToken = default)
        {
            Reads++;
            return Task.FromResult(Answer);
        }
    }

    private sealed class MovingTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
