using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using WIPMonitor.Models.Enums;

namespace WIPMonitor.Converter;

/// <summary>Ghép nhiều giá trị thành chuỗi "a|b|c" cho CommandParameter của drill-down.</summary>
public class JoinPipeConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        => string.Join("|", values.Select(v => v?.ToString() ?? ""));

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// StationType -> bool: true nếu loại trạm nằm trong danh sách cho phép truyền qua ConverterParameter.
/// Parameter dạng "Door,Assembly" hoặc "Cabinet,Assembly".
/// </summary>
public class StationTypeEnabledConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not StationType t || parameter is not string allowed) return false;
        foreach (var p in allowed.Split(','))
            if (string.Equals(p.Trim(), t.ToString(), StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}

/// <summary>bool -> Visibility (true = Visible).</summary>
public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => (value is bool b && b) ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => value is Visibility v && v == Visibility.Visible;
}

/// <summary>ProductType -> nhãn tiếng Việt.</summary>
public class ProductTypeToTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is ProductType t ? (t == ProductType.Door ? "Cánh" : "Cabinet") : "";

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}

/// <summary>StockStatus -> nhãn tiếng Việt.</summary>
public class StockStatusToTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is StockStatus s ? (s == StockStatus.Ready ? "Sẵn sàng" : "Đã lắp ráp") : "";

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}

/// <summary>int (Count) -> Visibility: 0 = Visible (để hiện thông báo rỗng), khác 0 = Collapsed.</summary>
public class ZeroToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => (value is int n && n == 0) ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}
