using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using WIPMonitor.Database;
using WIPMonitor.Models.Database;
using WIPMonitor.Service;

namespace WIPMonitor.ViewModels.UserControlViewModels.History;

public partial class UCHistoryViewModel : ObservableObject
{
    private const int PageSize = 50;

    private readonly IServiceProvider _provider;
    private readonly StockService _stockService;
    private readonly ExportService _exportService;

    public ObservableCollection<Stock> Items { get; } = new();

    // Danh sách line cho ComboBox lọc (mục đầu = Tất cả, Id = -1)
    public ObservableCollection<LineFilterItem> LineOptions { get; } = new();

    [ObservableProperty] private string searchSerial = "";
    [ObservableProperty] private string filterType = "-1";     // -1 = tất cả, 0 = Door, 1 = Cabinet
    [ObservableProperty] private string filterStatus = "-1";   // -1 = tất cả, 0 = Ready, 1 = Assembled
    [ObservableProperty] private int filterLineId = -1;        // -1 = tất cả

    // ===== Phân trang =====
    [ObservableProperty] private int currentPage = 1;
    [ObservableProperty] private int totalPages = 1;
    [ObservableProperty] private int totalCount;
    [ObservableProperty] private string pageInfo = "";

    public UCHistoryViewModel(IServiceProvider provider, StockService stockService, ExportService exportService)
    {
        _provider = provider;
        _stockService = stockService;
        _exportService = exportService;
        LoadLineOptions();
        Load();
    }

    private void LoadLineOptions()
    {
        LineOptions.Clear();
        LineOptions.Add(new LineFilterItem { Id = -1, Name = "Tất cả line" });
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        foreach (var l in db.Lines.AsNoTracking().OrderBy(l => l.DisplayOrder).ToList())
            LineOptions.Add(new LineFilterItem { Id = l.Id, Name = l.LineName });
    }

    // Đổi bộ lọc -> về trang 1 rồi tải lại
    partial void OnSearchSerialChanged(string value) => ResetAndLoad();
    partial void OnFilterTypeChanged(string value) => ResetAndLoad();
    partial void OnFilterStatusChanged(string value) => ResetAndLoad();
    partial void OnFilterLineIdChanged(int value) => ResetAndLoad();

    private void ResetAndLoad()
    {
        CurrentPage = 1;
        Load();
    }

    [RelayCommand]
    private void Load()
    {
        Items.Clear();
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var q = db.Stocks.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(SearchSerial))
            q = q.Where(s => s.Serial.Contains(SearchSerial));

        int ft = ParseFilter(FilterType);
        if (ft >= 0)
            q = q.Where(s => (int)s.ProductType == ft);

        int fs = ParseFilter(FilterStatus);
        if (fs >= 0)
            q = q.Where(s => (int)s.Status == fs);

        if (FilterLineId >= 0)
            q = q.Where(s => s.SourceLineId == FilterLineId);

        TotalCount = q.Count();
        TotalPages = Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
        if (CurrentPage > TotalPages) CurrentPage = TotalPages;
        if (CurrentPage < 1) CurrentPage = 1;

        var page = q.OrderByDescending(s => s.DateTimeInsert)
            .Skip((CurrentPage - 1) * PageSize)
            .Take(PageSize)
            .ToList();

        // Map line id -> tên để hiển thị
        var lineNames = db.Lines.AsNoTracking().ToDictionary(l => l.Id, l => l.LineName);
        foreach (var s in page)
        {
            s.SourceLineName = lineNames.TryGetValue(s.SourceLineId, out var nm) ? nm : $"#{s.SourceLineId}";
            Items.Add(s);
        }

        PageInfo = $"{CurrentPage}/{TotalPages}  ({TotalCount})";
        FirstPageCommand.NotifyCanExecuteChanged();
        PrevPageCommand.NotifyCanExecuteChanged();
        NextPageCommand.NotifyCanExecuteChanged();
        LastPageCommand.NotifyCanExecuteChanged();
    }

    private static int ParseFilter(string v) => int.TryParse(v, out var n) ? n : -1;

    private bool CanPrev() => CurrentPage > 1;
    private bool CanNext() => CurrentPage < TotalPages;

    [RelayCommand(CanExecute = nameof(CanPrev))]
    private void FirstPage() { CurrentPage = 1; Load(); }

    [RelayCommand(CanExecute = nameof(CanPrev))]
    private void PrevPage() { CurrentPage--; Load(); }

    [RelayCommand(CanExecute = nameof(CanNext))]
    private void NextPage() { CurrentPage++; Load(); }

    [RelayCommand(CanExecute = nameof(CanNext))]
    private void LastPage() { CurrentPage = TotalPages; Load(); }

    [RelayCommand]
    private async Task SetReady(Stock? item)
    {
        if (item == null) return;
        await _stockService.SetStatusAsync(item.Serial, Models.Enums.StockStatus.Ready);
        Load();
    }

    [RelayCommand]
    private async Task SetAssembled(Stock? item)
    {
        if (item == null) return;
        await _stockService.SetStatusAsync(item.Serial, Models.Enums.StockStatus.Assembled);
        Load();
    }

    [RelayCommand]
    private async Task Delete(Stock? item)
    {
        if (item == null) return;
        var r = MessageBox.Show($"Xóa serial {item.Serial} khỏi tồn?", "Xác nhận",
            MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (r != MessageBoxResult.Yes) return;
        await _stockService.DeleteBySerialAsync(item.Serial);
        Load();
    }

    [RelayCommand]
    private void Export()
    {
        var dlg = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx|CSV (*.csv)|*.csv", FileName = "Stock.xlsx" };
        if (dlg.ShowDialog() != true) return;
        try
        {
            // Export toàn bộ kết quả theo bộ lọc hiện tại (không chỉ trang đang xem)
            using var scope = _provider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var q = db.Stocks.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(SearchSerial))
                q = q.Where(s => s.Serial.Contains(SearchSerial));
            int ft = ParseFilter(FilterType);
            if (ft >= 0) q = q.Where(s => (int)s.ProductType == ft);
            int fs = ParseFilter(FilterStatus);
            if (fs >= 0) q = q.Where(s => (int)s.Status == fs);
            if (FilterLineId >= 0) q = q.Where(s => s.SourceLineId == FilterLineId);
            var all = q.OrderByDescending(s => s.DateTimeInsert).ToList();

            // Gán tên line nguồn để export hiển thị tên thay vì ID
            var lineNames = db.Lines.AsNoTracking().ToDictionary(l => l.Id, l => l.LineName);
            foreach (var s in all)
                s.SourceLineName = lineNames.TryGetValue(s.SourceLineId, out var nm) ? nm : $"#{s.SourceLineId}";

            _exportService.ExportStocks(dlg.FileName, all);
            MessageBox.Show("Đã export.", "Export", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Lỗi export: {ex.Message}", "Export", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}

/// <summary>Mục chọn line trong ComboBox lọc lịch sử (Id = -1 nghĩa là tất cả).</summary>
public class LineFilterItem
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}
