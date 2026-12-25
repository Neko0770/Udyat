namespace Udyat.Core;

/// <summary>Los ajustes del usuario. Se guardan al cambiarlos.</summary>
public interface ISettings
{
    /// <summary>Si se enseñan avisos de Windows. Al principio, sí.</summary>
    bool AlertsEnabled { get; set; }
}
