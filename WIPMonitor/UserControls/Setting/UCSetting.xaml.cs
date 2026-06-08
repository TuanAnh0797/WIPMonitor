using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using WIPMonitor.ViewModels.UserControlViewModels.Setting;

namespace WIPMonitor.UserControls.Setting;

public partial class UCSetting : UserControl
{
    public UCSetting()
    {
        InitializeComponent();
        DataContext = App.ServiceProvider.GetRequiredService<UCSettingViewModel>();
    }
}
