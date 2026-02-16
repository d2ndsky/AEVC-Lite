using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace AEVC.App.Converters
{
    public class NullToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Handle boolean values
            if (value is bool b)
            {
                bool isVisible = b;
                if (parameter?.ToString() == "Invert")
                {
                    isVisible = !isVisible;
                }
                return isVisible ? Visibility.Visible : Visibility.Collapsed;
            }

            // Handle null values (original behavior)
            bool isNull = value == null;
            if (parameter?.ToString() == "Invert")
            {
                return isNull ? Visibility.Visible : Visibility.Collapsed;
            }
            return isNull ? Visibility.Collapsed : Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return System.Windows.Data.Binding.DoNothing;
        }
    }
}
