using System.Runtime.CompilerServices;
using Udyat.Core.Commands;
using Udyat.Core.Usage;

namespace Udyat.Core.Sessions;

/// <param name="Sessions">Las sesiones, con las que te necesitan primero.</param>
/// <param name="Failed">IAs de las que no se han podido leer, y dónde.</param>
/// <param name="IsComplete">Si ya han contestado todas las IAs.</param>
public sealed record SessionSnapshot(
    IReadOnlyList<AgentSession> Sessions,
    IReadOnlyList<(AiTool Tool, string? Distribution)> Failed,
    bool IsComplete);

/// <summary>
/// Lee las sesiones de todas las IAs a la vez. Al revés que con los límites, si una consulta falla no se
/// enseña lo anterior: un «trabajando» de hace un rato engaña más que no decir nada.
/// </summary>
public sealed class SessionReader(IHostFinder hosts, IReadOnlyList<ISessionSource> sources, TimeProvider time)
{
    // Las cerradas hace más tiempo ya no dicen nada de lo que está pasando ahora
    private static readonly TimeSpan MaxAge = TimeSpan.FromDays(1);

    private readonly Dictionary<(AiTool Tool, string? Distribution), IReadOnlyList<AgentSession>?> _answers = [];

    /// <summary>
    /// Todas las sesiones que se conocen, una vez por cada IA que contesta y otra al final con las de WSL.
    /// De las que aún no han contestado se enseña lo de la lectura anterior.
    /// </summary>
    public async IAsyncEnumerable<SessionSnapshot> ReadAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        // Con Task.Run, lanzar los comandos no ocupa el hilo de la interfaz
        var inWsl = Task.Run(() => AskWslAsync(cancellationToken));
        var inWindows = sources.Select(source => Task.Run(() => AskAsync(source, hosts.Windows, cancellationToken))).ToList();

        await foreach (var answer in Task.WhenEach(inWindows))
        {
            Keep(await answer);
            yield return Show(isComplete: false);
        }

        var answers = await inWsl;
        foreach (var old in _answers.Keys.Where(key => key.Distribution is not null).ToList())
        {
            _answers.Remove(old); // Puede que esa distribución ya no esté en marcha
        }

        foreach (var answer in answers)
        {
            Keep(answer);
        }

        yield return Show(isComplete: true);
    }

    private static async Task<Answer> AskAsync(ISessionSource source, CommandHost host, CancellationToken cancellationToken) =>
        new(source.Tool, host.Distribution, await source.ReadAsync(host, cancellationToken));

    private async Task<Answer[]> AskWslAsync(CancellationToken cancellationToken)
    {
        var distributions = await hosts.FindDistributionsAsync(cancellationToken);

        return await Task.WhenAll(distributions.SelectMany(host =>
            sources.Select(source => AskAsync(source, host, cancellationToken))));
    }

    private void Keep(Answer answer) => _answers[(answer.Tool, answer.Distribution)] = answer.Sessions;

    private SessionSnapshot Show(bool isComplete)
    {
        var oldest = time.GetUtcNow() - MaxAge;
        return new SessionSnapshot(
            _answers.Values.SelectMany(sessions => sessions ?? [])
                .Where(session => session.IsLive || session.ActiveAt >= oldest)
                .OrderBy(session => session.State)
                .ThenByDescending(session => session.ActiveAt)
                .ToList(),
            _answers.Where(answer => answer.Value is null).Select(answer => answer.Key).ToList(),
            isComplete);
    }

    private sealed record Answer(AiTool Tool, string? Distribution, IReadOnlyList<AgentSession>? Sessions);
}
