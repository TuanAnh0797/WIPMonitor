using System.IO;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WIPMonitor.Database;
using WIPMonitor.Models.Database;
using WIPMonitor.Models.Enums;

namespace WIPMonitor.Service;

/// <summary>
/// Service nghiệp vụ trung tâm: cộng/trừ tồn theo serial.
///
/// Vì StockService là singleton còn AppDbContext là scoped, mỗi thao tác mở một scope riêng
/// để lấy DbContext mới (tránh dùng chung 1 DbContext giữa nhiều luồng PLC).
/// </summary>
public class StockService
{
    private readonly IServiceProvider _provider;
    private readonly ModelResolver _resolver = new();

    /// <summary>
    /// Phát ra khi tồn thay đổi để UI tự cập nhật. Tham số: LineId bị ảnh hưởng.
    /// </summary>
    public event Action<int>? StockChanged;

    public StockService(IServiceProvider provider)
    {
        _provider = provider;
    }

    /// <summary>
    /// Xử lý 1 lần scan từ trạm vệ sinh (cánh hoặc cabinet). 1 serial.
    /// </summary>
    public async Task HandleScanAsync(StationType stationType, int lineId, string serial)
    {
        if (string.IsNullOrWhiteSpace(serial)) return;
        serial = serial.Trim();

        switch (stationType)
        {
            case StationType.Door:
                await AddDoorAsync(lineId, serial);
                break;
            case StationType.Cabinet:
                await AddCabinetAsync(lineId, serial);
                break;
        }
    }

    /// <summary>
    /// Xử lý 1 lần scan tại trạm LẮP RÁP. Trạm có 2 vùng dữ liệu:
    ///   - cabinetSerial: bắt buộc.
    ///   - doorSerial   : có thể rỗng.
    ///
    /// Quy tắc:
    ///   1) Có cả cánh + cabinet -> đánh dấu đúng serial cánh đó và serial cabinet đó là Assembled.
    ///   2) Chỉ có cabinet       -> đánh dấu cabinet đó Assembled; tra master model cabinet -> model cánh,
    ///      rồi đánh dấu 1 cánh Ready CŨ NHẤT của model cánh đó là Assembled.
    ///   - Không tìm thấy serial / không có cánh tương thích -> bỏ qua phần đó và ghi log.
    /// </summary>
    public async Task HandleAssemblyAsync(int lineId, string? doorSerial, string cabinetSerial)
    {
        if (string.IsNullOrWhiteSpace(cabinetSerial)) return;
        cabinetSerial = cabinetSerial.Trim();
        doorSerial = doorSerial?.Trim();

        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // --- Cabinet ---
        var cabinet = await db.Stocks.FirstOrDefaultAsync(s =>
            s.Serial == cabinetSerial && s.ProductType == ProductType.Cabinet);
        if (cabinet == null || cabinet.Status != StockStatus.Ready)
        {
            Log($"[Assembly line {lineId}] Cabinet '{cabinetSerial}' không có trong tồn hoặc đã lắp -> bỏ qua.");
            return;
        }

        MarkAssembled(cabinet, lineId);
        var affectedLines = new HashSet<int> { cabinet.SourceLineId };

        // --- Door ---
        if (!string.IsNullOrEmpty(doorSerial))
        {
            // Trường hợp 1: PLC chỉ định rõ serial cánh -> trừ đúng serial đó (không áp dụng tỉ lệ).
            var door = await db.Stocks.FirstOrDefaultAsync(s =>
                s.Serial == doorSerial && s.ProductType == ProductType.Door);
            if (door != null && door.Status == StockStatus.Ready)
            {
                MarkAssembled(door, lineId);
                affectedLines.Add(door.SourceLineId);
            }
            else
            {
                Log($"[Assembly line {lineId}] Door '{doorSerial}' không có trong tồn hoặc đã lắp -> chỉ trừ cabinet.");
            }
        }
        else
        {
            // Trường hợp 2: chỉ có cabinet -> tra dòng master của model cabinet,
            // mỗi door model có giá trị trừ 1 cánh Ready (cũ nhất trước). Tỉ lệ cố định 1:1.
            var map = await db.DoorCabinetMaps.AsNoTracking()
                .FirstOrDefaultAsync(m => m.CabinetModel == cabinet.Model);

            if (map == null)
            {
                Log($"[Assembly line {lineId}] Cabinet model '{cabinet.Model}' chưa khai báo trong master -> không trừ cánh.");
            }
            else
            {
                foreach (var doorModel in map.GetDoorModels())
                {
                    var door = await db.Stocks
                        .Where(s => s.ProductType == ProductType.Door
                                    && s.Model == doorModel
                                    && s.Status == StockStatus.Ready)
                        .OrderBy(s => s.DateTimeInsert)
                        .FirstOrDefaultAsync();

                    if (door != null)
                    {
                        MarkAssembled(door, lineId);
                        affectedLines.Add(door.SourceLineId);
                    }
                    else
                    {
                        Log($"[Assembly line {lineId}] Cabinet '{cabinetSerial}': cần 1 cánh model '{doorModel}' nhưng không còn cánh Ready -> bỏ qua.");
                    }
                }
            }
        }

        await db.SaveChangesAsync();

        foreach (var ln in affectedLines)
            StockChanged?.Invoke(ln);
    }

