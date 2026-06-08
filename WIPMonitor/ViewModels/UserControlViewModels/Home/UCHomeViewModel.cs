using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WIPMonitor.Database;
using WIPMonitor.Models.Database;
using WIPMonitor.Models.Enums;
using WIPMonitor.Models.Home;
using WIPMonitor.Service;

namespace WIPMonitor.ViewModels.UserControlViewModels.Home;

public partial class UCHomeViewModel : ObservableObject
{
    private readonly IServiceProvider _provider;
    private readonly StockService _stockService;
    private readonly AppEvents _events;
    private readonly PLCService _plc;

    /// <summary>Danh sách trạng thái kết nối PLC để hiển thị (đèn xanh/đỏ).</summary>
    public ObservableCollection<PlcConnectionInfo> Connections { get; } = new();

    /// <summary>Danh sách line cho phần checkbox ẩn/hiện.</summary>
    public ObservableCollection<LineToggle> LineToggles { get; } = new();

    /// <summary>Các line đang hiển thị (đã lọc theo IsVisible/checkbox).</summary>
    public ObservableCollection<LineStockView> VisibleLines { get; } = new();

    // Drill-down
    [ObservableProperty] private bool isDetailOpen;
    [ObservableProperty] private string detailTitle = "";
    public ObservableCollection<SerialItem> DetailSerials { get; } = new();

    // Số tủ cabinet hiển thị tối đa trên mỗi line (vượt thì cuộn)
    public int[] CabinetLimitOptions { get; } = new[] { 10, 20, 50, 100, 500 };
    [ObservableProperty] private int cabinetDisplayLimit = 10;

    partial void OnCabinetDisplayLimitChanged(int value) => RefreshVisible();

    // Cỡ font tối đa (đọc từ AppSetting) - dùng giới hạn Viewbox khi ít line
    [ObservableProperty] private double maxFontSize = 48;

    // Trần chiều cao cho Viewbox cụm Cánh (chặn không cho phóng quá to khi ít line)
    public double DoorViewboxMaxHeight => MaxFontSize * 9;

    partial void OnMaxFontSizeChanged(double value) => OnPropertyChanged(nameof(DoorViewboxMaxHeight));

    // Font danh sách tủ cabinet, scale theo số line đang hiển thị (bậc)
    [ObservableProperty] private double cabinetListFontSize = 12;

    // Cỡ chữ thời gian insert dưới mỗi serial (cài đặt được)
    [ObservableProperty] private double timeFontSize = 9;

    public UCHomeViewModel(IServiceProvider provider, StockService stockService, AppEvents events, PLCService plc)
    {
        _provider = provider;
        _stockService = stockService;
        _events = events;
        _plc = plc;

        _stockService.StockChanged += OnStockChanged;
        _events.ConfigChanged += OnConfigChanged;
        _plc.ConnectionsChanged += OnConnectionsChanged;
        LoadMaxFontSize();
        LoadLines();
        RefreshConnections(_plc.GetConnections());
    }

    private void OnConnectionsChanged(IReadOnlyList<PlcConnectionInfo> list)
        => Application.Current?.Dispatcher.Invoke(() => RefreshConnections(list));

    private void RefreshConnections(IReadOnlyList<PlcConnectionInfo> list)
    {
        Connections.Clear();
        foreach (var c in list) Connections.Add(c);
    }

    [RelayCommand]
    private void ShowPlcReason(PlcConnectionInfo? info)
    {
        if (info == null) return;
        if (info.IsConnected)
            MessageBox.Show($"{info.Endpoint}\n\nĐang kết nối bình thường.", "Trạng thái PLC",
                MessageBoxButton.OK, MessageBoxImage.Information);
        else
            MessageBox.Show($"{info.Endpoint}\n\nNguyên nhân: {(string.IsNullOrWhiteSpace(info.Reason) ? "Mất kết nối" : info.Reason)}",
                "Lỗi kết nối PLC", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void LoadMaxFontSize()
    {
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var s = db.AppSettings.AsNoTracking().FirstOrDefault(x => x.Key == "MaxFontSize");
        if (s != null && double.TryParse(s.Value, out var v) && v > 0) MaxFontSize = v;

        var tf = db.AppSettings.AsNoTracking().FirstOrDefault(x => x.Key == "TimeFontSize");
        if (tf != null && double.TryParse(tf.Value, out var tv) && tv > 0) TimeFontSize = tv;

        var cp = db.AppSettings.AsNoTracking().FirstOrDefault(x => x.Key == "CabinetPageDefault");
        if (cp != null && int.TryParse(cp.Value, out var cpv) && cpv > 0) CabinetDisplayLimit = cpv;
    }

    private void OnConfigChanged()
    {
        // Cấu hình line/station vừa được Save -> tải lại cỡ font + danh sách line + tồn ngay.
        Application.Current?.Dispatcher.Invoke(() =>
        {
            LoadMaxFontSize();
            LoadLines();
        });
    }

    private void OnStockChanged(int lineId)
    {
        Application.Current?.Dispatcher.Invoke(RefreshVisible);
    }

    private void LoadLines()
    {
        LineToggles.Clear();
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var lines = db.Lines.AsNoTracking().OrderBy(l => l.DisplayOrder).ToList();
        foreach (var l in lines)
        {
            var t = new LineToggle { LineId = l.Id, LineName = l.LineName, IsVisible = l.IsVisible };
            t.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(LineToggle.IsVisible))
                {
                    PersistVisible(t.LineId, t.IsVisible);
                    RefreshVisible();
                }
            };
            LineToggles.Add(t);
        }
        RefreshVisible();
    }

