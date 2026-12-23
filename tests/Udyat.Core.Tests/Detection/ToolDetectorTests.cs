using Udyat.Core.Commands;
using Udyat.Core.Detection;
using Udyat.Core.Usage;

namespace Udyat.Core.Tests.Detection;

public class ToolDetectorTests
{
    private static readonly ToolDefinition Example = new(new AiTool("example", "Example"), "example");

    [Theory]
    [InlineData("2.1.340 (Claude Code)", "2.1.340")]
    [InlineData("v1.5.22\r\n", "1.5.22")]
    [InlineData("example version 1.20.0-beta.3", "1.20.0-beta.3")]
    [InlineData("ok", null)] // Funciona, pero no dice su versión: no se inventa
    public async Task A_tool_that_answers_is_ready(string output, string? version)
    {
        var tool = await DetectAsync(new CommandResult(CommandStatus.Finished, Output: output));

        Assert.Equal(ToolState.Ready, tool.State);
        Assert.Equal(version, tool.Version);
    }

    [Fact]
    public async Task A_missing_command_is_not_installed()
    {
        var tool = await DetectAsync(new CommandResult(CommandStatus.NotFound));

        Assert.Equal(ToolState.NotInstalled, tool.State);
    }

    [Theory]
    [InlineData(CommandStatus.TimedOut, 0)]
    [InlineData(CommandStatus.Finished, 1)]
    public async Task A_command_that_fails_is_not_responding(CommandStatus status, int exitCode)
    {
        var tool = await DetectAsync(new CommandResult(status, exitCode, "1.2.3"));

        Assert.Equal(ToolState.NotResponding, tool.State);
        Assert.Null(tool.Version);
    }

    [Fact]
    public async Task Windows_goes_first_and_wsl_only_has_what_is_installed()
    {
        var second = new ToolDefinition(new AiTool("second", "Second"), "second");
        var windows = new CommandHost(null, new FakeRunner(new CommandResult(CommandStatus.NotFound)));
        var empty = new CommandHost("Empty", new FakeRunner(new CommandResult(CommandStatus.NotFound)));
        var ubuntu = new CommandHost("Ubuntu", new FakeRunner(new CommandResult(CommandStatus.Finished)));

        var tools = await new ToolDetector(new FakeHosts(windows, empty, ubuntu)).DetectAsync([Example, second]);

        Assert.Equal(
            [("example", null), ("second", null), ("example", "Ubuntu"), ("second", "Ubuntu")],
            tools.Select(tool => (tool.Tool.Id, tool.Host.Distribution)));
    }

    private static async Task<DetectedTool> DetectAsync(CommandResult result) =>
        Assert.Single(await new ToolDetector(new FakeHosts(new CommandHost(null, new FakeRunner(result)))).DetectAsync([Example]));
}
