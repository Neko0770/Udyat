using Udyat.Core.Usage;

namespace Udyat.Core.Sessions;

/// <summary>Qué está haciendo una sesión. El orden es el de la lista: arriba, lo que te necesita.</summary>
public enum SessionState
{
    /// <summary>Parada hasta que contestes o le des permiso.</summary>
    NeedsYou,

    /// <summary>Acabó con un error.</summary>
    Failed,

    /// <summary>Trabajando.</summary>
    Working,

    /// <summary>Abierta en algún sitio, pero la IA no dice si está trabajando.</summary>
    Open,

    /// <summary>Abierta y sin hacer nada.</summary>
    Idle,

    /// <summary>Terminó lo que se le pidió.</summary>
    Finished,

    /// <summary>La has parado o se ha cortado a medias.</summary>
    Stopped,
}

/// <summary>Una conversación con una IA.</summary>
/// <param name="Tool">La IA.</param>
/// <param name="Distribution">Distribución de WSL en la que está, o nulo si es Windows.</param>
/// <param name="Id">Identificador que le da la IA.</param>
/// <param name="State">Qué está haciendo.</param>
/// <param name="Title">Su título. Solo se enseña: no se guarda ni se escribe en ningún registro.</param>
/// <param name="Project">Carpeta en la que trabaja, sin la ruta.</param>
/// <param name="Model">Modelo que usa.</param>
/// <param name="ActiveAt">Última vez que se sabe que hizo algo.</param>
public sealed record AgentSession(
    AiTool Tool,
    string? Distribution,
    string Id,
    SessionState State,
    string? Title = null,
    string? Project = null,
    string? Model = null,
    DateTimeOffset? ActiveAt = null)
{
    /// <summary>Si sigue abierta. Las demás son historia.</summary>
    public bool IsLive => State is not (SessionState.Failed or SessionState.Finished or SessionState.Stopped);

    /// <summary>El nombre de la última carpeta de una ruta, sea de Windows o de Linux.</summary>
    public static string? ProjectFrom(string? path) =>
        path?.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries).LastOrDefault();
}
