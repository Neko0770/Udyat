using System.Text.Json;
using Udyat.Core.Commands;
using Udyat.Core.Sessions;
using Udyat.Core.Usage;

namespace Udyat.Providers.OpenCode;

/// <summary>
/// Lee las últimas sesiones de OpenCode 2, de todos los proyectos. No dice si una está esperando un permiso:
/// en ese caso sale como «trabajando».
/// </summary>
public sealed class OpenCodeSessionSource(TimeProvider time) : ISessionSource
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);
    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    // Si OpenCode se cierra de golpe, la sesión se queda apuntada como «trabajando» para siempre
    private static readonly TimeSpan MaxSilence = TimeSpan.FromHours(1);

    // «parentID=null» deja fuera las de los subagentes, y «--standalone» no arranca su servicio en segundo plano
    private static readonly string[] Arguments =
    [
        "api", "session.list",
        "--param", "limit=50", "--param", "order=desc", "--param", "parentID=null", "--param", "archived=false",
        "--standalone",
    ];

    public AiTool Tool => KnownTools.OpenCode;

    public async Task<IReadOnlyList<AgentSession>?> ReadAsync(
        CommandHost host,
        CancellationToken cancellationToken = default)
    {
        var result = await host.Runner.RunAsync("opencode", Arguments, Timeout, cancellationToken);
        if (result.Status == CommandStatus.NotFound)
        {
            return [];
        }

        try
        {
            return result.Succeeded
                ? JsonSerializer.Deserialize<Answer>(result.Output, Json)?.Data?.Select(info => ToSession(info, host)).ToList()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private AgentSession ToSession(Info info, CommandHost host) => new(
        Tool,
        host.Distribution,
        info.Id,
        ToState(info),
        info.Title,
        AgentSession.ProjectFrom(info.Location?.Directory),
        info.Model?.Id,
        DateTimeOffset.FromUnixTimeMilliseconds(info.Time.Updated));

    // «busy» es cuándo empezó la última respuesta e «idle» cuándo acabó: si no ha acabado, sigue en ello
    private SessionState ToState(Info info)
    {
        if (info.Time.Busy is { } busy && !(info.Time.Idle >= busy))
        {
            var silence = time.GetUtcNow() - DateTimeOffset.FromUnixTimeMilliseconds(info.Time.Updated);
            return silence < MaxSilence ? SessionState.Working : SessionState.Stopped;
        }

        return info.Outcome switch
        {
            "failed" => SessionState.Failed,
            "interrupted" => SessionState.Stopped,
            _ => SessionState.Finished,
        };
    }

    private sealed record Answer(List<Info>? Data);

    private sealed record Info(string Id, string? Title, string? Outcome, Times Time, ModelRef? Model, Place? Location);

    private sealed record Times(long Updated, long? Busy, long? Idle);

    private sealed record ModelRef(string? Id);

    private sealed record Place(string? Directory);
}
