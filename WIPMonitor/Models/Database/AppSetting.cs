using System.ComponentModel.DataAnnotations;

namespace WIPMonitor.Models.Database;

/// <summary>
/// Cấu hình chung của ứng dụng, lưu dạng key-value.
/// Hiện dùng cho: MaxFontSize (cỡ font tối đa trên màn hình Home).
/// </summary>
public class AppSetting
{
    [Key]
    [MaxLength(100)]
    public string Key { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Value { get; set; } = string.Empty;
}
