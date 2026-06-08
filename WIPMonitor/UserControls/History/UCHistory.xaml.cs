using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using WIPMonitor.ViewModels.UserControlViewModels.History;

namespace WIPMonitor.UserControls.History;

public partial class UCHistory : UserControl
{
    public UCHistory()
    {
        InitializeComponent();
        DataContext = App.ServiceProvider.GetRequiredService<UCHistoryViewModel>();
    }
}
