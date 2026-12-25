using CommunityToolkit.Mvvm.ComponentModel;
using Udyat.App.Localization;
using Udyat.Providers.Antigravity;

namespace Udyat.App.ViewModels;

/// <summary>El interruptor para conectar Antigravity, con la explicación de para qué sirve.</summary>
public sealed class AntigravityLinkViewModel(AntigravityConnection connection, Localizer localizer) : ObservableObject
{
    private AntigravityConnectionState _state;

    public Localizer Loc => localizer;

    /// <summary>Si Antigravity está en Windows. Si no, no hay nada que conectar.</summary>
    public bool IsInstalled { get; private set; }

    /// <summary>Si el interruptor sirve de algo. Si no, en su lugar solo queda la explicación.</summary>
    public bool CanSwitch => _state is AntigravityConnectionState.Connected or AntigravityConnectionState.Disconnected;

    public bool IsConnected
    {
        get => _state == AntigravityConnectionState.Connected;
        set
        {
            if (value != IsConnected)
            {
                Show(value ? connection.Connect() : connection.Disconnect());
            }
        }
    }

    public string Explanation => _state switch
    {
        AntigravityConnectionState.Connected => localizer.AgyConnected,
        AntigravityConnectionState.HasOtherStatusLine => localizer.AgyOtherStatusLine,
        AntigravityConnectionState.UnsupportedPath => localizer.AgyUnsupportedPath,
        AntigravityConnectionState.SettingsFailed => localizer.AgySettingsFailed,
        _ => localizer.AgyDisconnected,
    };

    public void Refresh(bool isInstalled)
    {
        IsInstalled = isInstalled;
        OnPropertyChanged(nameof(IsInstalled));
        Show(connection.Read());
    }

    private void Show(AntigravityConnectionState state)
    {
        _state = state;
        OnPropertyChanged(nameof(IsConnected));
        OnPropertyChanged(nameof(CanSwitch));
        OnPropertyChanged(nameof(Explanation));
    }
}
