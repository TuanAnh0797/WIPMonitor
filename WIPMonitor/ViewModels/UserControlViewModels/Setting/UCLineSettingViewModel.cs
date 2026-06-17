using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WIPMonitor.Database;
using WIPMonitor.Models.Database;
using WIPMonitor.Models.Enums;
using WIPMonitor.Service;

namespace WIPMonitor.ViewModels.UserControlViewModels.Setting;

public partial class UCLineSettingViewModel : ObservableObject
{
    private readonly IServiceProvider _provider;
    private readonly PLCService _plc;
    private readonly AppEvents _events;

    public ObservableCollection<LineSetting> Lines { get; } = new();
    public Array StationTypes => Enum.GetValues(typeof(StationType));

    [ObservableProperty] private LineSetting? selectedLine;
    [ObservableProperty] private string newLineName = "";
    [ObservableProperty] private double maxFontSize = 48;
    [ObservableProperty] private double timeFontSize = 9;
    [ObservableProperty] private int cabinetPageDefault = 10;
    [ObservableProperty] private int serialRatio = 7;
    [ObservableProperty] private int modelRatio = 3;
    [ObservableProperty] private int modelPageSize = 5;
    public int[] CabinetLimitOptions { get; } = new[] { 10, 20, 50, 100, 500 };

    public UCLineSettingViewModel(IServiceProvider provider, PLCService plc, AppEvents events)
    {
        _provider = provider;
        _plc = plc;
        _events = events;
        Load();
    }

    private void Load()
    {
        Lines.Clear();
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var data = db.Lines.AsNoTracking()
            .Include(l => l.Stations)
            .OrderBy(l => l.DisplayOrder).ToList();
        foreach (var l in data) Lines.Add(l);

        var fs = db.AppSettings.AsNoTracking().FirstOrDefault(x => x.Key == "MaxFontSize");
        if (fs != null && double.TryParse(fs.Value, out var v) && v > 0) MaxFontSize = v;

        var tf = db.AppSettings.AsNoTracking().FirstOrDefault(x => x.Key == "TimeFontSize");
        if (tf != null && double.TryParse(tf.Value, out var tv) && tv > 0) TimeFontSize = tv;

        var cp = db.AppSettings.AsNoTracking().FirstOrDefault(x => x.Key == "CabinetPageDefault");
        if (cp != null && int.TryParse(cp.Value, out var cpv) && cpv > 0) CabinetPageDefault = cpv;

        var sr = db.AppSettings.AsNoTracking().FirstOrDefault(x => x.Key == "SerialRatio");
        if (sr != null && int.TryParse(sr.Value, out var srv) && srv > 0) SerialRatio = srv;

        var mr = db.AppSettings.AsNoTracking().FirstOrDefault(x => x.Key == "ModelRatio");
        if (mr != null && int.TryParse(mr.Value, out var mrv) && mrv > 0) ModelRatio = mrv;

        var mp = db.AppSettings.AsNoTracking().FirstOrDefault(x => x.Key == "ModelPageSize");
        if (mp != null && int.TryParse(mp.Value, out var mpv) && mpv > 0) ModelPageSize = mpv;
    }

    [RelayCommand]
    private void AddLine()
    {
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var order = (db.Lines.Max(l => (int?)l.DisplayOrder) ?? 0) + 1;
        var line = new LineSetting
        {
            LineName = string.IsNullOrWhiteSpace(NewLineName) ? $"Line {order}" : NewLineName,
            IsUse = true,
            IsVisible = true,
            DisplayOrder = order
        };
        // Tạo sẵn 3 trạm mẫu
        line.Stations.Add(new StationSetting { Name = "Vệ sinh cánh", StationType = StationType.Door, IPAddress = "192.168.0.10", Port = 5000, AddressTrigger = 100, AddressData = 200, TotalRegisterData = 30, AddressAlive = 5000 });
        line.Stations.Add(new StationSetting { Name = "Vệ sinh cabinet", StationType = StationType.Cabinet, IPAddress = "192.168.0.10", Port = 5000, AddressTrigger = 110, AddressData = 260, TotalRegisterData = 30, AddressAlive = 5000 });
        line.Stations.Add(new StationSetting { Name = "Lắp ráp", StationType = StationType.Assembly, IPAddress = "192.168.0.10", Port = 5000, AddressTrigger = 120, AddressData = 320, TotalRegisterData = 30, AddressDataDoor = 360, TotalRegisterDoor = 30, AddressAlive = 5000 });
        db.Lines.Add(line);
        db.SaveChanges();
        NewLineName = "";
        Load();
    }

    [RelayCommand]
    private void DeleteLine(LineSetting? line)
    {
        if (line == null) return;
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var l = db.Lines.FirstOrDefault(x => x.Id == line.Id);
        if (l != null) { db.Lines.Remove(l); db.SaveChanges(); }
        Load();
    }

