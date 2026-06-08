using System.Windows;
using System.Windows.Controls;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using WIPMonitor.ViewModels.FormViewModels;

namespace WIPMonitor.Views;

public partial class LoginWindow : Window
{
    private readonly LoginWindowViewModel _vm;

    public LoginWindow()
    {
        InitializeComponent();
        _vm = App.ServiceProvider.GetRequiredService<LoginWindowViewModel>();
        DataContext = _vm;
        WeakReferenceMessenger.Default.Register<CloseWindowMessage>(this, (r, m) => Close());
    }

    private void Pwd_PasswordChanged(object sender, RoutedEventArgs e)
    {
        _vm.Password = ((PasswordBox)sender).Password;
    }
}
