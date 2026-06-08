using System.IO;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WIPMonitor.Database;
using WIPMonitor.Models.Database;
using WIPMonitor.Models.Enums;
using WIPMonitor.Service;
using WIPMonitor.UserControls.History;
using WIPMonitor.UserControls.Home;
using WIPMonitor.UserControls.Setting;
using WIPMonitor.ViewModels.FormViewModels;
using WIPMonitor.ViewModels.UserControlViewModels.History;
using WIPMonitor.ViewModels.UserControlViewModels.Home;
using WIPMonitor.ViewModels.UserControlViewModels.Setting;
using WIPMonitor.Views;

namespace WIPMonitor;

public partial class App : Application
{
    public static IServiceProvider ServiceProvider { get; private set; } = null!;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection();

        // ===== Database (SQLite) =====
        string dbPath = Path.Combine(Directory.GetCurrentDirectory(), "Resources", "Database", "WIPMonitor.db");
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        services.AddDbContext<AppDbContext>(opt => opt.UseSqlite($"Data Source={dbPath}"),
            ServiceLifetime.Scoped);

        // ===== Auth =====
        services.AddSingleton<UserSession>();
        services.AddSingleton<AuthorizationService>();

        // ===== Services =====
        services.AddSingleton<WIPMonitor.Interface.language.ILocalizationService, LocalizationService>();
        services.AddSingleton<ModelResolver>();
        services.AddSingleton<ExportService>();
        services.AddSingleton<AppEvents>();
        services.AddSingleton<StockService>();
        services.AddSingleton<PLCService>();

        // ===== ViewModels =====
        services.AddSingleton<MainWindowViewModel>();
        services.AddTransient<LoginWindowViewModel>();
        services.AddTransient<UserManagementViewModel>();
        services.AddSingleton<UCHomeViewModel>();
        services.AddSingleton<UCSettingViewModel>();
        services.AddSingleton<UCLineSettingViewModel>();
        services.AddSingleton<UCDoorMapViewModel>();
        services.AddSingleton<UCHistoryViewModel>();

        // ===== UserControls =====
        services.AddSingleton<UCHome>();
        services.AddSingleton<UCSetting>();
        services.AddSingleton<UCHistory>();

        ServiceProvider = services.BuildServiceProvider();

        // Khởi tạo dịch vụ ngôn ngữ (nạp dictionary mặc định)
        ServiceProvider.GetRequiredService<WIPMonitor.Interface.language.ILocalizationService>();

        await InitDatabaseAsync();

        // Auto-login nếu có remember
        using (var scope = ServiceProvider.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var remember = db.RememberUser.FirstOrDefault();
            if (remember != null)
            {
                var auth = scope.ServiceProvider.GetRequiredService<AuthorizationService>();
                await auth.LoginAsync(remember.UserID, remember.PassWord, true);
            }
        }

        // Khởi động đọc PLC (chạy nền cho mọi line IsUse, độc lập UI)
        ServiceProvider.GetRequiredService<PLCService>().Start();

