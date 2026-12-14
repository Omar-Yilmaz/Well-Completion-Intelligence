using System.Globalization;
using System.Windows.Data;

namespace WCI.App.Converters;

/// <summary>
/// Culture-safe converter for nullable double fields so users can type decimals like "2902.273"
/// or intermediate states like "2902." without WPF stripping the decimal point mid-keystroke.
/// </summary>
public sealed class NullableDoubleConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is double d ? d.ToString("0.######", CultureInfo.InvariantCulture) : "";

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var raw = (value as string)?.Trim();
        if (string.IsNullOrEmpty(raw)) return null;

        // Normalize comma decimal separators (common on regional keyboards) to invariant dot
        string normalized = raw.Replace(',', '.');
        if (normalized is "-" or "." or "-." || normalized.EndsWith('.'))
            return Binding.DoNothing;

        return double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out double result)
            ? result
            : Binding.DoNothing;
    }
}

/// <summary>
/// Culture-safe converter for non-nullable double fields (e.g., Efficiency Calculator & Schematic depths).
/// </summary>
public sealed class DoubleConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is double d ? d.ToString("0.######", CultureInfo.InvariantCulture) : "0";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var raw = (value as string)?.Trim();
        if (string.IsNullOrEmpty(raw)) return Binding.DoNothing;

        string normalized = raw.Replace(',', '.');
        if (normalized is "-" or "." or "-." || normalized.EndsWith('.'))
            return Binding.DoNothing;

        return double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out double result)
            ? result
            : Binding.DoNothing;
    }
}
