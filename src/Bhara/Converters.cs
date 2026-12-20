using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using Bhara.Core;

namespace Bhara;

/// <summary>Badge background for পরিশোধিত / আংশিক / বাকি, from the current light/dark colours.</summary>
public sealed class StateBackgroundConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value switch
    {
        RentState.Paid => Theme("PaidBackBrush"),
        RentState.Partial => Theme("PartialBackBrush"),
        _ => Theme("UnpaidBackBrush"),
    };

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;

    internal static Brush Theme(string key) =>
        Application.Current?.TryFindResource(key) as Brush ?? Brushes.Gray;

    internal static SolidColorBrush Brush(string hex)
    {
        var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        b.Freeze();
        return b;
    }
}

public sealed class StateForegroundConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value switch
    {
        RentState.Paid => StateBackgroundConverter.Theme("PaidForeBrush"),
        RentState.Partial => StateBackgroundConverter.Theme("PartialForeBrush"),
        _ => StateBackgroundConverter.Theme("UnpaidForeBrush"),
    };

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Visible when the value is true (or, with parameter "not", when false).</summary>
public sealed class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var on = value is true;
        if (parameter is "not") on = !on;
        return on ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Visible when the value is a non-empty string or a non-null object.</summary>
public sealed class NotEmptyToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is null || value is string { Length: 0 } ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>True when all bound values are equal; used to highlight the current menu item.</summary>
public sealed class EqualsMultiConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) =>
        values.Length >= 2 && Equals(values[0]?.ToString(), values[1]?.ToString());

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => [];
}
