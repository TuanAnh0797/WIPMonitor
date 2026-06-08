using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace WIPMonitor.Models.Database;

/// <summary>
/// Tài khoản đăng nhập. Giữ nguyên cấu trúc như dự án mẫu (SetSupply).
/// </summary>
public partial class User : ObservableObject
{
    public string UserID { get; set; } = string.Empty;

    [ObservableProperty]
    private string userName = string.Empty;

    [ObservableProperty]
    private string passWord = string.Empty;

    [ObservableProperty]
    private string role = string.Empty;
}
