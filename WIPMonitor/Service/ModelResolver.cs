namespace WIPMonitor.Service;

/// <summary>
/// Suy ra model từ serial. Cả cánh (door) và cabinet đều lấy 12 ký tự đầu của serial.
/// Cabinet yêu cầu bắt đầu bằng "NR"; cánh chỉ cần đủ độ dài.
/// </summary>
public class ModelResolver
{
    /// <summary>
    /// Model cabinet = 12 ký tự đầu, serial phải bắt đầu "NR". Null nếu không hợp lệ.
    /// </summary>
    public string? ResolveCabinetModel(string serial)
    {
        if (string.IsNullOrWhiteSpace(serial)) return null;
        serial = serial.Trim();
        if (serial.Length < 12) return null;
        if (!serial.StartsWith("NR", StringComparison.OrdinalIgnoreCase)) return null;
        return serial.Substring(0, 12);
    }

    /// <summary>
    /// Model cánh = 12 ký tự đầu của serial. Null nếu serial quá ngắn.
    /// </summary>
    public string? ResolveDoorModel(string serial)
    {
        if (string.IsNullOrWhiteSpace(serial)) return null;
        serial = serial.Trim();
        if (serial.Length < 12) return null;
        return serial.Substring(0, 12);
    }
}
