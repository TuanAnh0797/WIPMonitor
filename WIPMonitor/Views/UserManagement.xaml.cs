using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using WIPMonitor.ViewModels.FormViewModels;

namespace WIPMonitor.Views;

public partial class UserManagement : Window
{
    public UserManagement()
    {
        InitializeComponent();
        DataContext = App.ServiceProvider.GetRequiredService<UserManagementViewModel>();
    }
}
