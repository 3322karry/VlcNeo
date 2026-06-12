using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace VlcNeo.Helpers;

// bool → Visibility (true=Visible)
public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
        => value is true ? Visibility.Visible : Visibility.Collapsed;
    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => value is Visibility.Visible;
}

// bool → Visibility (true=Collapsed, inverted)
public class BoolToVisibilityInvertedConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
        => value is true ? Visibility.Collapsed : Visibility.Visible;
    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => value is Visibility.Collapsed;
}

// bool → inverted bool
public class InvertBoolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
        => value is bool b && !b;
    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => value is bool b && !b;
}

// IsPlaying → play/pause icon glyph
public class PlayPauseIconConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
        => value is true ? "\uE769" : "\uE768"; // Pause : Play
    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();
}

// IsMuted → speaker icon glyph
public class MuteIconConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
        => value is true ? "\uE74F" : "\uE767"; // Mute : Volume
    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();
}

// IsActive bool → accent or white foreground brush
public class ActiveColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is true)
        {
            // Try get accent color from resources
            if (Application.Current.Resources.TryGetValue("AppAccentBrush", out var brush))
                return brush;
            return new SolidColorBrush(Color.FromArgb(255, 255, 136, 0));
        }
        return new SolidColorBrush(Color.FromArgb(204, 255, 255, 255));
    }
    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();
}

// double/int → string
public class IntToStringConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
        => ((int)(double)value).ToString();
    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => double.TryParse(value?.ToString(), out var d) ? d : 0.0;
}

// TimeSpan → "hh:mm:ss" string
public class TimeSpanToStringConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is TimeSpan ts)
            return ts.TotalHours >= 1 ? ts.ToString(@"h\:mm\:ss") : ts.ToString(@"m\:ss");
        return "0:00";
    }
    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();
}
