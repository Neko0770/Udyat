using System.Text.RegularExpressions;
using Udyat.Core.Commands;
using Udyat.Core.Sessions;
using Udyat.Core.Usage;

namespace Udyat.Providers.Antigravity;

/// <summary>
/// Lee las conversaciones de Antigravity con «agy conversations list». Solo dice cuáles están abiertas, no si
/// trabajan ni con qué modelo. Las cerradas no se enseñan: van mezcladas con las de los subagentes.
/// </summary>
public sealed partial class AntigravitySessionSource : ISessionSource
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

        return result.Succeeded
            ? OpenPattern().Matches(result.Output)
                .Select(match => new AgentSession(
                    Tool,
                    host.Distribution,
                    match.Groups["id"].Value,
                    SessionState.Open,
                    match.Groups["title"].Value is "" or "(untitled)" ? null : match.Groups["title"].Value))
                .ToList()
            : null;
    }

    // ID                                    SIZE     MODIFIED          STATUS  TITLE
    // 00000000-0000-0000-0000-000000000000  1.4 MB   2026-01-01 12:00  active  Example
    [GeneratedRegex(
        @"^(?<id>[0-9a-f-]{36})[ \t]+[\d.,]+ ?[KMGT]?i?B[ \t]+\d{4}-\d{2}-\d{2} \d{2}:\d{2}[ \t]+active\b[ \t]*(?<title>[^\r\n]*)",
        RegexOptions.Multiline)]
    private static partial Regex OpenPattern();
}
