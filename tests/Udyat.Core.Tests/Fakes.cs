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
internal sealed class FakeHosts(params CommandHost[] hosts) : IHostFinder
{
    public List<CommandHost> Hosts { get; } = [.. hosts];

    public Task<IReadOnlyList<CommandHost>> FindAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<CommandHost>>(Hosts.ToList());
}
