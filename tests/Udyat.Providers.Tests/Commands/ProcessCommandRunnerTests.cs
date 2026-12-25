using Udyat.Core.Commands;
using Udyat.Providers.Commands;

namespace Udyat.Providers.Tests.Commands;

public class ProcessCommandRunnerTests
{
    private static readonly TimeSpan LongTimeout = TimeSpan.FromMinutes(1);

    private readonly ProcessCommandRunner _runner = new(Path.GetTempPath());

    [Fact]
    public async Task Returns_what_the_command_prints()
    {
        // «dotnet» está seguro donde se pasan estos tests
        var result = await _runner.RunAsync("dotnet", ["--version"], LongTimeout);

        Assert.True(result.Succeeded);
        Assert.Matches(@"^\d+\.\d+", result.Output);
    }

    [Fact]
    public async Task A_command_that_fails_keeps_its_exit_code()
    {
        var result = await _runner.RunAsync("dotnet", ["this-command-does-not-exist"], LongTimeout);

        Assert.Equal(CommandStatus.Finished, result.Status);
        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task A_command_that_does_not_exist_is_not_found()
    {
        var result = await _runner.RunAsync("udyat-no-such-command", [], LongTimeout);

        Assert.Equal(CommandStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task A_slow_command_is_closed()
    {
        var result = await RunSlowAsync(TimeSpan.FromMilliseconds(300), CancellationToken.None);

        Assert.Equal(CommandStatus.TimedOut, result.Status);
    }

    [Fact]
    public async Task Cancelling_is_not_the_same_as_timing_out()
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => RunSlowAsync(LongTimeout, cancellation.Token));
    }

    // Un comando que tarda unos 30 segundos si nadie lo cierra
    private Task<CommandResult> RunSlowAsync(TimeSpan timeout, CancellationToken cancellationToken) =>
        OperatingSystem.IsWindows()
            ? _runner.RunAsync("ping", ["-n", "30", "127.0.0.1"], timeout, cancellationToken)
            : _runner.RunAsync("sleep", ["30"], timeout, cancellationToken);
}
