using System.Text.RegularExpressions;
using Udyat.Core.Commands;
using Udyat.Core.Sessions;
using Udyat.Core.Usage;

namespace Udyat.Providers.Antigravity;

/// <summary>
/// Lee las conversaciones de Antigravity con «agy conversations list», que solo dice cuáles están abiertas. Si
/// Udyat está conectado, lo demás (qué hacen, dónde y con qué modelo) lo va contando el propio Antigravity.
/// Las cerradas no se enseñan: van mezcladas con las de los subagentes.
/// </summary>
public sealed partial class AntigravitySessionSource(AntigravityStatusFolder statuses, TimeProvider time) : ISessionSource
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

    public AiTool Tool => KnownTools.Antigravity;

    public async Task<IReadOnlyList<AgentSession>?> ReadAsync(
        CommandHost host,
        CancellationToken cancellationToken = default)
    {
        // Sin «--limit 0» solo salen las 20 que más ocupan, no las últimas
        var result = await host.Runner.RunAsync(
            "agy",
            ["conversations", "list", "--limit", "0"],
            Timeout,
            cancellationToken);

        if (result.Status == CommandStatus.NotFound)
        {
            return [];
        }

        statuses.RemoveOld(time.GetUtcNow());
        return result.Succeeded
            ? OpenPattern().Matches(result.Output)
                .Select(match => ToSession(match.Groups["id"].Value, match.Groups["title"].Value, host))
                .ToList()
            : null;
    }

    private AgentSession ToSession(string id, string title, CommandHost host)
    {
        var last = host.Distribution is null ? statuses.Find(id) : null; // El Antigravity de WSL no se conecta

        return new AgentSession(
            Tool,
            host.Distribution,
            id,
            last?.Status.State ?? SessionState.Open,
            title is "" or "(untitled)" ? null : title,
            last?.Status.Project,
            last?.Status.Model,
            last?.At);
    }

    // ID                                    SIZE     MODIFIED          STATUS  TITLE
    // 00000000-0000-0000-0000-000000000000  1.4 MB   2026-01-01 12:00  active  Example
    [GeneratedRegex(
        @"^(?<id>[0-9a-f-]{36})[ \t]+[\d.,]+ ?[KMGT]?i?B[ \t]+\d{4}-\d{2}-\d{2} \d{2}:\d{2}[ \t]+active\b[ \t]*(?<title>[^\r\n]*)",
        RegexOptions.Multiline)]
    private static partial Regex OpenPattern();
}
