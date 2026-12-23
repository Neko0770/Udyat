using Udyat.Core.Commands;
using Udyat.Providers.Wsl;

namespace Udyat.Providers.Tests.Wsl;

public class WslHostFinderTests
{
    [Fact]
    public async Task Finds_windows_and_the_running_distributions_except_docker()
    {
        // Así llega lo que escribe wsl.exe: en UTF-16, con un carácter nulo tras cada letra
        var output = string.Concat("docker-desktop\r\nUbuntu\r\nDebian\r\n".Select(letter => $"{letter}\0"));

        var hosts = await new WslHostFinder(FakeRunner.Printing(output)).FindAsync();

        Assert.Equal([null, "Ubuntu", "Debian"], hosts.Select(host => host.Distribution));
    }

    [Theory]
    [InlineData(CommandStatus.NotFound, 0)]
    [InlineData(CommandStatus.Finished, 1)] // Ninguna en marcha
    public async Task Without_wsl_there_is_only_windows(CommandStatus status, int exitCode)
    {
        var hosts = await new WslHostFinder(new FakeRunner(new CommandResult(status, exitCode, "text"))).FindAsync();

        Assert.Null(Assert.Single(hosts).Distribution);
    }
}
