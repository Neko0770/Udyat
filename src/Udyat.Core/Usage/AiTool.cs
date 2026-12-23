namespace Udyat.Core.Usage;

/// <summary>Una IA o un agente. El <paramref name="Id"/> no cambia nunca; el nombre es el que se enseña.</summary>
public sealed record AiTool(string Id, string Name);
