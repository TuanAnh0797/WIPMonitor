using System;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;

namespace WIPMonitor.Models.Database;

/// <summary>
/// Master: 1 model cabinet -> tối đa 10 model cánh (door) tương ứng, mỗi model 1 cột.
/// Tỉ lệ cố định 1:1 cho mỗi cột (1 cabinet cần đúng 1 cánh của mỗi door model được khai báo).
/// Cột nào để trống thì bỏ qua (không trừ).
/// Ràng buộc: CabinetModel là duy nhất (mỗi cabinet model chỉ có 1 dòng master).
///
/// Dùng ở khâu lắp ráp khi trạm chỉ gửi mã cabinet: tra dòng master của model cabinet đó,
/// với mỗi door model có giá trị, trừ 1 cánh Ready (cũ nhất trước) của model cánh tương ứng.
/// </summary>
public partial class DoorCabinetMap : ObservableObject
{
    [Key]
    public int Id { get; set; }

    /// <summary>Model cabinet (12 ký tự đầu serial cabinet). Duy nhất.</summary>
    [ObservableProperty]
    private string cabinetModel = string.Empty;

    // ===== 10 cột model cánh tương ứng (để trống = bỏ qua) =====
    [ObservableProperty] private string doorModel1 = string.Empty;
    [ObservableProperty] private string doorModel2 = string.Empty;
    [ObservableProperty] private string doorModel3 = string.Empty;
    [ObservableProperty] private string doorModel4 = string.Empty;
    [ObservableProperty] private string doorModel5 = string.Empty;
    [ObservableProperty] private string doorModel6 = string.Empty;
    [ObservableProperty] private string doorModel7 = string.Empty;
    [ObservableProperty] private string doorModel8 = string.Empty;
    [ObservableProperty] private string doorModel9 = string.Empty;
    [ObservableProperty] private string doorModel10 = string.Empty;

    public DateTime? UpdateTime { get; set; }

    /// <summary>
    /// Trả về danh sách model cánh có giá trị (đã trim, bỏ cột trống).
    /// </summary>
    public System.Collections.Generic.IEnumerable<string> GetDoorModels()
    {
        var all = new[]
        {
            DoorModel1, DoorModel2, DoorModel3, DoorModel4, DoorModel5,
            DoorModel6, DoorModel7, DoorModel8, DoorModel9, DoorModel10
        };
        foreach (var d in all)
        {
            var t = d?.Trim();
            if (!string.IsNullOrEmpty(t)) yield return t;
        }
    }
}
