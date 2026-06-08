using System;

namespace WIPMonitor.Service;

/// <summary>
/// Bus sự kiện đơn giản, đăng ký Singleton.
/// Dùng để thông báo cho các ViewModel khác (Home...) tự làm mới khi cấu hình line/station thay đổi.
/// </summary>
public class AppEvents
{
    /// <summary>Phát ra sau khi người dùng ấn Save ở màn Cài đặt và cấu hình đã được áp dụng.</summary>
    public event Action? ConfigChanged;

    public void RaiseConfigChanged() => ConfigChanged?.Invoke();
}
