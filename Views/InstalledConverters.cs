using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using System;
using System.Globalization;

namespace ReWindows
{
    /// <summary>Installed apps get an amber chip (they can be removed); missing apps get a neutral green one.</summary>
    public class InstalledColorConverter : IValueConverter
    {
        private static readonly Color Installed = Color.Parse("#e0953a");
        private static readonly Color Missing = Color.Parse("#3fb97a");

        private static readonly ISolidColorBrush InstalledFg = new ImmutableSolidColorBrush(Installed);
        private static readonly ISolidColorBrush MissingFg = new ImmutableSolidColorBrush(Missing);
        private static readonly ISolidColorBrush InstalledBg = new ImmutableSolidColorBrush(Installed, 0.16);
        private static readonly ISolidColorBrush MissingBg = new ImmutableSolidColorBrush(Missing, 0.16);

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            bool bg = parameter as string == "bg";
            bool installed = value is true;
            return installed ? (bg ? InstalledBg : InstalledFg) : (bg ? MissingBg : MissingFg);
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }

    public class InstalledTextConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            value is true ? "Installed" : "Not installed";

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}
