using Udyat.Core.Commands;
using Udyat.Core.Usage;

namespace Udyat.Core.Detection;

/// <summary>Una IA que Udyat sabe buscar y el comando con el que se comprueba.</summary>
public sealed record ToolDefinition(AiTool Tool, string Command);

/// <summary>Situación de una IA en este PC.</summary>
public enum ToolState
{
    /// <summary>El comando no existe.</summary>
    NotInstalled,

    /// <summary>El comando existe, pero falla o no contesta a tiempo.</summary>
    NotResponding,

    /// <summary>Instalada y funcionando.</summary>
    Ready,
}

/// <param name="Tool">La IA.</param>
/// <param name="Host">Dónde se ha buscado.</param>
/// <param name="State">Su situación.</param>
/// <param name="Version">Versión instalada, o nulo si no se ha podido saber.</param>
public sealed record DetectedTool(AiTool Tool, CommandHost Host, ToolState State, string? Version = null);
