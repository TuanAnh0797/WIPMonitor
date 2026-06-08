using System.Windows;
using System.Windows.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using WIPMonitor.Service;
using WIPMonitor.UserControls.History;
using WIPMonitor.UserControls.Home;
using WIPMonitor.UserControls.Setting;
using WIPMonitor.Views;

namespace WIPMonitor.ViewModels.FormViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    [ObservableProperty] private string applicationTitle = "WIP Monitor — Tủ lạnh";
    [ObservableProperty] private UserControl? currentView;
    [ObservableProperty] private string selectedPage = "Home";
    [ObservableProperty] private string currentUser = "Guest";
    [ObservableProperty] private string avatar = "G";
    [ObservableProperty] private Visibility isLoginVisibility = Visibility.Visible;
    [ObservableProperty] private Visibility isLogoutVisibility = Visibility.Collapsed;
    [ObservableProperty] private Visibility isAdmin = Visibility.Collapsed;
    [ObservableProperty] private string statusConnectionPLC = "Disconnected";

    private readonly UserSession _session;
    private readonly AuthorizationService _auth;
    private readonly PLCService _plc;
    private readonly WIPMonitor.Interface.language.ILocalizationService _loc;

    public MainWindowViewModel(UserSession session, AuthorizationService auth, PLCService plc,
        WIPMonitor.Interface.language.ILocalizationService loc)
    {
        _session = session;
        _auth = auth;
        _plc = plc;
        _loc = loc;

        _session.PropertyChanged += (_, _) => RefreshUser();
        _plc.ConnectionSummaryChanged += (ok, total) =>
            Application.Current?.Dispatcher.Invoke(() =>
                StatusConnectionPLC = total > 0 && ok == total ? "Connected"
                    : ok > 0 ? $"{ok}/{total}" : "Disconnected");

        CurrentView = App.ServiceProvider.GetRequiredService<UCHome>();
        SelectedPage = "Home";
        ApplicationTitle = _loc.GetString("AppTitle");
        RefreshUser();
    }

    private void RefreshUser()
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher != null && !dispatcher.CheckAccess())
        {
            dispatcher.Invoke(RefreshUser);
            return;
        }

        if (_session.CurrentUser == null)
        {
            CurrentUser = "Guest";
            Avatar = "G";
            IsAdmin = Visibility.Collapsed;
            IsLoginVisibility = Visibility.Visible;
            IsLogoutVisibility = Visibility.Collapsed;
        }
        else
        {
            CurrentUser = _session.CurrentUser.UserName;
            Avatar = string.IsNullOrEmpty(CurrentUser) ? "U" : CurrentUser.Substring(0, 1).ToUpper();
            IsAdmin = _session.Role == "Admin" ? Visibility.Visible : Visibility.Collapsed;
            IsLoginVisibility = Visibility.Collapsed;
            IsLogoutVisibility = Visibility.Visible;
        }
        ShowSettingCommand.NotifyCanExecuteChanged();
        UserManagementMethodCommand.NotifyCanExecuteChanged();
    }

    private bool CanSetting() => _auth.HasRole("Admin");

    [RelayCommand]
    private void ShowHome()
    {
        CurrentView = App.ServiceProvider.GetRequiredService<UCHome>();
        SelectedPage = "Home";
    }

    [RelayCommand(CanExecute = nameof(CanSetting))]
    private void ShowSetting()
    {
        CurrentView = App.ServiceProvider.GetRequiredService<UCSetting>();
        SelectedPage = "Cài đặt";
    }

    [RelayCommand]
    private void ShowHistory()
    {
        CurrentView = App.ServiceProvider.GetRequiredService<UCHistory>();
        SelectedPage = "Lịch sử";
    }

    [RelayCommand]
    private void Login()
    {
        var w = new LoginWindow();
        w.ShowDialog();
    }

    [RelayCommand]
    private void Logout()
    {
        _auth.Logout();
        ShowHome();
    }

    [RelayCommand(CanExecute = nameof(CanSetting))]
    private void UserManagementMethod()
    {
        var w = new UserManagement();
        w.ShowDialog();
    }

    [RelayCommand]
    private void ChangeLanguage(string? lang)
    {
        if (string.IsNullOrEmpty(lang)) lang = _loc.CurrentLanguage == "vi" ? "en" : "vi";
        _loc.ChangeLanguage(lang);
        ApplicationTitle = _loc.GetString("AppTitle");
    }
}
