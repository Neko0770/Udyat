using Udyat.Core.Commands;

namespace Udyat.Providers.Tests;

/// <summary>Contesta siempre lo mismo sin lanzar ningún programa.</summary>
internal sealed class FakeRunner(CommandResult result) : ICommandRunner
{
    public static FakeRunner Printing(string output) => new(new CommandResult(CommandStatus.Finished, Output: output));

    /// <summary>Los argumentos de la última llamada.</summary>
    public IReadOnlyList<string> Arguments { get; private set; } = [];

    public Task<CommandResult> RunAsync(
        string command,
        IReadOnlyList<string> arguments,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        Arguments = arguments;
        return Task.FromResult(result);
    }
}

/// <summary>Un reloj parado, para que los tests den siempre lo mismo.</summary>
internal sealed class FixedTime : TimeProvider
{
    public static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Now;
}
