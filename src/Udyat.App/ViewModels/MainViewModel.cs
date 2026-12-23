using CommunityToolkit.Mvvm.ComponentModel;

namespace Udyat.App.ViewModels;

public partial class MainViewModel : ObservableObject
{
    public string Version { get; } = typeof(MainViewModel).Assembly.GetName().Version?.ToString(3) ?? "";
}
