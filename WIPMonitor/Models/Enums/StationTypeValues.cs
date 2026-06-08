using System;

namespace WIPMonitor.Models.Enums;

/// <summary>
/// Cung cấp danh sách giá trị StationType cho binding trong XAML (DataGridComboBoxColumn).
/// </summary>
public static class StationTypeValues
{
    public static Array All => Enum.GetValues(typeof(StationType));
}
