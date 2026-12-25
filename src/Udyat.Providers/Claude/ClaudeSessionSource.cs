using System.Text.Json;
using Udyat.Core.Commands;
using Udyat.Core.Sessions;
using Udyat.Core.Usage;

namespace Udyat.Providers.Claude;

/// <summary>Lee las sesiones de Claude Code con «claude agents --json»: las abiertas y las de segundo plano.</summary>
public sealed class ClaudeSessionSource(ClaudeTranscripts transcripts) : ISessionSource
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);
    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public AiTool Tool => KnownTools.Claude;

    public async Task<IReadOnlyList<AgentSession>?> ReadAsync(
        CommandHost host,
        CancellationToken cancellationToken = default)
    {
        var result = await host.Runner.RunAsync("claude", ["agents", "--json", "--all"], Timeout, cancellationToken);
        if (result.Status == CommandStatus.NotFound)
        {
            return [];
        }

        try
        {
            return result.Succeeded
                ? JsonSerializer.Deserialize<List<Entry>>(result.Output, Json)?
                    .Where(entry => AgentSession.ProjectFrom(entry.Cwd) != UdyatFolders.QueriesName) // Es Udyat leyendo los límites
                    .Select(entry => ToSession(entry, host))
                    .ToList()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private AgentSession ToSession(Entry entry, CommandHost host)
    {
        // El registro de las sesiones de WSL está dentro de la distribución: de esas no se sabe el modelo
        var transcript = host.Distribution is null && entry.SessionId is { } id ? transcripts.Find(id) : null;

        return new AgentSession(
            Tool,
            host.Distribution,
            entry.SessionId ?? entry.Id ?? "",
            ToState(entry),
            entry.Name,
            AgentSession.ProjectFrom(entry.Cwd),
            transcript?.Model,
            transcript?.WrittenAt
                ?? (entry.StartedAt is { } started ? DateTimeOffset.FromUnixTimeMilliseconds(started) : null));
    }

    // «state» solo lo tienen las de segundo plano, y es más preciso; «status» es el del programa abierto
    private static SessionState ToState(Entry entry) => (entry.State, entry.Status) switch
    {
        ("blocked", _) or (_, "waiting") => SessionState.NeedsYou,
        ("failed", _) => SessionState.Failed,
        ("stopped", _) => SessionState.Stopped,
        ("done", _) => SessionState.Finished,
        ("working", _) or (_, "busy") => SessionState.Working,
        (_, "idle") => SessionState.Idle,
        _ => SessionState.Open,
    };

    private sealed record Entry(
        string? Id,
        string? SessionId,
        string? Name,
        string? Cwd,
        string? State,
        string? Status,
        long? StartedAt);
}