    private void PersistVisible(int lineId, bool visible)
    {
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var line = db.Lines.FirstOrDefault(l => l.Id == lineId);
        if (line != null) { line.IsVisible = visible; db.SaveChanges(); }
    }

    public void RefreshVisible()
    {
        VisibleLines.Clear();
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Font danh sách tủ cabinet theo số line đang hiển thị (bậc), chặn theo MaxFontSize.
        int visibleCount = LineToggles.Count(x => x.IsVisible);
        double baseFont = visibleCount <= 1 ? 22
                        : visibleCount == 2 ? 17
                        : visibleCount == 3 ? 13
                        : visibleCount == 4 ? 11
                        : 10;
        CabinetListFontSize = Math.Min(baseFont, MaxFontSize);

        foreach (var t in LineToggles.Where(x => x.IsVisible))
        {
            var view = new LineStockView { LineId = t.LineId, LineName = t.LineName };

            var ready = db.Stocks.AsNoTracking()
                .Where(s => s.SourceLineId == t.LineId && s.Status == StockStatus.Ready)
                .ToList();

            var wings = ready.Where(s => s.ProductType == ProductType.Door).ToList();
            var cabinets = ready.Where(s => s.ProductType == ProductType.Cabinet).ToList();

            view.PageSize = CabinetDisplayLimit;

            // CÁNH: danh sách từng cánh (cũ nhất trước) + phân trang + tổng hợp theo model
            view.AllDoorUnits = wings
                .OrderBy(s => s.DateTimeInsert)
                .Select(s => new UnitItem { Serial = s.Serial, TimeDisplay = s.DateTimeInsertDisplay })
                .ToList();
            view.BuildDoorPage();
            foreach (var g in wings.GroupBy(s => s.Model).OrderBy(g => g.Key))
                view.DoorItems.Add(new ModelStockItem { Model = g.Key, Quantity = g.Count() });

            // CABINET: danh sách từng tủ (cũ nhất trước) + phân trang + tổng hợp theo model
            view.AllCabinetUnits = cabinets
                .OrderBy(s => s.DateTimeInsert)
                .Select(s => new UnitItem { Serial = s.Serial, TimeDisplay = s.DateTimeInsertDisplay })
                .ToList();
            view.BuildCabinetPage();
            foreach (var g in cabinets.GroupBy(s => s.Model).OrderBy(g => g.Key))
                view.CabinetItems.Add(new ModelStockItem { Model = g.Key, Quantity = g.Count() });

            view.DoorTotal = wings.Count;
            view.CabinetTotal = cabinets.Count;
            VisibleLines.Add(view);
        }
    }

    /// <summary>
    /// Mở chi tiết serial của 1 model. Tham số dạng "lineId|type|model".
    /// </summary>
    [RelayCommand]
    private void ShowDetail(string? param)
    {
        if (string.IsNullOrEmpty(param)) return;
        var parts = param.Split('|');
        if (parts.Length < 3) return;
        int lineId = int.Parse(parts[0]);
        var type = (ProductType)int.Parse(parts[1]);
        var model = parts[2];

        DetailSerials.Clear();
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var list = db.Stocks.AsNoTracking()
            .Where(s => s.SourceLineId == lineId && s.ProductType == type
                        && s.Model == model && s.Status == StockStatus.Ready)
            .OrderByDescending(s => s.DateTimeInsert)
            .ToList();

        foreach (var s in list)
            DetailSerials.Add(new SerialItem { Serial = s.Serial, TimeDisplay = s.DateTimeInsertDisplay });

        DetailTitle = $"{model} ({(type == ProductType.Door ? "Cánh" : "Cabinet")}) — {DetailSerials.Count} serial";
        IsDetailOpen = true;
    }

    [RelayCommand]
    private void CloseDetail() => IsDetailOpen = false;
}

public partial class LineToggle : ObservableObject
{
    public int LineId { get; set; }
    public string LineName { get; set; } = "";
    [ObservableProperty] private bool isVisible;
}
