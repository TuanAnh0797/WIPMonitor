using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using WIPMonitor.Service;

namespace WIPMonitor.ViewModels.FormViewModels;

public partial class LoginWindowViewModel : ObservableObject
{
    [ObservableProperty] private string userID = "";
    [ObservableProperty] private string password = "";
    [ObservableProperty] private bool isRemember = true;
    [ObservableProperty] private string status = "";

    private readonly AuthorizationService _auth;

    public LoginWindowViewModel(AuthorizationService auth)
    {
        _auth = auth;
    }

    [RelayCommand]
    private async Task Login()
    {
        Status = "";
        bool ok = await _auth.LoginAsync(UserID, Password, IsRemember);
        if (ok)
            WeakReferenceMessenger.Default.Send(new CloseWindowMessage());
        else
            Status = "Sai tài khoản hoặc mật khẩu!";
    }

    [RelayCommand]
    private void Close()
    {
        WeakReferenceMessenger.Default.Send(new CloseWindowMessage());
    }
}

public class CloseWindowMessage { }
