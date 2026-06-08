using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace WIPMonitor.Models.Database;

/// <summary>
/// Cấu hình một Line sản xuất. Mỗi Line sở hữu nhiều Station (trạm).
/// </summary>
public class LineSetting
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string LineName { get; set; } = string.Empty;

    /// <summary>
    /// Line có chạy nền không (đọc PLC, cộng/trừ tồn).
    /// IsUse = false thì toàn bộ station của line ngừng đọc PLC.
    /// </summary>
    public bool IsUse { get; set; } = true;

    /// <summary>
    /// Có hiển thị line này trên màn hình Main không.
    /// Ẩn (IsVisible = false) CHỈ ẩn UI; phần đọc PLC và cộng/trừ tồn vẫn chạy bình thường khi IsUse = true.
    /// </summary>
    public bool IsVisible { get; set; } = true;

    /// <summary>
    /// Thứ tự hiển thị trên màn hình Main.
    /// </summary>
    public int DisplayOrder { get; set; }

    public DateTime InsertTime { get; set; } = DateTime.Now;
    public DateTime? UpdateTime { get; set; }

    /// <summary>
    /// Các trạm thuộc line này.
    /// </summary>
    public List<StationSetting> Stations { get; set; } = new();
}
