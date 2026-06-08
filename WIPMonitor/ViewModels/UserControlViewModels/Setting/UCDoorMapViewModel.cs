using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using WIPMonitor.Database;
using WIPMonitor.Models.Database;
using WIPMonitor.Service;

namespace WIPMonitor.ViewModels.UserControlViewModels.Setting;

public partial class UCDoorMapViewModel : ObservableObject
{
    private const int PageSize = 50;
    private readonly IServiceProvider _provider;
    private readonly ExportService _export;

    public ObservableCollection<DoorCabinetMap> Items { get; } = new();

    [ObservableProperty] private string newCabinetModel = "";
    [ObservableProperty] private string newDoorModel = "";
    [ObservableProperty] private int newQuantity = 1;
    [ObservableProperty] private string searchText = "";

    [ObservableProperty] private int currentPage = 1;
    [ObservableProperty] private int totalPages = 1;
    [ObservableProperty] private int totalCount;
    [ObservableProperty] private string pageInfo = "";

    public UCDoorMapViewModel(IServiceProvider provider, ExportService export)
    {
        _provider = provider;
        _export = export;
        Load();
    }

    private void Load()
    {
        Items.Clear();
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var q = db.DoorCabinetMaps.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(SearchText))
            q = q.Where(m => m.CabinetModel.Contains(SearchText) || m.DoorModel.Contains(SearchText));

        TotalCount = q.Count();
        TotalPages = Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
        if (CurrentPage > TotalPages) CurrentPage = TotalPages;
        if (CurrentPage < 1) CurrentPage = 1;

        foreach (var m in q.OrderBy(m => m.CabinetModel)
                     .Skip((CurrentPage - 1) * PageSize).Take(PageSize).ToList())
            Items.Add(m);

        PageInfo = $"{CurrentPage}/{TotalPages}  ({TotalCount})";
        FirstPageCommand.NotifyCanExecuteChanged();
        PrevPageCommand.NotifyCanExecuteChanged();
        NextPageCommand.NotifyCanExecuteChanged();
        LastPageCommand.NotifyCanExecuteChanged();
    }

    partial void OnSearchTextChanged(string value) { CurrentPage = 1; Load(); }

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
    private void Add()
    {
        if (string.IsNullOrWhiteSpace(NewCabinetModel) || string.IsNullOrWhiteSpace(NewDoorModel)) return;
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var cab = NewCabinetModel.Trim();
        var door = NewDoorModel.Trim();
        var qty = NewQuantity > 0 ? NewQuantity : 1;

        // Unique theo cặp (cabinet + door): trùng cặp -> cập nhật số lượng, khác -> thêm dòng mới
        var existing = db.DoorCabinetMaps.FirstOrDefault(m => m.CabinetModel == cab && m.DoorModel == door);
        if (existing == null)
            db.DoorCabinetMaps.Add(new DoorCabinetMap { CabinetModel = cab, DoorModel = door, Quantity = qty, UpdateTime = DateTime.Now });
        else
        { existing.Quantity = qty; existing.UpdateTime = DateTime.Now; }
        db.SaveChanges();
        NewCabinetModel = NewDoorModel = "";
        NewQuantity = 1;
        Load();
    }

    [RelayCommand]
    private void Save(DoorCabinetMap? item)
    {
        if (item == null) return;
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var m = db.DoorCabinetMaps.FirstOrDefault(x => x.Id == item.Id);
        if (m != null) { m.CabinetModel = item.CabinetModel; m.DoorModel = item.DoorModel; m.UpdateTime = DateTime.Now; db.SaveChanges(); }
    }

    [RelayCommand]
    private void Delete(DoorCabinetMap? item)
    {
        if (item == null) return;
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var m = db.DoorCabinetMaps.FirstOrDefault(x => x.Id == item.Id);
        if (m != null) { db.DoorCabinetMaps.Remove(m); db.SaveChanges(); }
        Load();
    }

    [RelayCommand]
    private void ExportTemplate()
    {
        var dlg = new SaveFileDialog
        {
            Filter = "Excel (*.xlsx)|*.xlsx|CSV (*.csv)|*.csv",
            FileName = "MasterTemplate.xlsx"
        };
        if (dlg.ShowDialog() != true) return;
        try
        {
            _export.ExportMasterTemplate(dlg.FileName);
            MessageBox.Show("Đã xuất file mẫu import.", "Export", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Lỗi xuất file mẫu: {ex.Message}", "Export", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void ExportData()
    {
        var dlg = new SaveFileDialog
        {
            Filter = "Excel (*.xlsx)|*.xlsx|CSV (*.csv)|*.csv",
            FileName = "DoorCabinetMap.xlsx"
        };
        if (dlg.ShowDialog() != true) return;
        try
        {
            using var scope = _provider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var all = db.DoorCabinetMaps.AsNoTracking().OrderBy(m => m.CabinetModel).ToList();
            _export.ExportDoorCabinetMap(dlg.FileName, all);
            MessageBox.Show($"Đã xuất {all.Count} dòng master.", "Export", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Lỗi export: {ex.Message}", "Export", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void Import()
    {
        var dlg = new OpenFileDialog { Filter = "CSV (*.csv)|*.csv|All files (*.*)|*.*" };
        if (dlg.ShowDialog() != true) return;
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        int n = 0;
        try
        {
            foreach (var line in File.ReadAllLines(dlg.FileName))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var p = line.Split(',');
                if (p.Length < 2) continue;
                var cab = p[0].Trim();
                var door = p[1].Trim();
                if (string.IsNullOrEmpty(cab) || string.IsNullOrEmpty(door)) continue;
                if (cab.Equals("CabinetModel", StringComparison.OrdinalIgnoreCase)) continue; // header

                int qty = 1;
                if (p.Length >= 3 && int.TryParse(p[2].Trim(), out var q) && q > 0) qty = q;

                var ex = db.DoorCabinetMaps.FirstOrDefault(m => m.CabinetModel == cab && m.DoorModel == door);
                if (ex == null) db.DoorCabinetMaps.Add(new DoorCabinetMap { CabinetModel = cab, DoorModel = door, Quantity = qty, UpdateTime = DateTime.Now });
                else { ex.Quantity = qty; ex.UpdateTime = DateTime.Now; }
                n++;
            }
            db.SaveChanges();
            MessageBox.Show($"Đã import {n} dòng.", "Import", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Lỗi import: {ex.Message}", "Import", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        Load();
    }
}
