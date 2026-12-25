using Udyat.Core.Commands;
using Udyat.Providers.Wsl;

namespace Udyat.Providers.Tests.Wsl;

public class WslHostFinderTests
{
    [Fact]
    public async Task Finds_the_running_distributions_except_docker()
    {
        // Así llega lo que escribe wsl.exe: en UTF-16, con un carácter nulo tras cada letra
        var output = string.Concat("docker-desktop\r\nUbuntu\r\nDebian\r\n".Select(letter => $"{letter}\0"));

        var hosts = await new WslHostFinder(FakeRunner.Printing(output)).FindDistributionsAsync();

        Assert.Equal(["Ubuntu", "Debian"], hosts.Select(host => host.Distribution));
    }

    [Theory]
    [InlineData(CommandStatus.NotFound, 0)]
    [InlineData(CommandStatus.Finished, 1)] // Ninguna en marcha
    public async Task Without_wsl_there_are_none(CommandStatus status, int exitCode)
    {
        var windows = new FakeRunner(new CommandResult(status, exitCode, "text"));

        Assert.Empty(await new WslHostFinder(windows).FindDistributionsAsync());
    }
}
