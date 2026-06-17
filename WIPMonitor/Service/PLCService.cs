using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WIPMonitor.Database;
using WIPMonitor.Helper;
using WIPMonitor.Models.Database;
using WIPMonitor.Models.Enums;

namespace WIPMonitor.Service;

/// <summary>
/// Quản lý kết nối PLC cho toàn bộ station của các line đang IsUse.
/// Các station có cùng IP:Port được gom vào 1 vòng đọc dùng chung 1 kết nối TCP,
/// để xử lý gọn cả 2 kịch bản: 1 PLC dùng chung (khác thanh ghi) và nhiều PLC riêng.
///
/// Việc đọc PLC độc lập hoàn toàn với trạng thái ẩn/hiện line trên UI.
///
/// Tự động kết nối lại khi mất mạng:
///   - Backoff: thử lại nhanh lúc đầu (1s), giãn dần (x2) đến tối đa 30s nếu vẫn fail.
///   - Khi kết nối lại được, reset backoff về 1s.
///   - Ghi log mỗi lần MẤT và KHÔI PHỤC kết nối (chỉ khi trạng thái đổi, không spam).
/// </summary>
public class PLCService
{
    private const int RetryMinMs = 1000;    // backoff khởi điểm
    private const int RetryMaxMs = 30000;   // backoff tối đa
    private const int IoTimeoutMs = 5000;   // timeout cho mỗi thao tác PLC

    private readonly IServiceProvider _provider;
    private readonly StockService _stockService;

    private CancellationTokenSource? _cts;
    private readonly List<Task> _loops = new();
    private bool _isRunning;

    // Trạng thái kết nối theo endpoint "ip:port"
    private readonly ConcurrentDictionary<string, bool> _connState = new();
    // Lý do lỗi gần nhất theo endpoint
    private readonly ConcurrentDictionary<string, string> _connReason = new();

    /// <summary>Phát ra khi tổng trạng thái kết nối thay đổi: (số kết nối ok, tổng số endpoint).</summary>
    public event Action<int, int>? ConnectionSummaryChanged;

    /// <summary>Phát ra khi trạng thái kết nối thay đổi, kèm danh sách chi tiết từng endpoint.</summary>
    public event Action<IReadOnlyList<PlcConnectionInfo>>? ConnectionsChanged;

    /// <summary>Ảnh chụp trạng thái hiện tại của từng kết nối (để UI lấy lúc mở màn hình).</summary>
    public IReadOnlyList<PlcConnectionInfo> GetConnections()
        => _connState.OrderBy(kv => kv.Key)
            .Select(kv => new PlcConnectionInfo(kv.Key, kv.Value,
                _connReason.TryGetValue(kv.Key, out var r) ? r : ""))
            .ToList();

    public PLCService(IServiceProvider provider, StockService stockService)
    {
        _provider = provider;
        _stockService = stockService;
    }

    public void Start()
    {
        if (_isRunning) return;
        _isRunning = true;
        _cts = new CancellationTokenSource();

        var groups = LoadActiveStationGroups();
        _connState.Clear();
        foreach (var g in groups)
        {
            _connState[g.Key] = false;
            var token = _cts.Token;
            _loops.Add(Task.Run(() => RunEndpointLoop(g.Key, g.Value, token)));
        }
        RaiseSummary();
        Log("PLCService started.");
    }

    public void Stop()
    {
        _isRunning = false;
        _cts?.Cancel();
        try { Task.WaitAll(_loops.ToArray(), 3000); } catch { }
        _loops.Clear();
        _cts?.Dispose();
        _cts = null;
        _connState.Clear();
        RaiseSummary();
        Log("PLCService stopped.");
    }

    public void Restart()
    {
        Stop();
        Start();
    }

    /// <summary>
    /// Lấy danh sách station đang hoạt động, nhóm theo "ip:port".
    /// </summary>
    private Dictionary<string, List<StationSetting>> LoadActiveStationGroups()
    {
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var stations = db.Stations
            .AsNoTracking()
            .Include(s => s.Line)
            .Where(s => s.IsUse && s.Line != null && s.Line.IsUse)
            .ToList();

        return stations
            .GroupBy(s => $"{s.IPAddress}:{s.Port}")
            .ToDictionary(g => g.Key, g => g.ToList());
    }

