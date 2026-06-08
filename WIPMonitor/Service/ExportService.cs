using System.IO;
using System.Text;
using ClosedXML.Excel;
using WIPMonitor.Models.Database;
using WIPMonitor.Models.Enums;

namespace WIPMonitor.Service;

/// <summary>
/// Xuất dữ liệu ra Excel (.xlsx) hoặc CSV (.csv) tùy phần mở rộng file người dùng chọn.
/// </summary>
public class ExportService
{
    private static bool IsCsv(string path) => path.EndsWith(".csv", StringComparison.OrdinalIgnoreCase);

    // ===== STOCK =====
    public void ExportStocks(string filePath, IEnumerable<Stock> stocks)
    {
        var headers = new[] { "Serial", "Loại", "Model", "Line nguồn", "Trạng thái", "Thời gian vào", "Line lắp ráp", "Thời gian lắp ráp" };
        var rows = stocks.Select(s => new object[]
        {
            s.Serial,
            s.ProductType == ProductType.Door ? "Cánh" : "Cabinet",
            s.Model,
            string.IsNullOrEmpty(s.SourceLineName) ? s.SourceLineId.ToString() : s.SourceLineName,
            s.Status == StockStatus.Ready ? "Sẵn sàng" : "Đã lắp ráp",
            s.DateTimeInsertDisplay,
            s.ConsumedLineId?.ToString() ?? "",
            s.DateTimeConsumedDisplay
        });

        if (IsCsv(filePath)) WriteCsv(filePath, headers, rows);
        else WriteXlsx(filePath, "Stock", headers, rows);
    }

    // ===== MASTER (DoorCabinetMap) =====
    public void ExportDoorCabinetMap(string filePath, IEnumerable<DoorCabinetMap> maps)
    {
        var headers = new[]
        {
            "CabinetModel", "DoorModel1", "DoorModel2", "DoorModel3", "DoorModel4", "DoorModel5",
            "DoorModel6", "DoorModel7", "DoorModel8", "DoorModel9", "DoorModel10"
        };
        var rows = maps.Select(m => new object[]
        {
            m.CabinetModel,
            m.DoorModel1, m.DoorModel2, m.DoorModel3, m.DoorModel4, m.DoorModel5,
            m.DoorModel6, m.DoorModel7, m.DoorModel8, m.DoorModel9, m.DoorModel10
        });

        if (IsCsv(filePath)) WriteCsv(filePath, headers, rows);
        else WriteXlsx(filePath, "DoorCabinetMap", headers, rows);
    }

    // ===== TEMPLATE import master =====
    public void ExportMasterTemplate(string filePath)
    {
        var headers = new[]
        {
            "CabinetModel", "DoorModel1", "DoorModel2", "DoorModel3", "DoorModel4", "DoorModel5",
            "DoorModel6", "DoorModel7", "DoorModel8", "DoorModel9", "DoorModel10"
        };
        var rows = new List<object[]>
        {
            new object[] { "NR-BD41WGVB1", "NR-DOORAAA01", "NR-DOORBBB01", "", "", "", "", "", "", "", "" },
            new object[] { "NR-SV341MPV1", "NR-DOORBBB01", "", "", "", "", "", "", "", "", "" }
        };

        if (IsCsv(filePath)) WriteCsv(filePath, headers, rows);
        else WriteXlsx(filePath, "Template", headers, rows);
    }

    // ===== Helpers =====
    private static void WriteXlsx(string filePath, string sheet, string[] headers, IEnumerable<object[]> rows)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(sheet);
        for (int c = 0; c < headers.Length; c++) ws.Cell(1, c + 1).Value = headers[c];
        ws.Row(1).Style.Font.Bold = true;

        int r = 2;
        foreach (var row in rows)
        {
            for (int c = 0; c < row.Length; c++)
                ws.Cell(r, c + 1).Value = row[c]?.ToString() ?? "";
            r++;
        }
        ws.Columns().AdjustToContents();
        wb.SaveAs(filePath);
    }

    private static void WriteCsv(string filePath, string[] headers, IEnumerable<object[]> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", headers.Select(Escape)));
        foreach (var row in rows)
            sb.AppendLine(string.Join(",", row.Select(v => Escape(v?.ToString() ?? ""))));
        // UTF-8 BOM để Excel mở tiếng Việt không lỗi font
        File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(true));
    }

    private static string Escape(string v)
    {
        if (v.Contains(',') || v.Contains('"') || v.Contains('\n'))
            return "\"" + v.Replace("\"", "\"\"") + "\"";
        return v;
    }
}