        var main = new MainWindow();
        main.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try { ServiceProvider?.GetRequiredService<PLCService>().Stop(); } catch { }
        base.OnExit(e);
    }

    /// <summary>
    /// Bật/tắt seed dữ liệu demo (Line 2, master cánh-cabi, tồn mẫu).
    /// ĐỂ BẬT LẠI SEED DEMO: đổi giá trị này thành true.
    /// Mặc định false cho môi trường thật (chỉ có sẵn user PE/1 và 1 line mẫu).
    /// </summary>
    private const bool EnableDemoSeed = false;

    private async Task InitDatabaseAsync()
    {
        using var scope = ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();
        if (EnableDemoSeed)
            await SeedDemoAsync(db);
    }

    /// <summary>
    /// Seed dữ liệu demo: thêm Line 2, master cánh, và tồn mẫu để màn Main có số ngay.
    /// </summary>
    private async Task SeedDemoAsync(AppDbContext db)
    {
        // Thêm Line 1 nếu chưa có (không còn seed mặc định trong DbContext)
        if (!db.Lines.Any(l => l.DisplayOrder == 1))
        {
            var line1 = new LineSetting { LineName = "Line 1", IsUse = true, IsVisible = true, DisplayOrder = 1 };
            line1.Stations.Add(new StationSetting { Name = "Vệ sinh cánh", StationType = StationType.Door, IPAddress = "192.168.0.10", Port = 5000, AddressTrigger = 100, AddressDataDoor = 200, TotalRegisterDoor = 30, AddressAlive = 5000 });
            line1.Stations.Add(new StationSetting { Name = "Vệ sinh cabinet", StationType = StationType.Cabinet, IPAddress = "192.168.0.10", Port = 5000, AddressTrigger = 110, AddressData = 260, TotalRegisterData = 30, AddressAlive = 5000 });
            line1.Stations.Add(new StationSetting { Name = "Lắp ráp", StationType = StationType.Assembly, IPAddress = "192.168.0.10", Port = 5000, AddressTrigger = 120, AddressData = 320, TotalRegisterData = 30, AddressDataDoor = 360, TotalRegisterDoor = 30, AddressAlive = 5000 });
            db.Lines.Add(line1);
            await db.SaveChangesAsync();
        }

        // Thêm Line 2 nếu chưa có
        if (!db.Lines.Any(l => l.DisplayOrder == 2))
        {
            var line2 = new LineSetting { LineName = "Line 2", IsUse = true, IsVisible = true, DisplayOrder = 2 };
            line2.Stations.Add(new StationSetting { Name = "Vệ sinh cánh", StationType = StationType.Door, IPAddress = "192.168.0.11", Port = 5000, AddressTrigger = 100, AddressDataDoor = 200, TotalRegisterDoor = 30, AddressAlive = 5000 });
            line2.Stations.Add(new StationSetting { Name = "Vệ sinh cabinet", StationType = StationType.Cabinet, IPAddress = "192.168.0.11", Port = 5000, AddressTrigger = 110, AddressData = 260, TotalRegisterData = 30, AddressAlive = 5000 });
            line2.Stations.Add(new StationSetting { Name = "Lắp ráp", StationType = StationType.Assembly, IPAddress = "192.168.0.11", Port = 5000, AddressTrigger = 120, AddressData = 320, TotalRegisterData = 30, AddressDataDoor = 360, TotalRegisterDoor = 30, AddressAlive = 5000 });
            db.Lines.Add(line2);
            await db.SaveChangesAsync();
        }

        // Master: model cabinet -> model cánh (12 ký tự đầu serial)
        if (!db.DoorCabinetMaps.Any())
        {
            db.DoorCabinetMaps.AddRange(
                new DoorCabinetMap { CabinetModel = "NR-BD41WGVB1", DoorModel = "NR-DOORAAA01", Quantity = 1, UpdateTime = DateTime.Now },
                new DoorCabinetMap { CabinetModel = "NR-BL381GPG1", DoorModel = "NR-DOORAAA01", Quantity = 1, UpdateTime = DateTime.Now },
                new DoorCabinetMap { CabinetModel = "NR-SV341MPV1", DoorModel = "NR-DOORBBB01", Quantity = 2, UpdateTime = DateTime.Now }
            );
            await db.SaveChangesAsync();
        }

        // Tồn demo
        if (!db.Stocks.Any())
        {
            var rnd = new Random();
            var line1 = db.Lines.First(l => l.DisplayOrder == 1).Id;
            var line2Id = db.Lines.First(l => l.DisplayOrder == 2).Id;
            // model = 12 ký tự đầu của serial
            var doorModels = new[] { "NR-DOORAAA01", "NR-DOORBBB01" };
            var cabiModels = new[] { "NR-BD41WGVB1", "NR-BL381GPG1", "NR-SV341MPV1" };
            int seq = 1;
            var list = new List<Stock>();

            void Gen(int lineId, ProductType type, string[] models, int perModel)
            {
                foreach (var m in models)
                {
                    int n = rnd.Next(perModel / 2, perModel);
                    for (int i = 0; i < n; i++)
                    {
                        // serial = model (12 ký tự) + hậu tố -> model cắt 12 ký tự đầu vẫn đúng
                        list.Add(new Stock
                        {
                            Serial = $"{m}{seq:D6}",
                            ProductType = type,
                            Model = m,
                            SourceLineId = lineId,
                            Status = StockStatus.Ready,
                            DateTimeInsert = DateTime.Now.AddMinutes(-rnd.Next(0, 600))
                        });
                        seq++;
                    }
                }
            }

            Gen(line1, ProductType.Door, doorModels, 40);
            Gen(line1, ProductType.Cabinet, cabiModels, 40);
            Gen(line2Id, ProductType.Door, doorModels, 30);
            Gen(line2Id, ProductType.Cabinet, cabiModels, 30);

            db.Stocks.AddRange(list);
            await db.SaveChangesAsync();
        }
    }
}
