using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using WIPMonitor.Database;
using WIPMonitor.Models.Database;

namespace WIPMonitor.ViewModels.FormViewModels;

public partial class UserManagementViewModel : ObservableObject
{
    private readonly IServiceProvider _provider;

    public ObservableCollection<User> Users { get; } = new();

    [ObservableProperty] private string newUserId = "";
    [ObservableProperty] private string newUserName = "";
    [ObservableProperty] private string newPassword = "";
    [ObservableProperty] private string newRole = "Operator";

    public UserManagementViewModel(IServiceProvider provider)
    {
        _provider = provider;
        Load();
    }

    private void Load()
    {
        Users.Clear();
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        foreach (var u in db.Users.ToList()) Users.Add(u);
    }

    [RelayCommand]
    private void Add()
    {
        if (string.IsNullOrWhiteSpace(NewUserId)) return;
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (db.Users.Any(u => u.UserID == NewUserId)) return;
        db.Users.Add(new User { UserID = NewUserId, UserName = NewUserName, PassWord = NewPassword, Role = NewRole });
        db.SaveChanges();
        NewUserId = NewUserName = NewPassword = "";
        Load();
    }

    [RelayCommand]
    private void Delete(User? user)
    {
        if (user == null) return;
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var u = db.Users.FirstOrDefault(x => x.UserID == user.UserID);
        if (u != null) { db.Users.Remove(u); db.SaveChanges(); }
        Load();
    }

    /// <summary>Đổi quyền (Role) cho user - lưu ngay giá trị Role hiện tại trên lưới.</summary>
    [RelayCommand]
    private void SaveRole(User? user)
    {
        if (user == null) return;
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var u = db.Users.FirstOrDefault(x => x.UserID == user.UserID);
        if (u != null)
        {
            u.Role = user.Role;
            db.SaveChanges();
            System.Windows.MessageBox.Show($"Đã cập nhật quyền cho {u.UserID} thành {u.Role}.",
                "Người dùng", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
        }
    }

    /// <summary>Đổi mật khẩu cho user - nhập qua hộp thoại.</summary>
    [RelayCommand]
    private void ChangePassword(User? user)
    {
        if (user == null) return;
        var dlg = new WIPMonitor.Views.ChangePasswordDialog(user.UserID);
        if (dlg.ShowDialog() != true) return;

        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var u = db.Users.FirstOrDefault(x => x.UserID == user.UserID);
        if (u != null)
        {
            u.PassWord = dlg.NewPassword;
            db.SaveChanges();
            System.Windows.MessageBox.Show($"Đã đổi mật khẩu cho {u.UserID}.",
                "Người dùng", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
        }
    }
}
