using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Udyat.App.Localization;
using Udyat.Core.Local;

namespace Udyat.App.ViewModels;

/// <summary>Los agentes locales y el formulario para añadir otro.</summary>
public sealed partial class LocalAgentsViewModel(LocalAgentMonitor monitor, Localizer localizer) : ObservableObject
{
    public Localizer Loc => localizer;

    public ObservableCollection<LocalAgentRowViewModel> Rows { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddCommand))]
    [NotifyPropertyChangedFor(nameof(CanAdd))]
    public partial string NewName { get; set; } = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddCommand))]
    [NotifyPropertyChangedFor(nameof(CanAdd))]
    public partial string NewTarget { get; set; } = "";

    public void Refresh()
    {
        Rows.Clear();
        foreach (var status in monitor.Read())
        {
            Rows.Add(new LocalAgentRowViewModel(status, new RelayCommand(() => Remove(status.Agent)), localizer));
        }
    }

    /// <summary>Hasta que no están los dos campos, el botón de añadir no se ve.</summary>
    public bool CanAdd => !string.IsNullOrWhiteSpace(NewName) && !string.IsNullOrWhiteSpace(NewTarget);

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private void Add()
    {
        monitor.Add(NewName, NewTarget);
        NewName = NewTarget = "";
        Refresh();
    }

    private void Remove(LocalAgent agent)
    {
        monitor.Remove(agent);
        Refresh();
    }
}
