using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace WIPMonitor.Models.Home;

/// <summary>
/// 1 dòng tồn gộp theo model.
/// </summary>
public partial class ModelStockItem : ObservableObject
{
    public string Model { get; set; } = string.Empty;

    [ObservableProperty]
    private int quantity;
}

/// <summary>
/// 1 dòng chi tiết: serial + thời gian vào hệ thống (dùng chung cho cả cánh và cabinet).
/// Serial đã bao gồm model (12 ký tự đầu) nên không hiển thị model riêng.
/// </summary>
public class UnitItem
{
    public string Serial { get; set; } = string.Empty;
    public string TimeDisplay { get; set; } = string.Empty;
}

/// <summary>
/// Hiển thị 1 Line trên màn hình Home. Cả cánh và cabinet đều có:
///   - danh sách từng đơn vị (model + serial, cũ nhất lên đầu) có phân trang riêng
///   - tổng hợp số lượng theo model
/// </summary>
public partial class LineStockView : ObservableObject
{
    public int LineId { get; set; }
    public string LineName { get; set; } = string.Empty;

    [ObservableProperty] private int doorTotal;
    [ObservableProperty] private int cabinetTotal;

    public int PageSize { get; set; } = 20;

    // ===== CÁNH =====
    public List<UnitItem> AllDoorUnits { get; set; } = new();
    public ObservableCollection<UnitItem> DoorUnits { get; } = new();
    public ObservableCollection<ModelStockItem> DoorItems { get; } = new();

    [ObservableProperty] private int doorPage = 1;
    [ObservableProperty] private int doorTotalPages = 1;
    [ObservableProperty] private string doorPageInfo = "1/1";

    public void BuildDoorPage()
    {
        DoorTotalPages = Math.Max(1, (int)Math.Ceiling(AllDoorUnits.Count / (double)PageSize));
        if (DoorPage > DoorTotalPages) DoorPage = DoorTotalPages;
        if (DoorPage < 1) DoorPage = 1;
        DoorUnits.Clear();
        foreach (var u in AllDoorUnits.Skip((DoorPage - 1) * PageSize).Take(PageSize)) DoorUnits.Add(u);
        DoorPageInfo = $"{DoorPage}/{DoorTotalPages}";
        NextDoorPageCommand.NotifyCanExecuteChanged();
        PrevDoorPageCommand.NotifyCanExecuteChanged();
    }

    private bool CanDoorPrev() => DoorPage > 1;
    private bool CanDoorNext() => DoorPage < DoorTotalPages;

    [RelayCommand(CanExecute = nameof(CanDoorPrev))]
    private void PrevDoorPage() { DoorPage--; BuildDoorPage(); }

    [RelayCommand(CanExecute = nameof(CanDoorNext))]
    private void NextDoorPage() { DoorPage++; BuildDoorPage(); }

    // ===== CABINET =====
    public List<UnitItem> AllCabinetUnits { get; set; } = new();
    public ObservableCollection<UnitItem> CabinetUnits { get; } = new();
    public ObservableCollection<ModelStockItem> CabinetItems { get; } = new();

    [ObservableProperty] private int cabinetPage = 1;
    [ObservableProperty] private int cabinetTotalPages = 1;
    [ObservableProperty] private string cabinetPageInfo = "1/1";

    public void BuildCabinetPage()
    {
        CabinetTotalPages = Math.Max(1, (int)Math.Ceiling(AllCabinetUnits.Count / (double)PageSize));
        if (CabinetPage > CabinetTotalPages) CabinetPage = CabinetTotalPages;
        if (CabinetPage < 1) CabinetPage = 1;
        CabinetUnits.Clear();
        foreach (var u in AllCabinetUnits.Skip((CabinetPage - 1) * PageSize).Take(PageSize)) CabinetUnits.Add(u);
        CabinetPageInfo = $"{CabinetPage}/{CabinetTotalPages}";
        NextCabinetPageCommand.NotifyCanExecuteChanged();
        PrevCabinetPageCommand.NotifyCanExecuteChanged();
    }

    private bool CanCabPrev() => CabinetPage > 1;
    private bool CanCabNext() => CabinetPage < CabinetTotalPages;

    [RelayCommand(CanExecute = nameof(CanCabPrev))]
    private void PrevCabinetPage() { CabinetPage--; BuildCabinetPage(); }

    [RelayCommand(CanExecute = nameof(CanCabNext))]
    private void NextCabinetPage() { CabinetPage++; BuildCabinetPage(); }
}

/// <summary>
/// 1 dòng serial khi xem chi tiết model (popup drill-down).
/// </summary>
public class SerialItem
{
    public string Serial { get; set; } = string.Empty;
    public string TimeDisplay { get; set; } = string.Empty;
}