    [RelayCommand]
    private void AddStation(LineSetting? line)
    {
        if (line == null) return;
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Stations.Add(new StationSetting
        {
            LineId = line.Id,
            Name = "Trạm mới",
            StationType = StationType.Door,
            IPAddress = "192.168.0.10",
            Port = 5000,
            TotalRegisterData = 30,
            AddressAlive = 5000
        });
        db.SaveChanges();
        Load();
    }

    [RelayCommand]
    private void DeleteStation(StationSetting? station)
    {
        if (station == null) return;
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var s = db.Stations.FirstOrDefault(x => x.Id == station.Id);
        if (s != null) { db.Stations.Remove(s); db.SaveChanges(); }
        Load();
    }

    /// <summary>
    /// Lưu toàn bộ thay đổi line + station đang chỉnh trên lưới, rồi restart PLC để áp cấu hình mới.
    /// </summary>
    [RelayCommand]
    private void SaveAll()
    {
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        foreach (var line in Lines)
        {
            var dbLine = db.Lines.Include(l => l.Stations).FirstOrDefault(l => l.Id == line.Id);
            if (dbLine == null) continue;
            dbLine.LineName = line.LineName;
            dbLine.IsUse = line.IsUse;
            dbLine.IsVisible = line.IsVisible;
            dbLine.UpdateTime = DateTime.Now;
            foreach (var st in line.Stations)
            {
                var dbSt = dbLine.Stations.FirstOrDefault(x => x.Id == st.Id);
                if (dbSt == null) continue;
                dbSt.Name = st.Name;
                dbSt.StationType = st.StationType;
                dbSt.IPAddress = st.IPAddress;
                dbSt.Port = st.Port;
                dbSt.AddressTrigger = st.AddressTrigger;
                dbSt.AddressData = st.AddressData;
                dbSt.TotalRegisterData = st.TotalRegisterData;
                dbSt.AddressDataDoor = st.AddressDataDoor;
                dbSt.TotalRegisterDoor = st.TotalRegisterDoor;
                dbSt.AddressAlive = st.AddressAlive;
                dbSt.AddressConfirmFinalReadData = st.AddressConfirmFinalReadData;
                dbSt.IsUse = st.IsUse;
                dbSt.UpdateTime = DateTime.Now;
            }
        }

        // Lưu cỡ font tối đa
        var fontSetting = db.AppSettings.FirstOrDefault(x => x.Key == "MaxFontSize");
        if (fontSetting == null)
            db.AppSettings.Add(new Models.Database.AppSetting { Key = "MaxFontSize", Value = MaxFontSize.ToString("0") });
        else
            fontSetting.Value = MaxFontSize.ToString("0");

        var timeFontSetting = db.AppSettings.FirstOrDefault(x => x.Key == "TimeFontSize");
        if (timeFontSetting == null)
            db.AppSettings.Add(new Models.Database.AppSetting { Key = "TimeFontSize", Value = TimeFontSize.ToString("0") });
        else
            timeFontSetting.Value = TimeFontSize.ToString("0");

        var pageDefaultSetting = db.AppSettings.FirstOrDefault(x => x.Key == "CabinetPageDefault");
        if (pageDefaultSetting == null)
            db.AppSettings.Add(new Models.Database.AppSetting { Key = "CabinetPageDefault", Value = CabinetPageDefault.ToString() });
        else
            pageDefaultSetting.Value = CabinetPageDefault.ToString();

        // Tỉ lệ chiều cao serial : model
        var serialRatioSetting = db.AppSettings.FirstOrDefault(x => x.Key == "SerialRatio");
        if (serialRatioSetting == null)
            db.AppSettings.Add(new Models.Database.AppSetting { Key = "SerialRatio", Value = SerialRatio.ToString() });
        else
            serialRatioSetting.Value = SerialRatio.ToString();

        var modelRatioSetting = db.AppSettings.FirstOrDefault(x => x.Key == "ModelRatio");
        if (modelRatioSetting == null)
            db.AppSettings.Add(new Models.Database.AppSetting { Key = "ModelRatio", Value = ModelRatio.ToString() });
        else
            modelRatioSetting.Value = ModelRatio.ToString();

        // Số model mỗi trang ở phần Tổng theo Model
        var modelPageSetting = db.AppSettings.FirstOrDefault(x => x.Key == "ModelPageSize");
        if (modelPageSetting == null)
            db.AppSettings.Add(new Models.Database.AppSetting { Key = "ModelPageSize", Value = ModelPageSize.ToString() });
        else
            modelPageSetting.Value = ModelPageSize.ToString();

        db.SaveChanges();

        // Áp dụng cấu hình mới: restart service đọc PLC theo cấu hình vừa lưu...
        _plc.Restart();
        // ...và báo các màn hình khác (Home...) tự làm mới ngay.
        _events.RaiseConfigChanged();

        Load();

        System.Windows.MessageBox.Show("Đã lưu và áp dụng cấu hình mới.", "Cài đặt",
            System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
    }
}
