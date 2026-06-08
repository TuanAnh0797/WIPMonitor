using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using WIPMonitor.ViewModels.UserControlViewModels.Home;

namespace WIPMonitor.UserControls.Home;

public partial class UCHome : UserControl
{
    public UCHome()
    {
        InitializeComponent();
        DataContext = App.ServiceProvider.GetRequiredService<UCHomeViewModel>();
    }
}
