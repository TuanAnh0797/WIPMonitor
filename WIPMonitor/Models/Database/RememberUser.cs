using System;

namespace WIPMonitor.Models.Database;

/// <summary>
/// Lưu thông tin "remember me" để auto-login. Giữ nguyên như dự án mẫu.
/// </summary>
public class RememberUser
{
    public int Id { get; set; }
    public string UserID { get; set; } = string.Empty;
    public string PassWord { get; set; } = string.Empty;
}
