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

    // Form thêm: 1 cabinet + tối đa 10 door model
    [ObservableProperty] private string newCabinetModel = "";
    [ObservableProperty] private string newDoorModel1 = "";
    [ObservableProperty] private string newDoorModel2 = "";
    [ObservableProperty] private string newDoorModel3 = "";
    [ObservableProperty] private string newDoorModel4 = "";
    [ObservableProperty] private string newDoorModel5 = "";
    [ObservableProperty] private string newDoorModel6 = "";
    [ObservableProperty] private string newDoorModel7 = "";
    [ObservableProperty] private string newDoorModel8 = "";
    [ObservableProperty] private string newDoorModel9 = "";
    [ObservableProperty] private string newDoorModel10 = "";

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
            q = q.Where(m =>
                m.CabinetModel.Contains(SearchText)
                || m.DoorModel1.Contains(SearchText) || m.DoorModel2.Contains(SearchText)
                || m.DoorModel3.Contains(SearchText) || m.DoorModel4.Contains(SearchText)
                || m.DoorModel5.Contains(SearchText) || m.DoorModel6.Contains(SearchText)
                || m.DoorModel7.Contains(SearchText) || m.DoorModel8.Contains(SearchText)
                || m.DoorModel9.Contains(SearchText) || m.DoorModel10.Contains(SearchText));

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
        if (string.IsNullOrWhiteSpace(NewCabinetModel)) return;
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var cab = NewCabinetModel.Trim();

        // Unique theo CabinetModel: trùng -> ghi đè 10 cột, khác -> thêm dòng mới
        var existing = db.DoorCabinetMaps.FirstOrDefault(m => m.CabinetModel == cab);
        if (existing == null)
        {
            existing = new DoorCabinetMap { CabinetModel = cab };
            db.DoorCabinetMaps.Add(existing);
        }
        existing.DoorModel1 = NewDoorModel1.Trim();
        existing.DoorModel2 = NewDoorModel2.Trim();
        existing.DoorModel3 = NewDoorModel3.Trim();
        existing.DoorModel4 = NewDoorModel4.Trim();
        existing.DoorModel5 = NewDoorModel5.Trim();
        existing.DoorModel6 = NewDoorModel6.Trim();
        existing.DoorModel7 = NewDoorModel7.Trim();
        existing.DoorModel8 = NewDoorModel8.Trim();
        existing.DoorModel9 = NewDoorModel9.Trim();
        existing.DoorModel10 = NewDoorModel10.Trim();
        existing.UpdateTime = DateTime.Now;
        db.SaveChanges();

        NewCabinetModel = NewDoorModel1 = NewDoorModel2 = NewDoorModel3 = NewDoorModel4 = NewDoorModel5 =
            NewDoorModel6 = NewDoorModel7 = NewDoorModel8 = NewDoorModel9 = NewDoorModel10 = "";
        Load();
    }

    [RelayCommand]
    private void Save(DoorCabinetMap? item)
    {
        if (item == null) return;
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var m = db.DoorCabinetMaps.FirstOrDefault(x => x.Id == item.Id);
        if (m != null)
        {
            m.CabinetModel = item.CabinetModel?.Trim() ?? "";
            m.DoorModel1 = item.DoorModel1?.Trim() ?? "";
            m.DoorModel2 = item.DoorModel2?.Trim() ?? "";
            m.DoorModel3 = item.DoorModel3?.Trim() ?? "";
            m.DoorModel4 = item.DoorModel4?.Trim() ?? "";
            m.DoorModel5 = item.DoorModel5?.Trim() ?? "";
            m.DoorModel6 = item.DoorModel6?.Trim() ?? "";
            m.DoorModel7 = item.DoorModel7?.Trim() ?? "";
            m.DoorModel8 = item.DoorModel8?.Trim() ?? "";
            m.DoorModel9 = item.DoorModel9?.Trim() ?? "";
            m.DoorModel10 = item.DoorModel10?.Trim() ?? "";
            m.UpdateTime = DateTime.Now;
            db.SaveChanges();
        }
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
                var cab = p[0].Trim();
                if (string.IsNullOrEmpty(cab)) continue;
                if (cab.Equals("CabinetModel", StringComparison.OrdinalIgnoreCase)) continue; // header

                // Lấy tối đa 10 cột door (cột thiếu coi như rỗng)
                string Col(int i) => p.Length > i ? p[i].Trim() : "";

                var ex = db.DoorCabinetMaps.FirstOrDefault(m => m.CabinetModel == cab);
                if (ex == null)
                {
                    ex = new DoorCabinetMap { CabinetModel = cab };
                    db.DoorCabinetMaps.Add(ex);
                }
                ex.DoorModel1 = Col(1);
                ex.DoorModel2 = Col(2);
                ex.DoorModel3 = Col(3);
                ex.DoorModel4 = Col(4);
                ex.DoorModel5 = Col(5);
                ex.DoorModel6 = Col(6);
                ex.DoorModel7 = Col(7);
                ex.DoorModel8 = Col(8);
                ex.DoorModel9 = Col(9);
                ex.DoorModel10 = Col(10);
                ex.UpdateTime = DateTime.Now;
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