    private static void MarkAssembled(Stock s, int assemblyLineId)
    {
        s.Status = StockStatus.Assembled;
        s.ConsumedLineId = assemblyLineId;
        s.DateTimeConsumed = DateTime.Now;
    }

    private async Task AddDoorAsync(int lineId, string serial)
    {
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var model = _resolver.ResolveDoorModel(serial);
        if (model == null) return;

        await UpsertStockAsync(db, serial, ProductType.Door, model, lineId);
        StockChanged?.Invoke(lineId);
    }

    private async Task AddCabinetAsync(int lineId, string serial)
    {
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var model = _resolver.ResolveCabinetModel(serial);
        if (model == null) return;

        await UpsertStockAsync(db, serial, ProductType.Cabinet, model, lineId);
        StockChanged?.Invoke(lineId);
    }

    /// <summary>
    /// Thêm mới hoặc cập nhật serial:
    ///   - Chưa có -> tạo mới, Ready.
    ///   - Đã có  -> cập nhật DateTimeInsert + đưa về Ready (cả khi trước đó Assembled),
    ///               cập nhật lại SourceLineId theo line vệ sinh gần nhất.
    /// </summary>
    private async Task UpsertStockAsync(AppDbContext db, string serial, ProductType type, string model, int lineId)
    {
        var existing = await db.Stocks.FirstOrDefaultAsync(s => s.Serial == serial);
        if (existing == null)
        {
            db.Stocks.Add(new Stock
            {
                Serial = serial,
                ProductType = type,
                Model = model,
                SourceLineId = lineId,
                Status = StockStatus.Ready,
                DateTimeInsert = DateTime.Now
            });
        }
        else
        {
            existing.ProductType = type;
            existing.Model = model;
            existing.SourceLineId = lineId;
            existing.Status = StockStatus.Ready;
            existing.DateTimeInsert = DateTime.Now;
            existing.ConsumedLineId = null;
            existing.DateTimeConsumed = null;
        }
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Đổi trạng thái 1 serial thủ công (từ màn History).
    ///   - Sang Assembled: ghi thời gian lắp (ConsumedLineId = SourceLineId nếu chưa có).
    ///   - Sang Ready: xóa thông tin lắp ráp, đưa về tồn.
    /// </summary>
    public async Task SetStatusAsync(string serial, StockStatus status)
    {
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var stock = await db.Stocks.FirstOrDefaultAsync(s => s.Serial == serial);
        if (stock == null) return;

        var affectedLine = stock.SourceLineId;
        if (status == StockStatus.Assembled)
        {
            stock.Status = StockStatus.Assembled;
            stock.ConsumedLineId ??= stock.SourceLineId;
            stock.DateTimeConsumed = DateTime.Now;
        }
        else
        {
            stock.Status = StockStatus.Ready;
            stock.ConsumedLineId = null;
            stock.DateTimeConsumed = null;
        }
        await db.SaveChangesAsync();
        StockChanged?.Invoke(affectedLine);
    }

    /// <summary>
    /// Xóa tay 1 serial khỏi tồn (theo Id record).
    /// </summary>
    public async Task DeleteBySerialAsync(string serial)
    {
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var stock = await db.Stocks.FirstOrDefaultAsync(s => s.Serial == serial);
        if (stock == null) return;
        var affectedLine = stock.SourceLineId;
        db.Stocks.Remove(stock);
        await db.SaveChangesAsync();
        StockChanged?.Invoke(affectedLine);
    }

    private static readonly object _logLock = new();

    private static void Log(string message)
    {
        try
        {
            lock (_logLock)
            {
                var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assembly.log");
                try
                {
                    const long maxBytes = 5 * 1024 * 1024;
                    var fi = new FileInfo(path);
                    if (fi.Exists && fi.Length > maxBytes)
                    {
                        var old = path + ".old";
                        if (File.Exists(old)) File.Delete(old);
                        File.Move(path, old);
                    }
                }
                catch { }
                using var w = new StreamWriter(path, true, Encoding.UTF8);
                w.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}");
            }
        }
        catch { }
    }
}
