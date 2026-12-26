using System;
using System.Globalization;
using System.Windows.Data;

namespace Spotwifi.Converters
{
    /// <summary>Đổi AlternationIndex (bắt đầu từ 0) thành số thứ tự bắt đầu từ 1.</summary>
    public class PlusOneConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value is int i ? (i + 1).ToString() : string.Empty;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}
