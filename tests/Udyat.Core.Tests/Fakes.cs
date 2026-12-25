using Udyat.Core.Commands;

namespace Udyat.Core.Tests;

/// <summary>Contesta lo que se le diga sin lanzar ningún programa.</summary>
internal sealed class FakeRunner(CommandResult result) : ICommandRunner
{
    public CommandResult Result { get; set; } = result;

    public Task<CommandResult> RunAsync(
        string command,
        IReadOnlyList<string> arguments,
        TimeSpan timeout,
        CancellationToken cancellationToken = default) => Task.FromResult(Result);
}

/// <summary>Los sitios que se le digan, sin mirar si hay WSL.</summary>
internal sealed class FakeHosts(ICommandRunner windows, params CommandHost[] distributions) : IHostFinder
{
    public CommandHost Windows { get; } = new(null, windows);

    public List<CommandHost> Distributions { get; } = [.. distributions];

    public Task<IReadOnlyList<CommandHost>> FindDistributionsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<CommandHost>>(Distributions.ToList());
}
