using System;
using System.Globalization;
using System.Windows.Data;

namespace DevLab.Custom.Controls;

/// <summary>可用宽度不足时将四张概览卡片切为两列。</summary>
public sealed class HardwareColumnsConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is double width && width < 680 ? 2 : 4;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
