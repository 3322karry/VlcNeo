using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace VlcNeo.ViewModels;

public partial class ShellViewModel : ObservableObject
{
    [ObservableProperty] private string _currentPageTitle = "播放器";
}
