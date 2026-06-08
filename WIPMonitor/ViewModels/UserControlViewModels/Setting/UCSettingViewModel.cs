using CommunityToolkit.Mvvm.ComponentModel;

namespace WIPMonitor.ViewModels.UserControlViewModels.Setting;

public partial class UCSettingViewModel : ObservableObject
{
    public UCLineSettingViewModel LineSetting { get; }
    public UCDoorMapViewModel DoorMap { get; }

    public UCSettingViewModel(UCLineSettingViewModel lineSetting, UCDoorMapViewModel doorMap)
    {
        LineSetting = lineSetting;
        DoorMap = doorMap;
    }
}
