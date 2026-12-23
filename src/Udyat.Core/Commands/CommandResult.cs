namespace Udyat.Core.Commands;

/// <summary>Cómo acabó un comando.</summary>
public enum CommandStatus
{
    /// <summary>Terminó por su cuenta. Que fuera bien o mal lo dice el código de salida.</summary>
    Finished,

    /// <summary>Ese comando no existe en este PC.</summary>
    NotFound,

    /// <summary>Tardó demasiado y se cerró.</summary>
    TimedOut,
}

/// <summary>Resultado de ejecutar un comando.</summary>
public sealed record CommandResult(CommandStatus Status, int ExitCode = 0, string Output = "", string Error = "")
{
    /// <summary>Terminó y sin errores.</summary>
    public bool Succeeded => Status == CommandStatus.Finished && ExitCode == 0;
}
