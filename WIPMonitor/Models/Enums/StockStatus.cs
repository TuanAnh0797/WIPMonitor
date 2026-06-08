using System;

namespace WIPMonitor.Models.Enums;

/// <summary>
/// Trạng thái của một serial trong tồn (Stock).
///   - Ready     : đã vệ sinh xong, đang chờ lắp ráp -> hiển thị trong tồn trên UI
///   - Assembled : đã được lắp ráp tiêu thụ          -> KHÔNG hiển thị trên UI nhưng vẫn lưu DB để truy vết
/// </summary>
public enum StockStatus
{
    Ready = 0,
    Assembled = 1
}
