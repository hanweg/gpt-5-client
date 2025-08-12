using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace ChatGPT5Client.WPF;

public class InverseBoolToVisibilityConverter : IValueConverter
{
    private static InverseBoolToVisibilityConverter? _instance;
    public static InverseBoolToVisibilityConverter Instance => _instance ??= new InverseBoolToVisibilityConverter();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool boolValue)
        {
            return boolValue ? Visibility.Collapsed : Visibility.Visible;
        }
        return Visibility.Visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is Visibility visibility)
        {
            return visibility != Visibility.Visible;
        }
        return false;
    }
}