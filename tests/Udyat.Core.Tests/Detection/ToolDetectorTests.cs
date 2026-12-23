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
    public async Task Tools_keep_their_order()
    {
        var second = new ToolDefinition(new AiTool("second", "Second"), "second");
        var detector = new ToolDetector(new FakeRunner(new CommandResult(CommandStatus.NotFound)));

        var tools = await detector.DetectAsync([Example, second]);

        Assert.Equal(["example", "second"], tools.Select(tool => tool.Tool.Id));
    }

    private static async Task<DetectedTool> DetectAsync(CommandResult result) =>
        Assert.Single(await new ToolDetector(new FakeRunner(result)).DetectAsync([Example]));

    // Contesta siempre lo mismo sin lanzar ningún programa
    private sealed class FakeRunner(CommandResult result) : ICommandRunner
    {
        public Task<CommandResult> RunAsync(
            string command,
            IReadOnlyList<string> arguments,
            TimeSpan timeout,
            CancellationToken cancellationToken = default) => Task.FromResult(result);
    }
}