    private async Task RunEndpointLoop(string endpoint, List<StationSetting> stations, CancellationToken token)
    {
        var parts = endpoint.Split(':');
        var ip = parts[0];
        var port = int.Parse(parts[1]);

        int backoff = RetryMinMs;

        while (_isRunning && !token.IsCancellationRequested)
        {
            try
            {
                using var tcp = new TcpClient();
                tcp.NoDelay = true;                  // tắt Nagle: gói nhỏ gửi ngay, giảm trễ
                tcp.ReceiveTimeout = IoTimeoutMs;     // phòng vệ thứ 2 ngoài CancellationToken
                tcp.SendTimeout = IoTimeoutMs;
                var connectTask = tcp.ConnectAsync(IPAddress.Parse(ip), port);
                var timeout = Task.Delay(IoTimeoutMs, token);
                if (await Task.WhenAny(connectTask, timeout) != connectTask)
                {
                    // Connect quá hạn: quan sát task bị bỏ để không sinh unobserved exception
                    // (tích tụ qua nhiều ngày chạy 24/7 có thể gây cảnh báo/leak nhẹ).
                    _ = connectTask.ContinueWith(t => { _ = t.Exception; },
                        TaskContinuationOptions.OnlyOnFaulted);
                    throw new TimeoutException($"Connect timeout {endpoint}");
                }
                await connectTask;

                SetConn(endpoint, true);   // ghi log "khôi phục" nếu trước đó đang mất
                backoff = RetryMinMs;      // kết nối OK -> reset backoff

                var stream = tcp.GetStream();
                using var plc = new PLC();

                while (_isRunning && !token.IsCancellationRequested && tcp.Connected)
                {
                    foreach (var st in stations)
                    {
                        token.ThrowIfCancellationRequested();

                        try
                        {
                            // Báo còn sống
                            await plc.WriteBit(stream, IoTimeoutMs, PLC.PlcDeviceType.M, st.AddressAlive, true);

                            // Kiểm tra trigger của trạm
                            var trigger = await plc.ReadBit(stream, IoTimeoutMs, PLC.PlcDeviceType.M, st.AddressTrigger);
                            if (!trigger) continue;

                            if (st.StationType == StationType.Assembly)
                            {
                                // Trạm lắp ráp: vùng Cabi = cabinet (bắt buộc), vùng cánh = cánh (có thể rỗng).
                                // Reg = 0 -> không đọc vùng đó.
                                string cabinetSerial = "";
                                if (st.TotalRegisterData > 0)
                                    cabinetSerial = ((string)await plc.ReadData(stream, IoTimeoutMs, PLC.PlcDeviceType.D,
                                        st.AddressData, st.TotalRegisterData, PLC.DataType.ASCII))?.Trim() ?? "";

                                string doorSerial = "";
                                if (st.TotalRegisterDoor > 0)
                                    doorSerial = ((string)await plc.ReadData(stream, IoTimeoutMs, PLC.PlcDeviceType.D,
                                        st.AddressDataDoor, st.TotalRegisterDoor, PLC.DataType.ASCII))?.Trim() ?? "";

                                if (!string.IsNullOrEmpty(cabinetSerial))
                                    await _stockService.HandleAssemblyAsync(st.LineId, doorSerial, cabinetSerial);
                            }
                            else if (st.StationType == StationType.Door)
                            {
                                // Trạm vệ sinh cánh: dùng cặp Data cánh / Reg cánh. Reg = 0 -> không đọc.
                                if (st.TotalRegisterDoor > 0)
                                {
                                    var serial = ((string)await plc.ReadData(stream, IoTimeoutMs, PLC.PlcDeviceType.D,
                                        st.AddressDataDoor, st.TotalRegisterDoor, PLC.DataType.ASCII))?.Trim() ?? "";
                                    if (!string.IsNullOrEmpty(serial))
                                        await _stockService.HandleScanAsync(st.StationType, st.LineId, serial);
                                }
                            }
                            else
                            {
                                // Trạm vệ sinh cabinet: dùng cặp Data Cabi / Reg Cabi. Reg = 0 -> không đọc.
                                if (st.TotalRegisterData > 0)
                                {
                                    var serial = ((string)await plc.ReadData(stream, IoTimeoutMs, PLC.PlcDeviceType.D,
                                        st.AddressData, st.TotalRegisterData, PLC.DataType.ASCII))?.Trim() ?? "";
                                    if (!string.IsNullOrEmpty(serial))
                                        await _stockService.HandleScanAsync(st.StationType, st.LineId, serial);
                                }
                            }

                            // Hạ trigger
                            await plc.WriteBit(stream, IoTimeoutMs, PLC.PlcDeviceType.M, st.AddressTrigger, false);
                        }
                        catch (InvalidOperationException ioEx)
                        {
                            // Lỗi NGHIỆP VỤ/CẤU HÌNH của riêng trạm này (vd PLC trả error code do
                            // địa chỉ thanh ghi sai). KHÔNG ngắt kết nối -> bỏ qua trạm này, đi tiếp
                            // các trạm khác. Có rate-limit để không spam log.
                            LogStationError(endpoint, st, ioEx.Message);
                        }
                    }

                    await Task.Delay(300, token);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                SetConn(endpoint, false, ex.Message);  // ghi log "mất kết nối" nếu trước đó đang OK
            }

            // Backoff: chờ trước khi thử lại, tăng dần đến RetryMaxMs
            try { await Task.Delay(backoff, token); }
            catch (OperationCanceledException) { break; }
            backoff = Math.Min(backoff * 2, RetryMaxMs);
        }

        SetConn(endpoint, false);
    }

    /// <summary>
    /// Cập nhật trạng thái kết nối của 1 endpoint. Chỉ ghi log khi trạng thái THAY ĐỔI.
    /// </summary>
    private void SetConn(string endpoint, bool ok, string? reason = null)
    {
        bool had = _connState.TryGetValue(endpoint, out var prev) && prev;
        _connState[endpoint] = ok;
        _connReason[endpoint] = ok ? "" : (reason ?? "Mất kết nối");

        if (ok && !had)
            Log($"[{endpoint}] CONNECTED (khôi phục kết nối).");
        else if (!ok && had)
            Log($"[{endpoint}] DISCONNECTED (mất kết nối){(reason != null ? " - " + reason : "")}.");

        RaiseSummary();
    }

    private void RaiseSummary()
    {
        int total = _connState.Count;
        int ok = _connState.Count(kv => kv.Value);
        ConnectionSummaryChanged?.Invoke(ok, total);
        ConnectionsChanged?.Invoke(GetConnections());
    }

    private static readonly object _logLock = new();

    // Rate-limit log lỗi trạm: lưu thời điểm + nội dung lỗi gần nhất theo station id,
    // chỉ ghi lại nếu nội dung đổi hoặc đã quá 60s, tránh spam khi 1 trạm lỗi liên tục.
    private readonly ConcurrentDictionary<int, (string msg, DateTime at)> _stationErrLog = new();

    /// <summary>
    /// Ghi log lỗi nghiệp vụ/cấu hình của 1 trạm (không phải lỗi kết nối).
    /// Có chống spam: cùng một lỗi chỉ ghi lại tối đa mỗi 60 giây.
    /// </summary>
    private void LogStationError(string endpoint, StationSetting st, string message)
    {
        var now = DateTime.Now;
        if (_stationErrLog.TryGetValue(st.Id, out var last)
            && last.msg == message && (now - last.at).TotalSeconds < 60)
            return; // cùng lỗi, chưa đủ 60s -> bỏ qua để không spam

        _stationErrLog[st.Id] = (message, now);
        Log($"[{endpoint}] Trạm '{st.Name}' (Id {st.Id}) lỗi đọc/ghi -> bỏ qua trạm này, vẫn giữ kết nối. Chi tiết: {message}");
    }

    /// <summary>
    /// Ghi log ra file plc_connection.log cạnh file thực thi.
    /// </summary>
    private static void Log(string message)
    {
        try
        {
            lock (_logLock)
            {
                var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "plc_connection.log");
                RotateIfTooBig(path);
                using var w = new StreamWriter(path, true, Encoding.UTF8);
                w.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}");
            }
        }
        catch { }
    }

    /// <summary>
    /// Xoay vòng log đơn giản: nếu file vượt ~5MB thì đổi tên thành ".old" (giữ 1 đời),
    /// tránh file log phình vô hạn khi chạy 24/7 nhiều tháng.
    /// </summary>
    private static void RotateIfTooBig(string path)
    {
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
    }
}

/// <summary>
/// Thông tin trạng thái 1 kết nối PLC (endpoint = "ip:port").
/// </summary>
public class PlcConnectionInfo
{
    public string Endpoint { get; }
    public bool IsConnected { get; }
    public string Reason { get; }
    public string StatusText => IsConnected ? "Đã kết nối" : "Mất kết nối";

    public PlcConnectionInfo(string endpoint, bool isConnected, string reason = "")
    {
        Endpoint = endpoint;
        IsConnected = isConnected;
        Reason = reason ?? "";
    }
}
