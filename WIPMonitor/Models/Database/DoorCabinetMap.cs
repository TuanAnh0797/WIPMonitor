using System;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;

namespace WIPMonitor.Models.Database;

/// <summary>
/// Master: ánh xạ model cabinet -> model cánh (door) kèm SỐ LƯỢNG cánh cần cho 1 cabinet.
/// Quan hệ nhiều-nhiều: 1 model cabinet có thể cần nhiều model cánh (mỗi model 1 dòng, có Quantity riêng);
/// 1 model cánh cũng dùng cho nhiều model cabinet.
/// Ràng buộc: cặp (CabinetModel + DoorModel) là duy nhất.
///
/// Dùng ở khâu lắp ráp khi trạm chỉ gửi mã cabinet: tra tất cả dòng của model cabinet đó,
/// với mỗi dòng trừ <Quantity> cánh Ready (cũ nhất trước) của model cánh tương ứng.
/// </summary>
public partial class DoorCabinetMap : ObservableObject
{
    [Key]
    public int Id { get; set; }

    /// <summary>Model cabinet (12 ký tự đầu serial cabinet).</summary>
    [ObservableProperty]
    private string cabinetModel = string.Empty;

    /// <summary>Model cánh tương ứng (12 ký tự đầu serial cánh).</summary>
    [ObservableProperty]
    private string doorModel = string.Empty;

    /// <summary>Số lượng cánh của model này cần cho 1 cabinet (mặc định 1).</summary>
    [ObservableProperty]
    private int quantity = 1;

    public DateTime? UpdateTime { get; set; }
}
