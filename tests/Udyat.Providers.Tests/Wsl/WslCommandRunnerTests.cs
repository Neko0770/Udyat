using Udyat.Core.Commands;
using Udyat.Providers.Wsl;

namespace Udyat.Providers.Tests.Wsl;

public class WslCommandRunnerTests
{
    [Fact]
    public async Task Skips_what_bash_prints_before_the_command()
    {
        var result = await RunAsync(FakeRunner.Printing("Welcome!\nudyat-output\n1.2.3\n"));

        Assert.True(result.Succeeded);
        Assert.Equal("1.2.3\n", result.Output);
    }

    [Fact]
    public async Task A_command_that_is_not_there_is_not_found()
    {
        var result = await RunAsync(FakeRunner.Printing("Welcome!\n"));

        Assert.Equal(CommandStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task Asks_the_distribution_by_its_name()
    {
        var runner = FakeRunner.Printing("");

        await RunAsync(runner);

        Assert.Equal(["--distribution", "Ubuntu", "--exec", "bash", "-lic"], runner.Arguments.Take(5));
        Assert.EndsWith("example '--flag' 'it'\\''s';; esac", runner.Arguments[5]);
    }

    private static Task<CommandResult> RunAsync(ICommandRunner windows) =>
        new WslCommandRunner(windows, "Ubuntu").RunAsync("example", ["--flag", "it's"], TimeSpan.FromSeconds(1));
}
