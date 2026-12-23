using Udyat.Core.Commands;
using Udyat.Core.Usage;

namespace Udyat.Core.Sessions;

/// <param name="Sessions">Las sesiones, con las que te necesitan primero.</param>
/// <param name="Failed">IAs de las que no se han podido leer, y dónde.</param>
public sealed record SessionSnapshot(
    IReadOnlyList<AgentSession> Sessions,
    IReadOnlyList<(AiTool Tool, string? Distribution)> Failed);

/// <summary>
/// Lee las sesiones de todas las IAs. Al revés que con los límites, si una consulta falla no se enseña lo
/// anterior: un «trabajando» de hace un rato engaña más que no decir nada.
/// </summary>
public sealed class SessionReader(IHostFinder finder, IReadOnlyList<ISessionSource> sources, TimeProvider time)
{
    // Las cerradas hace más tiempo ya no dicen nada de lo que está pasando ahora
    private static readonly TimeSpan MaxAge = TimeSpan.FromDays(1);

    public async Task<SessionSnapshot> ReadAsync(CancellationToken cancellationToken = default)
    {
        var hosts = await finder.FindAsync(cancellationToken);
        var answers = await Task.WhenAll(hosts.SelectMany(host => sources.Select(async source =>
            (source.Tool, host.Distribution, Sessions: await source.ReadAsync(host, cancellationToken)))));

        var oldest = time.GetUtcNow() - MaxAge;
        return new SessionSnapshot(
            answers.SelectMany(answer => answer.Sessions ?? [])
                .Where(session => session.IsLive || session.ActiveAt >= oldest)
                .OrderBy(session => session.State)
                .ThenByDescending(session => session.ActiveAt)
                .ToList(),
            answers.Where(answer => answer.Sessions is null)
                .Select(answer => (answer.Tool, answer.Distribution))
                .ToList());
    }
}
