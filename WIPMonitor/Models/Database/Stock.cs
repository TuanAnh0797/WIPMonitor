using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using WIPMonitor.Models.Enums;

namespace WIPMonitor.Models.Database;

/// <summary>
/// Tồn bán thành phẩm theo serial. Dùng chung cho cả cánh (Door) và cabinet.
/// Serial là duy nhất toàn hệ thống.
///
/// Quy tắc nghiệp vụ:
///   - Vệ sinh cánh/cabinet scan serial:
///       + Nếu serial chưa có  -> tạo record mới, Status = Ready.
///       + Nếu serial đã có    -> chỉ cập nhật lại DateTimeInsert (và đưa về Ready nếu trước đó Assembled).
///   - Lắp ráp scan serial:
///       + Nếu serial có và đang Ready -> Status = Assembled, ghi DateTimeConsumed + ConsumedLineId.
///       + Nếu không tìm thấy           -> KHÔNG làm gì cả.
///
/// Tồn hiển thị của một Line = số serial Status = Ready có SourceLineId = line đó,
/// tách theo ProductType và Model.
/// </summary>
public class Stock
{
    [Key]
    public int Id { get; set; }

    /// <summary>
    /// Serial duy nhất toàn hệ thống (đánh index unique).
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string Serial { get; set; } = string.Empty;

    /// <summary>
    /// Loại: Door (cánh) hay Cabinet.
    /// </summary>
    public ProductType ProductType { get; set; }

    /// <summary>
    /// Model.
    ///   - Cabinet: 12 ký tự đầu của serial (bắt đầu "NR").
    ///   - Door   : tra từ bảng DoorMaster theo serial.
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string Model { get; set; } = string.Empty;

    /// <summary>
    /// Line đã vệ sinh ra serial này (dùng để tính tồn hiển thị theo line).
    /// </summary>
    public int SourceLineId { get; set; }

    /// <summary>
    /// Trạng thái: Ready (chờ lắp) / Assembled (đã lắp, ẩn khỏi UI).
    /// </summary>
    public StockStatus Status { get; set; } = StockStatus.Ready;

    /// <summary>
    /// Thời điểm vào hệ thống (lần vệ sinh gần nhất).
    /// </summary>
    public DateTime DateTimeInsert { get; set; } = DateTime.Now;

    /// <summary>
    /// Line đã lắp ráp tiêu thụ serial này (null nếu chưa lắp).
    /// </summary>
    public int? ConsumedLineId { get; set; }

    /// <summary>
    /// Thời điểm lắp ráp (null nếu chưa lắp).
    /// </summary>
    public DateTime? DateTimeConsumed { get; set; }

    // ===== Hiển thị (không lưu DB) =====
    [NotMapped]
    public string DateTimeInsertDisplay => DateTimeInsert.ToString("dd/MM/yyyy HH:mm:ss");

    [NotMapped]
    public string DateTimeConsumedDisplay => DateTimeConsumed?.ToString("dd/MM/yyyy HH:mm:ss") ?? "";

    /// <summary>Tên line nguồn để hiển thị (gán khi load, không lưu DB).</summary>
    [NotMapped]
    public string SourceLineName { get; set; } = string.Empty;
}
