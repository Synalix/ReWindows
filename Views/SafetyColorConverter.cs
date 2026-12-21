using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using ReWindows.ViewModels;
using System;
using System.Globalization;

namespace ReWindows
{
    /// <summary>
    /// Maps a TweakSafety to a brush. Pass ConverterParameter="bg" for the soft tinted chip background,
    /// otherwise the solid text colour is returned. Brushes are created once and shared.
    /// </summary>
    public class SafetyColorConverter : IValueConverter
    {
        private static readonly Color Safe = Color.Parse("#3fb97a");
        private static readonly Color Moderate = Color.Parse("#e0953a");
        private static readonly Color Dangerous = Color.Parse("#e5534b");

        private static readonly ISolidColorBrush SafeFg = new ImmutableSolidColorBrush(Safe);
        private static readonly ISolidColorBrush ModerateFg = new ImmutableSolidColorBrush(Moderate);
        private static readonly ISolidColorBrush DangerousFg = new ImmutableSolidColorBrush(Dangerous);
        private static readonly ISolidColorBrush SafeBg = new ImmutableSolidColorBrush(Safe, 0.16);
        private static readonly ISolidColorBrush ModerateBg = new ImmutableSolidColorBrush(Moderate, 0.16);
        private static readonly ISolidColorBrush DangerousBg = new ImmutableSolidColorBrush(Dangerous, 0.16);

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            bool bg = parameter as string == "bg";
            return value is TweakSafety safety ? safety switch
            {
                TweakSafety.Safe => bg ? SafeBg : SafeFg,
                TweakSafety.Moderate => bg ? ModerateBg : ModerateFg,
                TweakSafety.Dangerous => bg ? DangerousBg : DangerousFg,
                _ => Brushes.Gray
            } : Brushes.Gray;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}
