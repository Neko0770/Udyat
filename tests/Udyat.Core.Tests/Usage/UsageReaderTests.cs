using Udyat.Core.Commands;
using Udyat.Core.Detection;
using Udyat.Core.Usage;

namespace Udyat.Core.Tests.Usage;

public class UsageReaderTests
{
    private static readonly AiTool Installed = new("installed", "Installed");
    private static readonly AiTool Missing = new("missing", "Missing");

    [Fact]
    public async Task Only_the_tools_that_work_are_read()
    {
        var installed = new FakeSource(Installed);
        var missing = new FakeSource(Missing);
        var reader = new UsageReader(
            new ToolDetector(new OnlyInstalledRunner()),
            [new ToolDefinition(Missing, "missing"), new ToolDefinition(Installed, "installed")],
            [installed, missing]);

        var snapshot = await reader.ReadAsync();

        Assert.Equal([ToolState.NotInstalled, ToolState.Ready], snapshot.Tools.Select(tool => tool.State));
        Assert.Equal("installed", Assert.Single(snapshot.Pools).Id);
        Assert.False(missing.WasRead);
    }

    private sealed class OnlyInstalledRunner : ICommandRunner
    {
        public Task<CommandResult> RunAsync(
            string command,
            IReadOnlyList<string> arguments,
            TimeSpan timeout,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new CommandResult(command == "installed" ? CommandStatus.Finished : CommandStatus.NotFound));
    }

    private sealed class FakeSource(AiTool tool) : IUsageSource
    {
        public AiTool Tool => tool;

        public bool WasRead { get; private set; }

        public Task<IReadOnlyList<LimitPool>> ReadAsync(CancellationToken cancellationToken = default)
        {
            WasRead = true;
            return Task.FromResult<IReadOnlyList<LimitPool>>([LimitPool.Unknown(tool, DateTimeOffset.UnixEpoch)]);
        }
    }
}
