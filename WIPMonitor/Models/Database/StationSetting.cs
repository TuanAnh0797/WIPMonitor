using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using CommunityToolkit.Mvvm.ComponentModel;
using WIPMonitor.Models.Enums;

namespace WIPMonitor.Models.Database;

/// <summary>
/// Cấu hình một trạm (Station) thuộc một Line.
/// Mỗi trạm là một điểm đọc PLC độc lập: có IP/Port + bộ thanh ghi riêng.
/// Hỗ trợ cả 2 kịch bản:
///   - 3 PLC riêng  : các station có IPAddress khác nhau.
///   - 1 PLC dùng chung: các station cùng IPAddress/Port nhưng khác địa chỉ thanh ghi.
/// </summary>
public partial class StationSetting : ObservableObject
{
    [Key]
    public int Id { get; set; }

    /// <summary>
    /// Line chứa trạm này.
    /// </summary>
    public int LineId { get; set; }

    [ForeignKey(nameof(LineId))]
    public LineSetting? Line { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Loại công đoạn: Door / Cabinet / Assembly. Quyết định cặp thanh ghi nào được dùng.
    /// Observable để UI bật/tắt ô cấu hình ngay khi đổi loại trạm.
    /// </summary>
    [ObservableProperty]
    private StationType stationType;

    // ===== Kết nối PLC =====
    [Required]
    [MaxLength(50)]
    public string IPAddress { get; set; } = string.Empty;

    public int Port { get; set; }

    // ===== Thanh ghi (giống PLCSetting trong dự án mẫu) =====
    /// <summary>Địa chỉ bit trigger: PLC bật lên báo có dữ liệu mới cần đọc.</summary>
    public int AddressTrigger { get; set; }

    /// <summary>Địa chỉ thanh ghi data (vùng chứa serial scan).</summary>
    public int AddressData { get; set; }

    /// <summary>Số register data cần đọc.</summary>
    public int TotalRegisterData { get; set; }

    /// <summary>
    /// (Chỉ dùng cho trạm Assembly) Địa chỉ vùng data thứ 2 - chứa serial CÁNH.
    /// Vùng data chính (AddressData) ở trạm Assembly chứa serial CABINET.
    /// Nếu vùng cánh đọc lên rỗng -> coi như chỉ gửi cabinet (tra master).
    /// </summary>
    public int AddressDataDoor { get; set; }

    /// <summary>(Chỉ dùng cho trạm Assembly) Số register của vùng data cánh.</summary>
    public int TotalRegisterDoor { get; set; }

    /// <summary>Bit báo đọc xong (confirm), nếu PLC yêu cầu.</summary>
    public int AddressConfirmFinalReadData { get; set; }

    /// <summary>Bit alive: app ghi để báo còn sống.</summary>
    public int AddressAlive { get; set; }

    /// <summary>
    /// Trạm có hoạt động không. IsUse = false thì không đọc PLC cho trạm này.
    /// </summary>
    public bool IsUse { get; set; } = true;

    public DateTime InsertTime { get; set; } = DateTime.Now;
    public DateTime? UpdateTime { get; set; }
}
