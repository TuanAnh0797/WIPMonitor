using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using WIPMonitor.ViewModels.FormViewModels;

namespace WIPMonitor;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = App.ServiceProvider.GetRequiredService<MainWindowViewModel>();
    }
}
