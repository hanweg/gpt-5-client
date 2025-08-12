using System;
using System.Globalization;
using System.Windows.Data;

namespace ChatGPT5Client.WPF;

public class ModelComparisonConverter : IValueConverter
{
    public static readonly ModelComparisonConverter Instance = new();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string selectedModel && parameter is string modelItem)
        {
            return selectedModel == modelItem;
        }
        return false;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}