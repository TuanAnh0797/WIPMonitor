using CommunityToolkit.Mvvm.ComponentModel;
using WIPMonitor.Models.Database;

namespace WIPMonitor.Service;

public partial class UserSession : ObservableObject
{
    [ObservableProperty] private User? currentUser;

    public string Role => CurrentUser?.Role ?? "Guest";
    public bool IsLoggedIn => CurrentUser != null;
}
